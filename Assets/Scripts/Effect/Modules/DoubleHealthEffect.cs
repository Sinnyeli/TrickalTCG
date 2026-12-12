using System.Collections.Generic;

/// <summary>모듈 · 체력 2배: 대상의 최대 체력과 현재 체력을 2배로 만듭니다. 예) 거대화 물약.</summary>
[UnityEngine.CreateAssetMenu(fileName = "DoubleHealthEffect", menuName = "Card Effects/Modules/Double Health")]
public class DoubleHealthEffect : CardEffect
{
    public override void Resolve(RuntimeCard source, List<RuntimeCard> targets)
    {
        if (targets == null)
            return;
        foreach (RuntimeCard target in targets)
            if (target != null && target.Zone == CardZone.Field && target.CurrentHealth > 0)
            {
                target.DoubleHealth(source);
                GameManager.Instance?.GetBattlefield(target.Owner)?.RefreshMinionView(target);
            }
    }
}
