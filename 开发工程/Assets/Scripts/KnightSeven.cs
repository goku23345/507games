using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class KnightLevel
{
    const float SevenStep = .02f, SevenCutLength = 1.1f, SevenCutArrival = .36f;
    const float SevenDodgeCancelCarry = .08f;
    const float SevenHitStopDuration = .10f, SevenShakeDuration = .22f;
    const float SevenCleaveShakeDuration = .14f;
    const float SevenHurtDuration = .27272728f;
    const float SevenRestartDelay = .55f, SevenDeathBlinkPeriod = 1.2f;
    const string SevenSaveKey = "DodgeStudy.SevenStage.BossDoor.v1";

    bool sevenActive, sevenTesting, sevenLow, sevenSlide, sevenHasKey, sevenDoorOpen, sevenSaved, sevenComplete;
    bool sevenCrouchHeld, sevenParryPressed, sevenCutSwapped;
    bool sevenDoorEnterPressed, sevenDoorUpHeld;
    int sevenStage = 1, sevenDestination, sevenCarryFacing = 1;
    float sevenParry = -1, sevenParryCooldown, sevenDodgeCooldown, sevenDodgeCarry, sevenCutTime, sevenMessageTime;
    float sevenHitStop, sevenShakeRemaining, sevenCleaveShakeRemaining, sevenDeathAge, sevenRestartRemaining, sevenHurtRemaining;
    string sevenArrival = "";
    SevenPortalTravel sevenTravel;
    int SevenSaveState
    {
        get
        {
            var snapshot = ReadSevenSlot(SevenAutomaticSlot, out _);
            return snapshot?.checkpoint == SevenCheckpoint.Complete ? 2 : snapshot?.checkpoint == SevenCheckpoint.BossDoor ? 1 : 0;
        }
    }

    void StartSeven()
    {
        sevenActive = true;
        string[] args = Environment.GetCommandLineArgs();
        sevenTesting = Array.IndexOf(args, "-verify-seven") >= 0;
        sevenIsolatedData = sevenTesting || Array.IndexOf(args, "-ui-preview") >= 0;
#if UNITY_EDITOR
        int previewStage = UnityEditor.SessionState.GetInt(SevenMapLayout.PreviewStageKey, 0);
        UnityEditor.SessionState.EraseInt(SevenMapLayout.PreviewStageKey);
        sevenIsolatedData |= previewStage >= 1 && previewStage <= SevenMapCatalog.StageCount;
#endif
        Application.targetFrameRate = 60;
        Time.timeScale = 1;
        cam = Camera.main;
        font = CreateWhiteboxFont();
        StartSevenInterface();
        RenderSettings.ambientLight = new Color(.72f, .78f, .85f);
        var light = new GameObject("Whitebox key light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(35, -25, 0);
        var player = Instantiate(Resources.Load<GameObject>("Knight"));
        hero = player.GetComponent<SpriteRenderer>();
        heroAnim = player.GetComponent<Animator>();
        hero.sortingOrder = 10;
        foreach (var slash in sevenSlashTimings) slash.Load();
        BuildSevenSurfaceRooms();
        PrepareSpikes();
        if (!SceneManager.GetSceneByName("LowerPassage").isLoaded)
            SceneManager.LoadSceneAsync("LowerPassage", LoadSceneMode.Additive);
        OpenSevenRoom(1);
        VisualSeven();
        PresentSeven();
        if (sevenTesting) StartCoroutine(VerifySeven());
#if UNITY_EDITOR
        else if (previewStage >= 1 && previewStage <= SevenMapCatalog.StageCount)
            StartCoroutine(PlaySevenMapPreview(previewStage));
#endif
    }

#if UNITY_EDITOR
    System.Collections.IEnumerator PlaySevenMapPreview(int stage)
    {
        while (stage == SevenMapCatalog.StageCount && !PrepareSevenUnderground()) yield return null;
        BeginSeven(false);
        if (stage == 1) yield break;
        sevenHasKey = sevenDoorOpen = stage == SevenMapCatalog.StageCount;
        OpenSevenRoom(stage);
    }
#endif

    void ResetSevenActors(SevenRoom room, bool cleared)
    {
        foreach (var enemy in room.enemies)
        {
            var e = enemy.foe;
            e.x = e.home;
            e.y = enemy.homeY;
            e.hp = cleared ? 0 : e.maxHP;
            enemy.health.Reset(e.hp);
            e.face = -1;
            e.state = e.bossCycle = 0;
            e.t = 0;
            e.ramHit = enemy.shooting = false;
            e.warning.gameObject.SetActive(false);
            e.root.gameObject.SetActive(!cleared);
            if (!cleared) e.anim.Play("Idle", 0, 0);
        }
    }

    void PlaceSevenPlayer(float px, float py)
    {
        x = px;
        y = py;
        vy = inv = buffer = coyote = sevenParryCooldown = sevenDodgeCooldown = sevenDodgeCarry = 0;
        roll = sevenParry = -1;
        ClearSevenSlashEffects();
        CancelSevenSlash();
        face = 1;
        grounded = true;
        sevenDeathAge = sevenRestartRemaining = 0;
        sevenHurtRemaining = 0;
        sevenCleaveShakeRemaining = 0;
        sevenLow = sevenSlide = sevenCrouchHeld = sevenParryPressed = sevenDeathArmed = sevenUsePressed = false;
        sevenDoorEnterPressed = false;
        SyncPresentation();
        ResetSevenCamera();
    }

    void OpenSevenRoom(int number, SevenPortalTravel travel = SevenPortalTravel.Forward)
    {
        ClearSevenShots();
        ClearCoinBursts();
        sevenBacktracking = travel != SevenPortalTravel.Forward;
        sevenStage = number;
        inLower = number >= 6;
        sevenMessageTime = sevenHitStop = sevenShakeRemaining = 0;
        if (number == 2)
        {
            spikeTime = 0;
            spikeHitCycle = -1;
        }
        ShowSevenRoom();
        ResetSevenActors(SevenCurrent, sevenBacktracking || number == 6 && sevenSaved);
        sevenPlayerHealth.Reset(hp);
        bossEngaged = false;
        if (number == 6 && !sevenSaved)
        {
            liftTime = 0;
            liftCrossed = false;
            var pos = lift.transform.position;
            pos.y = lift.bottom;
            lift.transform.position = pos;
        }
        var room = SevenCurrent;
        sevenKeyPromptPower = sevenDoorPromptPower = 0;
        ResetSevenMapSavePoints(room);
        ResetSevenUndergroundDoor(room);
        foreach (var platform in room.lifts)
        {
            platform.time = 0;
            SetSevenMapLiftHeight(platform, platform.travel.yMin);
        }
        ResetSevenMapTraps(room);
        if (travel == SevenPortalTravel.ReturnLeft)
        {
            float clearance = SevenPortalHalfWidth + tuning.playerHalfWidth + .35f;
            PlaceSevenPlayer(room.portalX - clearance, room.portalY);
            face = -1;
        }
        else if (number == 6 && sevenSaved && sevenBossSave != null) PlaceSevenPlayer(sevenSaveX, sevenSaveY);
        else PlaceSevenPlayer(room.startX, room.startY);
        Debug.Log($"SEVEN_ROOM stage={number} x={x:F2} key={sevenHasKey} door={sevenDoorOpen} saved={sevenSaved} complete={sevenComplete}");
    }

    void BeginSeven(bool resume)
    {
        if (resume)
        {
            var latest = MostRecentSevenSave();
            if (latest == null || latest.checkpoint >= SevenCheckpoint.Underground &&
                latest.checkpoint < SevenCheckpoint.Complete && !sevenLowerReady)
            {
                sevenPanelStatus = latest == null ? "尚無可讀取的存檔。" : "正在準備地下場景，請稍後重試。";
                return;
            }
            LoadSevenSnapshot(latest, true);
            return;
        }

        if (SevenGlitchesIntoPlay)
        {
            BeginSevenScreenGlitch(() => BeginSeven(false));
            return;
        }
        started = true;
        sevenCutTime = 0;
        sevenHasKey = sevenDoorOpen = sevenSaved = sevenComplete = sevenCompletionWriteFailed = false;
        sevenCheckpoint = null;
        sevenGel = 1;
        sevenEvidence = sevenLessons = 0;
        RestoreSevenMapPickups(null);
        RestoreSevenCoins(0);
        hp = tuning.playerHP;
        OpenSevenRoom(1);
        SetSevenScreen(SevenScreen.Play);
        if (!SaveSevenCheckpoint(SevenCheckpoint.Entrance, sevenGel))
        {
            sevenCheckpoint = MakeSevenSnapshot(SevenCheckpoint.Entrance, sevenGel);
            SevenMessage("入口自動存檔失敗。");
        }
    }

    void RetrySeven()
    {
        int evidence = sevenEvidence, lessons = sevenLessons, collected = sevenCoinMask;
        string[] placedCoins = sevenMapPickups.Where(key => key.StartsWith(MapCoinPrefix, StringComparison.Ordinal)).ToArray();
        LoadSevenSnapshot(sevenCheckpoint ?? MakeSevenSnapshot(SevenCheckpoint.Entrance, 1), false);
        hp = tuning.playerHP;
        sevenEvidence |= evidence;
        sevenLessons |= lessons;
        sevenMapPickups.UnionWith(placedCoins);
        RestoreSevenCoins(sevenCoinMask | collected);
        sevenDirty = sevenEvidence != sevenCheckpoint.evidence || sevenLessons != sevenCheckpoint.lessons ||
            sevenCoinMask != sevenCheckpoint.coinMask || !sevenMapPickups.SetEquals(sevenCheckpoint.mapPickups ?? Array.Empty<string>());
        SevenMessage("已回到 " + SevenSnapshotLabel(sevenCheckpoint) + "。");
    }

    void UpdateSeven()
    {
        if (sevenTesting) return;
        bool doorUp = Input.GetAxisRaw("Vertical") > .65f;
        bool enterDoorPressed = Input.GetKeyDown(KeyCode.W) || (doorUp && !sevenDoorUpHeld);
        sevenDoorUpHeld = doorUp;
        PrepareSevenUnderground();
        if (StepSevenScreenGlitch(Mathf.Min(Time.unscaledDeltaTime, .05f)))
        {
            UpdateSevenMusic();
            UpdateSevenHud();
            VisualSeven();
            return;
        }
        if (started && hp <= 0)
        {
            if (TickSevenDeath(Time.unscaledDeltaTime, Input.anyKey || SevenAnyPadButton(),
                Input.anyKeyDown || SevenNewPadButton()))
            {
                VisualSeven();
                return;
            }
        }
        else if (!StepSevenMenuInput())
        {
            if (Input.GetKeyDown(KeyCode.F1)) showHitboxes = !showHitboxes;
            inputMove = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
            if (inputMove == 0)
            {
                float stick = Input.GetAxisRaw("Horizontal");
                if (Mathf.Abs(stick) > .2f) inputMove = stick;
            }
            sevenCrouchHeld = Input.GetKey(KeyCode.S) || Input.GetKey(SevenPadCrouch);
            jumpHeld = Input.GetKey(KeyCode.Space) || Input.GetKey(SevenPadJump);
            jumpPressed |= Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(SevenPadJump);
            bool shiftHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(SevenPadDodge);
            rollPressed |= Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift) ||
                Input.GetKeyDown(SevenPadDodge) || shiftHeld && (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(SevenPadCrouch));
            if (started && sevenCutTime == 0 && (Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(SevenPadAttack)))
                QueueSevenSlash(Time.unscaledTimeAsDouble);
            sevenParryPressed |= Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(SevenPadParry);
            interactPressed |= Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(SevenPadInteract);
            sevenDoorEnterPressed |= enterDoorPressed;
            sevenUsePressed |= Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(SevenPadGel);
        }
        if (started && !paused && (hp > 0 || sevenHitStop > 0 || sevenShakeRemaining > 0 || sevenSlashEffects.Count > 0))
        {
            accumulator += Mathf.Min(Time.deltaTime, .1f);
            while (accumulator >= SevenStep && !paused)
            {
                accumulator -= SevenStep;
                bool frozen = sevenHitStop > 0;
                if (!frozen && hp > 0 && sevenCutTime == 0 && sevenUsePressed) UseSevenGel();
                StepSeven(SevenStep, inputMove, sevenCrouchHeld, jumpPressed, jumpHeld,
                    rollPressed, sevenParryPressed, interactPressed, sevenDoorEnterPressed);
                if (!frozen)
                    jumpPressed = rollPressed = interactPressed =
                        sevenParryPressed = sevenDoorEnterPressed = sevenUsePressed = false;
            }
        }
        UpdateSevenMusic();
        UpdateSevenHud();
        VisualSeven();
    }

    bool TickSevenDeath(float dt, bool held, bool pressed)
    {
        if (!held) sevenDeathArmed = true;
        if (sevenHitStop > 0) return false;
        sevenDeathAge += dt;
        if (sevenRestartRemaining > 0)
        {
            sevenRestartRemaining -= dt;
            if (sevenRestartRemaining > 0) return false;
            RetrySeven();
            return true;
        }
        if (sevenDeathArmed && pressed) sevenRestartRemaining = SevenRestartDelay;
        return false;
    }

    static float SevenDeathHintOpacity(float age)
    {
        float phase = Mathf.Repeat(age, SevenDeathBlinkPeriod) / SevenDeathBlinkPeriod;
        float step = Mathf.Floor(phase * 4) / 4;
        return 1 - .72f * (1 - Mathf.Abs(1 - step * 2));
    }

    void StepSeven(float dt, float move, bool crouch, bool jump, bool held, bool dodge, bool parry, bool interact,
        bool enterDoor)
    {
        if (!started || paused) return;
        sevenShakeRemaining = Mathf.Max(0, sevenShakeRemaining - dt);
        sevenCleaveShakeRemaining = Mathf.Max(0, sevenCleaveShakeRemaining - dt);
        if (sevenHitStop > 0)
        {
            sevenHitStop = sevenHitStop <= dt + .0001f ? 0 : sevenHitStop - dt;
            return;
        }
        if (hp <= 0)
        {
            TickSevenSlashEffects(dt);
            foreach (var enemy in SevenCurrent.enemies) TickSevenContinuingSlashHits(enemy);
            return;
        }
        clock += dt;
        // A W press made on the final opening tick still belongs to the opening state.
        bool enteringOpenDoor = enterDoor && SevenUndergroundDoorReady;
        TickSevenUndergroundDoor(SevenCurrent, dt);
        foreach (var point in SevenCurrent.savePoints) TickSevenMapSavePoint(point, dt);
        if (sevenCutTime > 0)
        {
            TickSevenWorldPrompts(dt);
            TickSevenCut(dt);
            return;
        }

        TickCoinBursts(dt);
        sevenHurtRemaining = Mathf.Max(0, sevenHurtRemaining - dt);
        sevenMessageTime = Mathf.Max(0, sevenMessageTime - dt);
        inv = Mathf.Max(0, inv - dt);
        previousX = x;
        previousY = y;
        if (sevenStage == 6 && lift.gameObject.activeSelf) TickLift(dt);
        TickSevenMapLifts(SevenCurrent, dt);
        if (parry && TrySevenTutorialParry()) jump = dodge = parry = false;
        bool slashStarted = MoveSeven(dt, move, crouch, jump, held, dodge, parry);
        TickSevenSlashEffects(dt);
        TrackSevenLesson(jump, dodge);
        if (Mathf.Abs(x - previousX) > .01f || Mathf.Abs(y - previousY) > .01f || slashStarted || parry) sevenDirty = true;
        if (y < SevenCurrent.fallBaseY - 5)
        {
            if (sevenStage == 2)
            {
                PlaceSevenPlayer(sevenBacktracking ? 13.9f : 9.1f, sevenBacktracking ? 0 : 1.25f);
                SevenMessage("回到缺口旁。按住跳躍鍵再試一次。");
            }
            else
            {
                hp = 0;
                CancelSevenSlash();
            }
            return;
        }
        if (sevenStage == 2) TickSpikes(dt);
        TickSevenMapTraps(dt);
        TickSevenCombat(dt);
        if (hp <= 0 || sevenHitStop > 0) return;
        CollectCoins();
        CollectSevenMapGels();
        if (enteringOpenDoor && AtSevenUndergroundDoor())
        {
            if (sevenLowerReady) BeginSevenCut(6, "進入地下通道");
            else SevenMessage("正在準備地下通道，請稍後再試。");
            return;
        }
        if (interact) InteractSeven();
        TickSevenWorldPrompts(dt);
        CheckSevenPortals();
    }

    void BeginSevenImpact()
    {
        sevenHitStop = SevenHitStopDuration;
        sevenDirty = true;
        SevenSound(SevenTone.Hit);
        sevenShakeRemaining = SevenShakeDuration;
        previousX = x;
        previousY = y;
    }

    bool MoveSeven(float dt, float move, bool crouch, bool jump, bool held, bool dodge, bool parry)
    {
        var room = SevenCurrent;
        int requestedFace = Mathf.Abs(move) > .05f ? (move > 0 ? 1 : -1) : face;
        if (roll < 0) face = requestedFace;
        sevenParryCooldown = Mathf.Max(0, sevenParryCooldown - dt);
        sevenDodgeCooldown = Mathf.Max(0, sevenDodgeCooldown - dt);
        bool underTunnel = SevenUnderTunnel(room);
        bool wantsSlide = grounded && (crouch || underTunnel);
        buffer = jump ? .14f : Mathf.Max(0, buffer - dt);
        coyote = grounded ? .12f : Mathf.Max(0, coyote - dt);

        if (buffer > 0 && coyote > 0 && !underTunnel)
        {
            CancelSevenDodge();
            face = requestedFace;
            CancelSevenSlash(keepFreshInput: true, keepCombo: true);
            sevenHurtRemaining = 0;
            vy = jumpSpeed;
            grounded = false;
            coyote = buffer = 0;
            Debug.Log("SEVEN_JUMP stage=" + sevenStage);
        }

        bool startedDodge = false;
        if (dodge && sevenParry < 0)
        {
            if (roll >= 0)
            {
                // Switching the ground pose keeps the same elapsed dodge and cooldown.
                if (grounded) sevenSlide = wantsSlide;
            }
            else if (sevenDodgeCooldown <= 0)
            {
                CancelSevenSlash(keepCombo: true);
                sevenHurtRemaining = 0;
                roll = 0;
                sevenDodgeCarry = 0;
                sevenSlide = grounded && wantsSlide;
                sevenDodgeCooldown = .6f;
                startedDodge = true;
                if (sevenStage == 2)
                    SevenMessage(sevenSlide ? "滑鏟成功。滑鏟與短衝共用閃避判定。" : "短衝成功。下一段可用 S＋Shift 滑過柱底。");
                Debug.Log(sevenSlide ? "SEVEN_SLIDE" : "SEVEN_DODGE");
            }
        }
        if (parry && roll < 0 && atk < 0 && sevenHurtRemaining <= 0 && sevenParryCooldown <= 0)
        {
            sevenParry = 0;
            sevenParryCooldown = .54f;
        }
        if (sevenParry >= 0 || startedDodge && combo == 0) sevenSlashInputs.Clear();
        bool slashStarted = !startedDodge && sevenParry < 0 && sevenHurtRemaining <= 0 && TryStartSevenSlash(requestedFace);

        sevenLow = grounded && (wantsSlide || sevenSlide);
        float walkSpeed = move * speed * (sevenLow ? .5f : 1);
        float carryWeight = Mathf.Clamp01((sevenDodgeCarry - dt * .5f) / SevenDodgeCancelCarry);
        float dx = roll >= 0 ? face * tuning.dodgeSpeed :
            Mathf.Lerp(walkSpeed, sevenCarryFacing * tuning.dodgeSpeed, carryWeight);
        sevenDodgeCarry = Mathf.Max(0, sevenDodgeCarry - dt);
        float minX = sevenStage == 6 ? sevenLiftExitX - 12.4f : sevenStage == 7 ? 118.5f : -1.5f;
        if (room.entryX != room.defaultEntryX) minX = Mathf.Min(minX, room.entryX - .25f);
        if (room.key != null) minX = Mathf.Min(minX, room.key.position.x);
        if (sevenStage == 6 && sevenSaved && x >= sevenLiftExitX + .35f) minX = sevenLiftExitX + .35f;
        x = Mathf.Clamp(x + dx * dt, minX, room.lastX);
        BlockSevenMapObstacles(room);
        if (!sevenLow)
            foreach (Rect tunnel in room.tunnels)
            {
                if (y + tuning.playerBodyHeight <= tunnel.yMin || y >= tunnel.yMax) continue;
                float left = tunnel.xMin - tuning.playerHalfWidth;
                float right = tunnel.xMax + tuning.playerHalfWidth;
                if (previousX <= left && x > left) x = left;
                if (previousX >= right && x < right) x = right;
            }
        if (sevenStage == 6 && lift.gameObject.activeSelf && !sevenSaved && y < sevenUpperY - .012f)
        {
            float wall = sevenLiftExitX - 1f;
            if (previousX <= wall && x > wall) x = wall;
        }
        FollowSevenStairs(room);

        float oldY = y;
        vy = Mathf.Max(-20, vy - gravity * dt * (vy > 0 && !held ? 1.8f : 1));
        y += vy * dt;
        if (vy > 0) BlockSevenMapObstacleCeilings(room, oldY);
        grounded = false;
        if (vy <= 0)
        {
            foreach (var floor in room.floors) LandSeven(floor, oldY);
            foreach (var stairs in room.stairs)
                if (x >= stairs.bounds.xMin && x <= stairs.bounds.xMax)
                    LandSeven(new Platform(stairs.bounds.xMin, stairs.bounds.xMax, stairs.TopAt(x)), oldY);
            foreach (var platform in room.lifts) LandSeven(platform.Surface, oldY);
            if (sevenStage == 6 && lift.gameObject.activeSelf) LandSeven(lift.GetComponent<WhiteboxPlatform>().Surface, oldY);
        }
        if (sevenStage == 6 && !liftCrossed && x >= sevenLiftExitX && y >= sevenUpperY - .05f)
        {
            liftCrossed = true;
            Debug.Log("SEVEN_LIFT_CROSSED");
        }
        if (roll >= 0 && (roll += dt) >= tuning.dodgeDuration) { roll = -1; sevenSlide = false; }
        sevenLow = grounded && (crouch || sevenSlide || SevenUnderTunnel(room));
        if (sevenParry >= 0 && (sevenParry += dt) > .32f) sevenParry = -1;
        AdvanceSevenSlash(dt);
        return slashStarted;
    }

    void CancelSevenDodge()
    {
        if (roll < 0) return;
        // Only the outgoing horizontal speed blends out. The dodge pose and i-frames end here.
        sevenDodgeCarry = Mathf.Min(SevenDodgeCancelCarry, Mathf.Max(0, tuning.dodgeDuration - roll));
        sevenCarryFacing = face;
        roll = -1;
        sevenSlide = false;
    }

    bool SevenUnderTunnel(SevenRoom room)
    {
        foreach (Rect tunnel in room.tunnels)
            if (y + SevenLowHeight < tunnel.yMin && x + tuning.playerHalfWidth > tunnel.xMin + .005f &&
                x - tuning.playerHalfWidth < tunnel.xMax - .005f)
                return true;
        return false;
    }

    void LandSeven(Platform floor, float oldY)
    {
        if (x < floor.left - .18f || x > floor.right + .18f || oldY < floor.top - .031f || y > floor.top) return;
        y = floor.top;
        vy = 0;
        grounded = true;
    }

    bool NearSeven(float px, float py, float reach = 1.15f) =>
        Mathf.Abs(x - px) <= reach && Mathf.Abs(y - py) < .85f && grounded;

    bool SevenClear()
    {
        foreach (var enemy in SevenCurrent.enemies)
            if (enemy.foe.hp > 0) return false;
        return true;
    }

    bool SevenExitOpen()
    {
        if (sevenComplete || sevenStage == 2 && sevenHasKey && !sevenBacktracking) return false;
        return SevenClear() && (sevenStage != 6 || sevenBossSave == null || sevenSaved);
    }

    bool CanPickUpSevenKey()
    {
        if (SevenCurrent.key == null || sevenHasKey) return false;
        Vector3 key = SevenCurrent.key.position;
        return NearSeven(key.x, key.y - SevenMapCatalog.KeyPickupOffset, 1.55f);
    }

    bool AtSevenUndergroundDoor() => sevenStage == 2 && !sevenComplete &&
        TouchesSevenPortal(SevenCurrent.doorPosition.x, SevenCurrent.doorPosition.y, SevenUndergroundDoorHalfWidth);

    void InteractSeven()
    {
        if (CanPickUpSevenKey())
        {
            sevenHasKey = true;
            sevenBacktracking = true;
            sevenEvidence |= SevenArchive;
            sevenDirty = true;
            SevenSound(SevenTone.Accept);
            SevenMessage("已取得鑰匙及離線紀錄匣。沿原路往左穿過傳送門。");
            Debug.Log("SEVEN_KEY_PICKED");
            return;
        }
        if (!sevenDoorOpen && AtSevenUndergroundDoor())
        {
            if (!sevenHasKey)
            {
                sevenDoorNeedsKey = true;
                return;
            }
            sevenDoorOpen = true;
            PlaySevenUndergroundDoorOpening();
            sevenDirty = true;
            SevenSound(SevenTone.Accept);
            SevenMessage("地下門已解鎖。");
            Debug.Log("SEVEN_DOOR_UNLOCKED");
            return;
        }
        var point = NearbySevenMapSavePoint();
        if (point == null) return;
        if (point != sevenBossSave)
        {
            if (!SaveSevenPlacedCheckpoint(point))
            {
                SevenMessage("存檔失敗。按 F 重試。");
                return;
            }
            PlaySevenMapSave(point);
            hp = tuning.playerHP;
            SevenSound(SevenTone.Accept);
            sevenMessageTime = 0;
            return;
        }
        if (!sevenSaved)
        {
            if (!SaveSevenCheckpoint(SevenCheckpoint.BossDoor, sevenGel))
            {
                SevenMessage("存檔失敗。按 F 重試。");
                return;
            }
            sevenSaved = true;
            PlaySevenMapSave(point);
            hp = tuning.playerHP;
            SevenSound(SevenTone.Accept);
            sevenMessageTime = 0;
            Debug.Log("SEVEN_BOSS_CHECKPOINT");
        }
    }

    bool TouchesSevenPortal(float px, float py, float halfWidth = SevenPortalHalfWidth)
    {
        return PlayerBody().Overlaps(new Rect(px - halfWidth, py, halfWidth * 2, SevenPortalHeight));
    }

    void CheckSevenPortals()
    {
        if (sevenComplete) return;
        var room = SevenCurrent;
        if (SevenLeftPortalOpen && TouchesSevenPortal(room.entryX, room.startY))
        {
            BeginSevenCut(sevenStage - 1, sevenStage - 1 == SevenReturnFirst ? "帶鑰匙返回地下門" : "沿原路返回",
                SevenPortalTravel.ReturnLeft);
            return;
        }
        if (!room.hasExit || !TouchesSevenPortal(room.portalX, room.portalY) || !SevenExitOpen()) return;
        if (sevenStage == 7)
        {
            sevenComplete = true;
            sevenEvidence |= SevenFootage | SevenSample;
            sevenCompletionWriteFailed = !SaveSevenCheckpoint(SevenCheckpoint.Complete, sevenGel);
            BeginSevenCut(2, "Boss 已擊敗 · 返回地下門");
        }
        else BeginSevenCut(sevenStage + 1, "", sevenBacktracking ? SevenPortalTravel.ReturnRight : SevenPortalTravel.Forward);
    }

    void BeginSevenCut(int next, string arrival, SevenPortalTravel travel = SevenPortalTravel.Forward)
    {
        sevenDestination = next;
        sevenArrival = arrival;
        sevenTravel = travel;
        sevenCutTime = .001f;
        sevenCutSwapped = false;
        QueueSevenGlitchCapture();
        Debug.Log($"SEVEN_PORTAL from={sevenStage} to={next}");
    }

    void TickSevenCut(float dt)
    {
        sevenCutTime += dt;
        if (!sevenCutSwapped && sevenCutTime >= SevenCutArrival)
        {
            sevenCutSwapped = true;
            OpenSevenRoom(sevenDestination, sevenTravel);
        }
        if (sevenCutTime < SevenCutLength) return;
        sevenCutTime = 0;
        if (sevenComplete)
        {
            SevenMessage("Demo 完成。你已回到第二關的地下門。");
            SetSevenScreen(SevenScreen.Results);
        }
        else if (sevenStage == 2 && sevenHasKey)
            SevenMessage(sevenBacktracking ? "沿原路往左，前往地下門。" : "帶著鑰匙前往地下門。");
        else if (sevenStage == 2 && !SaveSevenCheckpoint(SevenCheckpoint.TutorialLanding, sevenGel))
            SevenMessage("入口自動存檔失敗。");
        else if (sevenStage == 6 && sevenCheckpoint.checkpoint < SevenCheckpoint.Underground)
        {
            int supplies = Mathf.Min(SevenMaximumGel, sevenGel + 1);
            if (SaveSevenCheckpoint(SevenCheckpoint.Underground, supplies))
            {
                sevenGel = supplies;
                hp = tuning.playerHP;
                SevenMessage("地下安全區已存檔 · 已補充凝膠", SevenNotice.Saved);
            }
            else SevenMessage("地下安全區自動存檔失敗。");
        }
    }

    void SevenMessage(string text, SevenNotice notice = SevenNotice.Info)
    {
        message = text;
        sevenNotice = notice;
        sevenMessageTime = 3.1f;
    }
}
