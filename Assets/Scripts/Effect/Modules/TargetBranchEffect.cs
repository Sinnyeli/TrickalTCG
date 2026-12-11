using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 모듈 · 대상 분기: 선택된 대상마다 조건(필터)을 검사해 서로 다른 효과를 적용합니다.
/// 예) 아군 수인에게 +1/+1, 그 대상이 티그라면 대신 +2/+2.
/// 하위 효과의 Targeting 설정은 무시되고, 이 효과가 고른 대상에 바로 적용됩니다.
/// </summary>
[CreateAssetMenu(fileName = "TargetBranchEffect", menuName = "Card Effects/Modules/Target Branch")]
public class TargetBranchEffect : CardEffect
{
    [Header("Branch condition (per target)")]
    [SerializeField]
    private EffectTargetFilter branchFilter = EffectTargetFilter.SpecificCard;

    [SerializeField]
    private CardRace branchRace;

    [SerializeField]
    private CardType branchType;

    [SerializeField]
    private CardData branchCard;

    [Header("Effects")]
    [SerializeField]
    private List<CardEffect> ifMatch = new List<CardEffect>();

    [SerializeField]
    private List<CardEffect> otherwise = new List<CardEffect>();

    private bool resolving;

    public override void Resolve(RuntimeCard source, List<RuntimeCard> targets)
    {
        if (source == null || targets == null || resolving)
            return;

        var matched = new List<RuntimeCard>();
        var rest = new List<RuntimeCard>();

        foreach (var target in targets)
        {
            if (target == null)
                continue;

            if (MatchesFilter(target, branchFilter, branchRace, branchType, branchCard))
                matched.Add(target);
            else
                rest.Add(target);
        }

        resolving = true;
        try
        {
            Run(source, ifMatch, matched);
            Run(source, otherwise, rest);
        }
        finally
        {
            resolving = false;
        }
    }

    private void Run(RuntimeCard source, List<CardEffect> effects, List<RuntimeCard> group)
    {
        foreach (var effect in effects)
        {
            if (effect == null || effect == this)
                continue;

            var remaining = group.FindAll(t => t != null && t.Zone == CardZone.Field);
            if (remaining.Count == 0)
                return;

            effect.Resolve(source, remaining);
        }
    }
}
