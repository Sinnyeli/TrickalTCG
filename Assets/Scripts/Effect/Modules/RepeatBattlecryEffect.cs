using System.Collections.Generic;

/// <summary>모듈 · 등장 재발동: 대상(보통 자신)의 등장 효과를 한 번 더 실행합니다. 예) 엘다인 램프.</summary>
[UnityEngine.CreateAssetMenu(fileName = "RepeatBattlecryEffect", menuName = "Card Effects/Modules/Repeat Battlecry")]
public class RepeatBattlecryEffect : CardEffect
{
    public override void Resolve(RuntimeCard source, List<RuntimeCard> targets)
    {
        if (targets == null || GameManager.Instance == null)
            return;
        foreach (RuntimeCard target in new List<RuntimeCard>(targets))
            if (target != null && target.Zone == CardZone.Field && target.CurrentHealth > 0)
                GameManager.Instance.EffectManager.ResolveBattlecry(target);
    }
}
