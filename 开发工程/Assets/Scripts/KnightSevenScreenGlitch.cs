using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Video;

public partial class KnightLevel
{
    const float SevenGlitchSwap = .16f, SevenGlitchDuration = .34f;
    const float SevenNewGameBlackIn = 1.05f, SevenNewGameBlackOut = 1.10f;
    const float SevenOpeningSkipDuration = 1f;
    // Land after each dissolve or panel pan, with its dialogue in view.
    static readonly double[] OpeningShotTimes = { 8.48, 19.68, 22.72, 25.48, 29.12, 31.96, 34.96 };
    int nextOpeningShot;
    float openingSkipHeld;
    VideoPlayer openingMovie;
    bool openingFinished, openingRevealing;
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

    void PrepareSevenOpening()
    {
        nextOpeningShot = 0;
        var host = new GameObject("Opening movie");
        host.transform.SetParent(transform, false);
        #if !UNITY_WEBGL || UNITY_EDITOR
        var audio = host.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.volume = sevenMusicVolume;
        #endif
        openingMovie = host.AddComponent<VideoPlayer>();
        openingMovie.playOnAwake = false;
        openingMovie.source = VideoSource.Url;
        openingMovie.url = new System.Uri(System.IO.Path.Combine(Application.streamingAssetsPath, "opening.mp4")).AbsoluteUri;
        openingMovie.renderMode = VideoRenderMode.APIOnly;
        openingMovie.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        #if UNITY_WEBGL && !UNITY_EDITOR
        openingMovie.audioOutputMode = VideoAudioOutputMode.Direct;
        openingMovie.SetDirectAudioVolume(0, sevenMaster * sevenMusicVolume);
        #else
        openingMovie.audioOutputMode = VideoAudioOutputMode.AudioSource;
        openingMovie.SetTargetAudioSource(0, audio);
        #endif
        openingMovie.loopPointReached += OnSevenOpeningEnded;
        openingMovie.errorReceived += OnSevenOpeningError;
        openingMovie.Prepare();
    }

    void OnSevenOpeningEnded(VideoPlayer player) => openingFinished = true;

    void OnSevenOpeningError(VideoPlayer player, string reason)
    {
        Debug.LogWarning("Opening movie: " + reason);
        openingFinished = true;
    }

    void ReleaseSevenOpening()
    {
        if (openingMovie == null) return;
        openingMovie.loopPointReached -= OnSevenOpeningEnded;
        openingMovie.errorReceived -= OnSevenOpeningError;
        openingMovie.Stop();
        Destroy(openingMovie.gameObject);
        openingMovie = null;
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused) openingSkipHeld = 0;
    }

    bool StepSevenNewGameTransition(float dt, bool escapeHeld = false, bool nextShotPressed = false)
    {
        if (!SevenNewGameTransitionActive) return false;
        sevenNewGameTransitionAge += dt;
        if (openingRevealing)
        {
            if (sevenNewGameTransitionAge >= SevenNewGameBlackOut)
            {
                sevenNewGameTransitionAge = -1;
                ClearSevenInput();
            }
            return true;
        }
        if (sevenNewGameTransitionAge < SevenNewGameBlackIn) return true;
        float movieDt = Mathf.Min(dt, sevenNewGameTransitionAge - SevenNewGameBlackIn);
        openingSkipHeld = escapeHeld ? openingSkipHeld + movieDt : 0;
        if (nextShotPressed && !openingFinished && openingMovie.isPrepared && openingMovie.canSetTime)
        {
            // Keep the cursor ahead of outstanding seeks when F is tapped rapidly.
            while (nextOpeningShot < OpeningShotTimes.Length && OpeningShotTimes[nextOpeningShot] <= openingMovie.time)
                nextOpeningShot++;
            if (nextOpeningShot < OpeningShotTimes.Length) openingMovie.time = OpeningShotTimes[nextOpeningShot++];
            else openingFinished = true;
        }
        if (openingFinished || openingSkipHeld >= SevenOpeningSkipDuration)
        {
            ReleaseSevenOpening();
            openingRevealing = true;
            sevenNewGameTransitionAge = 0;
            BeginSeven(false);
        }
        else if (openingMovie.isPrepared && !openingMovie.isPlaying) openingMovie.Play();
        return true;
    }

    void DrawSevenNewGameTransition()
    {
        float opacity = openingRevealing ? 1 - Mathf.Clamp01(sevenNewGameTransitionAge / SevenNewGameBlackOut) :
            Mathf.Clamp01(sevenNewGameTransitionAge / SevenNewGameBlackIn);
        SevenShade(opacity);
        if (openingRevealing || sevenNewGameTransitionAge < SevenNewGameBlackIn) return;
        Matrix4x4 previous = GUI.matrix;
        GUI.matrix = Matrix4x4.identity;
        if (openingMovie != null && openingMovie.texture != null && openingMovie.frame >= 0)
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), openingMovie.texture, ScaleMode.ScaleToFit, false);

        // Keep the ring circular and anchor the prompt to the safe corner on ultrawide screens too.
        Rect safe = Screen.safeArea;
        float scale = Mathf.Min(safe.width / 1280f, safe.height / 720f);
        Vector2 corner = new Vector2(safe.xMax, Screen.height - safe.yMin);
        GUI.matrix = Matrix4x4.TRS(corner, Quaternion.identity, new Vector3(scale, scale, 1));
        Color before = GUI.color;
        GUI.color = new Color(.015f, .025f, .055f, .80f);
        GUI.DrawTexture(new Rect(-344, -62, 320, 40), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(-336, -62, 145, 40), "F  下一個鏡頭", NeonTextStyle(18, Color.white, TextAnchor.MiddleCenter));
        GUI.Label(new Rect(-196, -62, 129, 40), "長按 Esc 跳過", NeonTextStyle(18, Color.white, TextAnchor.MiddleRight));
        const int marks = 32;
        int filled = Mathf.FloorToInt(marks * Mathf.Clamp01(openingSkipHeld / SevenOpeningSkipDuration));
        for (int i = 0; i < marks; i++)
        {
            float angle = i * (2 * Mathf.PI / marks);
            float x = -45 + 11 * Mathf.Sin(angle), y = -42 - 11 * Mathf.Cos(angle);
            GUI.color = i < filled ? NeonCyan : new Color(.42f, .46f, .53f);
            GUI.DrawTexture(new Rect(Mathf.Round(x) - 1, Mathf.Round(y) - 1, 3, 3), Texture2D.whiteTexture);
        }
        GUI.color = before;
        GUI.matrix = previous;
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

    void DrawSevenScreenGlitch(float time, float swap, float end, bool swapped, bool useCapture = true)
    {
        if (Event.current.type != EventType.Repaint || time <= 0 || time >= end) return;
        float progress = swapped ? Mathf.InverseLerp(swap, end, time) : Mathf.InverseLerp(0, swap, time);
        float strength = Mathf.SmoothStep(0, 1, swapped ? 1 - progress : progress);
        bool sampleFrame = useCapture && !swapped && sevenGlitchCaptured;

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
