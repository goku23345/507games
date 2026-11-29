using System.Collections.Generic;
using UnityEngine;

public partial class KnightLevel
{
    static readonly Color NeonBackground = new Color32(8, 10, 22, 255);
    static readonly Color NeonPanel = new Color32(11, 13, 30, 255);
    static readonly Color NeonInk = new Color32(216, 236, 245, 255);
    static readonly Color NeonMuted = new Color32(143, 176, 196, 255);
    static readonly Color NeonCyan = new Color32(24, 216, 240, 255);
    static readonly Color NeonMagenta = new Color32(240, 24, 168, 255);
    static readonly Color NeonAmber = new Color32(240, 168, 24, 255);
    static readonly Color NeonRed = new Color32(240, 48, 72, 255);
    static readonly Color NeonGreen = new Color32(48, 240, 144, 255);
    static readonly Color NeonEdge = new Color32(36, 59, 80, 255);

    static readonly Color NeonHint = new Color32(93, 124, 146, 255);
    GUIStyle sevenSliderStyle, sevenThumbStyle;
    Font neonDisplayFont;
    Texture2D neonPanelFrame, neonRowFrame, neonDisabledRow, neonPrimary, neonGhost, neonDanger, neonDropdown, neonDropdownPanel, neonHpFrame;
    Texture2D neonArrowUp, neonArrowDown, neonScanlines, neonDeathBackground;
    SevenHealthDisplay sevenPlayerHealth;
    readonly Dictionary<(int, Color, TextAnchor, bool, bool, bool), GUIStyle> neonTextStyles =
        new Dictionary<(int, Color, TextAnchor, bool, bool, bool), GUIStyle>();
    static readonly string[] NeonHudFullLabels = { "跳", "刀", "閃避", "背包", "暫停" };
    static readonly string[] NeonHudFullKeys = { "Space", "J", "Shift", "Tab", "Esc" };
    static readonly string[] NeonHudTutorLabels = { "跳", "閃避", "背包", "暫停" };
    static readonly string[] NeonHudTutorKeys = { "Space", "Shift", "Tab", "Esc" };

    void LoadSevenExampleSkin()
    {
        neonDisplayFont = Resources.Load<Font>("NeonUI/PressStart2P-Regular");
        neonPanelFrame = LoadNeonTexture("panel-frame");
        neonRowFrame = LoadNeonTexture("option-row");
        neonDisabledRow = LoadNeonTexture("option-row-disabled");
        neonPrimary = LoadNeonTexture("button-primary");
        neonGhost = LoadNeonTexture("button-ghost");
        neonDanger = LoadNeonTexture("button-danger");
        neonDropdown = LoadNeonTexture("dropdown-field");
        neonDropdownPanel = LoadNeonTexture("dropdown-panel");
        neonHpFrame = LoadNeonTexture("hp-frame");
        neonArrowUp = LoadNeonTexture("arrow-up");
        neonArrowDown = LoadNeonTexture("arrow-down");

        neonScanlines = new Texture2D(1, 3, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, name = "Neon UI scanlines"
        };
        neonScanlines.SetPixels(new[] { Color.clear, Color.clear, new Color(1, 1, 1, .028f) });
        neonScanlines.Apply();
        neonDeathBackground = BuildNeonDeathBackground();
    }

    static Texture2D BuildNeonDeathBackground()
    {
        const int width = 128, height = 64;
        var texture = new Texture2D(width, height, TextureFormat.RGB24, false)
        {
            name = "Neon UI death glow", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
        };
        var pixels = new Color[width * height];
        var background = new Color32(7, 6, 12, 255);
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float u = ((x + .5f) / width - .5f) / .6f;
            float v = ((y + .5f) / height - .55f) / .7f;
            float radius = Mathf.Sqrt(u * u + v * v);
            pixels[y * width + x] = Color.Lerp(background, NeonRed, .14f * (1 - Mathf.Clamp01(radius / .72f)));
        }
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }

    static Texture2D LoadNeonTexture(string name)
    {
        var texture = Resources.Load<Texture2D>("NeonUI/" + name);
        if (texture != null) texture.filterMode = FilterMode.Point;
        return texture;
    }

    void NeonFill(Rect rect, Color color)
    {
        if (Event.current.type != EventType.Repaint || rect.width <= 0 || rect.height <= 0) return;
        GUI.color = color;
        GUI.DrawTexture(NeonPaintRect(rect), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void NeonCutRect(Rect rect, Color color, int corner)
    {
        NeonFill(new Rect(rect.x, rect.y + corner, rect.width, rect.height - 2 * corner), color);
        for (int inset = corner; inset > 0; inset -= 2)
        {
            int stripe = Mathf.Min(2, inset);
            NeonFill(new Rect(rect.x + inset, rect.y + corner - inset, rect.width - 2 * inset, stripe), color);
            NeonFill(new Rect(rect.x + inset, rect.yMax - corner + inset - stripe, rect.width - 2 * inset, stripe), color);
        }
    }

    void NeonTexture(Rect rect, Texture2D texture, Color? tint = null)
    {
        if (Event.current.type != EventType.Repaint || texture == null) return;
        GUI.color = tint ?? Color.white;
        GUI.DrawTexture(NeonPaintRect(rect), texture);
        GUI.color = Color.white;
    }

    void NeonSlice(Rect rect, Texture2D texture, int border, Color? tint = null)
    {
        if (Event.current.type != EventType.Repaint || texture == null) return;
        float w = Mathf.Min(border, rect.width * .5f), h = Mathf.Min(border, rect.height * .5f);
        float u = border / (float)texture.width, v = border / (float)texture.height;
        var px = new Vector4(0, w, rect.width - w, rect.width);
        var py = new Vector4(0, h, rect.height - h, rect.height);
        var uvx = new Vector4(0, u, 1 - u, 1);
        var uvy = new Vector4(1, 1 - v, v, 0);
        GUI.color = tint ?? Color.white;
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
            {
                float width = uvx[col + 1] - uvx[col], height = uvy[row] - uvy[row + 1];
                if (width <= 0 || height <= 0) continue;
                GUI.DrawTextureWithTexCoords(
                    NeonPaintRect(new Rect(rect.x + px[col], rect.y + py[row], px[col + 1] - px[col], py[row + 1] - py[row])),
                    texture, new Rect(uvx[col], uvy[row + 1], width, height));
            }
        GUI.color = Color.white;
    }

    GUIStyle NeonTextStyle(int size, Color tint, TextAnchor alignment = TextAnchor.MiddleLeft, bool numbers = false,
        bool wrap = false, bool display = false)
    {
        var key = (size, tint, alignment, numbers, wrap, display);
        if (neonTextStyles.TryGetValue(key, out var style)) return style;
        style = new GUIStyle(GUI.skin.label)
        {
            font = (display ? neonDisplayFont : numbers ? sevenNumberFont : sevenPixelFont) ?? font,
            fontSize = size, wordWrap = wrap, alignment = alignment, padding = new RectOffset()
        };
        style.normal.textColor = tint;
        neonTextStyles.Add(key, style);
        return style;
    }

    void NeonLabel(Rect rect, string value, int size, Color tint, TextAnchor alignment = TextAnchor.MiddleLeft,
        bool numbers = false, bool wrap = false, bool display = false)
    {
        if (string.IsNullOrEmpty(value)) return;
        NeonPaintLabel(rect, value, NeonTextStyle(size, tint, alignment, numbers, wrap, display));
    }

    float NeonTextWidth(string value, int size, bool display = false) =>
        NeonTextStyle(size, Color.white, display: display).CalcSize(new GUIContent(value)).x;

    void NeonBilingual(Rect box, string title, string english, int size, Color color, bool display = false)
    {
        NeonLabel(box, title, size, color);
        float offset = NeonTextWidth(title, size) + 11;
        NeonLabel(new Rect(box.x + offset, box.y, Mathf.Max(1, box.width - offset), box.height),
            english, display ? size - 1 : size, color, display: display);
    }

    void NeonStroke(Rect box, Color paint, int line = 1)
    {
        NeonFill(new Rect(box.x, box.y, box.width, line), paint);
        NeonFill(new Rect(box.x, box.yMax - line, box.width, line), paint);
        NeonFill(new Rect(box.x, box.y + line, line, box.height - line * 2), paint);
        NeonFill(new Rect(box.xMax - line, box.y + line, line, box.height - line * 2), paint);
    }

    void NeonScanlineFill(Rect box)
    {
        if (Event.current.type == EventType.Repaint && neonScanlines != null)
            GUI.DrawTextureWithTexCoords(NeonPaintRect(box), neonScanlines, new Rect(0, 0, 1, box.height / 3f));
    }

    void NeonFrame(Rect box)
    {
        const int slice = 28;
        NeonSlice(box, neonPanelFrame, slice);
        var interior = new Rect(box.x + slice, box.y + slice, box.width - slice * 2, box.height - slice * 2);
        NeonFill(interior, new Color(0, 0, 0, .16f));
        NeonScanlineFill(interior);
    }

    void NeonSlantedFill(Rect box, Color color)
    {
        if (Event.current.type != EventType.Repaint) return;
        for (int y = 0; y < box.height; y++)
            NeonFill(new Rect(box.x, box.y + y, box.width - Mathf.Floor(y * 9 / box.height), 1), color);
    }

    void NeonPanelTab(Rect panel, string caption = "SYSTEM", string subtitle = "系統")
    {
        const int labelSize = 11;
        string code = caption + " //";
        float codeWidth = NeonTextWidth(code, labelSize, true);
        var tab = new Rect(panel.x + 33, panel.y + 2, codeWidth + 116, 26);
        using var layout = NeonMoveGroup(neonLayoutParent + ".tab", "面板標籤", tab);
        if (Event.current.type != EventType.Repaint) return;
        Color ink = new Color32(6, 18, 26, 255);
        NeonSlantedFill(tab, NeonCyan);
        NeonLabel(new Rect(tab.x + 11, tab.y, codeWidth, tab.height), code, labelSize, ink, display: true);
        NeonLabel(new Rect(tab.x + 21 + codeWidth, tab.y, 34, tab.height), subtitle, 11, ink);
        for (int strike = 0; strike < 7; strike++)
            for (int y = 0; y < 12; y++)
                NeonFill(new Rect(tab.xMax - 58 + strike * 6 - y / 3, tab.y + 7 + y, 3, 1), ink);
    }

    void NeonPanelHeader(Rect box, string title, string english)
    {
        NeonFrame(box);
        NeonPanelTab(box);
        Rect titleBox = NeonPlace(neonLayoutParent + ".title", "標題", new Rect(box.x + 33, box.y + 35, box.width - 66, 29));
        NeonBilingual(titleBox, title, "//  " + english, 18, NeonCyan, true);
        NeonDiamondDivider(new Rect(box.x + 33, box.y + 76, box.width - 66, 1));
    }

    void NeonDotted(Rect box, Color color, int mark = 4, int spacing = 5)
    {
        if (Event.current.type != EventType.Repaint) return;
        for (float px = box.x; px < box.xMax; px += mark + spacing)
            NeonFill(new Rect(px, box.y, Mathf.Min(mark, box.xMax - px), box.height), color);
    }

    void NeonButtonFocus(Rect box, float offset)
    {
        if (Event.current.type != EventType.Repaint) return;
        box = Rect.MinMaxRect(box.xMin - offset, box.yMin - offset, box.xMax + offset, box.yMax + offset);
        NeonDotted(new Rect(box.x, box.y, box.width, 2), NeonAmber, 5, 4);
        NeonDotted(new Rect(box.x, box.yMax - 2, box.width, 2), NeonAmber, 5, 4);
        for (float y = box.y + 3; y < box.yMax - 3; y += 9)
        {
            float height = Mathf.Min(5, box.yMax - 3 - y);
            NeonFill(new Rect(box.x, y, 2, height), NeonAmber);
            NeonFill(new Rect(box.xMax - 2, y, 2, height), NeonAmber);
        }
    }

    void NeonButtonGlow(Rect box, Color tint)
    {
        NeonStroke(box, NeonOpacity(tint, .88f));
        NeonStroke(Rect.MinMaxRect(box.xMin - 2, box.yMin - 2, box.xMax + 2, box.yMax + 2),
            NeonOpacity(tint, .24f));
        NeonStroke(Rect.MinMaxRect(box.xMin - 4, box.yMin - 4, box.xMax + 4, box.yMax + 4),
            NeonOpacity(tint, .10f));
    }

    void NeonDiamond(Vector2 center, int radius, Color tint, bool fill)
    {
        for (int dy = -radius; dy <= radius; dy++)
        {
            int half = radius - Mathf.Abs(dy);
            if (fill || half < 2) NeonFill(new Rect(center.x - half, center.y + dy, half * 2 + 1, 1), tint);
            else
            {
                NeonFill(new Rect(center.x - half, center.y + dy, 2, 1), tint);
                NeonFill(new Rect(center.x + half - 1, center.y + dy, 2, 1), tint);
            }
        }
    }

    int NeonControl(Rect box, bool available, out bool hover, out bool held)
    {
        int index = available ? sevenUiNextRow++ : -1;
        hover = !neonLayoutPreview && available && !NeonPopupBlocksPointer() && NeonPaintRect(box).Contains(Event.current.mousePosition);
        if (Event.current.type == EventType.MouseDown && hover)
        {
            sevenUiFocus = index;
            sevenMousePressed = index;
        }
        if (Event.current.rawType == EventType.MouseUp && sevenMousePressed == index) sevenMousePressed = -1;
        held = available && sevenMousePressed == index && hover;
        return index;
    }

    bool NeonPressed(Rect box, int index, bool available)
    {
        if (neonLayoutPreview) return false;
        bool wasEnabled = GUI.enabled;
        if (NeonPopupBlocksPointer()) GUI.enabled = false;
        bool pressed = available && GUI.Button(NeonPaintRect(box), GUIContent.none, GUIStyle.none);
        GUI.enabled = wasEnabled;
        if (available && index >= 0 && sevenUiSubmit == index && Event.current.type == EventType.Repaint)
        {
            sevenUiSubmit = -1;
            pressed = true;
        }
        if (pressed) SevenSound(SevenTone.Accept);
        return pressed;
    }

    bool NeonButton(Rect box, string label, string secondary = "", Color? color = null, bool available = true, string hint = "", string layoutId = null)
    {
        using var layout = NeonMoveGroup(neonLayoutParent + ".button." + (layoutId ?? label), label, box);
        int index = NeonControl(box, available, out bool hover, out bool held);
        bool selected = available && index == sevenUiFocus;
        Rect paint = box;
        if (held) paint.position += Vector2.one;
        NeonFill(paint, selected ? NeonOpacity(NeonCyan, .16f) : new Color(1, 1, 1, .018f));
        NeonSlice(paint, available ? neonRowFrame : neonDisabledRow, 10, held ? new Color(.8f, .8f, .8f) : Color.white);
        if (selected)
        {
            NeonStroke(paint, NeonMagenta);
            NeonFill(new Rect(paint.x, paint.y, 4, paint.height), NeonMagenta);
        }
        if ((hover || selected) && !held) NeonButtonGlow(paint, selected ? NeonMagenta : NeonCyan);
        if (selected && !held) NeonButtonFocus(paint, 3);
        if (held) NeonFill(new Rect(paint.x + 2, paint.y + 2, paint.width - 4, 2), new Color(0, 0, 0, .4f));
        Color mark = selected ? NeonMagenta : hover ? NeonOpacity(NeonCyan,
            Mathf.Repeat(Time.unscaledTime, .8f) < .4f ? 1 : .25f) : NeonHint;
        NeonDiamond(new Vector2(paint.x + 27, Mathf.Round(paint.center.y)), 6, mark, selected);
        var c = !available ? NeonHint : selected ? NeonCyan : NeonInk;
        float left = paint.x + 46;
        float labelWidth = NeonTextWidth(label, 14);
        NeonLabel(new Rect(left, paint.y, labelWidth + 2, paint.height), label, 14, c);
        float markX = left + labelWidth + 11;
        if (secondary.Length > 0)
        {
            float secondaryWidth = NeonTextWidth(secondary, 12);
            NeonLabel(new Rect(markX, paint.y, secondaryWidth + 2, paint.height), secondary, 12, NeonHint);
            markX += secondaryWidth + 11;
        }
        if (hint.Length > 0)
        {
            NeonLabel(new Rect(markX, paint.y, 45, paint.height), hint, 10, NeonHint);
            markX += 32;
        }
        var check = new Rect(Mathf.Min(paint.xMax - 28, markX), paint.center.y - 8, 16, 16);
        if (selected) NeonFill(check, NeonOpacity(NeonMagenta, .12f));
        NeonStroke(check, selected ? NeonMagenta : NeonHint, 2);
        if (selected) NeonLabel(check, "✓", 11, NeonMagenta, TextAnchor.MiddleCenter);
        return NeonPressed(box, index, available);
    }

    bool NeonAction(Rect box, string label, string english, bool primary = true, bool danger = false, bool keyboard = true, string layoutId = null)
    {
        using var layout = NeonMoveGroup(neonLayoutParent + ".action." + (layoutId ?? label), label, box);
        bool held = false;
        int index = keyboard ? NeonControl(box, true, out _, out held) : -1;
        var asset = danger ? neonDanger : primary ? neonPrimary : neonGhost;
        bool hover = !neonLayoutPreview && !NeonPopupBlocksPointer() && NeonPaintRect(box).Contains(Event.current.mousePosition);
        held |= !keyboard && hover && Input.GetMouseButton(0);
        bool focused = index >= 0 && index == sevenUiFocus;
        Rect paint = box;
        if (held) paint.position += Vector2.one;
        NeonSlice(paint, asset, 12, held ? new Color(.8f, .8f, .8f) : Color.white);
        if (!held && (hover || focused)) NeonButtonGlow(paint, NeonCyan);
        if (!held && focused) NeonButtonFocus(paint, 5);
        if (held) NeonFill(new Rect(paint.x + 7, paint.y + 3, paint.width - 14, 3), new Color(0, 0, 0, .45f));
        Color ink = danger ? NeonRed : primary ? new Color32(6, 18, 26, 255) : NeonCyan;
        DrawNeonCenteredButtonLabel(paint, label, english, ink);
        return NeonPressed(box, index, true);
    }

    void DrawNeonCenteredButtonLabel(Rect box, string label, string secondary, Color ink, float reserved = 0,
        bool displaySecondary = true)
    {
        const int chineseSize = 13, secondarySize = 11;
        float width = NeonTextWidth(label, chineseSize) + 9 + NeonTextWidth(secondary, secondarySize, displaySecondary);
        float start = box.center.x - width * .5f + reserved * .5f;
        float chineseWidth = NeonTextWidth(label, chineseSize) + 9;
        NeonLabel(new Rect(start, box.y, chineseWidth, box.height), label, chineseSize, ink);
        NeonLabel(new Rect(start + chineseWidth, box.y, box.xMax - start - chineseWidth, box.height), secondary,
            secondarySize, ink, display: displaySecondary);
    }

    bool NeonFeatureButton(Rect box, string label, string english, bool outline = false)
    {
        using var layout = NeonMoveGroup(neonLayoutParent + ".button." + label, label, box);
        int index = NeonControl(box, true, out bool hover, out bool held);
        Rect paint = box;
        if (held) paint.position += Vector2.one;
        Color ink = outline ? NeonInk : new Color32(6, 18, 26, 255);
        if (outline) NeonStroke(paint, NeonRed);
        else
        {
            Color fill = held ? new Color(NeonCyan.r * .8f, NeonCyan.g * .8f, NeonCyan.b * .8f) : NeonCyan;
            NeonSlantedFill(paint, fill);
            NeonScanlineFill(new Rect(paint.x + 1, paint.y, paint.width - 10, paint.height));
        }
        if (!held && hover) NeonButtonGlow(paint, outline ? NeonRed : NeonCyan);
        if (!held && index == sevenUiFocus) NeonButtonFocus(paint, 4);
        float totalText = NeonTextWidth(label, 13) + 9 + NeonTextWidth(english, 11, true);
        float iconX = Mathf.Round(paint.center.x - (totalText + 23) * .5f);
        if (outline)
        {
            // Incomplete circular mark from the HTML ABORT button.
            for (int step = 0; step < 18; step++)
            {
                float angle = Mathf.Lerp(-2.5f, 2.5f, step / 17f);
                NeonFill(new Rect(iconX + 5 + Mathf.Round(Mathf.Cos(angle) * 6),
                    paint.center.y + Mathf.Round(Mathf.Sin(angle) * 6), 2, 2), NeonRed);
            }
        }
        else
        {
            for (int y = -5; y <= 5; y++)
                NeonFill(new Rect(iconX, paint.center.y + y, 7 - Mathf.Abs(y), 1), ink);
        }
        DrawNeonCenteredButtonLabel(paint, label, english, ink, 23);
        return NeonPressed(box, index, true);
    }

    void NeonSideHint(Rect rect, string text)
    {
        NeonFill(new Rect(rect.x + 2, rect.center.y - 2, 5, 4), NeonMagenta);
        NeonFill(new Rect(rect.x + 7, rect.center.y - 1, 2, 2), NeonMagenta);
        NeonLabel(new Rect(rect.x + 18, rect.y, rect.width - 18, rect.height), text, 11, NeonHint);
    }

    void NeonGrid()
    {
        for (int x = 0; x <= 1280; x += 32)
            NeonFill(new Rect(x, 0, 1, 720), new Color(.10f, .45f, .53f, .12f));
        for (int y = 0; y <= 720; y += 32)
            NeonFill(new Rect(0, y, 1280, 1), new Color(.10f, .45f, .53f, .12f));
    }

    void DrawNeonHealthMeter(Rect rect, int value, int maximum, SevenHealthDisplay health, Color fill,
        bool compact = false, float opacity = 1)
    {
        if (maximum <= 0 || opacity <= 0) return;
        if (compact) NeonStroke(rect, NeonOpacity(new Color32(112, 120, 132, 255), opacity));
        else NeonSlice(rect, neonHpFrame, 8, NeonOpacity(Color.white, opacity));
        float insetX = compact ? 1 : 11;
        float insetY = compact ? 1 : rect.height <= 24 ? 5 : 9;
        Rect inner = new Rect(rect.x + insetX, rect.y + insetY, rect.width - insetX * 2, rect.height - insetY * 2);
        NeonFill(inner, NeonOpacity(new Color32(8, 10, 18, 255), opacity));
        float current = Mathf.Clamp01(value / (float)maximum);
        float width = inner.width * current;
        NeonFill(new Rect(inner.x, inner.y, width, inner.height), NeonOpacity(fill, opacity));
        if (!compact)
            NeonDotted(new Rect(inner.x, inner.y, width, inner.height), new Color(0, 0, 0, .26f * opacity), 2, 10);
        float trail = Mathf.Clamp01(health.Trail / maximum);
        if (trail > current)
        {
            if (compact)
                NeonFill(new Rect(inner.x + width, inner.y, inner.width * (trail - current), inner.height),
                    NeonOpacity(NeonAmber, opacity));
            else NeonStripeMeter(inner, current, trail, NeonAmber, new Color32(122, 84, 16, 255), opacity);
        }
        if (health.HealFlash && health.HealFrom < value)
            NeonStripeMeter(inner, health.HealFrom / (float)maximum, current, NeonGreen, new Color32(14, 90, 52, 255), opacity);
    }

    static Color NeonOpacity(Color color, float opacity)
    {
        color.a *= opacity;
        return color;
    }

    void NeonStripeMeter(Rect inner, float from, float to, Color light, Color dark, float opacity)
    {
        var overlay = new Rect(inner.x + inner.width * from, inner.y, inner.width * (to - from), inner.height);
        NeonFill(overlay, NeonOpacity(dark, opacity));
        NeonDotted(overlay, NeonOpacity(light, opacity), 5, 3);
    }

    float NeonSlider(string id, string label, Rect box, float value)
    {
        using var layout = NeonMoveGroup("screen.Settings.field." + id, label, box);
        if (sevenSliderStyle == null)
        {
            sevenSliderStyle = new GUIStyle(GUIStyle.none) { fixedHeight = 20 };
            sevenThumbStyle = new GUIStyle(GUIStyle.none) { fixedWidth = 16, fixedHeight = 22 };
        }
        int index = NeonControl(box, true, out _, out _);
        bool selected = index == sevenUiFocus;
        if (selected && sevenUiAdjustment != 0)
        {
            value = Mathf.Clamp01(value + .05f * sevenUiAdjustment);
            sevenUiAdjustment = 0;
        }
        Rect slider = new Rect(box.x, box.center.y - 6, box.width - 54, 11);
        NeonFill(slider, new Color32(5, 7, 15, 255));
        NeonStroke(slider, NeonEdge, 2);
        NeonDotted(new Rect(slider.x + 2, slider.y + 2, slider.width - 4, 7), new Color(1, 1, 1, .055f), 2, 6);
        float fill = (slider.width - 4) * value;
        NeonDotted(new Rect(slider.x + 2, slider.y + 3, fill, 5), NeonCyan, 7, 2);
        float knob = Mathf.Lerp(slider.x + 1, slider.xMax - 1, value);
        NeonCutRect(new Rect(knob - 8, box.center.y - 11, 16, 22), NeonCyan, 4);
        NeonCutRect(new Rect(knob - 6, box.center.y - 9, 12, 18), NeonPanel, 3);
        NeonFill(new Rect(knob - 1, box.center.y - 6, 2, 12), NeonMagenta);
        if (selected) NeonButtonFocus(new Rect(slider.x, box.center.y - 10, slider.width, 20), 4);
        NeonLabel(new Rect(box.xMax - 48, box.y, 48, box.height), Mathf.RoundToInt(value * 100).ToString(),
            25, NeonAmber, TextAnchor.MiddleRight, numbers: true);
        if (neonLayoutPreview) return value;
        bool wasEnabled = GUI.enabled;
        if (NeonPopupBlocksPointer()) GUI.enabled = false;
        Rect hitbox = NeonPaintRect(new Rect(slider.x, box.center.y - 10, slider.width, 20));
        float selectedValue = GUI.HorizontalSlider(hitbox, value, 0, 1, sevenSliderStyle, sevenThumbStyle);
        GUI.enabled = wasEnabled;
        return selectedValue;
    }

    bool NeonSwitch(Rect box, string label, bool on, bool checkbox)
    {
        using var layout = NeonMoveGroup("screen.Settings.switch." + (checkbox ? "subtitles" : "fullscreen"), label, box);
        int index = NeonControl(box, true, out _, out _);
        Rect control = new Rect(box.x, box.center.y - 10, checkbox ? 18 : 42, checkbox ? 18 : 20);
        Color accent = on ? checkbox ? NeonMagenta : NeonCyan : checkbox ? NeonHint : NeonEdge;
        NeonFill(control, checkbox && on ? NeonOpacity(NeonMagenta, .12f) : new Color32(5, 7, 15, 255));
        NeonStroke(control, accent, 2);
        if (checkbox)
        {
            if (on) NeonLabel(control, "✓", 12, accent, TextAnchor.MiddleCenter);
        }
        else NeonFill(new Rect(control.x + (on ? 5 : 27), control.y + 5, 10, 10), on ? NeonCyan : NeonHint);
        NeonLabel(new Rect(control.xMax + 9, box.y, box.xMax - control.xMax - 9, box.height), label, 12, on ? NeonCyan : NeonMuted);
        if (sevenUiFocus == index) NeonButtonFocus(box, 3);
        return NeonPressed(box, index, true);
    }

    bool NeonPicker(Rect box, string code, string value, bool open)
    {
        int index = NeonControl(box, true, out bool hover, out _);
        NeonSlice(box, neonDropdown, 10);
        NeonLabel(new Rect(box.x + 17, box.y, 85, box.height), code, 9, NeonHint, display: true);
        NeonLabel(new Rect(box.x + 105, box.y, box.width - 147, box.height), value, 13, NeonCyan, TextAnchor.MiddleRight);
        NeonTexture(new Rect(box.xMax - 31, box.center.y - 4, 14, 8), open ? neonArrowUp : neonArrowDown);
        if (hover || sevenUiFocus == index) NeonButtonGlow(box, NeonCyan);
        if (sevenUiFocus == index) NeonButtonFocus(box, 4);
        return NeonPressed(box, index, true);
    }

    struct SevenHealthDisplay
    {
        const float TrailHold = .21f, TrailSpeed = .68f;
        const float EnemyHold = 2.8f, EnemyFade = .55f;
        int value;
        float delay, visibility, healTime;

        public float Trail { get; private set; }
        public int HealFrom { get; private set; }
        public bool HealFlash => healTime > 0;
        public float Opacity => Mathf.Clamp01(visibility / EnemyFade);

        public void Reset(int health)
        {
            this = default;
            value = health;
            Trail = health;
        }

        public void Observe(int health)
        {
            if (health == value) return;
            HealFrom = value;
            healTime = health > value ? .42f : 0;
            if (health < value)
            {
                Trail = Mathf.Max(Trail, value);
                delay = TrailHold;
                visibility = EnemyHold + EnemyFade;
            }
            else Trail = Mathf.Max(Trail, health);
            value = health;
        }

        public void Tick(float dt, int maxHealth)
        {
            float activeTime = Mathf.Max(0, dt - delay);
            delay = Mathf.Max(0, delay - dt);
            Trail = Mathf.MoveTowards(Trail, value, activeTime * maxHealth * TrailSpeed);
            visibility = Mathf.Max(0, visibility - dt);
            healTime = Mathf.Max(0, healTime - dt);
        }
    }

    void UpdateSevenHud()
    {
        float dt = Time.unscaledDeltaTime;
        sevenPlayerHealth.Observe(hp);
        sevenPlayerHealth.Tick(dt, tuning.playerHP);
        foreach (var enemy in SevenCurrent.enemies)
            enemy.health.Tick(dt, enemy.foe.maxHP);
    }

    void DrawSevenEnemyHealth(SevenEnemy enemy)
    {
        if (enemy.health.Opacity <= 0 || Event.current.type != EventType.Repaint) return;
        var foe = enemy.foe;
        Vector3 p = cam.WorldToViewportPoint(new Vector3(foe.x, foe.y + 3.03f, -1.7f));
        if (p.z <= 0 || p.x < 0 || p.x > 1 || p.y < 0 || p.y > 1) return;
        DrawSevenEnemyHealth(new Rect(p.x * NeonUiLayout.CanvasWidth - 57, (1 - p.y) * NeonUiLayout.CanvasHeight - 6, 114, 12), enemy);
    }

    void DrawSevenEnemyHealth(Rect rect, SevenEnemy enemy)
    {
        using var layout = NeonMoveGroup("hud.enemy", "小怪生命條", rect);
        DrawNeonHealthMeter(rect, enemy.foe.hp, enemy.foe.maxHP, enemy.health, NeonRed, compact: true,
            opacity: enemy.health.Opacity);
    }

    void DrawSevenHud()
    {
        DrawSevenPlayerStatus();
        DrawSevenBossStatus();
        DrawSevenBattleCues();

        bool notice = sevenMessageTime > 0;
        bool prominentCue = notice && (sevenNotice == SevenNotice.Parry || sevenNotice == SevenNotice.Evade);
        bool toast = notice && !prominentCue;
        Rect objective = new Rect(19, toast ? 549 : 611, 280, 90);
        using (NeonMoveGroup("hud.objective", "任務目標", objective))
        {
            NeonFill(objective, new Color32(4, 7, 18, 205));
            NeonStroke(objective, new Color32(28, 56, 72, 255));
            NeonFill(new Rect(objective.xMax - 10, objective.y, 10, 2), NeonCyan);
            NeonFill(new Rect(objective.xMax - 2, objective.y, 2, 10), NeonCyan);
            NeonBilingual(new Rect(objective.x + 13, objective.y + 7, 252, 18), "任務目標", "OBJECTIVE", 12, NeonMagenta, true);
            NeonLabel(new Rect(objective.x + 13, objective.y + 28, 254, 37), SevenHint(), 13, NeonMuted,
                TextAnchor.UpperLeft, wrap: true);
            NeonLabel(new Rect(objective.x + 13, objective.y + 65, 74, 17), $"{sevenStage:00} / 07", 17, NeonAmber, numbers: true);
            NeonLabel(new Rect(objective.x + 87, objective.y + 65, 180, 17), SevenTitles[sevenStage - 1], 11, NeonAmber);
        }

        if (toast)
        {
            Color color = sevenNotice == SevenNotice.Warning ? NeonAmber :
                sevenNotice == SevenNotice.Saved || sevenNotice == SevenNotice.Recovery ? NeonGreen : NeonCyan;
            DrawSevenBattleNotice(new Rect(19, 648, 312, 53), color,
                sevenNotice == SevenNotice.Saved ? "已存檔" : sevenNotice == SevenNotice.Warning ? "警戒" : "通知",
                sevenNotice == SevenNotice.Saved ? "SAVED" : sevenNotice == SevenNotice.Warning ? "WARNING" : "", message);
        }
        DrawSevenHudInputs();
    }

    void DrawSevenPlayerStatus()
    {
        Rect status = new Rect(18, 16, 300, 90);
        using (NeonMoveGroup("hud.player", "角色生命面板", status))
        {
            NeonFill(status, NeonPanel);
            NeonSlice(status, neonHpFrame, 12);
            Rect icon = new Rect(41, 42, 38, 38);
            NeonCutRect(icon, NeonCyan, 6);
            NeonCutRect(new Rect(icon.x + 2, icon.y + 2, 34, 34), new Color32(9, 28, 42, 255), 5);
            for (int i = 0; i < 3; i++)
            {
                NeonFill(new Rect(icon.x + 10, icon.y + 12 + i * 5, 15 - (i == 1 ? 4 : 0), 1), NeonCyan);
                NeonFill(new Rect(icon.x + 28, icon.y + 12 + i * 5, 2, 1), NeonCyan);
            }
            NeonLabel(new Rect(93, 34, 52, 18), "陳朗", 12, NeonCyan);
            NeonLabel(new Rect(146, 34, 160, 18), $"STAGE {sevenStage:00}", 9, NeonHint, display: true);
            Color shade = hp <= tuning.playerHP * .25f && Mathf.FloorToInt(Time.unscaledTime * 5) % 2 == 0
                ? new Color32(255, 73, 96, 255) : NeonRed;
            DrawNeonHealthMeter(new Rect(93, 56, 137, 28), hp, tuning.playerHP, sevenPlayerHealth, shade);
            NeonLabel(new Rect(232, 56, 63, 29), hp.ToString(), 21, NeonAmber, TextAnchor.MiddleRight, numbers: true);
        }

        DrawSevenSupply(new Rect(18, 115, 103, 48), sevenGel, false);
        if (sevenHasKey) DrawSevenSupply(new Rect(132, 115, 96, 48), 1, true);
        DrawSevenCoinTotal();
    }

    void DrawSevenCoinTotal()
    {
        var box = new Rect(239, 115, 102, 48);
        using var layout = NeonMoveGroup("hud.coins", "金幣計數", box);
        NeonFill(box, new Color32(4, 7, 18, 182));
        NeonStroke(box, new Color32(22, 54, 72, 255), 2);
        var icon = new Rect(box.x + 11, box.y + 11, 25, 25);
        NeonCutRect(icon, NeonAmber, 6);
        NeonCutRect(new Rect(icon.x + 2, icon.y + 2, 21, 21), new Color32(75, 47, 10, 255), 4);
        NeonLabel(icon, "◆", 11, NeonAmber, TextAnchor.MiddleCenter);
        NeonLabel(new Rect(box.x + 43, box.y, box.width - 46, box.height),
            $"{coinsTaken:00}/{sevenMapCoinTotal:00}", 22, NeonAmber, numbers: true);
    }

    void DrawSevenSupply(Rect box, int count, bool isKey)
    {
        using var layout = NeonMoveGroup(isKey ? "hud.key" : "hud.gel", isKey ? "地下門鑰匙" : "恢復凝膠", box);
        Color tint = count > 0 ? NeonCyan : NeonHint;
        NeonFill(box, new Color32(4, 7, 18, 182));
        NeonStroke(box, new Color32(22, 54, 72, 255), 2);
        Rect icon = new Rect(box.x + 11, box.y + 8, 31, 31);
        NeonCutRect(icon, tint, 6);
        NeonCutRect(new Rect(icon.x + 2, icon.y + 2, 27, 27), new Color32(7, 20, 33, 255), 4);
        if (isKey) NeonDiamond(icon.center, 6, tint, false);
        else
        {
            NeonFill(new Rect(icon.center.x - 5, icon.center.y - 1, 10, 2), tint);
            NeonFill(new Rect(icon.center.x - 1, icon.center.y - 5, 2, 10), tint);
        }
        NeonLabel(new Rect(box.x + 49, box.y, box.width - 51, box.height), $"x{count:00}", 23,
            count > 0 ? NeonAmber : NeonHint, numbers: true);
    }

    void DrawSevenBossStatus()
    {
        if (sevenStage == 7 && bossEngaged &&
            (SevenCurrent.enemies[0].foe.hp > 0 || SevenCurrent.enemies[0].health.Trail > 0))
        {
            var box = new Rect(336, 13, 926, 57);
            using var layout = NeonMoveGroup("hud.boss", "Boss 生命面板", box);
            var enemy = SevenCurrent.enemies[0];
            var boss = enemy.foe;
            NeonBilingual(new Rect(336, 13, 580, 24), "R-07 回收獸", "BOSS", 14, NeonMagenta, true);
            NeonLabel(new Rect(930, 13, 331, 24), BossLabel(boss), 11, NeonHint, TextAnchor.MiddleRight);
            DrawNeonHealthMeter(new Rect(336, 38, 926, 32), boss.hp, boss.maxHP, enemy.health, NeonRed);
        }
        if (sevenStage == 4 && (sevenShots.Count > 0 ||
            SevenCurrent.enemies.Exists(enemy => enemy.shooting && enemy.foe.state == 1)))
            DrawSevenHudChip(new Rect(1100, 77, 161, 27), "遠程不可彈反", "", NeonHint);
    }

    void DrawSevenBattleCues()
    {
        if (sevenMessageTime <= 1.4f) return;
        if (sevenNotice == SevenNotice.Parry)
        {
            DrawSevenHudChip(new Rect(441, 342, 159, 36), "招架", "PARRY", NeonAmber);
            DrawSevenHudChip(new Rect(614, 342, 158, 36), "破綻", "OPEN!", NeonMagenta);
        }
        else if (sevenNotice == SevenNotice.Evade)
            DrawSevenHudChip(new Rect(527, 342, 225, 36), "免傷", "NO DAMAGE", NeonGreen);
    }

    void DrawSevenHudChip(Rect box, string label, string tag, Color color)
    {
        using var layout = NeonMoveGroup("hud.cue." + tag, label, box);
        NeonStroke(box, color, 2);
        NeonFill(new Rect(box.x + 2, box.y + 2, box.width - 4, box.height - 4), new Color32(4, 7, 18, 220));
        NeonBilingual(new Rect(box.x + 13, box.y, box.width - 22, box.height), label, tag, 13, color, true);
    }

    void DrawSevenBattleNotice(Rect box, Color color, string label, string english, string body)
    {
        using var layout = NeonMoveGroup("hud.notice", "通知面板", box);
        NeonFill(box, new Color32(4, 7, 18, 229));
        NeonStroke(box, color, 2);
        NeonFill(new Rect(box.x + 11, box.y + 11, 7, 7), color);
        NeonBilingual(new Rect(box.x + 30, box.y + 5, box.width - 40, 20), label, english, 11, color, true);
        NeonLabel(new Rect(box.x + 30, box.y + 25, box.width - 40, 23), body, 11, NeonMuted, wrap: true);
    }

    void DrawSevenHudInputs()
    {
        const float right = 1261, y = 661;
        bool showAttack = !IsSevenCombatTutorial;
        string[] labels = showAttack ? NeonHudFullLabels : NeonHudTutorLabels;
        string[] binds = showAttack ? NeonHudFullKeys : NeonHudTutorKeys;
        float width = 16;
        for (int i = 0; i < binds.Length; i++)
            width += NeonHudKeyWidth(SevenGameKey(binds[i])) + NeonTextWidth(labels[i], 11) + 17;
        Rect strip = new Rect(right - width, y, width, 40);
        using (NeonMoveGroup("hud.inputs", "操作提示列", strip))
        {
            NeonFill(strip, new Color32(4, 7, 18, 174));
            NeonFill(new Rect(strip.x, strip.y, 3, strip.height), NeonCyan);
            float xx = strip.x + 12;
            for (int i = 0; i < binds.Length; i++)
            {
                string key = SevenGameKey(binds[i]);
                float ww = NeonHudKeyWidth(key);
                DrawSevenHtmlKey(new Rect(xx, y + 7, ww, 27), key, NeonCyan);
                xx += ww + 7;
                float textWidth = NeonTextWidth(labels[i], 11);
                NeonLabel(new Rect(xx, y + 7, textWidth + 2, 27), labels[i], 11, NeonMuted);
                xx += textWidth + 10;
            }
        }

    }

    static float NeonHudKeyWidth(string key) => key.Length <= 1 ? 27 : Mathf.Max(36, 13 + key.Length * 10);

    void DrawSevenHtmlKey(Rect rect, string value, Color color)
    {
        NeonFill(rect, new Color32(5, 14, 25, 244));
        NeonFill(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height / 2), new Color(color.r, color.g, color.b, .15f));
        NeonStroke(rect, color, 2);
        NeonLabel(rect, value.ToUpperInvariant(), value.Length == 1 ? 11 : 9, color, TextAnchor.MiddleCenter,
            display: true);
    }

    string SevenGameKey(string key)
    {
        if (!sevenControllerCues) return key;
        switch (key)
        {
            case "A":
            case "D": return "左搖桿";
            case "S": return "LB";
            case "Space": return "A";
            case "Shift": return "B";
            case "J": return "X";
            case "K": return "Y";
            case "F": return "RB";
            case "W": return "左搖桿↑";
            case "Q": return "R3";
            case "Tab": return "BACK";
            case "Esc": return "START";
            default: return key;
        }
    }
}
