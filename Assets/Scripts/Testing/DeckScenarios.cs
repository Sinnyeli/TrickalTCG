#if UNITY_EDITOR
using System.Collections.Generic;

/// <summary>Sample deck checks (DECK-xx). The decks live in Assets/Decks/Samples.</summary>
public static partial class BattleScenarios
{
    [BattleScenario("DECK-01", "Sample decks are legal: 30 cards, copy limits, collectible cards, a monster commander")]
    public static void SampleDecksAreLegal(BattleSandbox s)
    {
        int decks = 0;
        foreach (DeckData deck in SampleDeckInstaller.LoadSampleDecks())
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
        BattleSandbox.ExpectEqual(3, decks, "sample decks found");
    }
}
#endif
