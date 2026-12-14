using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// The decks every new account starts with (Assets/Resources/StarterDecks).
/// Written as normal saved decks, so players can edit or delete them like their own.
/// </summary>
public static class StarterDecks
{
    private const string Folder = "StarterDecks/";

    private static readonly (string asset, string id, string name)[] Decks =
    {
        ("SampleDeck_JubeeSwarm", "starter-jubee-swarm", "쥬비 스웜"),
        ("SampleDeck_VegetableRush", "starter-vegetable-rush", "채소 러시"),
        ("SampleDeck_BeastfolkTribal", "starter-beastfolk-tribal", "수인 트라이벌"),
        ("SampleDeck_WitchSpellslinger", "starter-witch-spellslinger", "마녀 스펠슬링어"),
    };

    public static IEnumerable<DeckData> Load()
    {
        foreach (var deck in Decks)
        {
            var data = Resources.Load<DeckData>(Folder + deck.asset);
            if (data != null)
                yield return data;
        }
    }

    /// <summary>Saves the starter decks into an account's deck folder. Existing files with the same ID are replaced.</summary>
    public static int InstallFor(LocalAccountStore store, string loginID)
    {
        string folder = store.GetDeckFolder(loginID);
        Directory.CreateDirectory(folder);
        int written = 0;
        foreach (var deck in Decks)
        {
            var data = Resources.Load<DeckData>(Folder + deck.asset);
            if (data == null)
            {
                Debug.LogWarning($"Starter deck {deck.asset} is missing from Resources/{Folder}.");
                continue;
            }
            try
            {
                File.WriteAllText(
                    Path.Combine(folder, deck.id + ".json"),
                    JsonUtility.ToJson(ToSaveData(data, deck.id, deck.name), true)
                );
                written++;
            }
            catch (Exception exception)
            {
                Debug.LogError($"Could not save starter deck {deck.name}: {exception.Message}");
            }
        }
        LocalStorageSync.Flush();
        return written;
    }

    public static DeckSaveData ToSaveData(DeckData deck, string id, string name)
    {
        var save = new DeckSaveData
        {
            deckID = id,
            deckName = name,
            commanderID = deck.commander != null ? deck.commander.CardID : "",
        };
        var counts = new Dictionary<string, int>();
        var order = new List<string>();
        foreach (CardData card in deck.cards)
        {
            if (card == null)
                continue;
            if (!counts.ContainsKey(card.CardID))
            {
                counts[card.CardID] = 0;
                order.Add(card.CardID);
            }
            counts[card.CardID]++;
        }
        foreach (string cardID in order)
            save.cards.Add(new DeckCardEntry(cardID, counts[cardID]));
        return save;
    }
}
