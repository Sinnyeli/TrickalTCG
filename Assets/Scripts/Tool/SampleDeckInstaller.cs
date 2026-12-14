#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Adds the starter decks (Assets/Resources/StarterDecks) to every existing local account.
/// New accounts get them automatically when they register (LoginUI → StarterDecks).
/// </summary>
public static class SampleDeckInstaller
{
    [MenuItem("Tools/Decks/Add Starter Decks To All Local Accounts")]
    public static void InstallForAllAccounts()
    {
        string accounts = Path.Combine(Application.persistentDataPath, "Accounts");
        if (!Directory.Exists(accounts))
        {
            EditorUtility.DisplayDialog("Starter Decks", "No local accounts yet. New accounts get the starter decks when they register.", "OK");
            return;
        }

        var store = new LocalAccountStore(Application.persistentDataPath);
        int count = 0;
        foreach (string file in Directory.GetFiles(accounts, "user_*.json"))
        {
            StarterDecks.InstallFor(store, Path.GetFileNameWithoutExtension(file).Substring("user_".Length));
            count++;
        }
        EditorUtility.DisplayDialog("Starter Decks", $"Added the starter decks to {count} account(s).", "OK");
    }
}
#endif
