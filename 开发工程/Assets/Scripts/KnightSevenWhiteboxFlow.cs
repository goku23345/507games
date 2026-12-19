using UnityEngine;

public partial class KnightLevel
{
    enum SevenBriefing { None, Spikes, Ram, Heal, Archive, LockedDoor, Combat }
    const int SevenSpikesRead = 1, SevenRamRead = 2, SevenHealRead = 4, SevenBossIntroSeen = 8, SevenDoorInspected = 16, SevenCombatRead = 32;
    const int CombatPageCount = 3;
    const float SevenBossIntroStopX = 123.2f, SevenBossBarrierX = 120.4f;
    const float SevenBossIntroDuration = 6f;
    const float SevenCreditsGlitchStart = 1.65f, SevenCreditsRollStart = SevenCreditsGlitchStart + SevenGlitchDuration + 1.1f;
    const float SevenCreditsRollDuration = 21f, SevenEndingDuration = SevenCreditsRollStart + SevenCreditsRollDuration + 3f;
    static readonly (string name, string role)[] SevenTeamCredits =
    {
        ("黎衡", "策劃"),
        ("林子敬", "主美/音效"),
        ("耿一寧", "UI設計"),
        ("陳舒瑞", "角色設計/怪物設計"),
        ("谭昕妍", "角色設計/怪物設計"),
        ("林依楊", "場景設計"),
        ("賴楚君", "開場動畫/分鏡")
    };
    const string SevenThanksHeading = "特別鳴謝";
    static readonly (string name, string role) SevenThanksCredit = ("馬立軍", "指導老師兼配音");
    const float SevenBossWalkIn = 1.6f, SevenBossPanStart = 1.88f, SevenBossLatch = 1.42f, SevenBossArmorLock = 4.87f;
    float SevenBossIntroAge => SevenBossIntroDuration - sevenBossIntroRemaining;
    bool SevenBossEntrancePending => sevenStage == 7 && sevenCutTime > 0 && sevenCutSwapped && !SevenClear();
    bool SevenBossWalkingIn => sevenBossIntroRemaining > 0 && SevenBossIntroAge < SevenBossWalkIn;

    void StartSevenBossIntro()
    {
        sevenWhiteboxSeen |= SevenBossIntroSeen;
        sevenBossIntroRemaining = SevenBossIntroDuration;
        SevenSound(SevenTone.BossEntrance);
        ClearSevenBufferedActions();
    }

    int sevenClearedRooms, sevenWhiteboxSeen, sevenArchivePage, sevenCombatPage;
    SevenBriefing sevenBriefing;
    float sevenBossIntroRemaining, sevenEndingRemaining;
    bool sevenBossSaveAttempted, sevenRamPending;

    bool SevenPromptOpen => sevenBriefing != SevenBriefing.None || sevenOutskirtsLessonOpen;
    bool SevenWhiteboxInputLocked => R07PhaseLocked || sevenBriefing != SevenBriefing.None || sevenBossIntroRemaining > 0 || sevenEndingRemaining > 0;

    void ResetSevenWhiteboxRoom(SevenRoom room)
    {
        sevenBriefing = SevenBriefing.None;
        sevenBossIntroRemaining = sevenEndingRemaining = 0;
        recorderEjectAt = float.NegativeInfinity;
        sevenBossSaveAttempted = false;
        sevenRamPending = room.ramDoorPanel != null && (sevenClearedRooms & (1 << 4)) == 0;
        if (room.ramDoorPanel != null)
            SetSevenRamDoor(room, (sevenClearedRooms & (1 << 4)) != 0);
    }

    void SetSevenRamDoor(SevenRoom room, bool open)
    {
        room.ramDoorPanel.gameObject.SetActive(!open);
        if (open) room.obstacles.Remove(room.ramDoorBounds);
        else if (!room.obstacles.Contains(room.ramDoorBounds)) room.obstacles.Add(room.ramDoorBounds);
    }

    void OpenSevenBriefing(SevenBriefing briefing)
    {
        HoldSevenHeroPose();
        foreach (var enemy in SevenCurrent.enemies)
            if (enemy.shooting && enemy.foe.state == 1) CancelSevenShotWindup(enemy);
        sevenBriefing = briefing;
        if (briefing == SevenBriefing.Archive) SetRecorderLine(0);
        sevenCombatPage = 0;
        CancelSevenSlash();
        ClearSevenBufferedActions();
    }

    void HoldSevenHeroPose()
    {
        previousX = x;
        previousY = y;
        sevenDodgeFrom = sevenDodgeTo;
    }

    void ClearSevenBufferedActions()
    {
        inputMove = 0;
        sevenCrouchHeld = jumpHeld = jumpPressed = rollPressed = interactPressed =
            sevenParryPressed = sevenDoorEnterPressed = sevenUsePressed = false;
    }

    void AdvanceSevenBriefing()
    {
        if (sevenBriefing == SevenBriefing.Combat && sevenCombatPage < CombatPageCount - 1)
        {
            sevenCombatPage++;
            return;
        }
        if (sevenBriefing == SevenBriefing.Archive)
        {
            if (sevenArchivePage < RecorderLines.Length - 1)
            {
                SetRecorderLine(sevenArchivePage + 1);
                return;
            }
            FinishRecorder();
        }
        sevenBriefing = SevenBriefing.None;
        ClearSevenBufferedActions();
    }

    bool TickSevenWhiteboxScript(float dt, bool interact)
    {
        if (sevenBriefing != SevenBriefing.None)
        {
            if (interact) AdvanceSevenBriefing();
            return true;
        }
        if (sevenBossIntroRemaining > 0)
        {
            float before = SevenBossIntroAge;
            sevenBossIntroRemaining = Mathf.Max(0, sevenBossIntroRemaining - dt);
            float age = SevenBossIntroAge;
            if (before < SevenBossLatch && age >= SevenBossLatch) SevenSound(SevenTone.BossLatch);
            if (before < R07View.EntranceLand && age >= R07View.EntranceLand) SevenSound(SevenTone.BossLand);
            if (before < SevenBossArmorLock && age >= SevenBossArmorLock) SevenSound(SevenTone.BossArmorLock);
            if (sevenBossIntroRemaining <= .001f)
            {
                sevenBossIntroRemaining = 0;
                ClearSevenBufferedActions();
                bossEngaged = true;
            }
            return true;
        }
        if (sevenEndingRemaining > 0)
        {
            sevenEndingRemaining = Mathf.Max(0, sevenEndingRemaining - dt);
            if (sevenEndingRemaining <= .001f)
            {
                sevenComplete = true;
                sevenEvidence |= SevenFootage | SevenSample;
                sevenCompletionWriteFailed = !SaveSevenCheckpoint(SevenCheckpoint.Complete, SevenMaximumGel);
                OpenSevenRoom(2);
                SevenMessage("Demo 完成。你已回到第二關的地下門。");
                SetSevenScreen(SevenScreen.Results);
            }
            return true;
        }
        if (sevenCutTime != 0 || hp <= 0) return false;
        if (sevenStage == 2 && !sevenComplete && (sevenWhiteboxSeen & SevenCombatRead) == 0)
        {
            foreach (var enemy in SevenCurrent.enemies)
            {
                if (enemy.ranged || enemy.rammer || enemy.foe.hp <= 0 || Mathf.Abs(x - enemy.foe.x) > 6.5f)
                    continue;
                sevenWhiteboxSeen |= SevenCombatRead;
                OpenSevenBriefing(SevenBriefing.Combat);
                return true;
            }
        }
        if (sevenStage == 3 && SevenCurrent.traps.Count > 0 && x >= SevenCurrent.traps[0].module.transform.position.x - 3f &&
            (sevenWhiteboxSeen & SevenSpikesRead) == 0)
        {
            sevenWhiteboxSeen |= SevenSpikesRead;
            OpenSevenBriefing(SevenBriefing.Spikes);
            return true;
        }
        if (sevenRamPending && NearSeven(SevenCurrent.ramDoorBounds.center.x, SevenCurrent.portalY, 1.85f))
        {
            sevenRamPending = false;
            foreach (var enemy in SevenCurrent.enemies)
                if (enemy.rammer) ResetSevenActor(enemy, false);
            if ((sevenWhiteboxSeen & SevenRamRead) != 0) return false;
            sevenWhiteboxSeen |= SevenRamRead;
            OpenSevenBriefing(SevenBriefing.Ram);
            return true;
        }
        return false;
    }

    void DrawSevenCredits()
    {
        float age = SevenEndingDuration - sevenEndingRemaining;
        SevenShade(Mathf.SmoothStep(0, 1, age / 1.5f));
        float glitchAge = age - SevenCreditsGlitchStart;
        bool reveal = glitchAge >= SevenGlitchSwap;
        if (reveal)
        {
            using var fit = new NeonLayoutScope(this, null, SevenFrontEndFit());
            // Finish the roll with the last line at the centre of the 1280 x 720 canvas.
            const float finalLineY = 1820;
            float roll = Mathf.Clamp01((age - SevenCreditsRollStart) / SevenCreditsRollDuration);
            float offset = Mathf.Round(roll * (finalLineY - SevenTitleCanvas.center.y));
            float logoHeight = 440f * sevenMainLogo.height / sevenMainLogo.width;
            if (360 - offset + logoHeight * .5f > 0)
                NeonTexture(new Rect(420, 360 - offset - logoHeight * .5f, 440, logoHeight), sevenMainLogo);
            DrawSevenCreditLine(750 - offset, "製作團隊", 36, NeonCyan);
            for (int i = 0; i < SevenTeamCredits.Length; i++)
                DrawSevenCreditRow(835 + 52 * i - offset, SevenTeamCredits[i]);
            DrawSevenCreditLine(1310 - offset, SevenThanksHeading, 36, NeonCyan);
            DrawSevenCreditRow(1390 - offset, SevenThanksCredit);
            DrawSevenCreditLine(1590 - offset, "ATB-507 期末作品", 30, NeonInk);
            DrawSevenCreditLine(finalLineY - offset, "感謝遊玩", 44, Color.white);
        }
        DrawSevenScreenGlitch(glitchAge, SevenGlitchSwap, SevenGlitchDuration, reveal, useCapture: false);
        if (sevenEndingRemaining < .65f)
            SevenShade(1 - Mathf.SmoothStep(0, 1, sevenEndingRemaining / .65f));
    }

    void DrawSevenCreditRow(float y, (string name, string role) credit)
    {
        if (y < -32 || y > SevenTitleCanvas.height + 32) return;
        const float nameWidth = 150, roleWidth = 320, gap = 36;
        float left = SevenTitleCanvas.center.x - (nameWidth + gap + roleWidth) * .5f;
        DrawSevenCreditCell(new Rect(left, y - 32, nameWidth, 64), credit.name);
        DrawSevenCreditCell(new Rect(left + nameWidth + gap, y - 32, roleWidth, 64), credit.role);
    }

    void DrawSevenCreditCell(Rect cell, string text)
    {
        const int size = 28;
        NeonLabel(new Rect(cell.xMin, cell.y, size, cell.height), "［", size, NeonInk, TextAnchor.MiddleCenter);
        NeonLabel(cell, text, size, NeonInk, TextAnchor.MiddleCenter);
        NeonLabel(new Rect(cell.xMax - size, cell.y, size, cell.height), "］", size, NeonInk, TextAnchor.MiddleCenter);
    }

    void DrawSevenCreditLine(float y, string text, int size, Color color)
    {
        if (y < -32 || y > SevenTitleCanvas.height + 32) return;
        NeonLabel(new Rect(0, y - 32, SevenTitleCanvas.width, 64), text, size, color, TextAnchor.MiddleCenter);
    }

    void DrawSevenWhiteboxScript()
    {
        if (R07PhaseLocked) return;
        if (sevenBossIntroRemaining > 0)
        {
            if (SevenBossIntroAge >= 4.03f && SevenBossIntroAge < 4.75f)
            {
                SevenShade(.12f);
                Text(570, 580, 210, 48, "R-07", 30, SevenGold);
            }
            return;
        }
        string key = SevenGameKey("F");
        if (sevenBriefing == SevenBriefing.Combat)
        {
            DrawCombatLesson(key);
            return;
        }
        var (title, body, action) = sevenBriefing switch
        {
            SevenBriefing.Spikes => ("地刺", $"地刺升起時會造成傷害。按 {SevenGameKey("Space")} 跳過，或等地刺縮回。", $"{key} 關閉"),
            SevenBriefing.Ram => ("D2 破損門", $"走到怪物與門之間的橙線，引牠朝門衝撞。品紅衝鋒不能彈反，跳開或按 {SevenGameKey("Shift")} 閃避。", $"{key} 關閉"),
            SevenBriefing.Heal => ("恢復凝膠", sevenGel > 0 ? $"受傷時按 {SevenGameKey("Q")} 使用凝膠，恢復生命。" :
                "恢復凝膠已用盡。沿路尋找補給。", $"{key} 關閉"),
            SevenBriefing.LockedDoor => ("D1 地下室 · 門禁終端",
                "未偵測到有效的員工 ID 卡。\n值班卡最後使用位置：值班室紀錄匣\n沿搬運區往右，穿過 D2 前往值班室。", $"{key} 關閉"),
            _ => ("", "", "")
        };
        SevenShade(.67f);
        NeonFill(new Rect(339, 193, 602, 334), new Color(.075f, .105f, .14f));
        NeonFill(new Rect(339, 193, 602, 3), SevenReady);
        Text(376, 224, 530, 53, title, 26, SevenReady);
        bool illustrated = sevenBriefing == SevenBriefing.Spikes || sevenBriefing == SevenBriefing.Ram ||
            sevenBriefing == SevenBriefing.Heal && sevenGel > 0;
        Text(376, illustrated ? 275 : 296, 530, illustrated ? 74 : 140, body, 23);
        if (illustrated) DrawSevenBriefingDiagram();
        Text(376, 461, 530, 42, action, 19, SevenGold);
    }

    void MaybeTeachSevenHealing()
    {
        if (!sevenActive || sevenStage < 2 || hp <= 0 || (sevenWhiteboxSeen & SevenHealRead) != 0 ||
            sevenBriefing != SevenBriefing.None) return;
        sevenWhiteboxSeen |= SevenHealRead;
        OpenSevenBriefing(SevenBriefing.Heal);
    }

    void TickSevenRammer(SevenEnemy enemy, float dt)
    {
        var e = enemy.foe;
        e.t += dt;
        switch (e.state)
        {
            case 0:
                if (x >= SevenCurrent.portalX - (SevenMapCatalog.RamDoorX - SevenMapCatalog.RamBaitX) || x < e.x - 1.25f && x >= e.x - enemy.behaviorRange)
                {
                    e.face = x >= e.x ? 1 : -1;
                    e.state = 1;
                    e.t = 0;
                }
                break;
            case 1:
                if (e.t >= SevenEnemyWindup(enemy))
                {
                    e.state = 2;
                    e.t = 0;
                    e.ramHit = false;
                }
                break;
            case 2:
                float old = e.x;
                e.x = Mathf.Clamp(e.x + e.face * RamSpeed * dt, SevenCurrent.entryX, SevenCurrent.portalX);
                var sweep = new Rect(Mathf.Min(old, e.x) - .55f, e.y + .1f, Mathf.Abs(e.x - old) + 1.1f, 1.8f);
                if (!e.ramHit && inv <= 0 && sweep.Overlaps(PlayerBody()) && !EvadeContact())
                {
                    e.ramHit = true;
                    ApplyPlayerDamage(e.mapDamage >= 0 ? e.mapDamage : tuning.ramDamage, fromEnemy: true);
                }
                if (e.face > 0 && sweep.xMax >= SevenCurrent.ramDoorBounds.xMin)
                {
                    enemy.deathAt = clock;
                    e.hp = 0;
                    e.state = 4;
                    enemy.health.Observe(0);
                    SetSevenRamDoor(SevenCurrent, true);
                    sevenClearedRooms |= 1 << 4;
                    sevenDirty = true;
                    SevenSound(SevenTone.SlashWall);
                    SevenMessage("D2 已撞開。繼續向右前往值班室。");
                    Debug.Log("SEVEN_RAM_DOOR_BROKEN");
                }
                else if (e.t >= 3.5f || Mathf.Approximately(e.x, old))
                {
                    e.state = 3;
                    e.t = 0;
                }
                break;
            case 3:
                if (e.t >= .75f) e.x = Mathf.MoveTowards(e.x, e.home, 5.5f * dt);
                if (e.t >= 1.15f && e.x == e.home)
                {
                    e.state = 0;
                    e.t = 0;
                }
                break;
        }
    }

    bool AtSevenRammerReset() => sevenStage == 4 && SevenCurrent.ramDoorPanel.gameObject.activeSelf &&
        SevenClear() && NearSeven(SevenCurrent.ramDoorBounds.center.x, SevenCurrent.portalY, 1.85f);
}
