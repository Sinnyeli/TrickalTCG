using System.Collections.Generic;
using UnityEngine;

/// <summary>모듈 · 버리기: 내 패에서 무작위 카드를 버립니다(커맨더 제외).</summary>
[CreateAssetMenu(fileName = "DiscardRandomCardsEffect", menuName = "Card Effects/Modules/Discard Random Cards")]
public class DiscardRandomCardsEffect : CardEffect
{
    [Min(1), SerializeField]
    private int amount = 1;

    public override void Resolve(RuntimeCard source, List<RuntimeCard> targets)
    {
        var game = GameManager.Instance;
        if (source == null || game == null)
            return;
        var hand = game.GetHandManager(source.Owner);
        var deck = game.GetDeck(source.Owner);
        if (hand == null)
            return;
        for (int i = 0; i < amount; i++)
        {
            var cards = new List<RuntimeCard>(hand.Hand).FindAll(c =>
                c != null && !c.IsCommander && c.Zone == CardZone.Hand
            );
            if (cards.Count == 0)
                return;
            var card = cards[Random.Range(0, cards.Count)];
            if (hand.RemoveCardFromHand(card))
                deck?.Discard(card);
        }
    }
}
