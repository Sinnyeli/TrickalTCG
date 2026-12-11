using System.Collections.Generic;
using MonsterTCG.Core;
using UnityEngine;

namespace MonsterTCG.UnityUI
{
    // Loads the card and Tamer CSVs from Resources and applies them over the code definitions.
    public static class CardData
    {
        public static void LoadFromResources()
        {
            Apply(CardTable.CardsResource, CardTable.ApplyCards);
            Apply(CardTable.TamersResource, CardTable.ApplyTamers);
        }

        private static void Apply(string path, System.Func<string, List<string>> apply)
        {
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null)
            {
                Debug.LogWarning($"[MonsterTCG] Resources/{path}.csv not found; using the values from code.");
                return;
            }
            foreach (string w in apply(asset.text))
                Debug.LogWarning("[MonsterTCG] " + w);
        }
    }
}
