#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Copies the sample decks (Assets/Decks/Samples) into the saved-deck list of every local account,
/// so they show up in the deck selector. Re-running it overwrites the same three decks.
/// </summary>
public static class SampleDeckInstaller
{
    public const string SampleFolder = "Assets/Decks/Samples";

    private static readonly (string asset, string id, string name)[] Samples =
    {
        ("SampleDeck_JubeeSwarm", "sample-jubee-swarm", "샘플: 쥬비 스웜"),
        ("SampleDeck_VegetableRush", "sample-vegetable-rush", "샘플: 채소 러시"),
        ("SampleDeck_BeastfolkTribal", "sample-beastfolk-tribal", "샘플: 수인 트라이벌"),
    };

    public static IEnumerable<DeckData> LoadSampleDecks()
    {
        foreach (var sample in Samples)
        {
            var deck = AssetDatabase.LoadAssetAtPath<DeckData>($"{SampleFolder}/{sample.asset}.asset");
            if (deck != null)
                yield return deck;
        }
    }

    [MenuItem("Tools/Decks/Add Sample Decks To All Local Accounts")]
    public static void InstallForAllAccounts()
    {
        string accounts = Path.Combine(Application.persistentDataPath, "Accounts");
        if (!Directory.Exists(accounts))
        {
            EditorUtility.DisplayDialog("Sample Decks", "No local accounts yet. Register once in the game, then run this again.", "OK");
            return;
        }

        var store = new LocalAccountStore(Application.persistentDataPath);
        int installed = 0;
        foreach (string file in Directory.GetFiles(accounts, "user_*.json"))
        {
            string loginID = Path.GetFileNameWithoutExtension(file).Substring("user_".Length);
            string folder = store.GetDeckFolder(loginID);
            Directory.CreateDirectory(folder);
            foreach (var sample in Samples)
            {
                var deck = AssetDatabase.LoadAssetAtPath<DeckData>($"{SampleFolder}/{sample.asset}.asset");
                if (deck == null)
                    continue;
                File.WriteAllText(Path.Combine(folder, sample.id + ".json"), JsonUtility.ToJson(ToSaveData(deck, sample.id, sample.name), true));
            }
            installed++;
        }

        EditorUtility.DisplayDialog("Sample Decks", $"Added {Samples.Length} sample decks to {installed} account(s).", "OK");
    }

    private static DeckSaveData ToSaveData(DeckData deck, string id, string name)
    {
        var save = new DeckSaveData { deckID = id, deckName = name, commanderID = deck.commander != null ? deck.commander.CardID : "" };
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
#endif
