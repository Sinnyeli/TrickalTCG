using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 모듈 · 덱 위 확인: 상대(또는 내) 덱 맨 위 카드를 보고, 맨 위에 두거나 맨 아래로 보냅니다.
/// 두 선택지는 그 카드의 그림을 쓴 임시 카드로 보여 줍니다.
/// </summary>
[CreateAssetMenu(fileName = "ScryTopCardEffect", menuName = "Card Effects/Modules/Scry Top Card")]
public class ScryTopCardEffect : CardEffect
{
    [SerializeField]
    private bool opponentDeck = true;

    public override void Resolve(RuntimeCard source, List<RuntimeCard> targets)
    {
        var game = GameManager.Instance;
        if (source == null || game == null)
            return;
        PlayerSide side = opponentDeck
            ? (source.Owner == PlayerSide.Player ? PlayerSide.Opponent : PlayerSide.Player)
            : source.Owner;
        var deck = game.GetDeck(side);
        var pile = deck?.GetDrawPileSnapshot();
        if (pile == null || pile.Count == 0)
            return;
        RuntimeCard top = pile[0];
        string name = LocalizationManager.Instance != null
            ? LocalizationManager.Instance.GetCardName(top.Data)
            : top.Data.cardName;
        bool korean = LocalizationManager.IsKorean;
        RuntimeCard keep = Option(source.Owner, top, korean ? $"맨 위에 두기: {name}" : $"Keep on top: {name}");
        RuntimeCard bottom = Option(source.Owner, top, korean ? $"맨 아래로: {name}" : $"Move to bottom: {name}");
        SpellChoiceUI.Choose(
            source.Owner,
            new List<RuntimeCard> { keep, bottom },
            choice =>
            {
                if (choice == bottom && deck.TryDrawRuntimeCard(top))
                    deck.ReturnDrawnCardToDeck(top);
            }
        );
    }

    private static RuntimeCard Option(PlayerSide owner, RuntimeCard top, string label)
    {
        var data = ScriptableObject.CreateInstance<SpellData>();
        data.name = label;
        data.cardName = label;
        data.description = label;
        data.artwork = top.Data.artwork;
        var card = new RuntimeCard(data);
        card.SetOwner(owner);
        return card;
    }
}
