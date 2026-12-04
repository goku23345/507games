using UnityEngine;

public partial class KnightLevel
{
    // Each atlas cell contains five ink columns and one transparent gutter.
    const string SevenStatusAlphabet = "ΛPØCYLƧΣNUTR1ZΞDF[]";
    const string SevenBossStatusText = "ΛPØCΛLYPƧΣ  NΣUTRΛL1ZΞD";
    const string SevenDeathStatusText = "[ F L Λ T L 1 N Ξ D ]";
    const float SevenStatusLock = .30f, SevenStatusAligned = .48f;
    const float SevenStatusFadeStart = 2.8f, SevenStatusEnd = 3.9f;
    float sevenBossDefeatAge = -1;
    Texture2D sevenStatusGlyphs;

    static bool AdvanceSevenBossDefeatStatus(ref float age, float dt)
    {
        if (age < 0) return false;
        float previous = age;
        age += dt;
        bool lockNow = previous < SevenStatusLock && age >= SevenStatusLock;
        if (age >= SevenStatusEnd) age = -1;
        return lockNow;
    }

    void DrawSevenBossDefeatStatus()
    {
        if (sevenBossDefeatAge < 0 || Event.current.type != EventType.Repaint) return;
        float age = sevenBossDefeatAge;
        float fade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(SevenStatusFadeStart, SevenStatusEnd, age));
        float flash = Mathf.Clamp01(1 - age / .17f);
        if (flash > 0) NeonFill(new Rect(0, 0, 1280, 720), new Color(.9f, .016f, .05f, .56f * flash));
        var band = new Rect(176, 276, 928, 86);
        NeonFill(band, new Color(.026f, .018f, .045f, .78f * fade));
        float disorder = 1 - Mathf.InverseLerp(SevenStatusLock, SevenStatusAligned, age);
        var ink = Color.Lerp(Color.white, new Color(1, .18f, .24f), disorder);
        NeonFill(new Rect(band.x, band.y, band.width, 2), NeonOpacity(ink, .6f * fade));
        NeonFill(new Rect(band.x, band.yMax - 2, band.width, 2), NeonOpacity(ink, .6f * fade));
        DrawSevenStatusText(band, SevenBossStatusText, 6, disorder, Mathf.FloorToInt(age * 34), ink, fade);
    }

    static char SevenStatusLetter(char letter, int index, int frame, float disorder)
    {
        int step = index * 13 + frame * 7;
        if (disorder > .01f && step % 5 < 2 * disorder)
            return SevenStatusAlphabet[step % (SevenStatusAlphabet.Length - 2)];
        return letter;
    }

    void DrawSevenStatusText(Rect box, string text, int pixel, float disorder, int frame, Color ink, float opacity)
    {
        if (sevenStatusGlyphs == null) sevenStatusGlyphs = LoadNeonTexture("combat-status-glyphs");
        if (sevenStatusGlyphs == null) return;
        float width = -1;
        foreach (char c in text) width += c == ' ' ? 3 : 6;
        float x = Mathf.Round(box.center.x - width * pixel / 2);
        float y = Mathf.Round(box.center.y - 7 * pixel / 2f);
        float cell = 1f / SevenStatusAlphabet.Length;
        for (int i = 0; i < text.Length; i++)
        {
            char letter = text[i];
            if (letter == ' ') { x += 3 * pixel; continue; }
            int seed = i * 13 + frame * 7;
            char visible = SevenStatusLetter(letter, i, frame, disorder);
            var uv = new Rect(SevenStatusAlphabet.IndexOf(visible) * cell, 0, cell * 5 / 6, 1);
            var face = new Rect(x + Mathf.Round((seed % 7 - 3) * 2 * disorder),
                y + Mathf.Round((seed % 9 - 4) * 3 * disorder), 5 * pixel, 7 * pixel);
            var shadow = face;
            shadow.position += new Vector2(2, 2);
            GUI.color = NeonOpacity(NeonMagenta, .78f * opacity);
            GUI.DrawTextureWithTexCoords(NeonPaintRect(shadow), sevenStatusGlyphs, uv);
            shadow.position = face.position + new Vector2(-2, -1);
            GUI.color = NeonOpacity(NeonCyan, .65f * opacity);
            GUI.DrawTextureWithTexCoords(NeonPaintRect(shadow), sevenStatusGlyphs, uv);
            GUI.color = NeonOpacity(ink, opacity);
            GUI.DrawTextureWithTexCoords(NeonPaintRect(face), sevenStatusGlyphs, uv);
            x += 6 * pixel;
        }
        GUI.color = Color.white;
    }
}
