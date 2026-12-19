using System;
using UnityEngine;

public partial class KnightLevel
{
    static readonly Rect NeonMenuBox = new Rect(349, 77, 582, 558);
    static readonly string[] SevenEvidenceCategories = { "歷史檔案", "現場影像", "活性樣本" };
    static readonly string[] SevenEvidenceTitles = { "蘇岑的實驗紀錄", "何晉的救援影像", "R-07 活性樣本" };
    const string SevenArchiveSource = "舊處理站 · 實驗紀錄匣   /   R-07";
    const string SevenArchiveSubtitle = "實驗記錄員　蘇岑　／　投影受損";
    static readonly string[][] SevenEvidencePages =
    {
        BuildRecorderEvidence(),
        new[] { "救援現場記錄\n\n何晉在救援時保存現場影像。戰後的活動跡象與離線紀錄所載的最後一次檢測結果不同。" },
        new[] { "回收組織樣本\n\n何晉保存了這份回收組織。樣本仍可觀察到活性，不能用舊紀錄中的一次無輸出結果推定它已失活。" }
    };
    int sevenSettingsDrop;
    float sevenSfxPreviewAt;
    Rect sevenSettingsPopup;
    bool sevenDrawSettingsPopup;

    static Rect NeonPanelBounds(SevenScreen screen) => screen switch
    {
        SevenScreen.Main => SevenTitleCanvas,
        SevenScreen.Pause => new Rect(318, 66, 644, 588),
        SevenScreen.Settings => new Rect(360, 108, 560, 504),
        SevenScreen.Confirm => new Rect(354, 241, 572, 238),
        _ => NeonMenuBox
    };

    bool SevenUsesOpeningBackdrop(SevenScreen screen) => screen switch
    {
        SevenScreen.Load => sevenSlotsSource != SevenScreen.Pause,
        SevenScreen.Settings => sevenSettingsSource != SevenScreen.Pause,
        SevenScreen.Confirm => sevenConfirmSource != SevenScreen.Pause &&
            (sevenConfirmSource != SevenScreen.Load || sevenSlotsSource != SevenScreen.Pause),
        _ => screen == SevenScreen.Main
    };

    void DrawSevenMenu(float? previewTime = null)
    {
        SevenScreen drawn = sevenScreen;
        sevenUiNextRow = 0;
        sevenUiHoverCandidate = -1;
        bool mainMenu = drawn == SevenScreen.Main;
        bool mainModal = drawn == SevenScreen.Confirm && sevenConfirmOverMain;
        if (mainModal)
        {
            if (Event.current.type == EventType.Repaint)
            {
                DrawSevenMenuBackdrop(previewTime ?? sevenTitleAge, true);
                using (new NeonLayoutScope(this, null, SevenFrontEndFit()))
                using (NeonMoveGroup("screen.Main", "整個面板", NeonPanelBounds(SevenScreen.Main)))
                    DrawSevenMain(previewTime ?? sevenMainAge, interactive: false);
                SevenShade(.34f);
            }
        }
        else if (SevenUsesOpeningBackdrop(drawn))
            DrawSevenMenuBackdrop(previewTime ?? sevenTitleAge, mainMenu);
        else SevenShade(.82f);

        using var display = new NeonLayoutScope(this, null, SevenFrontEndFit());
        using (NeonMoveGroup("screen." + drawn, "整個面板", NeonPanelBounds(drawn)))
        {
            switch (drawn)
            {
                case SevenScreen.Main: DrawSevenMain(previewTime ?? sevenMainAge); break;
                case SevenScreen.Pause: DrawSevenPause(); break;
                case SevenScreen.Controls: DrawSevenControls(); break;
                case SevenScreen.Inventory: DrawSevenInventory(); break;
                case SevenScreen.Item: DrawSevenItem(); break;
                case SevenScreen.Evidence: DrawSevenEvidence(); break;
                case SevenScreen.Read: DrawSevenEvidenceReader(); break;
                case SevenScreen.Settings: DrawSevenSettings(); break;
                case SevenScreen.Save:
                case SevenScreen.Load: DrawSevenSlots(drawn == SevenScreen.Save); break;
                case SevenScreen.Confirm: DrawSevenConfirmation(); break;
                case SevenScreen.Results: DrawSevenResults(); break;
            }
        }
        if (drawn == sevenScreen)
        {
            sevenUiActiveRows = sevenUiNextRow;
            if (!mainMenu || sevenUiActiveRows > 0)
                sevenUiFocus = Mathf.Clamp(sevenUiFocus, 0, Mathf.Max(0, sevenUiActiveRows - 1));
            if (!mainMenu && !neonLayoutPreview && Event.current.type == EventType.Repaint)
            {
                int hovered = Application.isFocused && !SevenScreenGlitchActive ? sevenUiHoverCandidate : -1;
                if (hovered >= 0 && hovered != sevenUiHoveredRow) SevenSound(SevenTone.Select);
                sevenUiHoveredRow = hovered;
            }
        }
    }

    void DrawSevenMenuBackdrop(float time, bool mainMenu)
    {
        if (Event.current.type != EventType.Repaint) return;
        NeonFill(SevenTitleCanvas, Color.black);
        using var display = new NeonLayoutScope(this, null, SevenFrontEndFit());
        LoadSevenTitleArt();
        time = Mathf.Max(time, SevenTitleIntroDuration);
        if (sevenTitleArtwork != null)
            DrawSevenFrontEndArtwork(time, new SevenTitleEntrance(time),
                mainMenu ? SevenFrontEndArt.MainMenu : SevenFrontEndArt.Backdrop);
        else NeonFill(SevenTitleCanvas, NeonBackground);

        if (!mainMenu) NeonFill(SevenTitleCanvas, new Color(0, 0, 0, .70f));
    }

    void DrawSevenMain(float time, bool interactive = true)
    {
        // Positions are in the menu artboard's 1920×1080 coordinate space.
        float characterEntrance = SevenMainCharacterEntrance(time);
        const float portraitHeight = 1054;
        float portraitWidth = sevenMainCharacter != null ? portraitHeight * sevenMainCharacter.width / sevenMainCharacter.height : portraitHeight * 2 / 3;
        Rect character = NeonPlace(NeonUiLayout.MainPortraitId, "陳朗立繪",
            SevenMainArtBox(661 - portraitWidth * .5f, 26, portraitWidth, portraitHeight));
        character.position += SevenMainCharacterParallax + Vector2.left * (124 * (1 - characterEntrance));
        DrawSevenTitleClipped(character, sevenMainCharacter, characterEntrance);

        float logoEntrance = SevenMainLogoEntrance(time);
        Rect logo = NeonPlace("screen.Main.title", "遊戲 Logo", SevenMainArtBox(1104, 74, 816, 367));
        logo.x += 144 * (1 - logoEntrance);
        if (sevenMainLogo != null)
        {
            if (logoEntrance < 1) DrawSevenTitleClipped(logo, sevenMainLogo, logoEntrance);
            else if (Event.current.type == EventType.Repaint) DrawSevenMainLogo(logo, time - SevenMainLogoEnd);
        }
        else DrawSevenMainLabel(logo, "UNDER THE MASK", 32, logoEntrance, TextAnchor.MiddleCenter, display: true);
        DrawSevenMainParticles();
        for (int row = 0; row < SevenMainOptionLabels.Length; row++)
        {
            if (!DrawSevenMainOption(row, time, interactive)) continue;
            SelectSevenMain(row);
            return;
        }
        if (sevenDifficultyProgress > 0)
            for (int row = 0; row < SevenDifficultyOptions.Length; row++)
            {
                if (!DrawSevenDifficultyOption(row, time, interactive && !SevenScreenGlitchActive)) continue;
                StartSevenDifficulty(SevenDifficultyOptions[row]);
                return;
            }

        if (interactive && !sevenChoosingDifficulty)
            NeonLabel(new Rect(945, 649, 264, 44), sevenPanelStatus, 16, NeonAmber, TextAnchor.MiddleRight, wrap: true);
    }

    void SelectSevenMain(int row)
    {
        switch (row)
        {
            case 0: SetSevenDifficultyPicker(true); break;
            case 1: OpenSevenSlots(false); break;
            case 2: OpenSevenSettings(); break;
            case 3: ConfirmSeven("離開遊戲？", "已確認寫入的存檔及設定會保留。", "離開", Application.Quit, overMain: true); break;
        }
    }

    static Rect SevenMainArtBox(float x, float y, float width, float height)
    {
        const float scale = NeonUiLayout.CanvasWidth / 1920f;
        return new Rect(x * scale, y * scale, width * scale, height * scale);
    }

    bool DrawSevenMainOption(int row, float time, bool interactive = true)
    {
        float entrance = SevenMainRowEntrance(row, time);
        float exit = SevenTitleProgress(sevenDifficultyProgress, row * .02f, .46f + row * .02f);
        return DrawSevenMainChoice(row, time, entrance * (1 - exit), 60 * (1 - entrance) + 110 * exit,
            interactive && SevenMainOptionsReady, difficulty: false);
    }

    bool DrawSevenDifficultyOption(int row, float time, bool interactive)
    {
        float opacity = SevenTitleProgress(sevenDifficultyProgress, .49f + row * .07f, .85f + row * .07f);
        return opacity > 0 && DrawSevenMainChoice(row, time, opacity, 54 * (1 - opacity),
            interactive && SevenDifficultyOptionsReady, difficulty: true);
    }

    bool DrawSevenMainChoice(int row, float time, float opacity, float offset, bool interactive, bool difficulty)
    {
        string label = SevenMainRowLabel(row, difficulty);
        Rect box = SevenMainRowBox(row);
        using var layout = NeonMoveGroup(SevenMainRowId(row, difficulty), label, box);
        if (opacity <= 0) return false;
        bool held = false;
        int index = interactive ? NeonControl(box, true, out _, out held) : -1;
        bool hover = interactive && !neonLayoutPreview && row == sevenMainHoveredRow;
        bool nightmare = difficulty && SevenDifficultyOptions[row] == SevenDifficulty.Nightmare &&
            !neonLayoutPreview && SevenDifficultyOptionsReady && SevenMainRowSelected(row);
        float shift = SevenMainRowShift(row);
        float scale = 1 + sevenMainRowEmphasis[row] * .10f;
        int fontSize = Mathf.RoundToInt(SevenMainOptionFontSize * scale);

        if (hover)
        {
            Rect cursor = SevenMainCursorBox(row, label, shift, scale);
            if (sevenMainCursor != null)
                NeonTexture(cursor, sevenMainCursor, NeonOpacity(Color.white, held ? .7f : .86f));
            else NeonStroke(cursor, NeonCyan);
        }

        Rect text = SevenMainLabelBox(row, shift);
        text.x += offset;
        if (hover)
        {
            const float outline = 2;
            DrawSevenMainLabel(new Rect(text.position + Vector2.left * outline, text.size), label, fontSize, opacity,
                TextAnchor.MiddleRight, tint: Color.black);
            DrawSevenMainLabel(new Rect(text.position + Vector2.right * outline, text.size), label, fontSize, opacity,
                TextAnchor.MiddleRight, tint: Color.black);
            DrawSevenMainLabel(new Rect(text.position + Vector2.up * outline, text.size), label, fontSize, opacity,
                TextAnchor.MiddleRight, tint: Color.black);
            DrawSevenMainLabel(new Rect(text.position + Vector2.down * outline, text.size), label, fontSize, opacity,
                TextAnchor.MiddleRight, tint: Color.black);
        }
        if (interactive && sevenMainKeyboardFocus && index == sevenUiFocus)
        {
            float width = NeonTextWidth(label, fontSize);
            NeonFill(new Rect(text.xMax - width, text.yMax - 5, width, 2), NeonCyan);
        }
        if (nightmare) DrawSevenNightmareText(text, label, fontSize, time, opacity);
        else DrawSevenMainLabel(text, label, fontSize, opacity, TextAnchor.MiddleRight);
        return interactive && NeonPressed(box, index, true);
    }

    void DrawSevenNightmareText(Rect text, string label, int size, float time, float opacity)
    {
        int tick = Mathf.FloorToInt(time * 26);
        if (Event.current.type != EventType.Repaint || tick % 13 >= 6)
        {
            DrawSevenMainLabel(text, label, size, opacity, TextAnchor.MiddleRight, tint: NeonRed);
            return;
        }

        float direction = tick % 2 == 0 ? 1 : -1;
        var ghost = new Rect(text.position + new Vector2(direction * 9, 2), text.size);
        DrawSevenMainLabel(ghost, label, size, .48f * opacity, TextAnchor.MiddleRight,
            tint: new Color32(228, 35, 65, 255));
        DrawSevenMainLabel(text, label, size, opacity, TextAnchor.MiddleRight, tint: NeonRed);
        float width = NeonTextWidth(label, size);
        var sliceStyle = NeonTextStyle(Mathf.Clamp(Mathf.RoundToInt(size * neonPaintScale * neonLayoutMatrix.m11), 1, 512),
            Color.white, TextAnchor.MiddleRight);
        Color savedColor = GUI.color;
        for (int band = 0; band < 3; band++)
        {
            float y = text.center.y - 14 + band * 13 + tick % 3 * 2;
            var slice = new Rect(text.xMax - width - 17, y, width + 34, band == 1 ? 7 : 4);
            NeonFill(slice, NeonOpacity(NeonBackground, .75f * opacity));
            Rect clip = NeonPaintRect(slice);
            float displacement = direction * (band == 1 ? -13 : 11 - band * 2);
            Rect shifted = NeonPaintRect(new Rect(text.position + Vector2.right * displacement, text.size));
            shifted.position -= clip.position;
            GUI.color = savedColor * NeonOpacity(new Color32(255, 79, 107, 255), opacity);
            GUI.BeginGroup(clip);
            sliceStyle.Draw(shifted, label, false, false, false, false);
            GUI.EndGroup();
        }
        GUI.color = savedColor;
    }

    void DrawSevenMainLabel(Rect box, string label, int size, float opacity, TextAnchor alignment,
        bool display = false, Color? tint = null)
    {
        if (Event.current.type != EventType.Repaint) return;
        Color savedColor = GUI.color;
        // Menu rows own their interaction tint. Draw their text without IMGUI hover styling.
        GUI.color = savedColor * NeonOpacity(tint ?? Color.white, opacity);
        NeonPaintLabel(box, label, NeonTextStyle(size, Color.white, alignment, display: display), useNormalState: true);
        GUI.color = savedColor;
    }

    void DrawSevenPause()
    {
        Rect panel = NeonPanelBounds(SevenScreen.Pause);
        const float left = 353, width = 574;
        NeonFrame(panel);
        NeonPanelTab(panel);
        NeonBilingual(NeonPlace("screen.Pause.title", "暫停標題", new Rect(left, 108, 421, 29)),
            "暫停", "//  PAUSED", 19, NeonCyan, true);
        var sector = new Rect(816, 112, 111, 24);
        NeonStroke(sector, NeonMagenta);
        NeonLabel(sector, $"SECTOR {sevenStage:00}", 12, NeonMagenta, TextAnchor.MiddleCenter);
        NeonSideHint(new Rect(left, 145, width, 19), SevenTitles[sevenStage - 1]);
        NeonDiamondDivider(new Rect(left, 174, width, 1));
        if (NeonFeatureButton(new Rect(left, 190, width, 37), "繼續", "RESUME"))
        {
            SelectSevenPause(0);
            return;
        }

        string[] labels = { "設定", "操作教學", "角色背包", "手動存檔", "讀取存檔", "重新開始本關" };
        string[] tags = { "SETTINGS", "CONTROLS", "INVENTORY", "SAVE", "LOAD", "RESTART" };
        for (int i = 0; i < labels.Length; i++)
        {
            if (!NeonButton(new Rect(left, 235 + i * 44, width, 37), labels[i], tags[i])) continue;
            SelectSevenPause(i + 1);
            return;
        }
        if (NeonFeatureButton(new Rect(left, 503, width, 37), "返回主選單", "MAIN MENU", outline: true))
        {
            SelectSevenPause(7);
            return;
        }
        NeonDotted(new Rect(left, 557, width, 3), NeonOpacity(NeonCyan, .7f));
        if (NeonAction(new Rect(left, 574, 139, 40), "確認", "SELECT", keyboard: false))
            SelectSevenPause(sevenUiFocus);
        bool hasStatus = sevenPanelStatus.Length > 0;
        NeonLabel(new Rect(left + 153, 574, width - 153, 40), hasStatus ? sevenPanelStatus : "方向鍵選擇 · Enter 確認",
            11, hasStatus ? NeonAmber : NeonHint, wrap: true);
    }

    void SelectSevenPause(int row)
    {
        switch (row)
        {
            case 0: SetSevenScreen(SevenScreen.Play); break;
            case 1: OpenSevenSettings(); break;
            case 2: SetSevenScreen(SevenScreen.Controls); break;
            case 3: OpenSevenInventory(SevenScreen.Pause); break;
            case 4: OpenSevenSlots(true); break;
            case 5: OpenSevenSlots(false); break;
            case 6: RequestSevenRestart(); break;
            case 7: RequestSevenMain(); break;
        }
    }

    void NeonDiamondDivider(Rect rect)
    {
        for (int part = 0; part < 20; part++)
        {
            float strength = Mathf.Clamp01(Mathf.Min(part, 19 - part) / 4f) * .72f;
            NeonFill(new Rect(rect.x + part * rect.width / 20, rect.y, rect.width / 20 + 1, 1),
                new Color(NeonCyan.r, NeonCyan.g, NeonCyan.b, strength));
        }
        NeonDiamond(rect.center, 9, NeonPanel, true);
        NeonDiamond(rect.center, 9, NeonCyan, false);
    }

    void DrawSevenControls()
    {
        NeonPanelHeader(NeonMenuBox, "操作教學", sevenControllerCues ? "CONTROLLER" : "KEYBOARD");
        string[] actions = { "移動", "下蹲／蹲行", "跳躍", "地面／空中閃避", "滑鏟（地面）", "彈反近戰", "攻擊", "互動／進入地下門", "凝膠／背包" };
        string[] keyboard = { "A / D", "S", "Space", "Shift", "S + Shift", "K", "J", "F / W", "Q / Tab" };
        string[] pad = { "左搖桿", "LB", "A", "B", "LB + B", "Y", "X", "RB / 左搖桿↑", "R3 / BACK" };
        using (NeonMoveGroup("screen.Controls.bindings", "按鍵列表", new Rect(375, 172, 530, 384)))
        {
            for (int i = 0; i < actions.Length; i++)
            {
                int row = 172 + i * 43;
                NeonFill(new Rect(375, row + 39, 530, 1), NeonEdge);
                NeonLabel(new Rect(378, row, 290, 39), actions[i], 18, NeonInk);
                NeonLabel(new Rect(645, row, 124, 39), (sevenControllerCues ? pad : keyboard)[i], 16, NeonCyan, TextAnchor.MiddleRight);
                if (i < 6 && (sevenLessons & (1 << i)) != 0)
                    NeonLabel(new Rect(778, row, 122, 39), "已練習", 15, NeonGreen, TextAnchor.MiddleRight);
            }
        }
        if (NeonButton(new Rect(375, 575, 530, 42), "返回", "ESC")) BackSevenScreen();
    }

    void DrawSevenInventory()
    {
        NeonPanelHeader(NeonMenuBox, "角色背包", "INVENTORY");
        using (NeonMoveGroup("screen.Inventory.health", "角色及生命列", new Rect(375, 171, 530, 69)))
        {
            NeonLabel(new Rect(375, 171, 175, 33), "陳朗", 22, NeonInk);
            NeonLabel(new Rect(680, 174, 225, 28), $"{hp:000} / {tuning.playerHP} HP", 25,
                NeonMagenta, TextAnchor.MiddleRight, numbers: true);
            DrawNeonHealthMeter(new Rect(375, 216, 530, 24), hp, tuning.playerHP, sevenPlayerHealth, NeonRed);
        }
        NeonLabel(new Rect(375, 255, 200, 33), "道具", 18, NeonAmber);
        if (NeonButton(new Rect(375, 295, 530, 53), "刀具", "x01", NeonAmber)) { sevenItem = 0; SetSevenScreen(SevenScreen.Item); }
        if (NeonButton(new Rect(375, 357, 530, 53), "恢復凝膠", $"x{sevenGel:00}", NeonAmber)) { sevenItem = 1; SetSevenScreen(SevenScreen.Item); }
        if (sevenHasIdCard && NeonButton(new Rect(375, 419, 530, 53), "員工 ID 卡", "x01", NeonAmber))
        { sevenItem = 2; SetSevenScreen(SevenScreen.Item); }
        if (NeonButton(new Rect(375, 494, 530, 45), "證據", "EVIDENCE", NeonCyan)) OpenSevenEvidence(SevenScreen.Inventory);
        if (NeonButton(new Rect(375, 566, 530, 42), "關閉背包", "TAB / ESC", NeonAmber)) BackSevenScreen();
    }

    void DrawSevenItem()
    {
        NeonPanelHeader(NeonMenuBox, "道具詳情", "ITEM");
        string[] names = { "刀具", "恢復凝膠", "員工 ID 卡" };
        string[] descriptions =
        {
            "用於近戰攻擊，可以在蹲姿或空中出刀。",
            "使用後回復最多 35 點生命。遊玩時按 " + SevenGameKey("Q") + " 快速使用。生命已滿時不會消耗。",
            sevenDoorOpen ? "蘇岑的員工 ID 卡。已通過 D1 地下室門禁驗證。" :
                $"紀錄匣退出的員工卡。回到第二關 D1，按 {SevenGameKey("F")} 刷卡，開門後按 {SevenGameKey("W")} 進入地下通道。"
        };
        using (NeonMoveGroup("screen.Item.details", "道具詳情", new Rect(375, 185, 530, 243)))
        {
            NeonLabel(new Rect(375, 185, 530, 52), names[sevenItem], 29, NeonInk);
            NeonLabel(new Rect(375, 260, 530, 100), descriptions[sevenItem], 21, NeonMuted, wrap: true);
            NeonLabel(new Rect(375, 388, 530, 40), $"x{(sevenItem == 1 ? sevenGel : 1):00}", 28, NeonAmber, numbers: true);
        }
        if (NeonButton(new Rect(375, 566, 530, 42), "返回道具列表", "ESC", NeonAmber)) BackSevenScreen();
    }

    void DrawSevenEvidence()
    {
        NeonPanelHeader(NeonMenuBox, "證據", "EVIDENCE");
        for (int i = 0; i < SevenEvidenceCategories.Length; i++)
        {
            int yy = 190 + 110 * i;
            bool available = (sevenEvidence & (1 << i)) != 0;
            NeonLabel(new Rect(376, yy, 530, 28), SevenEvidenceCategories[i], 19, NeonCyan);
            if (NeonButton(new Rect(375, yy + 34, 530, 50), available ? SevenEvidenceTitles[i] : "尚未取得",
                available ? "OPEN" : "LOCKED", NeonCyan, available, layoutId: "evidence-" + i))
            {
                sevenItem = i;
                sevenReadPage = 0;
                SetSevenScreen(SevenScreen.Read);
            }
        }
        if (NeonButton(new Rect(375, 566, 530, 42), "返回", "ESC")) BackSevenScreen();
    }

    void DrawSevenEvidenceReader()
    {
        NeonPanelHeader(NeonMenuBox, SevenEvidenceTitles[sevenItem], "EVIDENCE FILE");
        var pages = SevenEvidencePages[sevenItem];
        using (NeonMoveGroup("screen.Read.body", "證據內文及頁碼", new Rect(376, 199, 528, 318)))
        {
            if (sevenItem == 0)
            {
                NeonLabel(new Rect(376, 183, 528, 24), SevenArchiveSource, 16, NeonCyan);
                NeonLabel(new Rect(376, 208, 528, 21), SevenArchiveSubtitle, 14, NeonMuted);
            }
            NeonLabel(new Rect(376, sevenItem == 0 ? 246 : 199, 528, sevenItem == 0 ? 232 : 265),
                pages[sevenReadPage], sevenItem == 0 ? 18 : 23, NeonInk, TextAnchor.UpperLeft, wrap: true);
            NeonLabel(new Rect(376, 486, 527, 31), $"{sevenReadPage + 1:00} / {pages.Length:00}", 25,
                NeonMuted, TextAnchor.MiddleRight, numbers: true);
        }
        if (NeonButton(new Rect(375, 564, 255, 45), sevenReadPage + 1 < pages.Length ? "下一頁" : "閱讀完成", SevenGameKey("F"), layoutId: "next-page"))
            NextSevenEvidencePage();
        if (NeonButton(new Rect(645, 564, 260, 45), "返回證據", "ESC")) BackSevenScreen();
    }

    void DrawSevenSettings()
    {
        Rect panel = NeonPanelBounds(SevenScreen.Settings);
        const float left = 393, field = 535, end = 887;
        NeonFrame(panel);
        NeonPanelTab(panel);
        NeonBilingual(NeonPlace("screen.Settings.title", "設定標題", new Rect(left, 142, end - left, 24)),
            "設定", "//  SETTINGS", 16, NeonCyan, true);
        NeonSideHint(new Rect(left, 168, end - left, 19), "按 Esc 返回");
        NeonDotted(new Rect(left, 191, end - left, 3), NeonOpacity(NeonCyan, .68f));

        string[] resolution = { "1280 × 720", "1920 × 1080" };
        string[] language = { "繁體中文（香港）" };
        string[] input = { "鍵盤", "手柄" };
        Rect resolutionBox = NeonPlace("screen.Settings.field.RES", "解析度選單", new Rect(field, 207, end - field, 40));
        Rect languageBox = NeonPlace("screen.Settings.field.LANG", "語言選單", new Rect(field, 265, end - field, 40));
        Rect inputBox = NeonPlace("screen.Settings.field.INPUT", "輸入提示選單", new Rect(field, 509, end - field, 33));
        Rect popup = SettingsPopupBox(sevenSettingsDrop, resolutionBox, languageBox, inputBox);
        sevenSettingsPopup = NeonPaintRect(popup);
        NeonSettingCaption(left, 206, "解析度", "RES", 42, 256);
        if (NeonPicker(resolutionBox, "RES", resolution[sevenResolution], sevenSettingsDrop == 1))
            ToggleSevenPicker(1);
        NeonSettingCaption(left, 264, "語言", "LANG", 42, 314);
        if (NeonPicker(languageBox, "LANG", language[0], sevenSettingsDrop == 2))
            ToggleSevenPicker(2);

        NeonSettingCaption(left, 316, "主音量", "MASTER", 43, 360);
        sevenMaster = NeonSlider("master", "主音量滑桿", new Rect(field, 316, end - field, 43), sevenMaster);
        NeonSettingCaption(left, 360, "音樂", "MUSIC", 43, 404);
        sevenMusicVolume = NeonSlider("music", "音樂滑桿", new Rect(field, 360, end - field, 43), sevenMusicVolume);
        NeonSettingCaption(left, 404, "音效", "SFX", 43, 448);
        float sfx = NeonSlider("sfx", "音效滑桿", new Rect(field, 404, end - field, 43), sevenSfxVolume);
        bool sfxChanged = !Mathf.Approximately(sfx, sevenSfxVolume);
        sevenSfxVolume = sfx;
        if (!neonLayoutPreview) ApplySevenAudio();
        if (sfxChanged && !neonLayoutPreview && Time.unscaledTime >= sevenSfxPreviewAt)
        {
            SevenSound(SevenTone.Select);
            sevenSfxPreviewAt = Time.unscaledTime + .3f;
        }

        NeonSettingCaption(left, 448, "全螢幕／字幕", "", 51, 498);
        if (NeonSwitch(new Rect(field, 457, 104, 32), "全螢幕", sevenFullscreen, false))
        {
            sevenFullscreen = !sevenFullscreen;
            ApplySevenDisplay(sevenFullscreen);
        }
        if (NeonSwitch(new Rect(field + 106, 457, 82, 32), "字幕", sevenSubtitles, true)) sevenSubtitles = !sevenSubtitles;
        NeonSettingCaption(left, 500, "輸入提示", "INPUT", 46, 552);
        if (NeonPicker(inputBox, "INPUT", input[sevenControllerCues ? 1 : 0], sevenSettingsDrop == 3))
            ToggleSevenPicker(3);

        if (NeonAction(new Rect(left, 562, 129, 41), "套用", "APPLY")) BackSevenScreen();
        if (NeonAction(new Rect(left + 140, 562, 139, 41), "取消", "CANCEL", primary: false)) CancelSevenSettings();
        if (sevenSettingsDrop == 0 || sevenScreen != SevenScreen.Settings) return;

        // The native controls behind the popup still draw, but its own rows own the pointer inside it.
        sevenDrawSettingsPopup = true;
        int selected = sevenSettingsDrop == 1 ? sevenResolution : sevenSettingsDrop == 3 ? sevenControllerCues ? 1 : 0 : 0;
        string[] options = sevenSettingsDrop == 1 ? resolution : sevenSettingsDrop == 2 ? language : input;
        int result = NeonDropdownOptions(popup, options, selected);
        sevenDrawSettingsPopup = false;
        if (result < 0) return;
        if (sevenSettingsDrop == 1)
        {
            sevenResolution = result;
            ApplySevenDisplay(sevenFullscreen);
        }
        if (sevenSettingsDrop == 3) sevenControllerCues = result == 1;
        CloseSevenPicker();
    }

    void NeonSettingCaption(float left, float top, string label, string tag, float height, float line)
    {
        NeonBilingual(NeonPlace("screen.Settings.caption." + label, label + "標籤", new Rect(left, top, 136, height)), label, tag, 11, NeonMuted, true);
        NeonDotted(new Rect(left, line, 520, 1), NeonEdge);
    }

    static Rect SettingsPopupBox(int field, Rect res, Rect lang, Rect input)
    {
        if (field == 1) return new Rect(res.x, res.yMax + 5, res.width, 83);
        if (field == 2) return new Rect(lang.x, lang.yMax + 5, lang.width, 51);
        if (field == 3) return new Rect(input.x, input.y - 88, input.width, 83);
        return new Rect();
    }

    bool NeonPopupBlocksPointer()
    {
        if (sevenScreen != SevenScreen.Settings || sevenSettingsDrop == 0 || sevenDrawSettingsPopup) return false;
        return sevenSettingsPopup.Contains(Event.current.mousePosition);
    }

    void ToggleSevenPicker(int field)
    {
        if (sevenSettingsDrop == field) { CloseSevenPicker(); return; }
        sevenSettingsDrop = field;
        sevenUiFocus = 10;
    }

    void CloseSevenPicker()
    {
        sevenUiFocus = sevenSettingsDrop == 1 ? 0 : sevenSettingsDrop == 2 ? 1 : 7;
        sevenSettingsDrop = 0;
    }

    int NeonDropdownOptions(Rect box, string[] options, int current)
    {
        NeonFill(new Rect(box.x + 4, box.y + 9, box.width, box.height), new Color(0, 0, 0, .72f));
        NeonSlice(box, neonDropdownPanel, 12);
        int chosen = -1;
        for (int i = 0; i < options.Length; i++)
        {
            Rect row = new Rect(box.x + 12, box.y + 8 + i * 32, box.width - 24, 32);
            int index = NeonControl(row, true, out bool hover, out _);
            if (hover || index == sevenUiFocus || i == current)
            {
                NeonFill(row, new Color(.94f, .095f, .66f, .11f));
                NeonFill(new Rect(row.x, row.y + 2, 3, row.height - 4), NeonMagenta);
            }
            NeonLabel(new Rect(row.x + 12, row.y, row.width - 43, row.height), options[i], 12, NeonCyan);
            if (i == current)
                NeonLabel(new Rect(row.xMax - 29, row.y, 24, row.height), "✓", 12, NeonMagenta, TextAnchor.MiddleCenter);
            if (NeonPressed(row, index, true)) chosen = i;
        }
        return chosen;
    }

    string SlotSevenDetails(SevenSnapshot snapshot) =>
        SevenSnapshotLabel(snapshot) + "  ·  " + SevenDifficultyLabel(snapshot.difficulty) + "  ·  " +
            (snapshot.savedAt == 1 ? "舊版存檔" :
            new DateTime(snapshot.savedAt, DateTimeKind.Utc).ToLocalTime().ToString("MM/dd HH:mm"));

    void DrawSevenSlots(bool saving)
    {
        Color accent = saving ? NeonAmber : NeonCyan;
        NeonPanelHeader(NeonMenuBox, saving ? "手動存檔" : "讀取存檔", saving ? "SAVE DATA" : "LOAD DATA");
        int yy = 180;
        for (int slot = saving ? 1 : 0; slot < SevenSlotCount; slot++)
        {
            Rect row = new Rect(375, yy, 530, 75);
            string kind = slot == SevenAutomaticSlot ? "自動槽" : $"手動槽 {slot:00}";
            var snapshot = sevenSlotRows[slot];
            string status = snapshot != null ? SlotSevenDetails(snapshot) : sevenCorruptRows[slot] ? "資料無法讀取" : "尚無資料";
            using var slotLayout = NeonMoveGroup(neonLayoutParent + ".slot." + slot, kind, row);
            if (NeonButton(new Rect(row.x, row.y, row.width, 39), kind,
                snapshot?.checkpoint == SevenCheckpoint.Complete ? "CLEAR" : snapshot == null ? "" : "DATA",
                accent, saving || snapshot != null))
            {
                if (saving) SelectSevenSave(slot);
                else SelectSevenLoad(slot);
            }
            NeonLabel(new Rect(row.x + 10, row.y + 42, row.width - 20, 26), status, 15,
                sevenCorruptRows[slot] ? NeonRed : NeonMuted);
            yy += 83;
        }
        NeonLabel(new Rect(375, 517, 530, 37), sevenPanelStatus, 15, NeonAmber);
        if (NeonButton(new Rect(375, 566, 530, 43), "返回", "ESC", accent)) BackSevenScreen();
    }

    void DrawSevenConfirmation()
    {
        Rect panel = NeonPanelBounds(SevenScreen.Confirm);
        NeonFrame(panel);
        NeonPanelTab(panel, "CONFIRM", "確認");
        const float left = 388, width = 504;
        NeonLabel(NeonPlace("screen.Confirm.title", "標題", new Rect(left, 280, width, 30)),
            sevenConfirmTitle, 21, NeonCyan);
        NeonLabel(NeonPlace("screen.Confirm.body", "確認訊息", new Rect(left, 321, width, 55)),
            sevenConfirmBody, 17, NeonMuted, TextAnchor.UpperLeft, wrap: true);
        if (NeonAction(new Rect(left + 226, 388, 150, 43), "取消", "CANCEL", primary: false))
        {
            sevenConfirm = null;
            BackSevenScreen();
            return;
        }
        if (NeonAction(new Rect(left, 388, 211, 43), sevenConfirmButton, "CONFIRM", danger: true, layoutId: "accept"))
        {
            Action accept = sevenConfirm;
            sevenConfirm = null;
            accept?.Invoke();
        }
    }

    void DrawSevenResults()
    {
        NeonPanelHeader(NeonMenuBox, "Demo 完成", "DEMO CLEAR");
        using (NeonMoveGroup("screen.Results.summary", "完成訊息", new Rect(375, 174, 530, 118)))
        {
            NeonLabel(new Rect(375, 174, 530, 56), "已回到第二關的地下門。", 23, NeonInk);
            NeonLabel(new Rect(375, 247, 530, 45), sevenCompletionWriteFailed ? "進度尚未保存" : "完成進度已存檔",
                18, sevenCompletionWriteFailed ? NeonRed : NeonGreen);
        }
        if (sevenCompletionWriteFailed && NeonButton(new Rect(375, 311, 530, 44), "重試保存", "RETRY", NeonRed))
            sevenCompletionWriteFailed = !SaveSevenCheckpoint(SevenCheckpoint.Complete, SevenMaximumGel);
        if (NeonButton(new Rect(375, 370, 530, 44), "查看證據", "EVIDENCE")) OpenSevenEvidence(SevenScreen.Results);
        if (NeonButton(new Rect(375, 435, 530, 44), "回到地下門", "RETURN", NeonAmber, !sevenCompletionWriteFailed))
            SetSevenScreen(SevenScreen.Play);
        if (NeonButton(new Rect(375, 500, 530, 44), "返回主選單", "MAIN MENU", NeonAmber)) RequestSevenMain();
    }

    void DrawSevenDeath()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (sevenDeathAge < SevenDeathFade) DrawSevenHud();
        SevenShade(Mathf.SmoothStep(0, 1, sevenDeathAge / SevenDeathFade));
        float transition = sevenDeathAge - SevenDeathGlitchStart;
        bool panelVisible = transition >= SevenGlitchSwap;
        if (panelVisible) DrawSevenDeathPanel(Mathf.Max(0, sevenDeathAge - SevenDeathReady));
        DrawSevenScreenGlitch(transition, SevenGlitchSwap, SevenGlitchDuration, panelVisible, useCapture: false);
    }

    static float SevenDeathPanelGlitch(float age)
    {
        float cycle = Mathf.Repeat(age, 8.5f);
        float burst = cycle < 5 ? cycle - 2.6f : cycle - 7.1f;
        if (burst < 0 || burst >= .20f) return 0;
        return burst < .07f ? .8f : burst < .12f ? 0 : .55f;
    }

    void DrawSevenDeathPanel(float age)
    {
        float glitch = SevenDeathPanelGlitch(age);
        int frame = Mathf.FloorToInt(age * 36);
        float offset = glitch * (frame % 2 == 0 ? 4 : -4);
        var panel = new Rect(360, 274, 560, 172);
        using var layout = NeonMoveGroup("screen.Death", "死亡面板", panel);
        using var jitter = new NeonLayoutScope(this, "screen.Death", Matrix4x4.Translate(new Vector3(offset, 0, 0)));
        NeonTexture(panel, neonDeathBackground);
        var scanline = new Color(0, 0, 0, .24f);
        for (float y = panel.y + 1; y < panel.yMax - 1; y += 3)
            NeonFill(new Rect(panel.x + 1, y, panel.width - 2, 1), scanline);
        NeonStroke(panel, NeonRed);

        var heading = new Rect(386, 302, 508, 32);
        using (NeonMoveGroup("screen.Death.heading", "死亡狀態標題", heading))
            DrawSevenStatusText(heading, SevenDeathStatusText, 4, glitch, frame, Color.white, 1);

        if (glitch > 0)
        {
            float row = panel.y + 14 + (frame % 9) * 15;
            NeonFill(new Rect(panel.x + 6, row, panel.width * .65f, 2), NeonOpacity(NeonCyan, glitch * .7f));
            NeonFill(new Rect(panel.center.x, row + 3, panel.width * .48f, 1), NeonOpacity(NeonMagenta, glitch));
        }
        if (sevenDeathAge < SevenDeathReady) return;
        Rect hint = NeonPlace("screen.Death.title", "按任意鍵提示", new Rect(386, 351, 508, 23));
        float opacity = sevenRestartRemaining > 0 ? 1 : SevenDeathHintOpacity(age);
        NeonLabel(hint, "按任意鍵重來 / PRESS ANY KEY", 14,
            new Color(NeonMuted.r, NeonMuted.g, NeonMuted.b, opacity), TextAnchor.MiddleCenter);
        Rect feedback = NeonPlace("screen.Death.restarting", "重新開始回饋", new Rect(386, 391, 508, 20));
        if (sevenRestartRemaining > 0)
            NeonLabel(feedback, "RESTARTING… / 重新開始", 15, NeonAmber, TextAnchor.MiddleCenter);
    }

}
