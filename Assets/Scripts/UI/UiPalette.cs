using UnityEngine;

// Shared colors for the battle HUD and the menu theme, so every screen matches.
// Neutral Unity-style greys for now (placeholder until real UI art); health, mana and ready keep
// their colours because they carry meaning.
public static class UiPalette
{
    public static readonly Color Gold = new Color(.92f, .92f, .92f); // primary buttons and highlights
    public static readonly Color Navy = new Color(.22f, .22f, .24f, .95f); // panels
    public static readonly Color Slate = new Color(.36f, .37f, .39f);
    public static readonly Color Row = new Color(.27f, .28f, .3f, .95f);
    public static readonly Color Inset = new Color(0f, 0f, 0f, .25f);
    public static readonly Color Field = new Color(.12f, .12f, .13f, .95f);
    public static readonly Color HealthRed = new Color(.86f, .24f, .24f);
    public static readonly Color ManaBlue = new Color(.24f, .55f, 1f);
    public static readonly Color ReadyGreen = new Color(.36f, .82f, .42f);
    public static readonly Color Muted = new Color(.7f, .7f, .72f);
    public static readonly Color DarkText = new Color(.12f, .12f, .12f);
    public static readonly Color BackdropTop = new Color(.2f, .2f, .22f);
    public static readonly Color BackdropBottom = new Color(.17f, .17f, .19f);
}
