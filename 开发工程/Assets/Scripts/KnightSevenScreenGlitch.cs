using System;
using System.Collections;
using UnityEngine;

public partial class KnightLevel
{
    const float SevenGlitchSwap = .16f, SevenGlitchDuration = .34f;
    const float SevenNewGameBlackIn = 1.05f, SevenNewGameTextIn = .50f;
    const float SevenNewGameTextHold = .95f, SevenNewGameTextOut = .55f, SevenNewGameBlackOut = 1.10f;
    const float SevenNewGameTextFade = SevenNewGameBlackIn + SevenNewGameTextIn + SevenNewGameTextHold;
    const float SevenNewGameReveal = SevenNewGameTextFade + SevenNewGameTextOut;
    const float SevenNewGameTransitionDuration = SevenNewGameReveal + SevenNewGameBlackOut;
    static readonly int SevenGlitchId = Shader.PropertyToID("_Glitch");
    RenderTexture sevenGlitchFrame;
    Material sevenGlitchMaterial;
    bool sevenGlitchMaterialLoaded, sevenGlitchCaptured;
    float sevenGlitchAge = -1;
    float sevenNewGameTransitionAge = -1;
    Action sevenGlitchSwitch;

    bool SevenScreenGlitchActive => sevenGlitchAge >= 0;
    bool SevenNewGameTransitionActive => sevenNewGameTransitionAge >= 0;
    bool SevenGlitchesIntoPlay => !sevenTesting && !SevenScreenGlitchActive &&
        (SevenUsesOpeningBackdrop(sevenScreen) || sevenScreen is SevenScreen.Load or SevenScreen.Confirm);

    bool StepSevenNewGameTransition(float dt)
    {
        if (!SevenNewGameTransitionActive) return false;
        float previous = sevenNewGameTransitionAge;
        sevenNewGameTransitionAge += dt;
        if (previous < SevenNewGameReveal && sevenNewGameTransitionAge >= SevenNewGameReveal)
            BeginSeven(false);
        if (sevenNewGameTransitionAge >= SevenNewGameTransitionDuration)
        {
            sevenNewGameTransitionAge = -1;
            ClearSevenInput();
        }
        return true;
    }

    static (float black, float text) SevenNewGameTransitionOpacity(float age)
    {
        float black = SevenTitleProgress(age, 0, SevenNewGameBlackIn) *
            (1 - SevenTitleProgress(age, SevenNewGameReveal, SevenNewGameTransitionDuration));
        float text = SevenTitleProgress(age, SevenNewGameBlackIn, SevenNewGameBlackIn + SevenNewGameTextIn) *
            (1 - SevenTitleProgress(age, SevenNewGameTextFade, SevenNewGameReveal));
        return (black, text);
    }

    void DrawSevenNewGameTransition()
    {
        var (black, text) = SevenNewGameTransitionOpacity(sevenNewGameTransitionAge);
        SevenShade(black);
        if (text <= 0) return;
        using var display = new NeonLayoutScope(this, null, SevenFrontEndFit());
        DrawSevenMainLabel(SevenTitleCanvas, "假裝這裡有開場動畫...", 32, text, TextAnchor.MiddleCenter);
    }

    void BeginSevenScreenGlitch(Action change)
    {
        if (SevenScreenGlitchActive) return;
        ClearSevenInput();
        sevenUiSubmit = -1;
        sevenGlitchSwitch = change;
        sevenGlitchAge = 0;
        QueueSevenGlitchCapture();
    }

    bool StepSevenScreenGlitch(float dt)
    {
        if (!SevenScreenGlitchActive) return false;
        float previous = sevenGlitchAge;
        sevenGlitchAge += dt;
        if (previous < SevenGlitchSwap && sevenGlitchAge >= SevenGlitchSwap)
        {
            sevenGlitchAge = SevenGlitchSwap;
            Action change = sevenGlitchSwitch;
            sevenGlitchSwitch = null;
            change?.Invoke();
        }
        else if (sevenGlitchAge >= SevenGlitchDuration)
        {
            sevenGlitchAge = -1;
            sevenGlitchCaptured = false;
        }
        return true;
    }

    void QueueSevenGlitchCapture()
    {
        sevenGlitchCaptured = false;
        if (!sevenTesting) StartCoroutine(CaptureSevenGlitchFrame());
    }

    IEnumerator CaptureSevenGlitchFrame()
    {
        yield return new WaitForEndOfFrame();
        if (!SevenScreenGlitchActive && sevenCutTime <= 0) yield break;
        int width = Screen.width, height = Screen.height;
        if (sevenGlitchFrame == null || sevenGlitchFrame.width != width || sevenGlitchFrame.height != height)
        {
            if (sevenGlitchFrame != null) Destroy(sevenGlitchFrame);
            sevenGlitchFrame = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
            {
                name = "Screen transition frame", hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp
            };
            sevenGlitchFrame.Create();
        }
        ScreenCapture.CaptureScreenshotIntoRenderTexture(sevenGlitchFrame);
        sevenGlitchCaptured = true;
    }

    void DrawSevenScreenGlitch(float time, float swap, float end, bool swapped)
    {
        if (Event.current.type != EventType.Repaint || time <= 0 || time >= end) return;
        float progress = swapped ? Mathf.InverseLerp(swap, end, time) : Mathf.InverseLerp(0, swap, time);
        float strength = Mathf.SmoothStep(0, 1, swapped ? 1 - progress : progress);
        bool sampleFrame = !swapped && sevenGlitchCaptured;

        if (!sevenGlitchMaterialLoaded)
        {
            sevenGlitchMaterialLoaded = true;
            var shader = Resources.Load<Shader>(SevenTitleResources + "ScreenGlitch");
            if (shader != null && shader.isSupported)
                sevenGlitchMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }
        if (sevenGlitchMaterial == null)
        {
            SevenShade(strength);
            return;
        }
        Texture source = sampleFrame ? sevenGlitchFrame : Texture2D.whiteTexture;
        sevenGlitchMaterial.SetTexture(TitleImageId, source);
        sevenGlitchMaterial.SetVector(SevenGlitchId, new Vector4(strength, time, sampleFrame ? 1 : 0, 0));
        Graphics.DrawTexture(NeonPaintRect(SevenTitleCanvas), source, sevenGlitchMaterial);
    }
}
