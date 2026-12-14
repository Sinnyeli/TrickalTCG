#if UNITY_EDITOR
using System.Collections.Generic;

/// <summary>Starter deck checks (DECK-xx). The decks live in Assets/Resources/StarterDecks.</summary>
public static partial class BattleScenarios
{
    [BattleScenario("DECK-01", "Starter decks are legal: 30 cards, copy limits, collectible cards, a monster commander")]
    public static void SampleDecksAreLegal(BattleSandbox s)
    {
        int decks = 0;
        foreach (DeckData deck in StarterDecks.Load())
        {
            decks++;
            BattleSandbox.Expect(deck.commander != null, $"{deck.name} has no commander.");
            BattleSandbox.ExpectEqual(DeckRules.MainDeckSize, deck.cards.Count, $"{deck.name} card count");

            var counts = new Dictionary<CardData, int>();
            foreach (CardData card in deck.cards)
            {
                BattleSandbox.Expect(card != null, $"{deck.name} has an empty card slot.");
                BattleSandbox.Expect(card.Collectible, $"{deck.name}: {card.CardID} is not collectible.");
                counts.TryGetValue(card, out int n);
                counts[card] = n + 1;
            }
            foreach (var pair in counts)
            {
                int limit = DeckRules.GetCopyLimit(pair.Key);
                BattleSandbox.Expect(
                    limit < 0 || pair.Value <= limit,
                    $"{deck.name}: {pair.Value} copies of {pair.Key.CardID} (limit {limit})."
                );
            }
        }
        BattleSandbox.ExpectEqual(4, decks, "starter decks found");
    }
    [BattleScenario("RULE-09", "The second player gets +1 mana (this turn only) on each of its first 3 turns")]
    public static void SecondPlayerManaBonus(BattleSandbox s)
    {
        BattleSandbox.SetField(s.Turns, "firstSide", PlayerSide.Player);
        BattleSandbox.SetField(s.Turns, "secondSideTurnsStarted", 0);
        s.SetMana(PlayerSide.Opponent, 0);

        for (int turn = 1; turn <= TurnManager.SecondPlayerBonusTurns + 1; turn++)
        {
            BattleSandbox.Expect(s.EndTurn(PlayerSide.Player), "Player could not end the turn.");
            int expected = turn + (turn <= TurnManager.SecondPlayerBonusTurns ? 1 : 0);
            BattleSandbox.ExpectEqual(turn, s.Turns.OpponentMaxMana, $"opponent max mana on its turn {turn}");
            BattleSandbox.ExpectEqual(expected, s.Turns.OpponentMana, $"opponent mana on its turn {turn}");
            BattleSandbox.Expect(s.EndTurn(PlayerSide.Opponent), "Opponent could not end the turn.");
        }
    }
}
#endif
