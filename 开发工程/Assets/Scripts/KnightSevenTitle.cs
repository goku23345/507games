using System;
using UnityEngine;

public partial class KnightLevel
{
    const string SevenTitleResources = "TitleScreen/";
    const string SevenTitlePrompt = "PRESS ANY KEY START";
    const float SevenTitleBackgroundEnd = 1.65f;
    static readonly Rect SevenTitleCanvas = new Rect(0, 0, NeonUiLayout.CanvasWidth, NeonUiLayout.CanvasHeight);
    static readonly int TitleImageId = Shader.PropertyToID("_MainTex");
    static readonly int TitleShapeId = Shader.PropertyToID("_Shape");
    static readonly int TitleMotionId = Shader.PropertyToID("_Motion");
    public const float SevenTitleIntroDuration = 2f;

    enum SevenFrontEndArt { Title, MainMenu, Backdrop }

    [Serializable]
    sealed class SevenTitleArtwork
    {
        public int width, height;
        public SevenTitleLayer[] layer;
    }

    [Serializable]
    sealed class SevenTitleLayer
    {
        public string name;
        public int x, y, width, height;
        [NonSerialized] public Texture2D image, mask;
        [NonSerialized] public Rect box;
        [NonSerialized] public SevenFlowerGlitchTiming glitch;
    }

    struct SevenFlowerGlitchTiming
    {
        double burstStartsAt;
        float burstDuration;

        public float Strength(double now, System.Random random)
        {
            if (burstDuration == 0 || now >= burstStartsAt + burstDuration)
            {
                double delay = burstDuration == 0
                    ? .25 + random.NextDouble() * .75
                    : .75 + random.NextDouble() * 1.65;
                burstStartsAt = now + delay;
                burstDuration = .26f + (float)random.NextDouble() * .19f;
            }

            float progress = Mathf.Clamp01((float)((now - burstStartsAt) / burstDuration));
            float pulse = Mathf.Sin(progress * Mathf.PI);
            float shimmer = .18f + .035f * Mathf.Sin((float)now * 9);
            return Mathf.Lerp(shimmer, .98f, pulse);
        }
    }

    readonly System.Random sevenFlowerRandom = new System.Random();
    SevenTitleArtwork sevenTitleArtwork;
    Texture2D sevenTitleBackground, sevenTitleOutline;
    Texture2D sevenMainCharacter, sevenMainLogo, sevenMainCursor;
    Font sevenTitlePromptFont;
    Material sevenTitleMotion;
    bool sevenTitleLoaded;
    float sevenTitleAge;
    const float SevenBootBlack = .45f, SevenBootFade = .24f, SevenBootPageDuration = 4f;
    int sevenBootPage;
    float sevenBootAge;
    bool SevenBootActive => sevenBootPage < 2;

    void StartSevenTitle()
    {
        sevenTitleAge = 0;
        LoadSevenTitleArt();
        SetSevenScreen(SevenScreen.Title);
    }

    void StepSevenTitle(float dt, bool pressed)
    {
        if (SevenBootActive)
        {
            sevenBootAge += dt;
            if (sevenBootAge >= SevenBootPageDuration)
            {
                sevenBootPage++;
                sevenBootAge -= SevenBootPageDuration;
            }
            return;
        }
        sevenTitleAge += dt;
        if (!pressed || SevenScreenGlitchActive) return;
        SevenSound(SevenTone.Accept);
        BeginSevenScreenGlitch(() =>
        {
            sevenTitleAge = Mathf.Max(sevenTitleAge, SevenTitleIntroDuration);
            SetSevenScreen(SevenScreen.Main);
        });
    }

    void LoadSevenTitleArt()
    {
        if (sevenTitleLoaded) return;
        sevenTitleLoaded = true;
        var data = Resources.Load<TextAsset>(SevenTitleResources + "artwork");
        sevenTitleBackground = Resources.Load<Texture2D>(SevenTitleResources + "background");
        sevenTitleOutline = Resources.Load<Texture2D>(SevenTitleResources + "logo-outline");
        sevenTitlePromptFont = Resources.Load<Font>(SevenTitleResources + "TitlePromptPixel");
        sevenMainCharacter = Resources.Load<Texture2D>(SevenTitleResources + "menu-character");
        sevenMainLogo = Resources.Load<Texture2D>(SevenTitleResources + "menu-logo");
        sevenMainCursor = Resources.Load<Texture2D>(SevenTitleResources + "menu-cursor");
        if (data == null || sevenTitleBackground == null) return;
        sevenTitleArtwork = JsonUtility.FromJson<SevenTitleArtwork>(data.text);
        if (sevenTitleArtwork?.layer == null || sevenTitleArtwork.width <= 0 || sevenTitleArtwork.height <= 0)
        {
            sevenTitleArtwork = null;
            return;
        }

        float xScale = SevenTitleCanvas.width / sevenTitleArtwork.width;
        float yScale = SevenTitleCanvas.height / sevenTitleArtwork.height;
        foreach (var layer in sevenTitleArtwork.layer)
        {
            layer.image = Resources.Load<Texture2D>(SevenTitleResources + layer.name);
            if (layer.name == "pattern-a" || layer.name == "pattern-b")
                layer.mask = Resources.Load<Texture2D>(SevenTitleResources + layer.name + "-mask");
            layer.box = new Rect(layer.x * xScale, layer.y * yScale, layer.width * xScale, layer.height * yScale);
        }

        var shader = Resources.Load<Shader>(SevenTitleResources + "TitleMotion");
        if (shader != null && shader.isSupported)
            sevenTitleMotion = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
    }

    static Rect SevenTitleViewport(float aspect)
    {
        const float design = (float)NeonUiLayout.CanvasWidth / NeonUiLayout.CanvasHeight;
        Vector2 size = SevenTitleCanvas.size;
        if (aspect > design) size.x *= design / aspect;
        else size.y *= aspect / design;
        return new Rect(SevenTitleCanvas.center - size * .5f, size);
    }

    Matrix4x4 SevenFrontEndFit()
    {
        float aspect = neonLayoutPreview ? SevenTitleCanvas.width / SevenTitleCanvas.height : Screen.width / (float)Screen.height;
        return NeonUiLayout.Transform(SevenTitleCanvas, SevenTitleViewport(aspect));
    }

    static float SevenTitleProgress(float time, float start, float end) =>
        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, time));

    readonly struct SevenTitleEntrance
    {
        public readonly float background, outline, logo, rightFlower, leftFlower, prompt, idle;

        public SevenTitleEntrance(float time)
        {
            background = SevenTitleProgress(time, .62f, SevenTitleBackgroundEnd);
            logo = SevenTitleProgress(time, .72f, 1.79f);
            rightFlower = SevenTitleProgress(time, .56f, 1.40f);
            leftFlower = SevenTitleProgress(time, .70f, 1.58f);
            prompt = SevenTitleProgress(time, 1.74f, SevenTitleIntroDuration);
            idle = SevenTitleProgress(time, 1.40f, SevenTitleIntroDuration);
            outline = OutlineFlash(time) * (1 - SevenTitleProgress(time, .84f, 1.42f));
        }

        static float OutlineFlash(float time)
        {
            if (time < .16f) return 0;
            if (time < .245f) return .96f;
            if (time < .295f) return .06f;
            if (time < .415f) return .88f;
            if (time < .47f) return .13f;
            return .82f + .14f * Mathf.Cos((time - .47f) * 7);
        }
    }

    void DrawSevenTitle(float? previewTime = null)
    {
        if (Event.current.type != EventType.Repaint) return;
        LoadSevenTitleArt();
        NeonFill(SevenTitleCanvas, Color.black);
        using var display = new NeonLayoutScope(this, "screen.Title", SevenFrontEndFit());
        if (!previewTime.HasValue && SevenBootActive)
        {
            DrawSevenBootWarning();
            return;
        }
        float t = previewTime ?? sevenTitleAge;
        var entrance = new SevenTitleEntrance(t);

        if (sevenTitleArtwork == null)
        {
            NeonLabel(new Rect(0, 260, 1280, 80), "UNDER THE MASK", 40,
                NeonOpacity(Color.white, Mathf.Max(entrance.outline, entrance.logo)), TextAnchor.MiddleCenter, display: true);
            DrawSevenTitlePrompt(new Rect(480, 606.67f, 329.33f, 26), t, entrance.prompt);
        }
        else
        {
            DrawSevenFrontEndArtwork(t, entrance, SevenFrontEndArt.Title);
        }

    }

    void DrawSevenBootWarning()
    {
        if (sevenBootAge <= SevenBootBlack) return;
        bool first = sevenBootPage == 0;
        Color accent = first ? NeonAmber : NeonCyan;
        NeonLabel(new Rect(170, 137, 940, 60), "警告", 44, accent);
        NeonLabel(new Rect(172, 203, 940, 32), "WARNING · READ BEFORE PLAY", 20, NeonMuted);
        NeonFill(new Rect(172, 255, 936, 2), accent);
        string heading = first ? "01 · 光敏性癲癇警告 / PHOTOSENSITIVITY" : "02 · 健康遊戲忠告 / HEALTH NOTICE";
        NeonLabel(new Rect(172, 283, 936, 46), heading, 26, accent);
        string body = first
            ? "本作品含有高頻閃爍與閃爍光影。\n光敏性癲癇及光敏性人群請謹慎觀看。"
            : "抵制不良遊戲，拒絕盜版遊戲。注意自我保護，謹防受騙上當。\n適度遊戲益腦，沉迷遊戲傷身。合理安排時間，享受健康生活。";
        NeonLabel(new Rect(172, 349, 940, 94), body, 24, NeonInk, TextAnchor.UpperLeft, wrap: true);
        string detail = first
            ? "This work contains strobing lights and rapid flashing visuals.\nPlease stop playing if you are photosensitive or have epilepsy."
            : "本公司積極履行《網絡遊戲行業防沉迷自律公約》。";
        NeonLabel(new Rect(172, 457, 940, 70), detail, 19, NeonMuted, TextAnchor.UpperLeft, wrap: true);
        NeonLabel(new Rect(172, 627, 940, 23), "NEON DISTRICT · BOOT SEQUENCE 00 / BUILD 0.1 · MINGYAO FILE SYSTEM", 13, NeonMuted);
        float opacity = Mathf.Clamp01(Mathf.Min(sevenBootAge - SevenBootBlack, SevenBootPageDuration - sevenBootAge) / SevenBootFade);
        if (opacity < 1) NeonFill(SevenTitleCanvas, new Color(0, 0, 0, 1 - opacity));
    }

    void DrawSevenFrontEndArtwork(float time, SevenTitleEntrance entrance, SevenFrontEndArt art)
    {
        bool mainMenu = art == SevenFrontEndArt.MainMenu;
        bool titleScreen = art == SevenFrontEndArt.Title;
        float flow = SevenTitleProgress(time, SevenTitleBackgroundEnd, SevenTitleIntroDuration);
        NeonTexture(SevenTitleCanvas, sevenTitleBackground, NeonOpacity(Color.white, entrance.background));
        foreach (var layer in sevenTitleArtwork.layer)
        {
            switch (layer.name)
            {
                case "pattern-a":
                    DrawSevenTitlePattern(layer, time, entrance.background, flow);
                    break;
                case "pattern-b":
                    DrawSevenTitlePattern(layer, time + 1.2f, entrance.background, flow);
                    break;
                case "flower-first":
                    if (titleScreen)
                        DrawSevenTitleFlower(layer, "title.flowers-right", "右上花朵", time, .43f, entrance.rightFlower,
                            new Vector2(300, -215), entrance.idle);
                    break;
                case "flower-second":
                case "city-flowers":
                    if (art != SevenFrontEndArt.Backdrop && mainMenu == (layer.name == "flower-second"))
                        DrawSevenTitleFlower(layer, mainMenu ? "main.flowers-left" : "title.flowers-left",
                            mainMenu ? "左下花朵" : "左下城市與花", time, 1.37f, entrance.leftFlower,
                            new Vector2(-320, 225), entrance.idle, mainMenu);
                    break;
                case "accent-front":
                    if (!mainMenu)
                        NeonFill(SevenTitleCanvas, new Color(0, 0, 0, 76f / 255 * entrance.background));
                    if (titleScreen)
                        NeonTexture(layer.box, layer.image, NeonOpacity(Color.white, entrance.background));
                    if (entrance.idle > 0) DrawSevenTitlePixels(time, entrance.idle);
                    break;
                case "logo":
                    if (titleScreen) DrawSevenTitleLogo(layer, time, entrance);
                    break;
                case "prompt":
                    if (titleScreen) DrawSevenTitlePrompt(layer.box, time, entrance.prompt, layer.image);
                    break;
                default:
                    NeonTexture(layer.box, layer.image, NeonOpacity(Color.white, entrance.background));
                    break;
            }
        }
    }

    void DrawSevenTitleLogo(SevenTitleLayer layer, float time, SevenTitleEntrance entrance)
    {
        Rect logo = NeonPlace("title.logo", "遊戲 Logo", layer.box);
        if (entrance.outline > 0)
            NeonTexture(logo, sevenTitleOutline, NeonOpacity(Color.white, entrance.outline));
        if (entrance.logo <= 0) return;

        if (entrance.logo >= 1)
        {
            float sweep = Mathf.Repeat(time / 4.1f, 1) * 1.85f - .62f;
            DrawSevenTitleMotion(logo, layer, new Vector4(3, time, entrance.idle, sweep));
        }
        else if (sevenTitleMotion != null)
            DrawSevenTitleMotion(logo, layer, new Vector4(4, time, 1, entrance.logo));
        else NeonTexture(logo, layer.image, NeonOpacity(Color.white, entrance.logo));
    }

    GUIStyle sevenTitlePromptStyle;

    void DrawSevenTitlePrompt(Rect box, float time, float progress, Texture2D fallback = null)
    {
        using var layout = NeonMoveGroup("title.prompt", "任意鍵提示", box);
        if (progress <= 0) return;
        float pulse = .74f + .26f * Mathf.Cos((time - SevenTitleIntroDuration) * Mathf.PI / 1.15f);
        Color tint = NeonOpacity(Color.white, progress * pulse);
        if (sevenTitlePromptFont == null && fallback != null)
        {
            NeonTexture(box, fallback, tint);
            return;
        }

        sevenTitlePromptStyle ??= new GUIStyle(NeonTextStyle(29, Color.white, TextAnchor.MiddleCenter))
        {
            font = sevenTitlePromptFont ?? sevenPixelFont ?? font
        };
        Color savedColor = GUI.color;
        GUI.color = savedColor * tint;
        NeonPaintLabel(box, SevenTitlePrompt, sevenTitlePromptStyle);
        GUI.color = savedColor;
    }

    void DrawSevenTitlePattern(SevenTitleLayer layer, float time, float opacity, float flow)
    {
        if (opacity < 1) NeonTexture(layer.box, layer.image, NeonOpacity(Color.white, opacity));
        else DrawSevenTitleMotion(layer.box, layer, new Vector4(1, time, flow, 0));
    }

    void DrawSevenTitleFlower(SevenTitleLayer layer, string id, string label, float time, float phase,
        float progress, Vector2 startingOffset, float idle, bool mainMenu = false)
    {
        Rect box = NeonPlace(id, label, layer.box);
        if (mainMenu) box.position += SevenMainFlowerParallax;
        if (progress < 1)
        {
            box.position += startingOffset * (1 - progress);
            DrawSevenTitleClipped(box, layer.image, progress);
            return;
        }

        float strength = mainMenu
            ? SevenMainFlowerBurst(SevenMainMusicAccentAge(SevenMainFlowerBeats))
            : layer.glitch.Strength(Time.realtimeSinceStartupAsDouble + phase, sevenFlowerRandom);
        DrawSevenTitleMotion(box, layer.image, new Vector4(2, time + phase, strength * idle, 0), clipToCanvas: mainMenu);
    }

    static Rect SevenTitleVisibleRect(Rect box) => Rect.MinMaxRect(
        Mathf.Max(box.xMin, SevenTitleCanvas.xMin), Mathf.Max(box.yMin, SevenTitleCanvas.yMin),
        Mathf.Min(box.xMax, SevenTitleCanvas.xMax), Mathf.Min(box.yMax, SevenTitleCanvas.yMax));

    static Rect SevenTitleVisibleUv(Rect box, Rect visible) =>
        new Rect((visible.xMin - box.xMin) / box.width, (box.yMax - visible.yMax) / box.height,
            visible.width / box.width, visible.height / box.height);

    void DrawSevenTitleClipped(Rect box, Texture2D texture, float opacity)
    {
        if (Event.current.type != EventType.Repaint || opacity <= 0 || texture == null) return;
        Rect visible = SevenTitleVisibleRect(box);
        if (visible.width <= 0 || visible.height <= 0) return;
        GUI.color = NeonOpacity(Color.white, opacity);
        GUI.DrawTextureWithTexCoords(NeonPaintRect(visible), texture, SevenTitleVisibleUv(box, visible), true);
        GUI.color = Color.white;
    }

    void DrawSevenTitleMotion(Rect rect, SevenTitleLayer layer, Vector4 motion) =>
        DrawSevenTitleMotion(rect, layer.image, motion, layer.mask);

    void DrawSevenTitleMotion(Rect rect, Texture2D image, Vector4 motion, Texture2D mask = null, bool clipToCanvas = false)
    {
        if (image == null) return;
        if (sevenTitleMotion == null || motion.z <= .001f)
        {
            if (clipToCanvas) DrawSevenTitleClipped(rect, image, 1);
            else NeonTexture(rect, image);
            return;
        }
        sevenTitleMotion.SetTexture(TitleImageId, image);
        if (mask != null) sevenTitleMotion.SetTexture(TitleShapeId, mask);
        sevenTitleMotion.SetVector(TitleMotionId, motion);
        if (clipToCanvas)
        {
            Rect visible = SevenTitleVisibleRect(rect);
            if (visible.width > 0 && visible.height > 0)
                Graphics.DrawTexture(NeonPaintRect(visible), image, SevenTitleVisibleUv(rect, visible), 0, 0, 0, 0, sevenTitleMotion);
        }
        else Graphics.DrawTexture(NeonPaintRect(rect), image, sevenTitleMotion);
    }

    void DrawSevenTitlePixels(float t, float strength)
    {
        for (int i = 0; i < 23; i++)
        {
            float life = Mathf.Repeat(t * (.38f + i % 3 * .053f) + i * .369f, 1);
            float opacity = Mathf.Sin(life * Mathf.PI) * (.23f + i % 5 * .09f) * strength;
            float x = 178 + (i * 193 % 911) + life * 59;
            float y = 341 + (i * 83 % 224) - life * 92;
            Color light = i % 3 == 0 ? NeonCyan : i % 3 == 1 ? NeonMagenta : new Color32(203, 149, 255, 255);
            float size = i % 4 == 0 ? 3 : 2;
            NeonFill(new Rect(Mathf.Round(x), Mathf.Round(y), size, size), NeonOpacity(light, opacity));
            if (i % 7 == 0)
                NeonFill(new Rect(x - 9, y + 3, 6, 1), NeonOpacity(light, opacity * .48f));
        }
    }

    void OnDestroy()
    {
        ReleaseSevenGlow();
        foreach (var room in sevenRooms)
        {
            if (room?.lampMaterial != null) Destroy(room.lampMaterial);
            if (room?.sceneryMaterial != null) Destroy(room.sceneryMaterial);
            if (room?.actorMaterial != null) Destroy(room.actorMaterial);
        }
        if (sevenDoorHinges != null) Destroy(sevenDoorHinges);
        if (sevenHeroHitFlashMaterial != null) Destroy(sevenHeroHitFlashMaterial);
        if (sevenTitleMotion != null) Destroy(sevenTitleMotion);
        if (sevenMainParticleAtlas != null) Destroy(sevenMainParticleAtlas);
        if (sevenGlitchFrame != null) Destroy(sevenGlitchFrame);
        if (sevenGlitchMaterial != null) Destroy(sevenGlitchMaterial);
        if (sevenSlashPixelSprite != null) Destroy(sevenSlashPixelSprite);
        ReleaseSevenParrySprites();
        ReleaseSevenHealSprites();
        ReleaseSevenEnemyHitSprites();
        ReleaseSevenDodgeLaunchSprites();
    }

#if UNITY_EDITOR
    public void ReleaseSevenTitlePreview()
    {
        if (sevenTitleMotion != null) DestroyImmediate(sevenTitleMotion);
    }
#endif
}
