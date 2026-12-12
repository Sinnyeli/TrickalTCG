using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 모듈 · 수치 피해: 피해량을 고정값 대신 능력치에서 가져옵니다.
/// 예) 대상의 공격력만큼 피해, 자신이 받은 피해만큼 피해.
/// 유닛 대상 전용입니다(영웅에게는 DamageEffect를 사용).
/// </summary>
[CreateAssetMenu(fileName = "DynamicDamageEffect", menuName = "Card Effects/Modules/Dynamic Damage")]
public class DynamicDamageEffect : CardEffect
{
    public enum AmountSource
    {
        Fixed,
        TargetAttack,
        TargetCurrentHealth,
        SourceAttack,
        SourceCurrentHealth,
        SourceDamageTaken,
    }

    [Header("Amount")]
    [SerializeField]
    private AmountSource amountSource = AmountSource.Fixed;

    [Tooltip("Fixed일 때의 피해량. 다른 출처일 때는 그 값에 더해집니다.")]
    [SerializeField]
    private int bonus;

    public override void Resolve(RuntimeCard source, List<RuntimeCard> targets)
    {
        if (source == null || targets == null || GameManager.Instance == null)
            return;

        var game = GameManager.Instance;

        // 주체 기준 수치는 피해를 주기 전에 고정합니다.
        int sourceValue = SourceValue(source);

        foreach (var target in new List<RuntimeCard>(targets))
        {
            if (target == null || target.Zone != CardZone.Field || target.CurrentHealth <= 0)
                continue;

            int amount = bonus + (IsTargetBased ? TargetValue(target) : sourceValue);

            if (amount <= 0)
                continue;

            amount += source.EffectDamageBonus(target.Owner, false);

            bool damaged = target.TakeDamage(amount, source);

            if (damaged && target.CurrentHealth > 0)
                game.EffectManager.ResolveOnDamageTaken(target);

            game.GetBattlefield(target.Owner)?.RefreshMinionView(target);
            game.CombatManager.CheckDeath(target);
        }
    }

    private bool IsTargetBased =>
        amountSource == AmountSource.TargetAttack
        || amountSource == AmountSource.TargetCurrentHealth;

    private int TargetValue(RuntimeCard target) =>
        amountSource == AmountSource.TargetAttack ? target.GetAttack() : target.CurrentHealth;

    private int SourceValue(RuntimeCard source)
    {
        switch (amountSource)
        {
            case AmountSource.SourceAttack:
                return source.GetAttack();
            case AmountSource.SourceCurrentHealth:
                return source.CurrentHealth;
            case AmountSource.SourceDamageTaken:
                return source.DamageTaken;
            default:
                return 0;
        }
    }
}
