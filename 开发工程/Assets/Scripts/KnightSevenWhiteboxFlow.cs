using UnityEngine;

public partial class KnightLevel
{
    enum SevenBriefing { None, LockedDoor, Spikes, Ram, Heal, Archive }
    const int SevenSpikesRead = 1, SevenRamRead = 2, SevenHealRead = 4, SevenBossIntroSeen = 8;
    const float SevenBossIntroStopX = 123.2f, SevenBossBarrierX = 120.4f;
    const float SevenBossIntroDuration = 6f, SevenEndingDuration = 7f;
    const float SevenBossWalkIn = 1.6f, SevenBossPanStart = 1.88f, SevenBossLatch = 1.42f, SevenBossArmorLock = 4.87f;
    float SevenBossIntroAge => SevenBossIntroDuration - sevenBossIntroRemaining;
    bool SevenBossEntrancePending => sevenStage == 7 && sevenCutTime > 0 && sevenCutSwapped && !SevenClear();
    bool SevenBossWalkingIn => sevenBossIntroRemaining > 0 && SevenBossIntroAge < SevenBossWalkIn;

    void StartSevenBossIntro()
    {
        sevenWhiteboxSeen |= SevenBossIntroSeen;
        sevenBossIntroRemaining = SevenBossIntroDuration;
        ClearSevenBufferedActions();
    }

    int sevenClearedRooms, sevenWhiteboxSeen, sevenArchivePage;
    SevenBriefing sevenBriefing;
    float sevenBossIntroRemaining, sevenEndingRemaining;
    bool sevenBossSaveAttempted, sevenRamPending;

    bool SevenPromptOpen => sevenBriefing != SevenBriefing.None || sevenOutskirtsLessonOpen;
    bool SevenWhiteboxInputLocked => R07PhaseLocked || sevenBriefing != SevenBriefing.None || sevenBossIntroRemaining > 0 || sevenEndingRemaining > 0;

    void ResetSevenWhiteboxRoom(SevenRoom room)
    {
        sevenBriefing = SevenBriefing.None;
        sevenBossIntroRemaining = sevenEndingRemaining = 0;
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
        sevenArchivePage = 0;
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
        if (sevenBriefing == SevenBriefing.Archive && ++sevenArchivePage < SevenEvidencePages[0].Length) return;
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
                BeginSevenCut(2, "Boss 已擊敗 · 返回地下門");
            }
            return true;
        }
        if (sevenCutTime != 0 || hp <= 0) return false;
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
        if (sevenEndingRemaining > 0)
        {
            float age = SevenEndingDuration - sevenEndingRemaining;
            string aftermath = age < 2.1f ? "R-07 的儲能結構迸裂。" :
                age < 4.5f ? "你倒在地上。活性血液滲入傷口，維持了微弱的呼吸。" : "何晉趕到，將你帶離地下。";
            SevenShade(age < 2.1f ? .38f : .78f);
            Text(340, 544, 600, 95, aftermath, 25);
            return;
        }

        string key = SevenGameKey("F");
        string archiveBody = sevenArchivePage == 0 ? SevenEvidencePages[0][0] + "\n\n持鑰匙從左門返回 D1。" :
            SevenEvidencePages[0][sevenArchivePage];
        var (title, body, action) = sevenBriefing switch
        {
            SevenBriefing.LockedDoor => ("D1 地下室", "門鎖住了。需要找到地下室鑰匙。", $"{key} 關閉"),
            SevenBriefing.Spikes => ("地刺", $"地刺升起時會造成傷害。按 {SevenGameKey("Space")} 跳過，或等地刺縮回。", $"{key} 關閉"),
            SevenBriefing.Ram => ("D2 破損門", $"走到怪物與門之間的橙線，引牠朝門衝撞。方向鎖定後跳開，或按 {SevenGameKey("Shift")} 閃避。", $"{key} 關閉"),
            SevenBriefing.Heal => ("恢復凝膠", sevenGel > 0 ? $"受傷時按 {SevenGameKey("Q")} 使用凝膠，恢復生命。" :
                "恢復凝膠已用盡。沿路尋找補給。", $"{key} 關閉"),
            _ => ("地下室鑰匙 · R-07 離線紀錄", archiveBody,
                $"{key} {(sevenArchivePage + 1 < SevenEvidencePages[0].Length ? "下一頁" : "關閉")}　　Esc 關閉")
        };
        SevenShade(.67f);
        NeonFill(new Rect(339, 193, 602, 334), new Color(.075f, .105f, .14f));
        NeonFill(new Rect(339, 193, 602, 3), SevenReady);
        Text(376, 224, 530, 53, title, 26, SevenReady);
        Text(376, 296, 530, 140, body, 23);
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
                if (x >= SevenCurrent.portalX - (SevenMapCatalog.RamDoorX - SevenMapCatalog.RamBaitX) || x < e.x - 1.25f && x >= e.x - 4.2f)
                {
                    e.face = x >= e.x ? 1 : -1;
                    e.state = 1;
                    e.t = 0;
                }
                break;
            case 1:
                if (e.t >= RamWindup)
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
                    ApplyPlayerDamage(tuning.ramDamage, fromEnemy: true);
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
