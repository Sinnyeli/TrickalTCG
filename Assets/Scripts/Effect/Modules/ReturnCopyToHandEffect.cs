using System.Collections.Generic;

/// <summary>모듈 · 패로 복귀: 자신의 새 사본을 주인의 패에 넣습니다(퇴장 효과용). 예) 셀리네의 미라주.</summary>
[UnityEngine.CreateAssetMenu(fileName = "ReturnCopyToHandEffect", menuName = "Card Effects/Modules/Return Copy To Hand")]
public class ReturnCopyToHandEffect : CardEffect
{
    public override void Resolve(RuntimeCard source, List<RuntimeCard> targets)
    {
        if (source == null || source.Data == null || GameManager.Instance == null)
            return;
        GameManager.Instance.GetHandManager(source.Owner)?.AddGeneratedCard(source.Data, source.Owner);
    }
}
