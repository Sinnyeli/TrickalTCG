using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "TriggeredEffect", menuName = "Card Effects/Triggered Effect")]
public class TriggeredEffect : CardEffect
{
    [Header("Trigger")]
    [SerializeField]
    private CardTriggerType triggerType;

    [Header("Trigger Conditions")]
    [SerializeField]
    private List<TriggerCondition> conditions = new List<TriggerCondition>();

    [Header("Effects")]
    [SerializeField]
    private List<CardEffect> effects = new List<CardEffect>();

    public enum EventRole
    {
        Subject,
        Actor,
    }

    [Header("Extended event matching")]
    [SerializeField]
    private EventRole matchRole = EventRole.Subject;

    [SerializeField]
    private bool actorMustBeSelf;

    [Tooltip("ON: conditions check the Match Role card, but TriggerCard effects hit the other card " +
        "(e.g. match the defender = Self, then damage the attacker).")]
    [SerializeField]
    private bool targetOtherRole;

    [SerializeField, Min(1)]
    private int requiredOccurrences = 1;

    [SerializeField]
    private bool repeatAfterThreshold = true;

    [SerializeField]
    private bool resetEachTurn;
    public bool ResetEachTurn => resetEachTurn;
    private readonly HashSet<RuntimeCard> resolvingSources = new HashSet<RuntimeCard>();

    public void ResolveGameplayTrigger(
        RuntimeCard source,
        RuntimeCard actor,
        RuntimeCard subject,
        RuntimeModifier snapshot,
        bool fromArtifact = false
    )
    {
        if (actorMustBeSelf && actor != source)
            return;
        RuntimeCard matched = matchRole == EventRole.Actor ? actor : subject;
        RuntimeCard other = matchRole == EventRole.Actor ? subject : actor;
        ResolveTrigger(source, matched, snapshot, fromArtifact, targetOtherRole ? other : null);
    }

    public CardTriggerType TriggerType => triggerType;

    // =========================================================
    // NORMAL RESOLVE
    // =========================================================

    public override void Resolve(RuntimeCard source, List<RuntimeCard> targets)
    {
        // Triggered effects do not resolve immediately.
        // TriggeredEffectManager activates them when
        // the appropriate gameplay event occurs.
    }

    // =========================================================
    // TRIGGER
    // =========================================================

    /// <param name="fromArtifact">An equipped artifact's ability: works even if the wearer is silenced.</param>
    /// <param name="targetOverride">The card TriggerCard effects hit, when it differs from the matched card.</param>
    public void ResolveTrigger(
        RuntimeCard source,
        RuntimeCard triggerCard,
        RuntimeModifier modifier = null,
        bool fromArtifact = false,
        RuntimeCard targetOverride = null
    )
    {
        if (
            source == null
            || (source.IsSilenced && !fromArtifact)
            || resolvingSources.Contains(source)
        )
            return;

        // =====================================================
        // CHECK CONDITIONS
        // =====================================================

        foreach (TriggerCondition condition in conditions)
        {
            if (condition == null)
                continue;

            if (!condition.IsMet(source, triggerCard, modifier))
            {
                return;
            }
        }

        int count = source.CountTrigger(this);
        if (count < Mathf.Max(1, requiredOccurrences))
            return;
        if (!repeatAfterThreshold && count > Mathf.Max(1, requiredOccurrences))
            return;
        if (repeatAfterThreshold)
            source.ResetTriggerCount(this);
        if (!resolvingSources.Add(source))
            return;
        try
        {
            // =====================================================
            // RESOLVE CHILD EFFECTS
            // =====================================================

            foreach (CardEffect effect in effects)
            {
                if (effect == null)
                    continue;

                // =================================================
                // TRIGGER CARD TARGET
                //
                // Used for effects such as Epica:
                //
                // "After you summon a unit,
                // give IT +1/+1."
                // =================================================

                if (effect.TargetType == EffectTargetType.TriggerCard)
                {
                    RuntimeCard hit = targetOverride ?? triggerCard;
                    if (hit == null)
                        continue;

                    // Make sure the trigger card also passes
                    // the effect's normal target filter.
                    if (!effect.MatchesTargetFilter(hit))
                    {
                        continue;
                    }

                    List<RuntimeCard> triggerTargets = new List<RuntimeCard> { hit };

                    if (effect is GainDefeatedStatsEffect gain)
                        gain.ResolveSnapshot(source, modifier);
                    else
                        effect.Resolve(source, triggerTargets);

                    continue;
                }

                // =================================================
                // NORMAL TARGETING
                //
                // Self, FriendlyUnit, EnemyUnit, etc.
                // continue through the normal EffectManager.
                //
                // Used for effects such as Diana:
                //
                // StatsGained trigger
                // -> condition checks the Beastfolk
                // -> BuffEffect targets Diana herself.
                // =================================================

                if (GameManager.Instance == null || GameManager.Instance.EffectManager == null)
                {
                    Debug.LogError("TriggeredEffect could not find " + "EffectManager.");

                    continue;
                }

                GameManager.Instance.EffectManager.ResolveCardEffect(source, effect);
            }
        }
        finally
        {
            resolvingSources.Remove(source);
        }
    }
}
