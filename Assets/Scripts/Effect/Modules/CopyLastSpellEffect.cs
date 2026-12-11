using System.Collections.Generic;
using UnityEngine;

/// <summary>모듈 · 마지막으로 사용한 내 마법의 복사본을 패에 생성합니다.</summary>
[CreateAssetMenu(fileName = "CopyLastSpellEffect", menuName = "Card Effects/Modules/Copy Last Spell")]
public class CopyLastSpellEffect : CardEffect
{
    [Min(1), SerializeField]
    private int amount = 1;

    public override void Resolve(RuntimeCard source, List<RuntimeCard> targets)
    {
        if (source == null || GameManager.Instance == null)
            return;

        var game = GameManager.Instance;
        var spell = game.GetLastCastSpell(source.Owner);
        if (spell == null)
            return;

        var hand = game.GetHandManager(source.Owner);
        for (int i = 0; i < amount; i++)
            hand?.AddGeneratedCard(spell, source.Owner);
    }
}
