using System;
using UnityEngine;

public partial class KnightLevel
{
    enum SevenScreen { Play, Main, Pause, Controls, Inventory, Item, Evidence, Read, Settings, Save, Load, Confirm, Results, Title }
    enum SevenTone { Select, Accept, Hit, Heal }
    enum SevenNotice { Info, Warning, Saved, Recovery, Parry, Evade }
    const KeyCode SevenPadJump = KeyCode.JoystickButton0, SevenPadDodge = KeyCode.JoystickButton1,
        SevenPadAttack = KeyCode.JoystickButton2, SevenPadParry = KeyCode.JoystickButton3,
        SevenPadCrouch = KeyCode.JoystickButton4, SevenPadInteract = KeyCode.JoystickButton5,
        SevenPadBag = KeyCode.JoystickButton6, SevenPadPause = KeyCode.JoystickButton7,
        SevenPadGel = KeyCode.JoystickButton9;

    SevenScreen sevenScreen = SevenScreen.Main, sevenSettingsSource, sevenInventorySource, sevenEvidenceSource,
        sevenSlotsSource, sevenConfirmSource;
    Action sevenConfirm;
    bool sevenConfirmOverMain;
    string sevenConfirmTitle, sevenConfirmBody, sevenConfirmButton, sevenPanelStatus;
    bool sevenIsolatedData, sevenDeathArmed, sevenUsePressed, sevenSubtitles = true, sevenControllerCues, sevenCompletionWriteFailed, sevenFullscreen;
    int sevenItem, sevenReadPage, sevenResolution;
    SevenSnapshot[] sevenSlotRows = new SevenSnapshot[SevenSlotCount];
    bool[] sevenCorruptRows = new bool[SevenSlotCount];
    float sevenMaster = .8f, sevenSfxVolume = .75f, sevenMusicVolume = .55f;
    Font sevenPixelFont, sevenNumberFont;
    AudioSource sevenSfx, sevenMusic;
    AudioClip[] sevenTones = new AudioClip[4];
    int sevenUiFocus, sevenUiActiveRows, sevenUiNextRow, sevenUiAdjustment, sevenUiSubmit = -1, sevenMousePressed = -1;
    SevenNotice sevenNotice;
    float sevenPadNav, sevenPadHorizontal;
    (float master, float sfx, float music, bool fullscreen, bool subtitles, bool controller, int resolution) sevenSettingsBefore;

    bool SevenBagScreen => sevenScreen == SevenScreen.Inventory || sevenScreen == SevenScreen.Item ||
        sevenScreen == SevenScreen.Evidence && sevenEvidenceSource != SevenScreen.Results ||
        sevenScreen == SevenScreen.Read && sevenEvidenceSource != SevenScreen.Results;

    void StartSevenInterface()
    {
        if (sevenIsolatedData)
            sevenTestSaveFolder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "neon-district-" + Guid.NewGuid().ToString("N"));
        neonUiLayout = Resources.Load<NeonUiLayout>(NeonUiLayout.ResourcePath);
        sevenPixelFont = Resources.Load<Font>("NeonUI/FusionPixel");
        sevenNumberFont = Resources.Load<Font>("NeonUI/VT323");
        LoadSevenExampleSkin();
        if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        sevenSfx = gameObject.AddComponent<AudioSource>();
        sevenMusic = gameObject.AddComponent<AudioSource>();
        sevenMusic.clip = Resources.Load<AudioClip>("NeonUI/UndergroundNeon");
        sevenMusic.loop = true;
        sevenMusic.playOnAwake = sevenSfx.playOnAwake = false;
        sevenTones[0] = CreateSevenTone("UI focus", 480, 640, .055f);
        sevenTones[1] = CreateSevenTone("UI accept", 490, 880, .10f);
        sevenTones[2] = CreateSevenTone("Combat impact", 170, 65, .10f);
        sevenTones[3] = CreateSevenTone("Gel recovery", 390, 790, .16f);
        if (!sevenIsolatedData)
        {
            sevenMaster = Mathf.Clamp01(PlayerPrefs.GetFloat("NeonUI.Master", .8f));
            sevenSfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("NeonUI.SFX", .75f));
            sevenMusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("NeonUI.Music", .55f));
            sevenSubtitles = PlayerPrefs.GetInt("NeonUI.Subtitles", 1) == 1;
            sevenControllerCues = PlayerPrefs.GetInt("NeonUI.Controller", 0) == 1;
            sevenResolution = Mathf.Clamp(PlayerPrefs.GetInt("NeonUI.Resolution", 0), 0, 1);
            sevenFullscreen = PlayerPrefs.GetInt("NeonUI.Fullscreen", Screen.fullScreen ? 1 : 0) == 1;
            if (PlayerPrefs.HasKey("NeonUI.Fullscreen")) ApplySevenDisplay(sevenFullscreen);
        }
        ApplySevenAudio();
        StartSevenTitle();
    }

    static AudioClip CreateSevenTone(string name, float start, float end, float length)
    {
        const int rate = 22050;
        var samples = new float[Mathf.RoundToInt(length * rate)];
        float phase = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / samples.Length;
            phase += Mathf.Lerp(start, end, t) / rate;
            float volume = Mathf.Min(1, i / 48f) * (1 - t) * (1 - t);
            samples[i] = Mathf.Sin(phase * Mathf.PI * 2) * volume * .24f;
        }
        var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    void SevenSound(SevenTone tone)
    {
        if (!sevenTesting && sevenSfx != null) sevenSfx.PlayOneShot(sevenTones[(int)tone]);
    }

    void ApplySevenAudio()
    {
        if (sevenTesting) return;
        AudioListener.volume = sevenMaster;
        sevenSfx.volume = sevenSfxVolume;
        sevenMusic.volume = sevenMusicVolume;
    }

    void UpdateSevenMusic()
    {
        if (sevenTesting || sevenMusic == null || sevenMusic.clip == null) return;
        bool play = started && sevenStage == 7 && bossEngaged && hp > 0 && !SevenClear();
        if (!play) { if (sevenMusic.isPlaying) sevenMusic.Stop(); return; }
        if (!sevenMusic.isPlaying) sevenMusic.Play();
    }

    void ApplySevenDisplay(bool fullscreen)
    {
        if (sevenTesting) return;
        int width = sevenResolution == 0 ? 1280 : 1920;
        Screen.SetResolution(width, width * 9 / 16, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
    }

    void SaveSevenSettings()
    {
        if (sevenIsolatedData) return;
        PlayerPrefs.SetFloat("NeonUI.Master", sevenMaster);
        PlayerPrefs.SetFloat("NeonUI.SFX", sevenSfxVolume);
        PlayerPrefs.SetFloat("NeonUI.Music", sevenMusicVolume);
        PlayerPrefs.SetInt("NeonUI.Subtitles", sevenSubtitles ? 1 : 0);
        PlayerPrefs.SetInt("NeonUI.Controller", sevenControllerCues ? 1 : 0);
        PlayerPrefs.SetInt("NeonUI.Resolution", sevenResolution);
        PlayerPrefs.SetInt("NeonUI.Fullscreen", sevenFullscreen ? 1 : 0);
        PlayerPrefs.Save();
    }

    void OnApplicationQuit()
    {
        if (!sevenIsolatedData || sevenTestSaveFolder == null) return;
        try
        {
            if (System.IO.Directory.Exists(sevenTestSaveFolder))
                System.IO.Directory.Delete(sevenTestSaveFolder, true);
        }
        catch (System.IO.IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    void ClearSevenInput()
    {
        inputMove = 0;
        jumpPressed = rollPressed = attackPressed = interactPressed =
            sevenParryPressed = sevenDoorEnterPressed = sevenUsePressed = false;
        jumpHeld = sevenCrouchHeld = false;
        sevenSlashInputs.Clear();
    }

    void SetSevenScreen(SevenScreen next)
    {
        bool mainModal = sevenConfirmOverMain &&
            (sevenScreen == SevenScreen.Main && next == SevenScreen.Confirm ||
             sevenScreen == SevenScreen.Confirm && next == SevenScreen.Main);
        if (!mainModal && next != sevenScreen && !sevenTesting && !SevenScreenGlitchActive &&
            SevenUsesOpeningBackdrop(sevenScreen) && SevenUsesOpeningBackdrop(next))
        {
            BeginSevenScreenGlitch(() => SetSevenScreen(next));
            return;
        }
        if (!mainModal && (next == SevenScreen.Main || sevenScreen == SevenScreen.Main)) ResetSevenMainMotion();
        sevenScreen = next;
        paused = started && next != SevenScreen.Play;
        sevenUiFocus = 0;
        sevenUiActiveRows = 0;
        sevenUiSubmit = -1;
        sevenMousePressed = -1;
        sevenUiAdjustment = 0;
        sevenPanelStatus = "";
        ClearSevenInput();
        if (next == SevenScreen.Main || next == SevenScreen.Save || next == SevenScreen.Load) RefreshSevenSlots();
        if (next == SevenScreen.Main && HasSevenSave()) sevenUiFocus = 1;
    }

    bool HasSevenSave()
    {
        foreach (var slot in sevenSlotRows)
            if (slot != null) return true;
        return false;
    }

    void RefreshSevenSlots()
    {
        for (int i = 0; i < SevenSlotCount; i++) sevenSlotRows[i] = ReadSevenSlot(i, out sevenCorruptRows[i]);
    }

    void OpenSevenInventory(SevenScreen source)
    {
        sevenInventorySource = source;
        SetSevenScreen(SevenScreen.Inventory);
    }

    void OpenSevenEvidence(SevenScreen source)
    {
        sevenEvidenceSource = source;
        SetSevenScreen(SevenScreen.Evidence);
    }

    void OpenSevenSettings()
    {
        sevenSettingsSource = sevenScreen;
        sevenSettingsBefore = (sevenMaster, sevenSfxVolume, sevenMusicVolume, sevenFullscreen,
            sevenSubtitles, sevenControllerCues, sevenResolution);
        sevenSettingsDrop = 0;
        SetSevenScreen(SevenScreen.Settings);
    }

    void CancelSevenSettings()
    {
        bool changedDisplay = sevenFullscreen != sevenSettingsBefore.fullscreen || sevenResolution != sevenSettingsBefore.resolution;
        (sevenMaster, sevenSfxVolume, sevenMusicVolume, sevenFullscreen, sevenSubtitles, sevenControllerCues, sevenResolution) = sevenSettingsBefore;
        ApplySevenAudio();
        if (changedDisplay) ApplySevenDisplay(sevenFullscreen);
        SetSevenScreen(sevenSettingsSource);
    }

    void OpenSevenSlots(bool storing)
    {
        sevenSlotsSource = sevenScreen;
        if (storing && !CanSaveSevenManually())
        {
            sevenPanelStatus = "請先離開戰鬥，在安全地面存檔。";
            return;
        }
        SetSevenScreen(storing ? SevenScreen.Save : SevenScreen.Load);
    }

    void ConfirmSeven(string title, string body, string button, Action accept, bool overMain = false)
    {
        sevenConfirmSource = sevenScreen;
        sevenConfirmOverMain = overMain;
        sevenConfirmTitle = title;
        sevenConfirmBody = body;
        sevenConfirmButton = button;
        sevenConfirm = accept;
        SetSevenScreen(SevenScreen.Confirm);
    }

    void RequestSevenRestart()
    {
        ConfirmSeven("重新開始本段？", "本輪進度和自動存檔會重新開始。", "重新開始", () => BeginSeven(false),
            overMain: sevenScreen == SevenScreen.Main);
    }

    void RequestSevenMain()
    {
        ConfirmSeven("返回主選單？", "離開後，未存進度會遺失。", "返回主選單", () =>
        {
            started = false;
            sevenCutTime = 0;
            OpenSevenRoom(1);
            SetSevenScreen(SevenScreen.Main);
        });
    }

    void SelectSevenSave(int slot)
    {
        if (sevenSlotRows[slot] != null || sevenCorruptRows[slot])
        {
            string old = sevenSlotRows[slot] == null ? "這個槽位已有無法讀取的資料。" : SlotSevenDetails(sevenSlotRows[slot]);
            ConfirmSeven("覆寫手動存檔？", old, "覆寫", () => PerformSevenSave(slot));
        }
        else PerformSevenSave(slot);
    }

    void PerformSevenSave(int slot)
    {
        if (SaveSevenManually(slot))
        {
            SetSevenScreen(SevenScreen.Pause);
            sevenPanelStatus = $"已存檔 · 手動槽 {slot:00}";
        }
        else
        {
            SetSevenScreen(SevenScreen.Save);
            sevenPanelStatus = "儲存失敗。可再選此槽重試，或按 Esc 返回。";
        }
    }

    void SelectSevenLoad(int slot)
    {
        if (ReadSevenSlot(slot, out bool unreadable) == null)
        {
            sevenPanelStatus = unreadable ? "無法讀取這個槽位。" : "這個槽位尚無資料。";
            return;
        }
        if (started && sevenDirty)
            ConfirmSeven("讀取存檔？", "讀取後會取代本輪未保存的進度。", "讀取", () => PerformSevenLoad(slot));
        else PerformSevenLoad(slot);
    }

    void PerformSevenLoad(int slot)
    {
        var snapshot = ReadSevenSlot(slot, out _);
        if (snapshot == null || snapshot.checkpoint >= SevenCheckpoint.Underground &&
            snapshot.checkpoint < SevenCheckpoint.Complete && !sevenLowerReady)
        {
            SetSevenScreen(SevenScreen.Load);
            sevenPanelStatus = "讀檔失敗。請稍後重試或選擇其他槽位。";
            return;
        }
        LoadSevenSnapshot(snapshot, true);
    }

    void BackSevenScreen()
    {
        switch (sevenScreen)
        {
            case SevenScreen.Pause: SetSevenScreen(SevenScreen.Play); break;
            case SevenScreen.Controls: SetSevenScreen(SevenScreen.Pause); break;
            case SevenScreen.Inventory: SetSevenScreen(sevenInventorySource); break;
            case SevenScreen.Item: SetSevenScreen(SevenScreen.Inventory); break;
            case SevenScreen.Evidence: SetSevenScreen(sevenEvidenceSource); break;
            case SevenScreen.Read: SetSevenScreen(SevenScreen.Evidence); break;
            case SevenScreen.Settings: SaveSevenSettings(); SetSevenScreen(sevenSettingsSource); break;
            case SevenScreen.Save:
            case SevenScreen.Load: SetSevenScreen(sevenSlotsSource); break;
            case SevenScreen.Confirm: sevenConfirm = null; SetSevenScreen(sevenConfirmSource); break;
            case SevenScreen.Results:
                if (sevenCompletionWriteFailed) RequestSevenMain();
                else SetSevenScreen(SevenScreen.Play);
                break;
        }
    }

    bool StepSevenMenuInput()
    {
        float dt = Time.unscaledDeltaTime;
        if (sevenScreen == SevenScreen.Title)
        {
            StepSevenTitle(dt, Input.anyKeyDown || SevenNewPadButton());
            return true;
        }
        if (SevenUsesOpeningBackdrop(sevenScreen)) sevenTitleAge += dt;
        if (sevenScreen == SevenScreen.Main)
        {
            Vector2 pointer = Input.mousePosition;
            pointer = new Vector2(pointer.x * NeonUiLayout.CanvasWidth / Screen.width,
                (Screen.height - pointer.y) * NeonUiLayout.CanvasHeight / Screen.height);
            StepSevenMainMotion(dt, pointer, Application.isFocused);
        }
        else if (sevenScreen == SevenScreen.Confirm && sevenConfirmOverMain)
            StepSevenMainMotion(dt, default, false);
        bool back = Input.GetKeyDown(KeyCode.Escape);
        bool menu = back || Input.GetKeyDown(SevenPadPause);
        bool bag = Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(SevenPadBag);
        if (sevenCutTime > 0) return true;
        if (sevenScreen == SevenScreen.Play)
        {
            if (menu) { SetSevenScreen(SevenScreen.Pause); return true; }
            if (bag) { OpenSevenInventory(SevenScreen.Play); return true; }
            return false;
        }
        if (bag && SevenBagScreen) { SetSevenScreen(sevenInventorySource); return true; }
        if (back || Input.GetKeyDown(SevenPadDodge))
        {
            if (sevenScreen == SevenScreen.Settings && sevenSettingsDrop != 0) CloseSevenPicker();
            else BackSevenScreen();
            return true;
        }
        if (sevenScreen == SevenScreen.Main && Input.GetKeyDown(KeyCode.C)) { BeginSeven(true); return true; }
        if (sevenScreen == SevenScreen.Read && (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(SevenPadInteract)))
        { NextSevenEvidencePage(); return true; }

        float axis = Input.GetAxisRaw("Vertical");
        int direction = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || axis > .65f && sevenPadNav <= .65f ? -1 :
            Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) || axis < -.65f && sevenPadNav >= -.65f ? 1 : 0;
        sevenPadNav = axis;
        if (sevenScreen == SevenScreen.Settings)
        {
            float horizontal = Input.GetAxisRaw("Horizontal");
            if (Input.GetKeyDown(KeyCode.LeftArrow) || horizontal < -.65f && sevenPadHorizontal >= -.65f) sevenUiAdjustment = -1;
            if (Input.GetKeyDown(KeyCode.RightArrow) || horizontal > .65f && sevenPadHorizontal <= .65f) sevenUiAdjustment = 1;
            sevenPadHorizontal = horizontal;
        }
        if (direction != 0 && sevenUiActiveRows > 0)
        {
            if (sevenScreen == SevenScreen.Settings && sevenSettingsDrop != 0)
            {
                int choices = sevenSettingsDrop == 2 ? 1 : 2;
                sevenUiFocus = 10 + (Mathf.Clamp(sevenUiFocus - 10, 0, choices - 1) + direction + choices) % choices;
            }
            else sevenUiFocus = (sevenUiFocus + direction + sevenUiActiveRows) % sevenUiActiveRows;
            if (sevenScreen == SevenScreen.Main)
            {
                sevenMainKeyboardFocus = true;
                sevenMainHoveredRow = -1;
            }
            SevenSound(SevenTone.Select);
        }
        if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(SevenPadJump)) && sevenUiActiveRows > 0)
            sevenUiSubmit = sevenUiFocus;
        return true;
    }

    static bool SevenNewPadButton()
    {
        for (int button = 0; button < 20; button++)
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.JoystickButton0 + button))) return true;
        return false;
    }

    static bool SevenAnyPadButton()
    {
        for (int button = 0; button < 20; button++)
            if (Input.GetKey((KeyCode)((int)KeyCode.JoystickButton0 + button))) return true;
        return false;
    }

    void NextSevenEvidencePage()
    {
        if (sevenReadPage + 1 < SevenEvidencePages[sevenItem].Length) sevenReadPage++;
        else SetSevenScreen(SevenScreen.Evidence);
    }

    void TrackSevenLesson(bool jump, bool dodge)
    {
        if (sevenStage == 1)
        {
            if (Mathf.Abs(x - previousX) > .01f) sevenLessons |= 1;
            if (sevenLow && SevenUnderTunnel(SevenCurrent)) sevenLessons |= 2;
        }
        if (sevenStage == 2)
        {
            if (jump && !grounded && vy > 0) sevenLessons |= 4;
            if (dodge && roll >= 0) sevenLessons |= sevenSlide ? 16 : 8;
        }
    }
}
