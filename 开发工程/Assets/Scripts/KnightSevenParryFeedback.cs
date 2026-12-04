using UnityEngine;

public partial class KnightLevel
{
    // The reference poses only start to separate again near the one-second mark.
    const float SevenParrySpeedUpStart = 59f / 60f, SevenParrySpeedUpEnd = 61f / 60f;
    const float SevenParryMinimumWorldRate = .01f, SevenParryFadeStart = .69f;
    const float SevenParryCameraReturnEnd = SevenParrySpeedUpEnd + 2f / 60f, SevenParryVisualDuration = 1.36f;
    const float SevenParryBurstFadeEnd = .32f, SevenParryBurstScale = 1.25f;
    Sprite[] sevenParryShieldSprites, sevenParryBurstSprites;
    float[] sevenParryShieldDurations, sevenParryBurstDurations;
    int sevenParryImpactDirection;
    float sevenParryFeedbackAge = -1;
    float sevenParrySpriteTime;

    bool SevenParryHoldsInput => sevenParryFeedbackAge >= 0 && sevenParryFeedbackAge < SevenParrySpeedUpStart;

    float SevenParryWorldRate => sevenParryFeedbackAge < 0 ? 1 :
        Mathf.SmoothStep(SevenParryMinimumWorldRate, 1,
            Mathf.InverseLerp(SevenParrySpeedUpStart, SevenParrySpeedUpEnd, sevenParryFeedbackAge));

    float SevenParryCameraPull
    {
        get
        {
            if (sevenParryFeedbackAge < 0) return 0;
            float age = sevenParryFeedbackAge + (sevenTesting || SevenPromptOpen ? 0 : accumulator);
            if (age < SevenParrySpeedUpEnd) return 1 - Mathf.Pow(1 - age / SevenParrySpeedUpEnd, 3);
            return Mathf.SmoothStep(1, 0, Mathf.InverseLerp(SevenParrySpeedUpEnd, SevenParryCameraReturnEnd, age));
        }
    }

    float SevenParryCameraKick => sevenParryFeedbackAge < 0 ? 0 :
        Mathf.Pow(1 - Mathf.Clamp01(sevenParryFeedbackAge / .22f), 2);

    void LoadSevenParryFeedback()
    {
        LoadPixelFxAtlas("AttackFx/blue-crescent-combo", CrescentPPU, out sevenCrescentSprites, out sevenCrescentDurations);
        LoadPixelFxAtlas("ParryFx/divine-shield-c98761e0", 25,
            out sevenParryShieldSprites, out sevenParryShieldDurations);
        LoadPixelFxAtlas("ParryFx/pixel-glitch-burst-v2", 31f / SevenParryBurstScale,
            out sevenParryBurstSprites, out sevenParryBurstDurations);
    }

    void PlaySevenParryFeedback()
    {
        sevenParryImpactDirection = face;
        sevenParryFeedbackAge = 0;
        sevenParrySpriteTime = 0;
        Play("Block");
    }

    void TickSevenParryFeedback(float dt, float worldDt)
    {
        if (sevenParryFeedbackAge < 0) return;
        sevenParryFeedbackAge += dt;
        sevenParrySpriteTime += worldDt;
        if (sevenParryFeedbackAge >= SevenParryVisualDuration && sevenParrySpriteTime >= SevenParryBurstFadeEnd)
            sevenParryFeedbackAge = -1;
    }

    Sprite SevenParryShieldFrame() =>
        PixelFxFrameAt(sevenParryShieldSprites, sevenParryShieldDurations, sevenParrySpriteTime * 1.8f);

    // Start on the expanded impact frame, then let the fragments advance at gameplay speed.
    Sprite SevenParryBurstFrame() =>
        PixelFxFrameAt(sevenParryBurstSprites, sevenParryBurstDurations, .16f + sevenParrySpriteTime * 1.4f);

    void DrawSevenParryFeedback()
    {
        float age = sevenParryFeedbackAge;
        if (age < 0 || Event.current.type != EventType.Repaint) return;
        float release = Mathf.InverseLerp(SevenParryFadeStart, SevenParrySpeedUpEnd, age);
        float lightTail = 1 - Mathf.InverseLerp(SevenParrySpeedUpEnd, SevenParryVisualDuration, age);
        float dim = Mathf.Lerp(.36f, 1, (1 - release) * (1 - release)) * lightTail;
        if (dim > 0) SevenShade(.34f * dim);

        // Align the painted centers of both atlases at the shield's original height.
        Vector2 point = SevenParryCanvasPoint(hero.transform.position + Vector3.up * 1.02f);
        float shieldFade = Mathf.InverseLerp(.022f, .17f, sevenParrySpriteTime);
        float shieldOpacity = .78f * (1 - Mathf.SmoothStep(0, 1, shieldFade));
        if (shieldOpacity > 0)
            DrawSevenParrySprite(SevenParryShieldFrame(), point, new Vector2(44.5f, 45f), shieldOpacity);

        float burstOpacity = 1 - Mathf.InverseLerp(.12f, SevenParryBurstFadeEnd, sevenParrySpriteTime);
        DrawSevenParrySprite(SevenParryBurstFrame(), point, new Vector2(80f, 63.5f), burstOpacity);
        float flash = 1 - Mathf.Clamp01(age / .08f);
        if (flash <= 0) return;
        Color core = NeonOpacity(new Color32(255, 245, 202, 255), flash);
        float width = Mathf.Lerp(34, 108, flash) * SevenParryBurstScale;
        float height = Mathf.Lerp(16, 42, flash) * SevenParryBurstScale;
        NeonFill(new Rect(point.x - width * .5f, point.y - 1, width, 2), core);
        NeonFill(new Rect(point.x - 1, point.y - height * .5f, 2, height), core);
    }

    Vector2 SevenParryCanvasPoint(Vector3 world)
    {
        var view = cam.WorldToViewportPoint(world);
        return new Vector2(view.x * NeonUiLayout.CanvasWidth, (1 - view.y) * NeonUiLayout.CanvasHeight);
    }

    void DrawSevenParrySprite(Sprite sprite, Vector2 point, Vector2 atlasCenter, float opacity)
    {
        if (sprite == null || opacity <= 0) return;
        float worldHeight = 2 * cam.orthographicSize * sprite.pixelsPerUnit;
        var pixelScale = new Vector2(NeonUiLayout.CanvasWidth / (worldHeight * cam.aspect),
            NeonUiLayout.CanvasHeight / worldHeight);
        var rect = new Rect(point - Vector2.Scale(atlasCenter, pixelScale), Vector2.Scale(sprite.rect.size, pixelScale));
        Texture2D texture = sprite.texture;
        var uv = new Rect(sprite.rect.x / texture.width, sprite.rect.y / texture.height,
            sprite.rect.width / texture.width, sprite.rect.height / texture.height);
        Color previous = GUI.color;
        GUI.color = NeonOpacity(Color.white, opacity);
        GUI.DrawTextureWithTexCoords(NeonPaintRect(rect), texture, uv);
        GUI.color = previous;
    }

    void ReleaseSevenParrySprites()
    {
        if (sevenCrescentSprites != null)
            foreach (var sprite in sevenCrescentSprites) Destroy(sprite);
        if (sevenParryShieldSprites != null)
            foreach (var sprite in sevenParryShieldSprites) Destroy(sprite);
        if (sevenParryBurstSprites != null)
            foreach (var sprite in sevenParryBurstSprites) Destroy(sprite);
    }
}
