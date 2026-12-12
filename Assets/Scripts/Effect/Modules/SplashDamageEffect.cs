using System.Collections.Generic;
using UnityEngine;

/// <summary>모듈 · 광역 피해: 대상과 그 양옆 유닛에게 피해를 줍니다. 예) 활활불타활.</summary>
[CreateAssetMenu(fileName = "SplashDamageEffect", menuName = "Card Effects/Modules/Splash Damage")]
public class SplashDamageEffect : CardEffect
{
    [Min(0), SerializeField]
    private int amount = 1;

    [SerializeField]
    private bool includeAdjacent = true;

    public override void Resolve(RuntimeCard source, List<RuntimeCard> targets)
    {
        var game = GameManager.Instance;
        if (source == null || targets == null || game == null)
            return;
        var hit = new List<RuntimeCard>();
        foreach (RuntimeCard target in targets)
        {
            if (target == null || target.Zone != CardZone.Field)
                continue;
            var field = game.GetBattlefield(target.Owner);
            if (field == null)
                continue;
            var row = new List<RuntimeCard>(field.Minions);
            int index = row.IndexOf(target);
            if (index < 0)
                continue;
            AddOnce(hit, target);
            if (includeAdjacent)
            {
                if (index > 0)
                    AddOnce(hit, row[index - 1]);
                if (index < row.Count - 1)
                    AddOnce(hit, row[index + 1]);
            }
        }
        foreach (RuntimeCard unit in hit)
        {
            if (unit.Zone != CardZone.Field || unit.CurrentHealth <= 0)
                continue;
            int dealt = amount + source.EffectDamageBonus(unit.Owner, false);
            bool damaged = unit.TakeDamage(dealt, source);
            if (damaged && unit.CurrentHealth > 0)
                game.EffectManager.ResolveOnDamageTaken(unit);
            game.GetBattlefield(unit.Owner)?.RefreshMinionView(unit);
        }
        foreach (RuntimeCard unit in hit)
            game.CombatManager.CheckDeath(unit);
    }

    private static void AddOnce(List<RuntimeCard> list, RuntimeCard card)
    {
        if (card != null && !list.Contains(card))
            list.Add(card);
    }
}
