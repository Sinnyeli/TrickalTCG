using System.Collections.Generic;
using UnityEngine;

/// <summary>모듈 · 아티팩트 파괴: 대상(보통 자신)이 장착한 지정 아티팩트를 파괴합니다. 예) 골판지 갑옷.</summary>
[CreateAssetMenu(fileName = "BreakArtifactEffect", menuName = "Card Effects/Modules/Break Artifact")]
public class BreakArtifactEffect : CardEffect
{
    [SerializeField]
    private ArtifactData artifact;

    public override void Resolve(RuntimeCard source, List<RuntimeCard> targets)
    {
        if (targets == null || artifact == null)
            return;
        foreach (RuntimeCard target in new List<RuntimeCard>(targets))
        {
            if (target == null)
                continue;
            foreach (RuntimeCard equipped in new List<RuntimeCard>(target.EquippedArtifacts))
                if (equipped != null && equipped.Data == artifact)
                {
                    target.BreakArtifact(equipped);
                    break;
                }
        }
    }
}
