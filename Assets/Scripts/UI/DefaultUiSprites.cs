using UnityEngine;

/// <summary>
/// Unity's built-in UI sprites (UISprite, Background, Knob …), referenced from an asset in Resources
/// so code-built UI can use them in player builds too. Placeholder look until real UI art arrives.
/// </summary>
public class DefaultUiSprites : ScriptableObject
{
    public Sprite uiSprite;
    public Sprite background;
    public Sprite inputField;
    public Sprite knob;
    public Sprite checkmark;

    private static DefaultUiSprites instance;
    private static bool loaded;

    public static DefaultUiSprites Instance
    {
        get
        {
            if (!loaded)
            {
                instance = Resources.Load<DefaultUiSprites>("DefaultUiSprites");
                loaded = true;
            }
            return instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        loaded = false;
    }
}
