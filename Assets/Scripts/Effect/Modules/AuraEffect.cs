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
    }

    [Header("Aura")]
    [SerializeField]
    private Side side = Side.Friendly;

    [SerializeField]
    private int attackAmount = 1;

    [SerializeField]
    private int healthAmount = 1;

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

            unit.AddModifier(new RuntimeModifier(attackAmount, healthAmount, true, source, true));
        }
    }
}
