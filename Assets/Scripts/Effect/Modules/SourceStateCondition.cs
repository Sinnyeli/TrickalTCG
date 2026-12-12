using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 모듈 · 상태 조건: 효과 주체(자신)의 상태를 검사합니다. 목록의 모든 조건을 만족해야 합니다.
/// ConditionalEffect의 condition에 넣어 사용합니다.
/// </summary>
[CreateAssetMenu(
    fileName = "SourceStateCondition",
    menuName = "Card Effects/Modules/Conditions/Source State"
)]
public class SourceStateCondition : CardEffectCondition
{
    public enum Check
    {
        Damaged,
        Undamaged,
        DidNotAttackThisTurn,
        AttackedThisTurn,
        IsOwnersTurn,
        IsOpponentsTurn,
        OnField,
        TookDamageThisTurn,
    }

    [SerializeField]
    private List<Check> checks = new List<Check>();

    public override bool IsMet(RuntimeCard source)
    {
        if (source == null)
            return false;

        foreach (var check in checks)
            if (!Passes(source, check))
                return false;

        return true;
    }

    private static bool Passes(RuntimeCard source, Check check)
    {
        switch (check)
        {
            case Check.Damaged:
                return source.DamageTaken > 0;
            case Check.Undamaged:
                return source.DamageTaken <= 0;
            case Check.DidNotAttackThisTurn:
                return !source.HasAttackedThisTurn;
            case Check.AttackedThisTurn:
                return source.HasAttackedThisTurn;
            case Check.IsOwnersTurn:
                return CurrentSide() is PlayerSide own && own == source.Owner;
            case Check.IsOpponentsTurn:
                return CurrentSide() is PlayerSide other && other != source.Owner;
            case Check.OnField:
                return source.Zone == CardZone.Field && source.CurrentHealth > 0;
            case Check.TookDamageThisTurn:
                return source.TookDamageThisTurn;
            default:
                return false;
        }
    }

    private static PlayerSide? CurrentSide() =>
        GameManager.Instance != null && GameManager.Instance.TurnManager != null
            ? GameManager.Instance.TurnManager.CurrentSide
            : (PlayerSide?)null;
}
