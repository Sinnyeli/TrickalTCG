using System.Collections.Generic;

/// <summary>모듈 · 이번 턴 공격 불가: 대상은 이번 턴에 공격할 수 없습니다. 다음 턴에는 평소대로.</summary>
[UnityEngine.CreateAssetMenu(fileName = "PreventAttackThisTurnEffect", menuName = "Card Effects/Modules/Prevent Attack This Turn")]
public class PreventAttackThisTurnEffect : CardEffect
{
    public override void Resolve(RuntimeCard source, List<RuntimeCard> targets)
    {
        if (targets == null)
            return;
        foreach (RuntimeCard target in targets)
            if (target != null && target.Zone == CardZone.Field)
            {
                target.DisableAttack();
                GameManager.Instance?.GetBattlefield(target.Owner)?.RefreshMinionView(target);
            }
    }
}
