using System.Collections.Generic;
using UnityEngine;

public class BattlefieldManager : MonoBehaviour
{
    [Header("Field Settings")]
    [SerializeField]
    private int maxMinions = 6;
    public bool HasAvailableMinionSlot => minions.Count < maxMinions;

    [Header("UI")]
    [SerializeField]
    private Transform minionContainer;
    public Transform MinionContainer => minionContainer;

    [SerializeField]
    private GameObject minionPrefab;

    [SerializeField]
    private BattlefieldLayout battlefieldLayout;

    [SerializeField]
    private PlayerSide side;

    [SerializeField]
    private GameManager gameManager;

    private List<RuntimeCard> minions = new List<RuntimeCard>();

    // This has the list of cards in field
    private Dictionary<RuntimeCard, MinionView> minionViews =
        new Dictionary<RuntimeCard, MinionView>();
    public IReadOnlyList<RuntimeCard> Minions => minions;

    public static event System.Action<RuntimeCard> OnUnitSummoned;

    private List<RuntimeCard> GetAllEquippedArtifacts()
    {
        List<RuntimeCard> artifacts = new List<RuntimeCard>();

        foreach (RuntimeCard minion in minions)
        {
            foreach (RuntimeCard artifact in minion.EquippedArtifacts)
            {
                if (artifact == null)
                    continue;

                artifacts.Add(artifact);
            }
        }

        return artifacts;
    }

    /// <summary>
    /// Puts a unit onto the field because an effect summoned it. Unlike playing it from hand,
    /// the unit's own 등장 (Battlecry) does not run; summon reactions and auras still do.
    /// </summary>
    public bool SummonCard(RuntimeCard card)
    {
        if (card == null)
            return false;
        card.SuppressBattlecryForSummon();
        try
        {
            return PlayCard(card);
        }
        finally
        {
            card.AllowBattlecry();
        }
    }

    public bool PlayCard(RuntimeCard card)
    {
        if (card == null)
        {
            Debug.LogWarning("Tried to play a null card.");

            return false;
        }

        // Card must currently be in Hand.
        if (card.Zone != CardZone.Hand)
        {
            Debug.LogWarning(
                $"{card.Data.cardName} cannot be played. " + $"Current zone: {card.Zone}"
            );

            return false;
        }

        // Check field capacity.
        if (minions.Count >= maxMinions)
        {
            Debug.Log("Battlefield is full!");

            return false;
        }

        // Only Monsters and Apostles can become minions.
        if (!(card.Data is MonsterData))
        {
            Debug.LogWarning($"{card.Data.cardName} cannot be placed " + $"on the battlefield.");

            return false;
        }

        // =====================================================
        // COMMIT PLAY
        // =====================================================

        // Validation succeeded.
        // The card is now being played, so it leaves the hand
        // BEFORE any Battlecry can resolve.
        HandManager hand = GameManager.Instance.GetHandManager(card.Owner);

        if (hand != null)
        {
            hand.RemoveCardFromHand(card);
        }

        // From here on a commander is an ordinary monster (see RuntimeCard.ReleaseCommander).
        card.ReleaseCommander();

        // Add to battlefield.
        minions.Add(card);

        // Change logical zone.
        card.ChangeZone(CardZone.Field);

        card.InitializeCombatStats();

        // Create visual representation.
        CreateMinionView(card);
        OnUnitSummoned?.Invoke(card);
        RefreshPassives();
        RefreshArtifactEffects();

        // Battlecry happens AFTER the card has left the hand.
        GameManager.Instance.EffectManager.ResolveBattlecry(card);

        return true;
    }

    public void ApplyRemoteField(List<RuntimeCard> cards)
    {
        // The guest only sees that a unit is gone, not why, so it fades out without the death effect.
        foreach (var old in new List<RuntimeCard>(minions))
            if (!cards.Contains(old))
                RemoveMinionView(old, died: false);
        foreach (var card in cards)
        {
            if (!minionViews.ContainsKey(card))
                CreateMinionView(card);
            else if (minionViews[card] != null)
                minionViews[card].SetMinion(card);
            RefreshMinionView(card);
        }
        minions.Clear();
        minions.AddRange(cards);
        if (battlefieldLayout != null)
            battlefieldLayout.RefreshLayout();
    }

    private void CreateMinionView(RuntimeCard card)
    {
        // Headless battles (automated tests) have no prefab and run without views.
        if (minionPrefab == null)
            return;

        GameObject minionObject = Instantiate(minionPrefab, minionContainer);

        MinionView minionView = minionObject.GetComponent<MinionView>();

        minionView.SetMinion(card);

        minionViews[card] = minionView;
        BattleFeedback.UnitEntered();
    }

    public void RefreshMinionView(RuntimeCard card)
    {
        if (card == null)
            return;

        if (!minionViews.TryGetValue(card, out MinionView view))
            return;

        if (view == null)
            return;

        view.RefreshStats();
        view.RefreshArtifacts();

        Debug.Log(
            $"Refreshing UI for {card.Data.cardName}: " + $"{card.GetAttack()}/{card.CurrentHealth}"
        );
    }

    private void RemoveMinionView(RuntimeCard card, bool died)
    {
        if (!minionViews.TryGetValue(card, out MinionView view))
            return;

        if (view != null)
        {
            BattleFeedback.UnitRemoved(view, died);
            Destroy(view.gameObject);
        }

        minionViews.Remove(card);
    }

    public void RefreshAttackers(PlayerSide side)
    {
        foreach (RuntimeCard card in minions)
        {
            if (card.Owner == side)
            {
                card.ResetForTurn();
            }
        }
    }

    public bool RemoveCard(RuntimeCard card)
    {
        if (card == null)
            return false;

        if (!minions.Contains(card))
            return false;

        // Remove effects from artifacts equipped to this minion.
        foreach (RuntimeCard artifact in card.EquippedArtifacts)
        {
            if (artifact == null)
                continue;

            foreach (RuntimeCard minion in minions)
            {
                minion.RemoveModifiersFromSource(artifact);
            }
        }

        RuntimeCard killer = card.LethalStatSnapshot != null ? card.LastDamageSource : null;
        RuntimeModifier defeatedStats =
            card.LethalStatSnapshot
            ?? new RuntimeModifier(card.GetAttack(), card.GetMaxHealth(), false);
        minions.Remove(card);
        card.ChangeZone(CardZone.Graveyard);

        RemoveMinionView(card, died: true);
        RuntimeCard.PublishTrigger(CardTriggerType.UnitDied, killer, card, defeatedStats);
        if (killer != null && killer.Owner != card.Owner)
            RuntimeCard.PublishTrigger(CardTriggerType.UnitKilled, killer, card, defeatedStats);

        RefreshPassives();
        RefreshArtifactEffects();

        GameManager.Instance.EffectManager.ResolveDeathrattle(card);

        // Artifact deathrattles above still see the equipment; afterwards it follows the unit to the Graveyard.
        card.RemoveAllArtifacts();

        return true;
    }

    public void SetMinionSelected(RuntimeCard card, bool selected)
    {
        if (card == null)
            return;

        if (!minionViews.TryGetValue(card, out MinionView view))
        {
            return;
        }

        if (view == null)
            return;

        view.SetSelected(selected);
        battlefieldLayout.RefreshLayout();
    }

    public void RefreshPassives()
    {
        var all = new List<RuntimeCard>();
        foreach (PlayerSide side in new[] { PlayerSide.Player, PlayerSide.Opponent })
        {
            var field = GameManager.Instance.GetBattlefield(side);
            if (field != null)
                all.AddRange(field.Minions);
        }
        foreach (var unit in all)
        {
            unit.RemovePassiveModifiers();
            unit.ClearPassiveBaseStatOverride();
        }
        foreach (var source in all)
        {
            if (source.IsSilenced || !(source.Data is MinionData data))
                continue;
            foreach (var effect in data.Passives)
            {
                if (effect is TriggeredEffect)
                    continue;
                var targets = all.FindAll(unit =>
                    unit.Owner == source.Owner && effect.IsValidTarget(source, unit)
                );
                source.SetResolvingPassive(true);
                try
                {
                    effect.Resolve(source, targets);
                }
                finally
                {
                    source.SetResolvingPassive(false);
                }
            }
        }
        // Artifact auras, for the unit wearing them (silence does not remove artifacts).
        foreach (var source in all)
        {
            foreach (var effect in new List<CardEffect>(source.ArtifactPassives))
            {
                if (effect is TriggeredEffect || effect is ConditionalStatEffect)
                    continue;
                var targets = all.FindAll(unit =>
                    unit.Owner == source.Owner && effect.IsValidTarget(source, unit)
                );
                source.SetResolvingPassive(true);
                try
                {
                    effect.Resolve(source, targets);
                }
                finally
                {
                    source.SetResolvingPassive(false);
                }
            }
        }
        foreach (var unit in all)
        {
            unit.RecalculateCurrentHealth();
            GameManager.Instance.GetBattlefield(unit.Owner)?.RefreshMinionView(unit);
        }
        foreach (PlayerSide side in new[] { PlayerSide.Player, PlayerSide.Opponent })
            GameManager.Instance.GetHandManager(side)?.RefreshAllCardViews();
    }

    public bool BounceCard(RuntimeCard card)
    {
        if (card == null)
            return false;

        if (!minions.Contains(card))
            return false;

        PlayerSide owner = card.Owner;

        HandManager hand = GameManager.Instance.GetHandManager(owner);

        if (hand == null)
            return false;

        // =====================================================
        // REMOVE ARTIFACT EFFECTS
        // =====================================================

        foreach (RuntimeCard artifact in card.EquippedArtifacts)
        {
            if (artifact == null)
                continue;

            foreach (RuntimeCard minion in minions)
            {
                minion.RemoveModifiersFromSource(artifact);
            }
        }

        // =====================================================
        // REMOVE ARTIFACTS
        // =====================================================

        card.RemoveAllArtifacts();

        // =====================================================
        // REMOVE FROM FIELD
        // =====================================================

        minions.Remove(card);

        RemoveMinionView(card, died: false);

        // =====================================================
        // RESET FIELD STATE
        // =====================================================

        card.ResetAfterBounce();

        // =====================================================
        // TRY TO RETURN TO HAND
        // =====================================================

        card.ChangeZone(CardZone.Hand);

        bool returned = hand.AddCard(card);

        if (!returned)
        {
            // Hand is full.
            // The bounced card is discarded instead.
            card.ChangeZone(CardZone.Graveyard);

            Debug.Log(
                $"{card.Data.cardName} could not return " + $"to hand because the hand was full."
            );
        }
        else
        {
            Debug.Log($"{card.Data.cardName} returned to " + $"{owner}'s hand.");
        }

        // =====================================================
        // RECALCULATE FIELD
        // =====================================================

        RefreshPassives();
        RefreshArtifactEffects();

        return true;
    }

    public void RefreshArtifactEffects()
    {
        // Remove existing artifact-effect modifiers.
        foreach (RuntimeCard minion in minions)
        {
            foreach (RuntimeCard artifact in GetAllEquippedArtifacts())
            {
                if (artifact == null)
                    continue;

                if (
                    artifact.Data is ArtifactData merchandise
                    && merchandise.ArtifactEffect is MayoEquipmentEffect
                )
                    continue;
                minion.RemoveModifiersFromSource(artifact);
            }
        }

        // Reapply artifact effects.
        foreach (RuntimeCard carrier in minions)
        {
            foreach (RuntimeCard artifact in carrier.EquippedArtifacts)
            {
                if (artifact == null)
                    continue;

                if (!(artifact.Data is ArtifactData artifactData))
                    continue;

                if (artifactData.ArtifactEffect is MayoEquipmentEffect)
                    continue; // Equipment activation is not an aura refresh.
                if (artifactData.ArtifactEffect == null)
                    continue;

                GameManager.Instance.EffectManager.ResolveArtifactEffect(
                    artifact,
                    artifactData.ArtifactEffect
                );
            }
        }

        // Refresh UI.
        foreach (RuntimeCard minion in minions)
        {
            RefreshMinionView(minion);
        }
    }

    public bool TransformCard(RuntimeCard target, CardData newData, bool allowCommander = false)
    {
        if (target == null || newData == null)
            return false;

        if (!minions.Contains(target))
            return false;

        if (!(newData is MinionData))
        {
            Debug.LogWarning(
                $"{newData.cardName} cannot be used " + $"as a Transform target result."
            );

            return false;
        }

        if (target.IsCommander && !allowCommander)
        {
            Debug.LogWarning("Commanders cannot currently be transformed.");

            return false;
        }

        string oldName = target.Data.cardName;

        // =====================================================
        // REMOVE ARTIFACT EFFECTS
        // =====================================================

        foreach (RuntimeCard artifact in target.EquippedArtifacts)
        {
            if (artifact == null)
                continue;

            foreach (RuntimeCard minion in minions)
            {
                minion.RemoveModifiersFromSource(artifact);
            }
        }

        // =====================================================
        // REMOVE EQUIPMENT
        // =====================================================

        // Transform is not death.
        // Artifact Deathrattles do NOT activate.
        target.RemoveAllArtifacts();

        // =====================================================
        // TRANSFORM
        // =====================================================

        bool success = target.TransformInto(newData);

        if (!success)
            return false;

        Debug.Log($"{oldName} transformed into " + $"{newData.cardName}.");

        // =====================================================
        // RECALCULATE FIELD
        // =====================================================

        RefreshPassives();
        RefreshArtifactEffects();

        RefreshTransformedMinionView(target);

        return true;
    }

    private void RefreshTransformedMinionView(RuntimeCard card)
    {
        if (card == null)
            return;

        if (!minionViews.TryGetValue(card, out MinionView view))
            return;

        if (view == null)
            return;

        view.SetMinion(card);

        Debug.Log(
            $"Transform UI refreshed: "
                + $"{card.Data.cardName}, "
                + $"Artwork: "
                + $"{(card.Data.artwork != null ? card.Data.artwork.name : "NULL")}"
        );
    }
}
