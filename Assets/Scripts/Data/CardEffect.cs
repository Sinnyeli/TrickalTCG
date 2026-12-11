using System.Collections.Generic;
using UnityEngine;

public abstract class CardEffect : ScriptableObject
{
    [Header("Targeting")]
    [SerializeField]
    private EffectTargetType targetType;

    [Header("Target Filter")]
    [SerializeField]
    private EffectTargetFilter targetFilter;

    [SerializeField]
    private CardRace cardRace;

    [SerializeField]
    private CardType cardType;

    public CardRace CardRace => cardRace;
    public CardType CardType => cardType;

    [SerializeField]
    private CardData specificCard;

    [Tooltip("다른: ON이면 이 효과의 주체(자신)는 대상에서 제외됩니다.")]
    [SerializeField]
    private bool excludeSource;

    public bool ExcludeSource => excludeSource;

    public EffectTargetType TargetType => targetType;

    public EffectTargetFilter TargetFilter => targetFilter;

    public CardData SpecificCard => specificCard;

    public abstract void Resolve(RuntimeCard source, List<RuntimeCard> targets);

    public virtual bool CanTarget(RuntimeCard source, RuntimeCard target) =>
        IsValidTarget(source, target);

    /// <summary>Target filter plus the "다른" (exclude source) option.</summary>
    public bool IsValidTarget(RuntimeCard source, RuntimeCard target) =>
        MatchesTargetFilter(target) && !(excludeSource && target == source);

    public bool MatchesTargetFilter(RuntimeCard target) =>
        MatchesFilter(target, targetFilter, cardRace, cardType, specificCard);

    /// <summary>Shared card filter used by effects and effect modules.</summary>
    public static bool MatchesFilter(
        RuntimeCard target,
        EffectTargetFilter filter,
        CardRace race,
        CardType type,
        CardData specific
    )
    {
        if (target == null)
            return false;

        switch (filter)
        {
            case EffectTargetFilter.None:
                return true;

            case EffectTargetFilter.SpecificCard:
                return target.Data == specific;

            case EffectTargetFilter.CardRace:
                if (target.Data is MonsterData unit)
                    return unit.HasRace(race);

                return false;

            case EffectTargetFilter.CardType:
                return MatchesCardType(target.Data, type);

            default:
                return false;
        }
    }

    private static bool MatchesCardType(CardData data, CardType type)
    {
        if (data == null)
            return false;

        switch (type)
        {
            case CardType.Monster:
            case CardType.LegacyApostle:
                return data is MonsterData;

            case CardType.Spell:
                return data is SpellData;

            case CardType.Artifact:
                return data is ArtifactData;

            default:
                return false;
        }
    }
}
