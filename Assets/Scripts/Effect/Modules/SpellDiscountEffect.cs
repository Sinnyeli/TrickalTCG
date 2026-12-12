using System.Collections.Generic;
using UnityEngine;

/// <summary>모듈 · 마법 할인: 다음에 사용하는 내 마법의 비용을 줄입니다.</summary>
[CreateAssetMenu(fileName = "SpellDiscountEffect", menuName = "Card Effects/Modules/Spell Discount")]
public class SpellDiscountEffect : CardEffect
{
    [Min(1), SerializeField]
    private int amount = 1;

    [Tooltip("ON: 이번 턴에 쓰지 않으면 사라집니다.")]
    [SerializeField]
    private bool thisTurnOnly;

    public override void Resolve(RuntimeCard source, List<RuntimeCard> targets)
    {
        if (source != null && GameManager.Instance != null)
            GameManager.Instance.AddNextSpellDiscount(source.Owner, amount, thisTurnOnly);
    }
}
