using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewArtifact", menuName = "TCG/Cards/Artifact")]
public class ArtifactData : CardData
{
    [Header("Stats")]
    [SerializeField]
    private int attackBonus;

    [SerializeField]
    private int healthBonus;

    [Header("Granted Keywords")]
    [SerializeField]
    private List<CardKeyword> grantedKeywords = new List<CardKeyword>();

    [Header("Artifact Effects")]
    [SerializeField]
    private CardEffect artifactEffect;

    [SerializeField]
    private CardEffect deathrattle;

    // =========================================
    // ABILITIES (resolved for the unit wearing the artifact: Self = the wearer)
    // =========================================

    [Header("Abilities (source = wearer)")]
    [Tooltip("장착 시: resolved once, right after the artifact is equipped.")]
    [SerializeField]
    private CardEffect onEquip;

    [Tooltip("상시: TriggeredEffect, AuraEffect or ConditionalStatEffect, active while equipped.")]
    [SerializeField]
    private List<CardEffect> wearerPassives = new List<CardEffect>();

    [Tooltip("내 턴 시작")]
    [SerializeField]
    private CardEffect turnStart;

    [Tooltip("내 턴 종료")]
    [SerializeField]
    private CardEffect turnEnd;

    [Tooltip("Passive rules (damage reduction, combat bonuses …).")]
    [SerializeField]
    private List<ArtifactRuleEntry> rules = new List<ArtifactRuleEntry>();

    public CardEffect OnEquip => onEquip;
    public CardEffect TurnStart => turnStart;
    public CardEffect TurnEnd => turnEnd;

    public IEnumerable<CardEffect> WearerPassives
    {
        get
        {
            if (wearerPassives == null)
                yield break;
            foreach (CardEffect effect in wearerPassives)
                if (effect != null)
                    yield return effect;
        }
    }

    public int RuleAmount(ArtifactRule rule)
    {
        int total = 0;
        if (rules != null)
            foreach (ArtifactRuleEntry entry in rules)
                if (entry.rule == rule)
                    total += entry.amount;
        return total;
    }
    public int AttackBonus => attackBonus;

    public int HealthBonus => healthBonus;

    public CardEffect ArtifactEffect => artifactEffect;

    public CardEffect Deathrattle => deathrattle;

    public bool GrantsKeyword(CardKeyword keyword)
    {
        return grantedKeywords != null && grantedKeywords.Contains(keyword);
    }

    public ArtifactData CreateFusionCopy()
    {
        var copy = Instantiate(this);
        copy.attackBonus = copy.healthBonus = 0; // Already included in captured totals.
        if (artifactEffect != null)
            copy.artifactEffect = Instantiate(artifactEffect);
        if (deathrattle != null)
            copy.deathrattle = Instantiate(deathrattle);
        return copy;
    }
}
