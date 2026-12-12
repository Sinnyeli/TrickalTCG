using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 모듈 · 턴당 1회: 하위 효과를 턴마다 한 번만 실행합니다(주인의 턴이 끝나면 초기화).
/// 하위 효과는 각자의 대상 설정대로 실행됩니다.
/// </summary>
[CreateAssetMenu(fileName = "OncePerTurnEffect", menuName = "Card Effects/Modules/Once Per Turn")]
public class OncePerTurnEffect : CardEffect
{
    [Tooltip("ON이면 주인의 턴에만 실행합니다.")]
    [SerializeField]
    private bool onlyOnOwnersTurn;

    [SerializeField]
    private List<CardEffect> effects = new List<CardEffect>();

    public override void Resolve(RuntimeCard source, List<RuntimeCard> targets)
    {
        var game = GameManager.Instance;
        if (source == null || game == null)
            return;
        if (onlyOnOwnersTurn && game.TurnManager != null && game.TurnManager.CurrentSide != source.Owner)
            return;
        if (source.AdvanceTurnAbilityCounter(this) > 1)
            return;
        foreach (CardEffect effect in effects)
            if (effect != null && effect != this)
                game.EffectManager.ResolveCardEffect(source, effect);
    }
}
