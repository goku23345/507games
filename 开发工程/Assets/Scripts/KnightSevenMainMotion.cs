using System.Collections.Generic;
using UnityEngine;

public partial class KnightLevel
{
    static readonly string[] SevenMainOptionIds =
    {
        "screen.Main.button.開始試玩", "screen.Main.button.讀取存檔",
        "screen.Main.button.設定", "screen.Main.button.離開遊戲"
    };
    static readonly string[] SevenMainOptionLabels = { "開始遊戲", "讀取存檔", "設置", "退出" };
    const int SevenMainOptionFontSize = 46;
    const float SevenMainRowStart = .22f, SevenMainRowStagger = .10f, SevenMainRowDuration = .36f;
    const float SevenMainLogoEnd = .56f;

    static readonly Rect[] SevenMainParticleRegions =
    {
        new Rect(464, 83, 155, 99),
        new Rect(152, 359, 263, 162),
        new Rect(650, 571, 255, 125)
    };

    const int SevenMainParticleGrid = 7;
    const float SevenMainParticleDrag = 14;
    static readonly byte[,] SevenMainParticleMasks =
    {
        { 0, 62, 34, 34, 34, 62, 0 },     // Square
        { 8, 20, 20, 34, 34, 65, 127 },   // Triangle
        { 28, 34, 65, 65, 65, 34, 28 },   // Circle
        { 8, 8, 8, 127, 8, 8, 8 }        // Plus
    };
    struct SevenMainParticle
    {
        public Vector2 origin, velocity;
        public float born, lifetime;
        public int shape, size;
        public Color color;
    }

    readonly System.Random sevenMainRandom = new System.Random();
    readonly List<SevenMainParticle> sevenMainParticles = new List<SevenMainParticle>(80);
    readonly float[] sevenMainRowEmphasis = new float[SevenMainOptionIds.Length];
    readonly float[] sevenMainNextBurst = new float[SevenMainParticleRegions.Length];
    Texture2D sevenMainParticleAtlas;
    float sevenMainAge;
    int sevenMainHoveredRow = -1;
    bool sevenMainKeyboardFocus;
    Vector2 sevenMainPointer, sevenMainParallax;
    Vector2 SevenMainCharacterParallax => Vector2.Scale(sevenMainParallax, new Vector2(10, 6));
    Vector2 SevenMainFlowerParallax => Vector2.Scale(sevenMainParallax, new Vector2(4, 2.5f));
    bool SevenMainOptionsReady =>
        sevenMainAge >= SevenMainRowStart + (SevenMainOptionIds.Length - 1) * SevenMainRowStagger + SevenMainRowDuration;

    void ResetSevenMainMotion()
    {
        sevenMainAge = 0;
        sevenMainHoveredRow = -1;
        sevenMainKeyboardFocus = false;
        sevenMainPointer = new Vector2(-1, -1);
        sevenMainParallax = Vector2.zero;
        System.Array.Clear(sevenMainRowEmphasis, 0, sevenMainRowEmphasis.Length);
        sevenMainParticles.Clear();
        for (int i = 0; i < sevenMainNextBurst.Length; i++)
            sevenMainNextBurst[i] = .25f + i * .24f + SevenMainRandomRange(0, .4f);
    }

    static Rect SevenMainRowBox(int row) => SevenMainArtBox(1420, 567 + row * 99.18f, 488, 96);

    static float SevenMainCharacterEntrance(float time) => SevenTitleProgress(time, 0, .62f);
    static float SevenMainLogoEntrance(float time) => SevenTitleProgress(time, .08f, SevenMainLogoEnd);

    static float SevenMainRowEntrance(int row, float time)
    {
        float start = SevenMainRowStart + row * SevenMainRowStagger;
        return SevenTitleProgress(time, start, start + SevenMainRowDuration);
    }

    static Rect SevenMainLabelBox(int row, float shift)
    {
        Rect box = SevenMainArtBox(1440, 567 + row * 99.18f, 373, 96);
        box.y += shift;
        return box;
    }

    Rect SevenMainResolvedRow(int row)
    {
        Rect box = SevenMainRowBox(row);
        return neonUiLayout == null ? box : neonUiLayout.Resolve(SevenMainOptionIds[row], box);
    }

    float SevenMainRowShift(int row)
    {
        float shift = 0;
        for (int i = 0; i < sevenMainRowEmphasis.Length; i++)
            if (i != row) shift += 7 * sevenMainRowEmphasis[i] / (row - i);
        return shift;
    }

    static bool SevenMainCompactCursor(int row) => SevenMainOptionLabels[row].Length <= 2;

    static Rect SevenMainCursorBox(int row, float shift, float scale)
    {
        if (SevenMainCompactCursor(row))
        {
            Rect label = SevenMainLabelBox(row, shift);
            float textWidth = Mathf.RoundToInt(SevenMainOptionFontSize * scale) * SevenMainOptionLabels[row].Length;
            const float padding = 50;
            float height = 59 * scale;
            return new Rect(label.xMax - textWidth - padding, label.center.y - height * .5f,
                textWidth + padding * 2, height);
        }

        Rect cursor = SevenMainArtBox(1420, 552 + row * 99.18f, 488, 117);
        Vector2 pivot = new Vector2(cursor.xMax, cursor.center.y);
        return new Rect(pivot + (cursor.position - pivot) * scale + Vector2.up * shift, cursor.size * scale);
    }

    void StepSevenMainMotion(float dt, Vector2 pointer, bool pointerAvailable)
    {
        sevenMainAge += dt;
        var local = (Vector2)SevenFrontEndFit().inverse.MultiplyPoint3x4(pointer);
        pointerAvailable &= SevenTitleCanvas.Contains(local);
        Vector2 distance = local - SevenTitleCanvas.center;
        Vector2 parallaxTarget = pointerAvailable ? new Vector2(
            2 * distance.x / SevenTitleCanvas.width, 2 * distance.y / SevenTitleCanvas.height) : Vector2.zero;
        sevenMainParallax = Vector2.Lerp(sevenMainParallax, parallaxTarget, 1 - Mathf.Exp(-8 * dt));
        if (pointerAvailable && pointer != sevenMainPointer) sevenMainKeyboardFocus = false;
        sevenMainPointer = pointer;
        int hovered = pointerAvailable && !sevenMainKeyboardFocus ? SevenMainHitRow(pointer) : -1;
        bool entered = hovered >= 0 && hovered != sevenMainHoveredRow;
        if (entered) sevenUiFocus = hovered;
        sevenMainHoveredRow = hovered;
        float ease = 1 - Mathf.Exp(-19 * dt);
        for (int row = 0; row < sevenMainRowEmphasis.Length; row++)
        {
            float target = row == hovered ? 1 : 0;
            float value = Mathf.Lerp(sevenMainRowEmphasis[row], target, ease);
            sevenMainRowEmphasis[row] = Mathf.Abs(value - target) < .002f ? target : value;
        }
        if (entered) BurstSevenMainCursor(hovered);

        for (int i = sevenMainParticles.Count - 1; i >= 0; i--)
            if (sevenMainAge >= sevenMainParticles[i].born + sevenMainParticles[i].lifetime)
                sevenMainParticles.RemoveAt(i);
        for (int i = 0; i < SevenMainParticleRegions.Length; i++)
        {
            if (sevenMainAge < sevenMainNextBurst[i]) continue;
            SpawnSevenMainParticles(SevenMainParticleRegions[i], sevenMainRandom.Next(4, 8), 0, Mathf.PI);
            sevenMainNextBurst[i] = sevenMainAge + SevenMainRandomRange(1.15f, 2.25f);
        }
    }

    int SevenMainHitRow(Vector2 pointer)
    {
        if (!SevenMainOptionsReady) return -1;
        Rect panel = neonUiLayout == null ? SevenTitleCanvas : neonUiLayout.Resolve("screen.Main", SevenTitleCanvas);
        Matrix4x4 layout = SevenFrontEndFit() * NeonUiLayout.Transform(SevenTitleCanvas, panel);
        Vector2 local = layout.inverse.MultiplyPoint3x4(pointer);
        // Keep targets stable as the artwork expands and the neighboring text moves.
        for (int row = 0; row < SevenMainOptionIds.Length; row++)
            if (SevenMainResolvedRow(row).Contains(local)) return row;
        return -1;
    }

    void BurstSevenMainCursor(int row)
    {
        float scale = 1 + sevenMainRowEmphasis[row] * .10f;
        Rect cursor = SevenMainCursorBox(row, SevenMainRowShift(row), scale);
        var placement = NeonUiLayout.Transform(SevenMainRowBox(row), SevenMainResolvedRow(row));
        Vector2 min = placement.MultiplyPoint3x4(cursor.min);
        Vector2 max = placement.MultiplyPoint3x4(cursor.max);
        float width = max.x - min.x;
        float middle = (min.y + max.y) * .5f;
        var left = new Rect(min.x + width * .10f, middle - 18, width * .16f, 15);
        var right = new Rect(min.x + width * .65f, middle + 2, width * .13f, 15);
        float speed = SevenMainCompactCursor(row) ? .7f : 1;
        SpawnSevenMainParticles(left, sevenMainRandom.Next(6, 10), Mathf.PI, 1.05f, speed);
        SpawnSevenMainParticles(right, sevenMainRandom.Next(5, 9), 0, 1.05f, speed);
    }

    float SevenMainRandomRange(float min, float max) => Mathf.Lerp(min, max, (float)sevenMainRandom.NextDouble());

    void SpawnSevenMainParticles(Rect region, int count, float direction, float spread, float speed = 1)
    {
        const int capacity = 80;
        for (int i = 0; i < count && sevenMainParticles.Count < capacity; i++)
        {
            float angle = direction + SevenMainRandomRange(-spread, spread);
            sevenMainParticles.Add(new SevenMainParticle
            {
                origin = new Vector2(SevenMainRandomRange(region.xMin, region.xMax), SevenMainRandomRange(region.yMin, region.yMax)),
                velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * SevenMainRandomRange(360, 1000) * speed,
                born = sevenMainAge,
                lifetime = SevenMainRandomRange(.32f, .66f),
                color = sevenMainRandom.Next(3) switch
                {
                    0 => NeonCyan,
                    1 => NeonMagenta,
                    _ => new Color32(198, 100, 255, 255)
                },
                shape = sevenMainRandom.Next(SevenMainParticleMasks.GetLength(0)),
                size = sevenMainRandom.Next(4, 12)
            });
        }
    }

    static float SevenMainParticleTravel(float age) => (1 - Mathf.Exp(-SevenMainParticleDrag * age)) / SevenMainParticleDrag;

    void DrawSevenMainParticles()
    {
        if (Event.current.type != EventType.Repaint || sevenMainParticles.Count == 0) return;
        if (sevenMainParticleAtlas == null) sevenMainParticleAtlas = CreateSevenMainParticleAtlas();
        float cell = 1f / SevenMainParticleMasks.GetLength(0);
        foreach (var particle in sevenMainParticles)
        {
            float age = sevenMainAge - particle.born;
            Vector2 pos = particle.origin + particle.velocity * SevenMainParticleTravel(age);
            Rect rect = new Rect(Mathf.Round(pos.x), Mathf.Round(pos.y), particle.size, particle.size);
            if (!SevenTitleCanvas.Contains(rect.min) || !SevenTitleCanvas.Contains(rect.max)) continue;
            float fade = Mathf.Pow(Mathf.Clamp01(1 - age / particle.lifetime), 1.6f);
            GUI.color = NeonOpacity(particle.color, fade);
            GUI.DrawTextureWithTexCoords(NeonPaintRect(rect), sevenMainParticleAtlas, new Rect(particle.shape * cell, 0, cell, 1));
        }
        GUI.color = Color.white;
    }

    static Texture2D CreateSevenMainParticleAtlas()
    {
        int shapes = SevenMainParticleMasks.GetLength(0);
        int width = shapes * SevenMainParticleGrid;
        var atlas = new Texture2D(width, SevenMainParticleGrid, TextureFormat.RGBA32, false)
        {
            name = "Menu pixel particles", hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[width * SevenMainParticleGrid];
        for (int shape = 0; shape < shapes; shape++)
            for (int y = 0; y < SevenMainParticleGrid; y++)
                for (int x = 0; x < SevenMainParticleGrid; x++)
                    if ((SevenMainParticleMasks[shape, SevenMainParticleGrid - 1 - y] & (1 << x)) != 0)
                        pixels[y * width + shape * SevenMainParticleGrid + x] = Color.white;
        atlas.SetPixels32(pixels);
        atlas.Apply(false, true);
        return atlas;
    }

    void DrawSevenMainLogo(Rect logo, float time)
    {
        float phase = Mathf.Repeat(time + .15f, 3.6f);
        float band = Mathf.Lerp(-.49f, 1.11f, phase / .95f);
        DrawSevenTitleMotion(logo, sevenMainLogo, new Vector4(3, time, phase < .95f ? 1.75f : 0, band));
    }
}
