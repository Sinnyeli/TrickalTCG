// The text on a card's type tag: the race for monsters ("Monster" when it has none), otherwise the card type.
public static class CardTypeLabel
{
    public static string For(CardData data)
    {
        string key;
        if (data is MonsterData monster)
            key = monster.cardRace == CardRace.Unspecified
                ? "CARD_TYPE_MONSTER"
                : "RACE_" + monster.cardRace.ToString().ToUpperInvariant();
        else if (data is SpellData)
            key = "CARD_TYPE_SPELL";
        else if (data is ArtifactData)
            key = "CARD_TYPE_ARTIFACT";
        else
            return "";

        LocalizationManager localization = LocalizationManager.Instance;
        if (localization == null)
            return Fallback(key);
        string text = localization.Get(key);
        return text.StartsWith("[") ? Fallback(key) : text;
    }

    private static string Fallback(string key)
    {
        int split = key.LastIndexOf('_');
        string word = key.Substring(split + 1);
        return word.Substring(0, 1) + word.Substring(1).ToLowerInvariant();
    }
}
