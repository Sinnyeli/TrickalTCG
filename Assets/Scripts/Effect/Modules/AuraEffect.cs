using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 모듈 · 오라: 필드에 있는 동안 지속되는 능력치 변화.
/// passive / additionalPassives 슬롯에 넣으면 BattlefieldManager.RefreshPassives가 매번 다시 적용합니다.
/// 대상 = side 쪽 필드의 유닛 중 Target Filter와 "다른"(excludeSource) 조건을 만족하는 유닛.
/// </summary>
[CreateAssetMenu(fileName = "AuraEffect", menuName = "Card Effects/Modules/Aura")]
public class AuraEffect : CardEffect
{
    public enum Side
    {
        Friendly,
        Enemy,
        Both,

        // Only the source itself (if it passes the filter), e.g. "장착자가 요정이면 +1/+1".
        Self,
    }

    [Header("Aura")]
    [SerializeField]
    private Side side = Side.Friendly;

    [SerializeField]
    private int attackAmount = 1;

    [SerializeField]
    private int healthAmount = 1;

    [Tooltip("ON: only units that share a race with the source (e.g. 숭배용 액자).")]
    [SerializeField]
    private bool sameRaceAsSource;

    public override void Resolve(RuntimeCard source, List<RuntimeCard> targets)
    {
        if (
            source == null
            || source.IsSilenced
            || source.Zone != CardZone.Field
            || source.CurrentHealth <= 0
            || GameManager.Instance == null
        )
            return;

        PlayerSide enemy =
            source.Owner == PlayerSide.Player ? PlayerSide.Opponent : PlayerSide.Player;

        if (side == Side.Self)
        {
            if (IsValidTarget(source, source))
                source.AddModifier(
                    new RuntimeModifier(attackAmount, healthAmount, true, source, true)
                );
            return;
        }

        if (side != Side.Enemy)
            Apply(source, source.Owner);

        if (side != Side.Friendly)
            Apply(source, enemy);
    }

    private void Apply(RuntimeCard source, PlayerSide fieldSide)
    {
        var field = GameManager.Instance.GetBattlefield(fieldSide);
        if (field == null)
            return;

        foreach (var unit in new List<RuntimeCard>(field.Minions))
        {
            if (unit == null || unit.CurrentHealth <= 0 || !IsValidTarget(source, unit))
                continue;
            if (sameRaceAsSource && !SharesRace(source, unit))
                continue;

            unit.AddModifier(new RuntimeModifier(attackAmount, healthAmount, true, source, true));
        }
    }

    private static bool SharesRace(RuntimeCard a, RuntimeCard b)
    {
        if (!(a.Data is MinionData first) || !(b.Data is MinionData second))
            return false;
        if (second.HasRace(first.cardRace))
            return true;
        if (first.additionalRaces != null)
            foreach (CardRace race in first.additionalRaces)
                if (second.HasRace(race))
                    return true;
        return false;
    }
}
