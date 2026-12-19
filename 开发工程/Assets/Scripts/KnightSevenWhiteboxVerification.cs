using System.Collections;
using UnityEngine;

public partial class KnightLevel
{
    void VerifyRecorderPlayback()
    {
        Assert(sevenBriefing == SevenBriefing.Archive && !sevenHasIdCard &&
            (sevenEvidence & SevenArchive) == 0 && SevenMission().Contains("投影"), "opening only plays the recorder");
        AdvanceSevenBriefing();
        RewindRecorder();
        Assert(sevenArchivePage == 0 && !sevenHasIdCard, "rewind reaches Chen without awarding the card");
        AdvanceSevenBriefing();
        DismissRecorderOrDoor();
        Assert(!sevenHasIdCard && !sevenDoorOpen && !sevenBacktracking && !MakeSevenSnapshot(SevenCheckpoint.Entrance, sevenGel).key,
            "early exit grants neither D1 access nor the return wave");
        InteractSeven();
        var dates = new[] { "03.07", "03.22", "04.19", "05.04" };
        Assert(SevenEvidencePages[0].Length == dates.Length, "the four recordings have separate dates");
        for (int i = 0; i < dates.Length; i++)
            Assert(SevenEvidencePages[0][i].Contains(dates[i]), "duty room evidence " + dates[i]);
        for (int i = 0; i < RecorderLines.Length; i++)
        {
            Assert(sevenBriefing == SevenBriefing.Archive && sevenArchivePage == i &&
                !sevenHasIdCard && !sevenBacktracking, "ID withheld through line " + i);
            AdvanceSevenBriefing();
        }
        Assert(sevenRoomRespawn.inventory.key && sevenRoomRespawn.inventory.keyReturn &&
            (sevenRoomRespawn.inventory.evidence & SevenArchive) != 0, "retry keeps the staff ID and log together");
        Assert(sevenBriefing == SevenBriefing.None && sevenHasIdCard && sevenBacktracking &&
            !sevenDoorOpen && (sevenEvidence & SevenArchive) != 0, "finishing the last line ejects the ID and saves the log");
    }

    SevenEnemy VerifySevenStageThreeEntry()
    {
        var guards = SevenCurrent.enemies.FindAll(e => e.appearance == SevenEnemyAppearance.KeyReturn);
        var active = SevenCurrent.enemies.FindAll(e => e.foe.hp > 0);
        Assert(sevenStage == 3 && !sevenHasIdCard && active.Count == 1 && active[0].ranged && !active[0].rammer &&
            active[0].appearance == SevenEnemyAppearance.FirstVisit && active[0].foe.root.gameObject.activeInHierarchy,
            "stage 3 starts with exactly one active first-visit shooter");
        Assert(guards.Count == 2 && guards.TrueForAll(e => !e.rammer && e.foe.hp == 0 && !e.foe.root.gameObject.activeSelf) &&
            guards.FindAll(e => e.ranged).Count == 1, "one melee and one ranged guard wait for the card return");
        return active[0];
    }

    IEnumerator VerifySevenWhiteboxFlow()
    {
        while (!PrepareSevenUnderground()) yield return null;
        VerifySevenBootWarnings();
        for (int stage = 2; stage <= 7; stage++)
        {
            var room = sevenRooms[stage - 1];
            Assert(room.stageArt != null && room.stageSprites.TryGetValue("background", out var background) &&
                background.texture.filterMode == FilterMode.Point, $"stage {stage} loads its point-filtered room art");
            var renderer = room.stageArt.Find("background").GetComponent<SpriteRenderer>();
            Vector3 scale = renderer.transform.lossyScale;
            float nativeWidth = renderer.sprite.rect.width / SevenMapCatalog.StageArtPixelsPerUnit(stage);
            Assert(Mathf.Abs(scale.x - scale.y) < .001f && Mathf.Abs(room.lastX - SevenArtLeft(room) - nativeWidth) < .001f,
                $"stage {stage} keeps the background pixel ratio and takes its width from the original canvas");
        }
        var loadingDoor = sevenRooms[3].stageArt.Find("d2-frame").GetComponent<SpriteRenderer>();
        var officeDoor = sevenRooms[4].stageArt.Find("d2-broken").GetComponent<SpriteRenderer>();
        float loadingDoorHeight = loadingDoor.sprite.bounds.size.y * loadingDoor.transform.lossyScale.y;
        float officeDoorHeight = officeDoor.sprite.bounds.size.y * officeDoor.transform.lossyScale.y;
        Assert(Mathf.Abs(loadingDoorHeight - officeDoorHeight) < .001f &&
            Mathf.Abs(230f * loadingDoor.transform.lossyScale.y / loadingDoor.sprite.pixelsPerUnit -
                133f / SevenMapCatalog.StagePixelsPerUnit) < .001f &&
            Mathf.Abs(sevenRooms[3].ramDoorBounds.height - loadingDoorHeight) < .001f,
            "D2 matches the adjoining doorway clearance, blocking height and office frame");
        int originalStage = sevenStage;
        sevenStage = 4;
        SevenCameraCenterRange(SevenCameraZoom, out float loadingZoom);
        sevenStage = 5;
        SevenCameraCenterRange(SevenCameraZoom, out float officeZoom);
        sevenStage = originalStage;
        Assert(Mathf.Abs(loadingZoom - officeZoom) < .001f,
            "loading and office render the same world-unit height on screen");
        int paintedBossTiers = 0;
        foreach (var sprite in sevenBossZone.GetComponentsInChildren<SpriteRenderer>(true))
            if (sprite.sprite != null && sprite.sprite.name.StartsWith("tier-") &&
                sprite.transform.parent.TryGetComponent<WhiteboxPlatform>(out var platform) &&
                Mathf.Abs(sprite.transform.position.y + sprite.sprite.bounds.max.y * sprite.transform.lossyScale.y -
                    platform.Surface.top) < .001f)
                paintedBossTiers++;
        Assert(paintedBossTiers == 8, "the eight painted boss platforms align with their playable surfaces");
        VerifySevenHeroSprites();
        VerifySevenDeathTransition();
        TickSevenDeath(.01f, true, true);
        Assert(sevenRestartRemaining == SevenRestartDelay && TickSevenDeath(SevenRestartDelay, true, false) &&
            hp > 0 && sevenStage == 1, "a fresh press after the death transition retries the current stage");
        Assert(SevenMission() == "調查黑影的動向", "the first objective investigates the shadow");
        VerifySevenOutskirts();
        Assert(SevenMission() == "調查黑影的動向", "reaching D1 alone does not reveal the locked door");
        Assert(sevenStage == 2 && !SevenExitOpen(), "Loading 1 starts with the forward portal closed");
        VisualSeven();
        PresentSeven();
        Assert(actorGlow != null && glowMaterial != null && glowMaterial.passCount == 3 &&
            System.Array.FindAll(cam.GetCommandBuffers(ActorGlowEvent),
                buffer => buffer.name == actorGlow.name && buffer.sizeInBytes > 0).Length == 1,
            "D1 uses a dedicated neon pass for actors");
        Assert(hero.sharedMaterial == SevenCurrent.actorMaterial && SevenCurrent.enemies.TrueForAll(enemy =>
            enemy.foe.hp <= 0 || enemy.sprite.sharedMaterial == SevenCurrent.actorMaterial),
            "entering D1 switches the hero and guards to the room lighting");
        VerifySevenBlade();
        SevenWalk(SevenCurrent.doorPosition.x);
        SevenInput(enterDoor: true);
        Assert(sevenCutTime == 0, "W alone cannot unlock D1");
        SevenInput(interact: true);
        float before = clock;
        SevenInput(1, enterDoor: true);
        Assert(sevenBriefing == SevenBriefing.LockedDoor && clock == before && !sevenDoorOpen && sevenCutTime == 0,
            "D1 access panel pauses combat and cannot be bypassed with W");
        SevenInput(interact: true);
        Assert(sevenBriefing == SevenBriefing.None && SevenMission() == "尋找員工 ID 卡" && SevenHint().Contains("值班室") &&
            (MakeSevenSnapshot(SevenCheckpoint.TutorialLanding, sevenGel).whiteboxSeen & SevenDoorInspected) != 0,
            "D1 inspection records the staff ID objective and directs the player to the office");

        VerifySevenLoadingFight(false);
        sevenParryImpactDirection = face;
        StartSevenCrescent();
        while (sevenCrescentContact < CrescentContactFrames.Length - 1)
            TickSevenCrescent(SevenStep);
        Assert(sevenCrescentShakeRemaining == 0, "crescent opening cuts have no finisher shake");
        while (sevenCrescentContact < CrescentContactFrames.Length)
            TickSevenCrescent(SevenStep);
        Assert(sevenCrescentShakeRemaining == CrescentShakeDuration, "the final crescent contact triggers the heavy shake");
        StopSevenCrescent();
        PlaceSevenPlayer(SevenCurrent.startX + 12, SevenCurrent.startY);
        SevenWait(20);
        sevenDirectionCueTime = sevenIdleForCue = sevenWrongWayForCue = 0;
        SevenWait(145);
        Assert(sevenDirectionCueTime == 0, "idle reminder waits for three seconds");
        SevenWait(8);
        Assert(sevenDirectionCueTime > 2, "idle player receives the route reminder");
        sevenDirectionCueTime = 0;
        for (int i = 0; i < 45; i++) SevenInput(-1);
        Assert(sevenDirectionCueTime == 0, "a brief detour does not prompt");
        for (int i = 0; i < 10; i++) SevenInput(-1);
        Assert(sevenDirectionCueTime > 1.9f, "walking away for one second after the clear prompts the route");
        SevenPortal(3, "Loading 1 connects to ranged encounter");
        yield return VerifySevenRouteFromStageThree(reloadSaves: false);
        OpenSevenRoom(1);
        VisualSeven();
        PresentSeven();
        Assert(actorGlow == null && glowMaterial == null &&
            !System.Array.Exists(cam.GetCommandBuffers(ActorGlowEvent), buffer => buffer.name == ActorGlowName),
            "returning outdoors removes the indoor glow before the next frame");
        Debug.Log($"WHITEBOX_FLOW_OK checks={passedChecks} failed={failedChecks}");
        Application.Quit();
    }

    // Both command-line suites must exercise the same authored encounters and return waves.
    IEnumerator VerifySevenRouteFromStageThree(bool reloadSaves)
    {
        var shooter = VerifySevenStageThreeEntry();
        Assert(SevenCurrent.traps.Count == 12 && SevenCurrent.traps.TrueForAll(trap => trap.module.width > 0),
            "stage 3 loads both raised spikes and ten floor strips");
        SevenWalk(SevenCurrent.startX + 1);
        long savedBeforeRestart = ReadSevenSlot(SevenAutomaticSlot, out _).savedAt;
        SetSevenScreen(SevenScreen.Pause);
        SelectSevenPause(6);
        Assert(sevenScreen == SevenScreen.Confirm, "pause menu asks to restart this room");
        sevenConfirm.Invoke();
        sevenConfirm = null;
        Assert(sevenStage == 3 && sevenScreen == SevenScreen.Play && Mathf.Abs(x - SevenCurrent.startX) < .01f &&
            shooter.foe.hp == shooter.foe.maxHP &&
            ReadSevenSlot(SevenAutomaticSlot, out _).savedAt == savedBeforeRestart,
            "room restart restores the stage-three entry and preserves the disk checkpoint");
        VerifySevenShotVisibility();
        float trapBriefingX = SevenCurrent.traps[0].module.transform.position.x - 3f;
        for (int i = 0; i < 120 && x < trapBriefingX; i++) SevenInput(1);
        float before = SevenCurrent.traps[0].time;
        SevenInput(1);
        Assert(sevenBriefing == SevenBriefing.Spikes && SevenCurrent.traps[0].time == before, "spike briefing freezes trap timing");
        Assert(previousX == x && previousY == y && SevenDodgeRenderX(0) == SevenDodgeRenderX(1),
            "moving into the spike prompt holds the same position across render frames");
        SevenInput(interact: true);
        SevenWhiteboxCrossSpikes(1);
        SevenWhiteboxFight(shooter.foe);
        Assert(SevenClear() && SevenExitOpen(), "defeating the shooter opens the stage 3 exit without activating return guards");
        SevenPortal(4, "ranged encounter connects to Loading 2");
        SevenInput();
        var rammer = SevenCurrent.enemies[0].foe;
        SevenWhiteboxWalk(SevenCurrent.ramDoorBounds.center.x - 2.2f);
        VisualSeven();
        Assert(sevenBriefing == SevenBriefing.None && !rammer.root.gameObject.activeSelf && !SevenClear(),
            "D2 remains blocked and the rammer is absent during the approach");
        for (int i = 0; i < 30 && sevenBriefing == SevenBriefing.None; i++) SevenInput(1);
        Assert(sevenBriefing == SevenBriefing.Ram && rammer.root.gameObject.activeSelf && rammer.hp == rammer.maxHP,
            "reaching D2 reveals its rammer and instructions");
        SevenInput(interact: true);
        // Approach from the left to exercise killing the rammer without hitting the door.
        PlaceSevenPlayer(rammer.home - 1.4f, rammer.y);
        SevenWhiteboxFight(rammer);
        Assert(!SevenExitOpen(), "an ordinary attack cannot open D2");
        SevenWhiteboxWalk(27.7f);
        int beforeHP = hp, supplies = sevenGel;
        SevenInput(interact: true);
        Assert(SevenCurrent.exitGate == null && SevenCurrent.portalX == SevenCurrent.ramDoorBounds.center.x,
            "the broken D2 opening is the sole forward exit");
        Assert(rammer.hp == rammer.maxHP && hp == beforeHP && sevenGel == supplies, "F resets only the D2 encounter");
        bool sawChargeWalk = false;
        for (int i = 0; i < 300 && !SevenExitOpen(); i++)
        {
            if (rammer.state == 2)
            {
                var actor = SevenCurrent.enemies[0];
                PresentSevenMob(actor);
                sawChargeWalk |= actor.art == rangedArt && System.Array.IndexOf(rangedArt.walk, actor.sprite.sprite) >= 0;
            }
            bool dodge = rammer.state == 2 && rammer.x > x - 3.1f && rammer.x < x && sevenDodgeCooldown <= 0;
            SevenInput(dodge ? -1 : 0, jump: dodge && grounded, held: dodge, dodge: dodge,
                interact: sevenBriefing != SevenBriefing.None);
        }
        Assert(sawChargeWalk, "D2 charge plays the ranged monster walk cycle");
        Assert(SevenExitOpen() && !SevenCurrent.ramDoorPanel.gameObject.activeSelf && hp > 0, "a rightward charge destroys D2 and its collision");
        SevenPortal(5, "D2 connects to duty room");
        VisualSeven();
        PresentSeven();
        yield return null;
        ScreenCapture.CaptureScreenshot(RootPath + "stage-five-scale.png");
        yield return null;
        SevenWhiteboxBack(4);
        Assert(SevenExitOpen() && !sevenHasIdCard && !rammer.root.gameObject.activeSelf && !sevenRamPending,
            "returning to D2 keeps the door open and the rammer absent");
        SevenPortal(5, "the duty room can be revisited before getting the ID card");

        SevenInput(parry: true);
        Assert(sevenParry >= 0, "K remains available in the office");
        SevenWait(30);
        SevenInput(attack: true);
        Assert(atk >= 0 && !SevenCurrent.hasExit, "J remains available and the office has no shortcut exit");
        SevenWait(40);
        sevenGel = 0;
        Assert(SaveSevenManually(2) && sevenGel == SevenMaximumGel &&
            ReadSevenSlot(2, out _).gel == SevenMaximumGel, "manual save refills and records three bottles");
        sevenGel = supplies = 1;
        var deskArt = SevenCurrent.stageArt.Find("desk").GetComponent<SpriteRenderer>();
        var device = SevenCurrent.recorder.GetComponent<SpriteRenderer>();
        Vector3 deskImageSize = Vector3.Scale(deskArt.sprite.bounds.size, deskArt.transform.lossyScale);
        float tabletop = deskArt.transform.position.y + deskImageSize.y * (.5f - 225f / 345f);
        float tabletopCenterX = deskArt.transform.position.x + deskImageSize.x * (252f / 608f - .5f);
        Assert(Mathf.Abs(device.transform.position.x - tabletopCenterX) < .02f &&
            device.bounds.min.y >= tabletop && device.bounds.min.y < tabletop + .1f &&
            recorderProjection != null && recorderChen != null && staffCard != null,
            "recorder sits on the desk and loads both portraits and the ID art");
        SevenWalk(SevenCurrent.recorder.position.x);
        Assert(grounded && CanReadNewRecorder() && sevenRecorderPromptPower > 0,
            "the office recorder is reachable from the floor");
        SevenInput(interact: true);
        VerifyRecorderPlayback();
        Assert(SevenMission() == "帶 ID 卡返回地下室 D1", "the ID switches the objective to D1");
        SevenInput(interact: true);
        Assert(sevenArchivePage == 0 && sevenBriefing == SevenBriefing.Archive, "the recorder can replay");
        sevenMessageTime = 0;
        for (int i = 0; i < RecorderLines.Length; i++) SevenInput(interact: true);
        Assert(sevenBriefing == SevenBriefing.None && sevenHasIdCard && sevenMessageTime == 0,
            "replay leaves one ID card and no second reward");
        if (reloadSaves)
        {
            VerifySevenKeyReturnSave();
            supplies = sevenGel;
        }
        SevenWhiteboxBack(4);
        Assert(!SevenCurrent.ramDoorPanel.gameObject.activeSelf, "D2 stays broken on the return");
        var returnGuards = SevenCurrent.enemies.FindAll(e => e.foe.hp > 0);
        Assert(returnGuards.Count == 2 && returnGuards.TrueForAll(e => e.appearance == SevenEnemyAppearance.KeyReturn && !e.ranged),
            "the two D2 return guards replace the rammer");
        returnGuards.Sort((a, b) => b.foe.x.CompareTo(a.foe.x));
        foreach (var guard in returnGuards) SevenWhiteboxFight(guard.foe);
        Assert(SevenClear() && SevenExitOpen(), "clearing the guards reopens the passage");
        SevenWhiteboxBack(3);
        var returning = SevenCurrent.enemies.FindAll(e => e.foe.hp > 0);
        Assert(sevenHasIdCard && shooter.foe.hp == 0 && !shooter.foe.root.gameObject.activeSelf &&
            returning.Count == 2 && returning.TrueForAll(e => e.appearance == SevenEnemyAppearance.KeyReturn &&
                !e.rammer && e.foe.root.gameObject.activeInHierarchy) && returning.FindAll(e => e.ranged).Count == 1,
            "stage 3 card return activates one melee and one ranged guard, keeping the original shooter defeated");
        SevenWhiteboxCrossSpikes(-1);
        Assert(SevenClear() && returning.TrueForAll(e => sevenReturnDefeated.Contains(e.mapId)),
            "stage 3 records both card-return kills");
        SevenWhiteboxBack(2);
        VerifySevenLoadingFight(true);
        Assert(message.Contains("D1") && SevenMission().Contains("刷"), "return combat points back to D1");
        if (reloadSaves) VerifySevenReturnReentry();
        Assert(sevenCheckpoint.checkpoint == SevenCheckpoint.Entrance, "return preserves the entrance checkpoint");
        SevenWalk(SevenCurrent.doorPosition.x);
        SevenWait(16);
        Assert(!sevenDoorOpen && sevenCutTime == 0 && sevenDoorPromptPower == 1 &&
            SevenUndergroundDoorPrompt() == ("刷卡開門", "F") && SevenMission() == "在 D1 刷員工 ID 卡",
            "touching the door with the staff ID offers interaction without unlocking");
        SevenInput(enterDoor: true);
        Assert(sevenCutTime == 0 && !sevenDoorOpen, "W still needs an F unlock after receiving the staff ID");
        SevenInput(interact: true, enterDoor: true);
        Assert(SevenUndergroundDoorOpening && sevenCutTime == 0, "F starts opening without travelling");
        SevenInput(enterDoor: true);
        SevenWait(50);
        Assert(SevenUndergroundDoorReady && sevenCutTime == 0, "opening completes while an early W is ignored");
        Assert(!SevenCurrent.doorVisual.gameObject.activeSelf && SevenCurrent.doorOpenArt.enabled &&
            SevenCurrent.doorOpenArt.sprite.name == "d1-open" && SevenMission() == "進入地下通道",
            "unlocking D1 displays the original open entrance and the new objective");
        SevenInput(enterDoor: true);
        SevenWait(65);
        Assert(sevenStage == 6 && SevenCurrent.enemies.Count == 3 && SevenCurrent.savePoints.Count == 1 &&
            sevenCheckpoint.checkpoint == SevenCheckpoint.Entrance, "D1 leads to three basement fights and one terminal");
        var supply = SevenCurrent.gels.Find(item => item.key == "gel/underground-supply");
        var support = SevenCurrent.stageArt.Find("left-support");
        Assert(supply != null && Mathf.Abs(supply.hitbox.center.x - support.position.x) < .02f &&
            supply.visual.sprite.texture.name == "potion" && supply.visual.gameObject.activeSelf,
            "the potion sits beneath the first cross-brace on entering the basement");
        Assert(supply.visual.sprite.pixelsPerUnit == 32 && supply.halo.sprite != null &&
            supply.halo.sortingOrder < supply.visual.sortingOrder &&
            supply.halo.bounds.min.y >= SevenCurrent.startY - .03f &&
            supply.halo.bounds.max.y < SevenCurrent.startY + 122f / SevenMapCatalog.StagePixelsPerUnit,
            "the enlarged potion and its neon ring fit beneath the raised platform");
        SevenWhiteboxWalk(SevenCurrent.startX + 2.4f);
        Assert(sevenGel == supplies && liftTime == 0, "the entrance leaves the supply and elevator untouched");
        var basementGuards = SevenCurrent.enemies.FindAll(e => e.foe.hp > 0);
        basementGuards.Sort((a, b) => a.foe.home.CompareTo(b.foe.home));
        Assert(basementGuards.Count == 3 && basementGuards[1].ranged, "the basement shooter guards the middle ledge");
        SevenWhiteboxFight(basementGuards[0].foe);
        SevenWhiteboxFight(basementGuards[1].foe);
        // Drop past the right lip to fight the guard outside the low passage.
        SevenWhiteboxWalk(SevenMapCatalog.StageArtX(6, 1300, lift.transform.position.x));
        SevenWait(35);
        SevenWhiteboxFight(basementGuards[2].foe);
        SevenWhiteboxWalk(supply.hitbox.center.x + 2.2f);
        ResetSevenCamera();
        VisualSeven();
        PresentSeven();
        yield return null;
        ScreenCapture.CaptureScreenshot(RootPath + "stage-six-potion.png");
        yield return null;
        // Reloading the office save fills the inventory. Heal after the fight to free a slot.
        if (sevenGel == SevenMaximumGel) UseSevenGel();
        supplies = sevenGel;
        SevenWhiteboxWalk(supply.hitbox.center.x);
        Assert(grounded && Mathf.Abs(y - SevenCurrent.startY) < .05f && !supply.visual.gameObject.activeSelf &&
            !supply.halo.gameObject.activeInHierarchy && sevenGel == Mathf.Min(SevenMaximumGel, supplies + 1) && sevenCheckpoint.checkpoint == SevenCheckpoint.Entrance,
            "walking back under the ledge collects one potion on the ground without changing checkpoint");
        var cabin = lift.transform.Find("lift");
        Assert(cabin != null, "the lift has the authored cabin sprite on its moving root");
        var cabinArt = cabin.GetComponent<SpriteRenderer>();
        float treadFromCenter = (cabinArt.sprite.rect.height * .5f - SevenLiftCabinDeckRow) /
            SevenMapCatalog.StagePixelsPerUnit;
        SevenWhiteboxWalk(lift.transform.position.x);
        bool matchedTreadDuringRide = true;
        for (int i = 0; i < 680 && y < sevenUpperY - .03f; i++)
        {
            SevenInput();
            PresentSeven();
            matchedTreadDuringRide &= grounded &&
                Mathf.Abs(hero.transform.position.y - (cabin.position.y + treadFromCenter)) < .001f;
        }
        Assert(grounded && y >= sevenUpperY - .03f, $"the player rides the elevator to the upper landing, y={y:F2}");
        Assert(matchedTreadDuringRide, "the player's visible feet stay on the cabin tread throughout the ride");
        SevenInput(1, jump: true, held: true);
        for (int i = 0; i < 44; i++) SevenInput(1, held: true);
        Assert(liftCrossed && y >= sevenUpperY - .05f, $"the player jumps across the shaft, x={x:F2}, y={y:F2}");
        SevenWhiteboxWalk(sevenSaveX);
        Assert(sevenSaved && SevenSaveState == 1 && hp == tuning.playerHP && SevenCurrent.portalX > sevenSaveX &&
            sevenCheckpoint.checkpoint == SevenCheckpoint.BossDoor, "the upper checkpoint activates automatically");
        SevenPortal(7, "the saved upper walkway connects to the boss arena");

        before = clock;
        SevenInput(1, attack: true, dodge: true);
        Assert(sevenBossIntroRemaining > 0 && !bossEngaged && clock == before, "the intro holds R-07, player and world");
        VisualSeven();
        Assert(!SevenCurrent.arenaGate.gameObject.activeSelf, "the arena gate stays open during the pan");
        SevenWait(310);
        VisualSeven();
        Assert(bossEngaged && sevenBossIntroRemaining == 0 && SevenCurrent.arenaGate.gameObject.activeSelf,
            "the intro then enables combat and closes the arena gate");
        Assert(hp == tuning.playerHP && SevenCurrent.enemies[0].foe.hp == SevenBossMaxHealth,
            "R-07 enters at full strength without a room-wide hit");
        if (reloadSaves) VerifySevenLethalPalm();
        RetrySeven();
        Assert(sevenStage == 7 && sevenSaved && hp == tuning.playerHP && sevenGel == SevenMaximumGel,
            "Boss retry stays in the arena with its entry supplies");
        Assert(sevenBossIntroRemaining > 0 && !bossEngaged, "a new entry from the checkpoint plays the boss introduction");
        if (reloadSaves)
        {
            BeginSeven(true);
            Assert(sevenStage == 6 && Mathf.Abs(x - sevenSaveX) < .01f && sevenDoorOpen,
                "Continue restores the persisted Boss-door checkpoint");
            SevenPortal(7, "retry re-enters the arena through the same portal");
        }
        SevenWait(310);
        Assert(bossEngaged && sevenBossIntroRemaining == 0, "combat becomes available after the retry introduction");
        var bossActor = SevenCurrent.enemies[0];
        var boss = bossActor.foe;
        VisualSeven();
        Assert(boss.root.Find("R-07 body").GetComponent<SpriteRenderer>().sharedMaterial == SevenCurrent.actorMaterial &&
            boss.root.Find("R-07 axe").GetComponent<SpriteRenderer>().sharedMaterial == SevenCurrent.actorMaterial &&
            boss.root.Find("R-07 flame arc").GetComponent<SpriteRenderer>().sharedMaterial != SevenCurrent.actorMaterial,
            "R-07 and the axe follow the arena lamp while the flame stays emissive");
        bool bossTrailObserved = false;
        var previousRandomState = Random.state;
        Random.InitState(507); // Reproduce the boss skill groups in the route test.
        for (int i = 0; i < 5200 && hp > 0 && boss.hp > 0; i++)
        {
            float delta = boss.x - x;
            bool swing = Mathf.Abs(delta) < 1.75f && Mathf.Abs(y - boss.y) < .9f;
            bool danger = boss.state == 1 && boss.t > BossWindup(boss) - .18f;
            if (sevenGel > 0 && hp < 70 && !SevenWhiteboxInputLocked && sevenHitStop == 0) UseSevenGel();
            float move = swing && face == Mathf.Sign(delta) ? 0 : Mathf.Sign(delta);
            bool beamDodge = false;
            if (BossIsBeam(boss) && (boss.state == 1 || boss.state == 2) && boss.t >= R07BeamLock)
            {
                Rect column = BossBeamBox(boss.beamTargetX, R07BeamStart + .09f);
                if (boss.beamSplit && !column.Overlaps(PlayerBody()))
                {
                    column = BossBeamBox(boss.beamExtras.x, R07BeamStart + .09f);
                    if (!column.Overlaps(PlayerBody())) column = BossBeamBox(boss.beamExtras.y, R07BeamStart + .09f);
                }
                if (column.Overlaps(PlayerBody()))
                {
                    move = x <= column.center.x ? -1 : 1;
                    beamDodge = boss.t >= R07BeamStart - .18f;
                }
            }
            bool parry = danger && BossCanBeParried(boss) && Mathf.Abs(delta) < 2.5f &&
                sevenParryCooldown <= 0 && atk < 0;
            bool cannon = BossMove(boss) == R07Move.Ultimate && (boss.state == 1 || boss.state == 2);
            if (cannon && delta * boss.face < .7f) move = -boss.face; // Only move until behind the muzzle.
            int beforeBossHit = boss.hp;
            SevenInput(move,
                jump: grounded && y < boss.y - .8f && Mathf.Abs(delta) < 3f,
                held: true, dodge: beamDodge || danger && !parry && !BossIsBeam(boss) && !cannon,
                parry: parry, attack: SevenParryHoldsInput || swing && !danger,
                interact: sevenBriefing != SevenBriefing.None);
            if (boss.hp < beforeBossHit) bossTrailObserved |= bossActor.health.Trail >= beforeBossHit;
            bossActor.health.Tick(SevenStep, boss.maxHP);
        }
        Random.state = previousRandomState;
        Assert(bossTrailObserved, "actual Boss damage leaves the previous health in the yellow trail");
        Assert(hp > 0 && boss.hp == 0, $"R-07 is beatable via ordinary combat, hp={hp}, boss={boss.hp}");
        Assert(SevenExitOpen(), "defeating R-07 opens the exit");
        VerifySevenCombatStatus();
        if (reloadSaves) VerifySevenArenaCoin();
        for (int i = 0; i < 480 && sevenEndingRemaining == 0; i++) SevenInput(1);
        Assert(sevenEndingRemaining > 0 && !sevenComplete, "the victory exit begins the credits fade");
        Assert(sevenMainLogo != null && sevenPixelFont != null, "credits load the game logo and pixel typeface");
        string creditText = "［］製作團隊" + SevenThanksHeading + SevenThanksCredit.name + SevenThanksCredit.role +
            "ATB-507 期末作品感謝遊玩";
        foreach (var credit in SevenTeamCredits) creditText += credit.name + credit.role;
        foreach (char c in new System.Collections.Generic.HashSet<char>(creditText))
            Assert(char.IsWhiteSpace(c) || sevenPixelFont.HasCharacter(c), $"pixel credits can display {c}");
        SevenWait(Mathf.CeilToInt((SevenCreditsRollStart + SevenCreditsRollDuration) / SevenStep));
        Assert(sevenStage == 7 && sevenEndingRemaining > 2 && !sevenComplete,
            "the final thanks stays on screen before returning to Results");
        SevenWait(Mathf.CeilToInt(sevenEndingRemaining / SevenStep) + 1);
        Assert(sevenStage == 2 && sevenComplete && sevenScreen == SevenScreen.Results &&
            sevenCheckpoint.checkpoint == SevenCheckpoint.Complete, "the credits save completion and show Results");
        Assert(SevenSaveState == 2 && Mathf.Abs(x - SevenHubSpawn) < .01f && sevenDoorOpen &&
            sevenEvidence == (SevenArchive | SevenFootage | SevenSample), "completion restores the hub with all evidence");
        if (reloadSaves)
        {
            Assert(coins.TrueForAll(coin => coin.taken) && CoinStateConsistent() &&
                ReadSevenSlot(SevenAutomaticSlot, out _).coinMask == (1 << SevenCoinTotal) - 1,
                $"the completion save records all base coins and the route collects all placed coins ({coinsTaken}/{coins.Count})");
        }
        OpenSevenEvidence(SevenScreen.Results);
        BackSevenScreen();
        Assert(sevenScreen == SevenScreen.Results, "evidence opened from results returns to results");
    }

    void VerifySevenBlade()
    {
        var original = hero.sprite;
        bool wasLeft = hero.flipX;
        Vector3 position = hero.transform.position;
        hero.transform.position = new Vector3(SevenCurrent.doorPosition.x, SevenCurrent.startY - SevenHeroFeetRenderOffset, position.z);
        hero.sprite = System.Array.Find(Resources.LoadAll<Sprite>(SevenHeroResources + "idle"), s => s.name == "idle-01");
        hero.flipX = false;
        PresentSevenBlade(SevenCurrent);
        var right = bladeBounce[1];
        hero.flipX = true;
        PresentSevenBlade(SevenCurrent);
        Assert(right.z > 0 && right.x > hero.transform.position.x &&
            Mathf.Abs(right.x + bladeBounce[1].x - 2 * hero.transform.position.x) < .001f,
            "the reflected light mirrors with the blade");
        hero.sprite = System.Array.Find(Resources.LoadAll<Sprite>(SevenHeroResources + "attack-3"), s => s.name == "attack-3-04");
        PresentSevenBlade(SevenCurrent);
        Assert(bladeBounce[2].z > right.z && bladeBounce[2].z > .9f,
            "the tip lights the floor most strongly during a downward slash");
        hero.transform.position += Vector3.up * 1.8f;
        PresentSevenBlade(SevenCurrent);
        Assert(System.Array.TrueForAll(bladeBounce, v => v.z == 0), "the floor reflection fades when the sword is high");
        hero.sprite = System.Array.Find(Resources.LoadAll<Sprite>(SevenHeroResources + "attack-1"), s => s.name == "attack-1-02");
        PresentSevenBlade(SevenCurrent);
        var properties = new MaterialPropertyBlock();
        hero.GetPropertyBlock(properties);
        Assert(properties.GetVector(OverheadHairId).y == hero.sprite.rect.yMax - 60,
            "the overhead pose excludes the fringe below the blade");
        hero.sprite = System.Array.Find(Resources.LoadAll<Sprite>(SevenHeroResources + "death"), s => s.name == "death-06");
        PresentSevenBlade(SevenCurrent);
        hero.GetPropertyBlock(properties);
        Assert(properties.GetFloat(IsHeroId) == 1 && properties.GetVector(BladeLineId) == Vector4.zero &&
            System.Array.TrueForAll(bladeBounce, v => v.z == 0),
            "a pose without a blade cannot turn hair highlights into light sources");
        hero.sprite = original;
        hero.flipX = wasLeft;
        hero.transform.position = position;
        PresentSevenBlade(SevenCurrent);
    }

    void VerifySevenHeroSprites()
    {
        BeginSevenWithControlsForVerification();
        VisualSeven();
        PresentSeven();
        Assert(actorGlow == null && glowMaterial == null && bladeLine == Vector4.zero, "the outdoor room keeps its original sword and lighting");
        Assert(hero.sprite.name == "idle-01" && hero.sprite.texture.filterMode == FilterMode.Point &&
            hero.sprite.pivot == new Vector2(80, 24), "the new hero loads point-filtered sprites with the feet pivot");

        SevenInput(1);
        VisualSeven();
        heroAnim.Update(0);
        Sprite run = hero.sprite;
        heroAnim.Update(.12f);
        Assert(animState == "Run" && run.name.StartsWith("run-") && hero.sprite != run,
            "moving plays the new run frames");

        PlaceSevenPlayer(SevenCurrent.startX, SevenCurrent.startY);
        SevenInput(crouch: true);
        VisualSeven();
        Assert(hero.sprite.name == "crouch-01", "crouch enters with the new low pose");
        for (int i = 0; i < 8; i++) SevenInput(crouch: true);
        VisualSeven();
        heroAnim.Update(0);
        Sprite crouchIdle = hero.sprite;
        Assert(animState == "CrouchIdle" && crouchIdle.name == "crouch-idle-01" &&
            hero.transform.localScale == Vector3.one * SevenStandingHeroScale,
            "holding crouch changes from the entry frame to the low idle at full proportions");
        heroAnim.Update(2.42f);
        Assert(hero.sprite.name == "crouch-idle-02", "held crouch blinks while staying in the same pose");
        SevenInput(1, crouch: true);
        VisualSeven();
        heroAnim.Update(0);
        Sprite crouchWalk = hero.sprite;
        heroAnim.Update(.14f);
        Assert(animState == "CrouchWalk" && crouchWalk.name == "crouch-walk-01" &&
            hero.sprite.name == "crouch-walk-02", "walking while crouched cycles dedicated steps");
        SevenInput(crouch: true);
        VisualSeven();
        heroAnim.Update(0);
        Assert(animState == "CrouchIdle" && hero.sprite == crouchIdle, "stopping with crouch held returns to low idle");
        SevenInput();
        VisualSeven();
        Assert(animState == "CrouchRise" && hero.sprite.name == "crouch-04", "releasing crouch plays the rise");
        SevenWait(7);
        VisualSeven();
        heroAnim.Update(0);
        Assert(animState == "Idle", "rise returns to standing idle");

        PlaceSevenPlayer(SevenCurrent.startX, SevenCurrent.startY);
        SevenInput(jump: true, held: true);
        VisualSeven();
        Assert(hero.sprite.name == "jump-01", "jump starts with takeoff art");
        bool sawFall = false;
        for (int i = 0; i < 90 && !grounded; i++)
        {
            SevenInput(held: true);
            VisualSeven();
            sawFall |= animState == "Fall" && hero.sprite.name == "jump-05";
        }
        Assert(sawFall && grounded && animState == "Land" && hero.sprite.name == "jump-06",
            "jump uses distinct fall and landing frames as physics changes phase");

        float dodgeDistance = tuning.dodgeSpeed * tuning.dodgeDuration;
        PlaceSevenPlayer(SevenCurrent.entryX + dodgeDistance + .35f, SevenCurrent.startY);
        float dodgeStart = x;
        SevenInput(-1, dodge: true);
        SevenInput();
        VisualSeven();
        Assert(x == dodgeStart && hero.sprite.name == "dodge-02", "dodge charges in place");
        SevenInput();
        sevenTesting = false;
        accumulator = SevenStep * .5f;
        VisualSeven();
        PresentSeven();
        Assert(hero.sprite.name == "dodge-02" && sevenHeroDodgeLaunch.sprite == null &&
            Mathf.Abs(hero.transform.position.x - dodgeStart) < .001f,
            "interpolated dodge stays in place until its blue frame");
        accumulator = SevenStep * .9f;
        VisualSeven();
        PresentSeven();
        Assert(hero.sprite.name == "dodge-03" && hero.transform.position.x < dodgeStart &&
            sevenHeroDodgeLaunch.sprite != null && sevenHeroDodgeLaunch.flipX,
            "interpolated dodge starts moving on its first blue frame");
        Vector3 launchOrigin = sevenHeroDodgeLaunch.transform.position;
        sevenTesting = true;
        accumulator = 0;
        SevenWait(5);
        VisualSeven();
        float dodgeTravelAtEightTicks = dodgeStart - x;
        Assert(animState == "Roll" && hero.sprite.name == "dodge-04" && sevenHeroDodgeTrail.sprite != null &&
            hero.flipX && sevenHeroDodgeTrail.flipX, "the ordinary dodge plays its middle blue frame at the shared pace");
        Assert(sevenHeroDodgeLaunch.sprite != null && sevenHeroDodgeLaunch.transform.position == launchOrigin &&
            x < launchOrigin.x - 1, "dodge launch dust stays at the planted foot as the player travels");
        Sprite heldDash = hero.sprite, heldTrail = sevenHeroDodgeTrail.sprite;
        Sprite heldDust = sevenHeroDodgeLaunch.sprite;
        paused = true;
        SevenWait(7);
        VisualSeven();
        Assert(hero.sprite == heldDash && sevenHeroDodgeTrail.sprite == heldTrail && sevenHeroDodgeLaunch.sprite == heldDust,
            "pause holds the dash pose, trail, and launch dust");
        paused = false;
        SevenWait(5);
        VisualSeven();
        float dodgeEnd = x;
        Assert(hero.sprite.name == "dodge-06" && Mathf.Abs(dodgeStart - x - dodgeDistance) < .001f,
            $"the ordinary dodge completes its original travel distance on entering recovery ({dodgeStart - x:F3}/{dodgeDistance:F3})");
        sevenTesting = false;
        accumulator = SevenStep * .4f;
        VisualSeven();
        PresentSeven();
        Assert(hero.sprite.name == "dodge-05" && hero.transform.position.x > dodgeEnd,
            "rendering still moves during the last blue frame");
        accumulator = SevenStep * .9f;
        VisualSeven();
        PresentSeven();
        Assert(hero.sprite.name == "dodge-06" && Mathf.Abs(hero.transform.position.x - dodgeEnd) < .001f,
            "rendering has already stopped when the first recovery frame appears");
        sevenTesting = true;
        accumulator = 0;
        Assert(DodgeInvulnerable(), "the original invulnerability still covers early dodge recovery");
        SevenWait(6);
        VisualSeven();
        Assert(roll >= 0 && hero.sprite.name == "dodge-07" && x == dodgeEnd,
            "dodge recovery plays in place through the nineteenth fixed tick");
        SevenInput();
        VisualSeven();
        PresentSeven();
        Assert(roll < 0 && animState == "Idle" && hero.sprite.name == "idle-01" &&
            sevenHeroDodgeTrail.sprite == null && sevenHeroDodgeLaunch.sprite == null &&
            Mathf.Abs(hero.transform.position.x - dodgeEnd) < .001f,
            "the ordinary dodge ends on the twentieth fixed tick");
        SevenWait(3);
        Assert(x == dodgeEnd, "neutral input adds no motion after dodge recovery");

        PlaceSevenPlayer(SevenCurrent.entryX + dodgeDistance + .35f, SevenCurrent.startY);
        float slideStart = x;
        SevenInput(-1, crouch: true, dodge: true);
        SevenInput(crouch: true);
        VisualSeven();
        Assert(x == slideStart && sevenHeroDodgeLaunch.sprite == null, "slide charges in place without launch dust");
        SevenInput(crouch: true);
        VisualSeven();
        Vector3 slideLaunchOrigin = sevenHeroDodgeLaunch.transform.position;
        Assert(sevenHeroDodgeLaunch.sprite == sevenHeroLaunchFrames[0] && sevenHeroDodgeLaunch.flipX &&
            Mathf.Abs(slideLaunchOrigin.x - (slideStart + .4f)) < .001f,
            "grounded slide starts the mirrored launch dust on its first blue frame");
        for (int i = 0; i < 5; i++) SevenInput(crouch: true);
        VisualSeven();
        Assert(animState == "Slide" && hero.sprite.name == "slide-04" && sevenHeroDodgeTrail.sprite != null &&
            sevenHeroDodgeTrail.flipX &&
            hero.transform.localScale == Vector3.one * SevenStandingHeroScale,
            "crouch dodge selects the low slide and trail at the original sprite proportions");
        Assert(Mathf.Abs(slideStart - x - dodgeTravelAtEightTicks) < .001f &&
            x < slideLaunchOrigin.x - 1f && sevenHeroDodgeLaunch.transform.position == slideLaunchOrigin &&
            sevenHeroDodgeLaunch.sprite != null && sevenHeroDodgeLaunch.sprite != sevenHeroLaunchFrames[0],
            "slide matches dodge travel pace and its dust animates at the original ground position");
        for (int i = 0; i < 5; i++) SevenInput(crouch: true);
        VisualSeven();
        float slideEnd = x;
        Assert(hero.sprite.name == "slide-06" && Mathf.Abs(slideStart - x - dodgeDistance) < .001f,
            "the slide reaches its original full distance when the blue poses end");
        for (int i = 0; i < 6; i++) SevenInput(crouch: true);
        Assert(roll >= 0 && x == slideEnd, "slide is still recovering on the nineteenth fixed tick");
        SevenInput(crouch: true);
        VisualSeven();
        Assert(roll < 0 && x == slideEnd && animState == "CrouchIdle" && sevenHeroDodgeLaunch.sprite == null,
            "slide and dodge both finish on the twentieth fixed tick");

        PlaceSevenPlayer(SevenCurrent.startX, SevenCurrent.startY);
        SevenInput(parry: true);
        VisualSeven();
        Assert(animState == "Block" && hero.sprite.name == "block-01", "parry uses the new guard");
        PlaceSevenPlayer(SevenCurrent.startX, SevenCurrent.startY);
        ApplyPlayerDamage(1);
        VisualSeven();
        Assert(animState == "Hurt" && hero.sprite.name == "hurt-01", "damage selects the new recoil");
        Assert(sevenHeroHitFlashMaterial != null && sevenHeroHitFlashMaterial.shader.isSupported &&
            hero.sharedMaterial == sevenHeroHitFlashMaterial && hero.color == Color.white,
            "the impact uses the solid white sprite effect");
        float hitX = x, hitClock = clock;
        SevenWait(5);
        SevenInput(1);
        VisualSeven();
        Assert(x == hitX && clock == hitClock && sevenHitStop == 0 && hero.sharedMaterial == sevenHeroHitFlashMaterial,
            "the full sprite flashes while the world holds for six fixed ticks");
        SevenInput();
        Assert(clock > hitClock, "simulation resumes on the tick after the hit stop");
        SevenWait(50);
        VisualSeven();
        Assert(hero.sharedMaterial == sevenHeroNormalMaterial, "the outdoor hero returns to its normal material after the flash");

        PlaceSevenPlayer(SevenCurrent.startX, SevenCurrent.startY);
        sevenHitStop = 0;
        for (int i = 0; i < 3; i++) SevenInput(attack: true);
        int contacts = 0;
        for (int i = 0; i < 130 && contacts < 3; i++)
        {
            if (combo == contacts + 1 && atk >= SevenCurrentSlash.HitStart)
            {
                VisualSeven();
                string expected = combo == 2 ? "attack-2-02" : $"attack-{combo}-03";
                Assert(hero.sprite.name == expected, "combo contact uses " + expected);
                contacts++;
            }
            SevenInput();
        }
        Assert(contacts == 3, "the three new attack clips play in the normal input combo");

        hp = 0;
        sevenDeathAge = 1;
        VisualSeven();
        Assert(animState == "Death" && hero.sprite.name == "death-06",
            "death holds the final new sprite through retry");
    }

    void VerifySevenContactTell(SevenEnemy actor)
    {
        var foe = actor.foe;
        foe.state = 1;
        foe.face = -1;
        actor.shooting = false;
        foe.t = SevenEnemyWindup(actor) - .2f;
        VisualSeven();
        Assert(actor.attackTell.enabled && actor.attackTell.transform.localPosition.x < 0 &&
            Mathf.Approximately(actor.attackTell.transform.localScale.x, (actor.rammer ? .83f : .68f) * 1.5f),
            "the charging limb carries the near-release cue for " + foe.root.name);
        Assert(actor.attackTell.color == (actor.rammer ? EnemyAttackTell.Magenta : Color.white) &&
            actor.attackOutline.enabled == actor.rammer, "only the D2 charge is unparryable at contact");
        if (actor.rammer) TickSevenRammer(actor, .21f);
        else TickSevenEnemy(actor, .21f);
        VisualSeven();
        Assert(foe.state == 2 && !actor.attackTell.enabled, "the cue clears on the attack pose for " + foe.root.name);
    }

    void VerifySevenShotVisibility()
    {
        var actor = SevenCurrent.enemies.Find(e => e.foe.hp > 0 && e.ranged);
        var foe = actor.foe;
        Vector3 cameraPosition = cam.transform.position;
        Vector2 playerPosition = new Vector2(x, y);
        x = foe.x - 3f;
        y = foe.y;
        cam.transform.position = new Vector3(foe.x - 2 * cam.orthographicSize * cam.aspect, foe.y + 1, -10);
        for (int i = 0; i < 55; i++) TickSevenEnemy(actor, SevenStep);
        Assert(foe.state == 0 && sevenShots.Count == 0, "an offscreen shooter cannot charge or fire");
        cam.transform.position = new Vector3(foe.x, foe.y + 1, -10);
        for (int i = 0; i < 35; i++) TickSevenEnemy(actor, SevenStep);
        VisualSeven();
        Assert(foe.state == 1 && sevenShots.Count == 0 && actor.attackTell.enabled &&
            actor.attackTell.color == EnemyAttackTell.Magenta && actor.attackOutline.enabled,
            "a visible shooter shows the pixel cue before its shot");
        var stairs = SevenCurrent.stairs[0];
        x = stairs.bounds.center.x;
        y = stairs.TopAt(x);
        for (int i = 0; i < 55; i++) TickSevenEnemy(actor, SevenStep);
        VisualSeven();
        Assert(foe.state == 0 && sevenShots.Count == 0 && !actor.attackTell.enabled && !actor.attackOutline.enabled,
            "entering the stairs cancels both the shot and its cue");
        x = foe.x - 3f;
        y = foe.y;
        for (int i = 0; i < 35; i++) TickSevenEnemy(actor, SevenStep);
        Assert(foe.state == 1 && sevenShots.Count == 0, "leaving the stairs starts a fresh windup");
        for (int i = 0; i < 15; i++) TickSevenEnemy(actor, SevenStep);
        VisualSeven();
        Assert(sevenShots.Count == 1 && !actor.attackTell.enabled && !actor.attackOutline.enabled, "the cue ends when the shot is fired");
        ClearSevenShots();
        ResetSevenActor(actor, false);
        cam.transform.position = cameraPosition;
        x = playerPosition.x;
        y = playerPosition.y;
    }

    void SevenWhiteboxWalk(float target)
    {
        for (int i = 0; i < 700 && Mathf.Abs(x - target) > .12f && hp > 0 && sevenEndingRemaining == 0; i++)
            SevenInput(Mathf.Sign(target - x), interact: sevenBriefing == SevenBriefing.Heal);
        Assert((Mathf.Abs(x - target) <= .12f || sevenEndingRemaining > 0) && hp > 0,
            $"walk to {target:F1} in room {sevenStage}, reached {x:F2},{y:F2}, hp={hp}");
    }

    void SevenWhiteboxBack(int destination)
    {
        var origin = SevenCurrent;
        Assert(SevenLeftPortalOpen && origin.root.activeInHierarchy && !sevenRooms[destination - 1].root.activeSelf,
            "return uses an active portal between separate rooms");
        for (int i = 0; i < 850 && sevenCutTime == 0 && hp > 0; i++)
            SevenInput(-1);
        Assert(sevenCutTime > 0 && sevenDestination == destination, $"left portal connects room {sevenStage} to {destination}");
        SevenWait(24);
        Assert(sevenStage == destination && sevenCutSwapped && sevenCutTime > 0 && !origin.root.activeSelf &&
            x < SevenCurrent.portalX && x > SevenCurrent.portalX - 2 && face == -1,
            $"return cutscene arrives inside room {destination}'s right portal");
        SevenWait(41);
        Assert(sevenStage == destination && sevenCutTime == 0, $"arrived at room {destination} without retriggering");
    }

    void SevenWhiteboxCrossSpikes(int direction)
    {
        // The floor strips form continuous beds. Use the three raised platforms in travel order.
        void JumpTo(float takeoff, float expectedY)
        {
            SevenWhiteboxWalk(takeoff);
            SevenInput(direction, jump: true, held: true);
            for (int step = 0; step < 80 && !grounded; step++) SevenInput(direction, held: true);
            Assert(grounded && Mathf.Abs(y - expectedY) < .05f && hp > 0,
                $"stage 3 jump from {takeoff:F2} to height {expectedY:F2}, reached {x:F2},{y:F2}, hp={hp}");
        }
        if (direction > 0)
        {
            JumpTo(7.2f, 2.25f);
            JumpTo(14.25f, 3.25f);
            JumpTo(20.25f, 2.25f);
            JumpTo(27.25f, SevenCurrent.portalY);
        }
        else
        {
            JumpTo(29.7f, 2.25f);
            JumpTo(23.65f, 3.25f);
            SevenWhiteboxFight(SevenCurrent.enemies.Find(e => e.foe.hp > 0 && !e.ranged).foe);
            JumpTo(17.25f, 2.25f);
            JumpTo(10.75f, 0);
            SevenWhiteboxFight(SevenCurrent.enemies.Find(e => e.foe.hp > 0 && e.ranged).foe);
        }
    }

    void VerifySevenLoadingFight(bool returning)
    {
        var wave = returning ? SevenEnemyAppearance.KeyReturn : SevenEnemyAppearance.FirstVisit;
        var active = SevenCurrent.enemies.FindAll(enemy => enemy.foe.hp > 0);
        Assert(sevenStage == 2 && sevenHasIdCard == returning && active.Count == 2 &&
            active.TrueForAll(enemy => enemy.appearance == wave && !enemy.rammer) &&
            active.FindAll(enemy => enemy.ranged).Count == (returning ? 1 : 0),
            $"stage 2 {wave} spawns only its two guards with the correct weapons");

        // Engage from the entrance side, independent of the editor's placement order.
        active.Sort((a, b) => returning ? b.foe.x.CompareTo(a.foe.x) : a.foe.x.CompareTo(b.foe.x));
        SevenWhiteboxFight(active[0].foe);
        Assert(!SevenExitOpen() && active[1].foe.hp > 0, "one guard still blocks the forward portal");
        SevenWhiteboxFight(active[1].foe);
        Assert(SevenExitOpen(), $"stage 2 {wave} clear opens the forward portal");
        if (returning)
            Assert(active.TrueForAll(enemy => sevenReturnDefeated.Contains(enemy.mapId)),
                "both card-return kills are recorded");
    }

    void SevenWhiteboxFight(Foe foe)
    {
        for (int i = 0; i < 1600 && hp > 0 && foe.hp > 0; i++)
        {
            float dx = foe.x - x;
            float direction = Mathf.Sign(dx);
            bool close = Mathf.Abs(dx) < 1.75f;
            bool higher = y < foe.y - .7f;
            bool threatening = foe.state == 1 && foe.t >= tuning.enemyWindup - .16f && foe.face != direction;
            bool shotNear = SevenProjectileApproaching();
            SevenInput(!close || face != direction || higher ? direction : 0, held: true,
                jump: grounded && higher && Mathf.Abs(dx) < 3.1f, dodge: shotNear || threatening && sevenStage == 4,
                attack: close && Mathf.Abs(y - foe.y) < .85f && !threatening,
                parry: close && threatening && sevenStage != 4, interact: sevenBriefing != SevenBriefing.None);
        }
        var actor = SevenCurrent.enemies.Find(enemy => enemy.foe == foe);
        float contactTime = clock;
        PresentSevenMob(actor);
        Assert(actor.sprite.sharedMaterial == sevenHeroHitFlashMaterial &&
            System.Array.IndexOf(actor.art.hurt, actor.sprite.sprite) >= 0,
            $"room {sevenStage} killing blow flashes the whole hurt sprite");
        clock = actor.hitAt + .08f;
        PresentSevenMob(actor);
        Assert(actor.hitDirection * actor.sprite.transform.localPosition.x > .25f &&
            actor.sprite.sharedMaterial == SevenCurrent.actorMaterial, "the hurt sprite recoils and regains the room lighting");
        clock = actor.hitAt + MobRecoilTime + SevenStep;
        PresentSevenMob(actor);
        Assert(actor.sprite.transform.localPosition == Vector3.zero &&
            System.Array.IndexOf(actor.art.death, actor.sprite.sprite) >= 0, "recoil settles before the death animation");
        clock = contactTime;
        PresentSevenMob(actor);
        Assert(foe.hp == 0 && hp > 0, $"beat enemy in room {sevenStage}, x={x:F2}, y={y:F2}, hp={hp}, foe={foe.hp}");
    }
}
