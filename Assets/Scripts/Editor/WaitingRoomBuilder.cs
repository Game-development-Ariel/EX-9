using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the waiting room of the game for two, inside the prefab of CoopGame: a black screen with the weak glow of the
/// main menu, a few words, two small lights (this hostage, and the one he waits for) and two buttons.
/// It looks like the main menu on purpose: the same fonts, the same colors, the same trembling light.
/// Positions are in pixels of the reference screen (1920 by 1080), measured from the middle of the screen.
/// </summary>
public static class WaitingRoomBuilder
{
    private const string TitleFontPath = "Fonts/CrimsonText";
    private const string SmallFontPath = "Fonts/CourierPrime";
    // The knock of the digging: the same sound the other hostage's knock has in the level.
    private const string KnockSound = "Level/DigKnock1";

    // The screen is drawn above the HUD of the level, which is the canvas number 0.
    private const int DrawingOrder = 10;
    private static readonly Vector2 ReferenceScreen = new Vector2(1920f, 1080f);
    private const float MatchWidthAndHeight = 0.5f;

    private static readonly Color TitleColor = new Color(0.9f, 0.87f, 0.8f);
    private static readonly Color QuietColor = new Color(0.86f, 0.84f, 0.78f, 0.5f);
    private static readonly Color GlowColor = new Color(1f, 0.72f, 0.42f, 0.2f);
    private static readonly Color LightColor = new Color(1f, 0.8f, 0.5f, 1f);

    private const string Title = "In the dark";
    private const string Subtitle = "W A I T I N G   F O R   A N O T H E R   H O S T A G E";
    private const string Hint = "Esc   back to the menu";

    // The glow and the two lines at the top stand where the main menu has its own.
    private static readonly Vector2 GlowPosition = new Vector2(0f, 230f);
    private const float GlowWidth = 1500f;
    private static readonly Vector2 TitlePosition = new Vector2(0f, 190f);
    private static readonly Vector2 TitleSize = new Vector2(1600f, 160f);
    private const int TitleFontSize = 104;
    private static readonly Vector2 SubtitlePosition = new Vector2(0f, 95f);
    private static readonly Vector2 SubtitleSize = new Vector2(1600f, 40f);
    private const int SubtitleFontSize = 24;

    // The two small lights, side by side, and a word under each.
    private const float LightsY = -50f;
    private const float LightFromMiddle = 110f;
    private const float LightWidth = 150f;
    private const float LightNameY = -125f;
    private static readonly Vector2 LightNameSize = new Vector2(200f, 30f);
    private const int LightNameFontSize = 20;
    private const string MyName = "you";
    private const string OtherName = "him";

    private static readonly Vector2 StatusPosition = new Vector2(0f, -215f);
    private static readonly Vector2 StatusSize = new Vector2(1400f, 44f);
    private const int StatusFontSize = 30;
    private static readonly Vector2 AloneButtonPosition = new Vector2(0f, -320f);
    private static readonly Vector2 BackButtonPosition = new Vector2(0f, -380f);
    private static readonly Vector2 HintPosition = new Vector2(0f, -470f);
    private static readonly Vector2 HintSize = new Vector2(900f, 36f);
    private const int HintFontSize = 20;

    public static void Build(Transform parent, CoopGame game)
    {
        Font titleFont = Resources.Load<Font>(TitleFontPath);
        Font smallFont = Resources.Load<Font>(SmallFontPath);

        GameObject room = SetupTools.Child(parent, "Waiting Room");
        Canvas canvas = room.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = DrawingOrder;
        CanvasScaler scaler = room.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceScreen;
        scaler.matchWidthOrHeight = MatchWidthAndHeight;
        // Without a raycaster the canvas doesn't know which button the mouse is over.
        room.AddComponent<GraphicRaycaster>();

        Image dark = MenuBuilder.AddImage(room.transform, "Dark", null, Color.black, Vector2.zero, Vector2.zero);
        dark.rectTransform.anchorMin = Vector2.zero;
        dark.rectTransform.anchorMax = Vector2.one;
        // The dark takes the clicks, so nothing of the level behind it can be pressed.
        dark.raycastTarget = true;
        CanvasGroup screen = dark.gameObject.AddComponent<CanvasGroup>();
        Transform page = dark.transform;

        Image glow = MenuBuilder.AddImage(page, "Glow", GameAssets.GlowSprite, GlowColor, GlowPosition, Vector2.one * GlowWidth);
        glow.gameObject.AddComponent<ImageFlicker>();
        MenuBuilder.AddText(page, "Title", titleFont, TitleFontSize, TitleColor, TitlePosition, TitleSize).text = Title;
        MenuBuilder.AddText(page, "Subtitle", smallFont, SubtitleFontSize, QuietColor, SubtitlePosition, SubtitleSize).text = Subtitle;

        AddLight(page, "My Light", -LightFromMiddle, MyName, smallFont).gameObject.AddComponent<ImageFlicker>();
        Image otherLight = AddLight(page, "Other Light", LightFromMiddle, OtherName, smallFont);

        Text status = MenuBuilder.AddText(page, "Status", smallFont, StatusFontSize, TitleColor, StatusPosition, StatusSize);
        Button alone = MenuBuilder.AddButton(page, "Go on alone", smallFont, AloneButtonPosition);
        Button back = MenuBuilder.AddButton(page, "Back to the menu", smallFont, BackButtonPosition);
        MenuBuilder.AddText(page, "Hint", smallFont, HintFontSize, QuietColor, HintPosition, HintSize).text = Hint;

        AudioSource knock = room.AddComponent<AudioSource>();
        knock.clip = GameAssets.Sound(KnockSound);
        knock.playOnAwake = false;

        foreach (Transform part in room.GetComponentsInChildren<Transform>(true))
        {
            part.gameObject.layer = LayerMask.NameToLayer(GameAssets.UiLayer);
        }

        WaitingRoom waiting = room.AddComponent<WaitingRoom>();
        SetupTools.SetField(waiting, "game", game);
        SetupTools.SetField(waiting, "screen", screen);
        SetupTools.SetField(waiting, "status", status);
        SetupTools.SetField(waiting, "otherLight", otherLight);
        SetupTools.SetField(waiting, "aloneButton", alone);
        SetupTools.SetField(waiting, "backButton", back);
        SetupTools.SetField(waiting, "knock", knock);
    }

    /// <summary>One small light, like a far lamp, and the word under it that says whose it is.</summary>
    private static Image AddLight(Transform page, string name, float x, string whose, Font font)
    {
        Image light = MenuBuilder.AddImage(page, name, GameAssets.GlowSprite, LightColor, new Vector2(x, LightsY), Vector2.one * LightWidth);
        MenuBuilder.AddText(page, name + " Name", font, LightNameFontSize, QuietColor, new Vector2(x, LightNameY), LightNameSize).text = whose;
        return light;
    }
}
