using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class KnightLevel
{
    enum SevenDifficulty { Hard, Easy, Nightmare }
    SevenDifficulty sevenDifficulty;

    static string SevenDifficultyLabel(SevenDifficulty difficulty) => difficulty switch
    {
        SevenDifficulty.Easy => "簡單",
        SevenDifficulty.Nightmare => "惡夢",
        _ => "困難"
    };

    int SevenEnemyMaxHealth(Foe enemy, int customHealth = 0) => (customHealth > 0 ? customHealth : enemy.exitGuard ? SevenBossMaxHealth : tuning.enemyHP) *
        (sevenDifficulty == SevenDifficulty.Nightmare ? 2 : 1);

    const float SevenStep = .02f, SevenCutLength = 1.1f, SevenCutArrival = .36f;
    const float SevenCoyoteDuration = .30f;
    const float SevenDodgePlaybackSpeed = 1.5f;
    const float SevenHitStopDuration = .10f, SevenShakeDuration = .22f;
    const float SevenPlayerHitStopDuration = .12f;
    const float SevenCleaveShakeDuration = .14f;
    const float SevenHurtDuration = .27272728f;
    const float SevenDeathFade = .85f, SevenDeathGlitchStart = SevenDeathFade + .14f;
    const float SevenDeathReady = SevenDeathGlitchStart + SevenGlitchDuration;
    const float SevenRestartDelay = .55f, SevenDeathBlinkPeriod = 1.2f;
    const string SevenSaveKey = "DodgeStudy.SevenStage.BossDoor.v1";

    bool sevenActive, sevenTesting, sevenLow, sevenSlide, sevenHasIdCard, sevenDoorOpen, sevenSaved, sevenComplete;
    bool sevenCrouchHeld, sevenParryPressed, sevenCutSwapped, sevenCutChapterPanel;
    bool sevenDoorEnterPressed, sevenDoorUpHeld;
    int sevenStage = 1, sevenDestination;
    float sevenParry = -1, sevenParryCooldown, sevenDodgeCooldown, sevenCutTime, sevenMessageTime;
    const float SevenHudHurtDuration = .22f;
    float sevenHudHurtTime;
    float sevenHitStop, sevenShakeRemaining, sevenCleaveShakeRemaining, sevenDeathAge, sevenRestartRemaining, sevenHurtRemaining;
    string sevenArrival = "";
    const float SevenStageTitleDuration = 1.65f, SevenDirectionCueDuration = 2.2f;
    float sevenStageTitleTime, sevenDirectionCueTime;
    SevenPortalTravel sevenTravel;
    int SevenSaveState
    {
        get
        {
            var snapshot = ReadSevenSlot(SevenAutomaticSlot, out _);
            return snapshot?.checkpoint == SevenCheckpoint.Complete ? 2 : snapshot?.checkpoint == SevenCheckpoint.BossDoor ? 1 : 0;
        }
    }

    void StartSeven(string[] args)
    {
        sevenActive = true;
        bool verifyWhitebox = Array.IndexOf(args, "-verify-whitebox-flow") >= 0;
        bool verifyR07 = Array.IndexOf(args, "-verify-r07") >= 0;
        sevenTesting = verifyWhitebox || verifyR07 || Array.IndexOf(args, "-verify-seven") >= 0;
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
        LoadSevenParryFeedback();
        RenderSettings.ambientLight = new Color(.72f, .78f, .85f);
        var light = new GameObject("Whitebox key light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(35, -25, 0);
        var player = Instantiate(Resources.Load<GameObject>("Knight"));
        hero = player.GetComponent<SpriteRenderer>();
        heroAnim = player.GetComponent<Animator>();
        hero.sortingOrder = 10;
        LoadSevenHeroAnimations();
        LoadSevenHealEffects();
        LoadSevenEnemyHitEffects();
        foreach (var slash in sevenSlashTimings) slash.Load();
        BuildSevenSurfaceRooms();
        if (!SceneManager.GetSceneByName("LowerPassage").isLoaded)
            SceneManager.LoadSceneAsync("LowerPassage", LoadSceneMode.Additive);
        OpenSevenRoom(1);
        VisualSeven();
        PresentSeven();
        if (verifyWhitebox) StartCoroutine(VerifySevenWhiteboxFlow());
        else if (verifyR07) StartCoroutine(VerifyR07Seven());
        else if (sevenTesting) StartCoroutine(VerifySeven());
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
        sevenHasIdCard = sevenDoorOpen = stage == SevenMapCatalog.StageCount;
        OpenSevenRoom(stage);
        StartSevenStageIntro();
    }
#endif

    readonly System.Collections.Generic.HashSet<string> sevenReturnDefeated = new System.Collections.Generic.HashSet<string>();
    void RestoreSevenReturnDefeated(string[] ids)
    {
        sevenReturnDefeated.Clear();
        if (ids != null) sevenReturnDefeated.UnionWith(ids);
    }

    void ResetSevenActors(SevenRoom room, bool cleared)
    {
        bool returning = sevenHasIdCard && !sevenDoorOpen && sevenStage >= SevenReturnFirst && sevenStage <= SevenReturnLast;
        foreach (var enemy in room.enemies)
        {
            bool inactive = enemy.appearance == SevenEnemyAppearance.KeyReturn
                ? !returning || sevenReturnDefeated.Contains(enemy.mapId)
                : cleared || returning || enemy.rammer && sevenRamPending;
            ResetSevenActor(enemy, inactive);
        }
    }

    void ResetSevenActor(SevenEnemy enemy, bool inactive)
    {
        var e = enemy.foe;
        e.x = e.home;
        e.y = enemy.homeY;
        e.maxHP = SevenEnemyMaxHealth(e, enemy.customHealth);
        e.hp = inactive ? 0 : e.maxHP;
        enemy.health.Reset(e.hp);
        e.face = -1;
        e.state = 0;
        e.t = 0;
        e.ramHit = enemy.shooting = false;
        e.warning.gameObject.SetActive(false);
        e.root.gameObject.SetActive(!inactive);
        if (e.exitGuard) ResetR07(e);
        enemy.hitAt = float.NegativeInfinity;
        enemy.deathAt = 0;
        enemy.moving = false;
    }

    void PlaceSevenPlayer(float px, float py)
    {
        ClearR07PlayerReaction();
        x = px;
        y = py;
        vy = inv = buffer = coyote = sevenParryCooldown = sevenDodgeCooldown = 0;
        roll = sevenParry = -1;
        ClearSevenSlashEffects();
        ClearSevenHealEffects();
        ClearSevenEnemyHitEffects();
        CancelSevenSlash();
        face = 1;
        grounded = true;
        sevenDeathAge = sevenRestartRemaining = 0;
        sevenBossDefeatAge = -1;
        sevenHurtRemaining = 0;
        sevenCleaveShakeRemaining = sevenCrescentShakeRemaining = 0;
        sevenParryFeedbackAge = -1;
        sevenLow = sevenSlide = sevenCrouchHeld = sevenParryPressed = sevenDeathArmed = sevenUsePressed = false;
        sevenDoorEnterPressed = false;
        ResetSevenHeroPose();
        SyncPresentation();
        ResetSevenCamera();
    }

    void OpenSevenRoom(int number, SevenPortalTravel travel = SevenPortalTravel.Forward)
    {
        ClearSevenShots();
        ClearCoinBursts();
        ResetSevenOutskirtsScene();
        sevenBacktracking = sevenHasIdCard && !sevenDoorOpen && travel != SevenPortalTravel.Forward;
        sevenStage = number;
        sevenStageTitleTime = sevenDirectionCueTime = 0;
        inLower = number >= 6;
        sevenMessageTime = sevenHitStop = sevenShakeRemaining = sevenHudHurtTime = 0;
        ShowSevenRoom();
        ResetSevenWhiteboxRoom(SevenCurrent);
        ResetSevenActors(SevenCurrent, (sevenClearedRooms & (1 << number)) != 0 || number == 6 && sevenSaved);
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
        sevenRecorderPromptPower = sevenDoorPromptPower = 0;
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
        sevenRoomEntry = sevenRoomRespawn = CaptureRoomRetry(new Vector2(x, y), travel);
        sevenIdleForCue = sevenWrongWayForCue = 0;
        Debug.Log($"SEVEN_ROOM stage={number} x={x:F2} staffID={sevenHasIdCard} door={sevenDoorOpen} saved={sevenSaved} complete={sevenComplete}");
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

        if (!SevenNewGameTransitionActive && SevenGlitchesIntoPlay)
        {
            BeginSevenScreenGlitch(() => BeginSeven(false));
            return;
        }
        StopSevenStageMusic();
        started = true;
        sevenCutTime = 0;
        sevenHasIdCard = sevenDoorOpen = sevenSaved = sevenComplete = sevenCompletionWriteFailed = false;
        sevenCheckpoint = null;
        sevenGel = 1;
        sevenEvidence = sevenLessons = sevenWhiteboxSeen = sevenClearedRooms = 0;
        sevenReturnDefeated.Clear();
        RestoreSevenMapPickups(null);
        RestoreSevenCoins(0);
        hp = tuning.playerHP;
        OpenSevenRoom(1);
        SetSevenScreen(SevenScreen.Play);
        StartSevenOutskirtsScene();
        if (!SaveSevenCheckpoint(SevenCheckpoint.Entrance, SevenMaximumGel))
        {
            sevenCheckpoint = MakeSevenSnapshot(SevenCheckpoint.Entrance, sevenGel);
            SevenMessage("入口自動存檔失敗。");
        }
        sevenRoomEntry.inventory.gel = sevenGel;
    }

    // Entry and the most recent terminal in this room are separate from the on-disk save slot.
    sealed class RoomRetry
    {
        public SevenSnapshot inventory;
        public SevenPortalTravel travel;
        public Vector2 spawn;
        public bool saved;
    }
    RoomRetry sevenRoomEntry, sevenRoomRespawn;

    RoomRetry CaptureRoomRetry(Vector2 spawn, SevenPortalTravel travel) => new RoomRetry
    {
        spawn = spawn, travel = travel, saved = sevenSaved,
        inventory = MakeSevenSnapshot(sevenCheckpoint?.checkpoint ?? SevenCheckpoint.Entrance, sevenGel)
    };

    void RetrySeven(bool fromEntrance = false)
    {
        var entry = sevenRoomEntry;
        var retry = fromEntrance ? entry : sevenRoomRespawn;
        var inventory = retry.inventory;
        string[] placedCoins = sevenMapPickups.Where(key => key.StartsWith(MapCoinPrefix, StringComparison.Ordinal)).ToArray();
        RestoreSevenMapPickups(inventory.mapPickups);
        sevenMapPickups.UnionWith(placedCoins);
        RestoreSevenCoins(sevenCoinMask);
        sevenGel = inventory.gel;
        sevenHasIdCard = inventory.key;
        sevenDoorOpen = inventory.door;
        sevenEvidence = inventory.evidence;
        sevenClearedRooms = inventory.clearedRooms;
        RestoreSevenReturnDefeated(inventory.returnDefeated);
        sevenSaved = retry.saved;
        hp = tuning.playerHP;
        sevenCutTime = 0;
        StopSevenCrescent();
        ClearSevenInput();
        OpenSevenRoom(sevenStage, retry.travel);
        PlaceSevenPlayer(retry.spawn.x, retry.spawn.y);
        if (retry.travel == SevenPortalTravel.ReturnLeft) face = -1;
        sevenRoomEntry = entry;
        sevenRoomRespawn = retry;
        sevenDirty = true;
        SetSevenScreen(SevenScreen.Play);
        if (sevenStage == 7 && !SevenClear())
        {
            PlaceSevenPlayer(SevenBossIntroStopX, SevenCurrent.startY);
            StartSevenBossIntro();
        }
        else StartSevenStageIntro();
    }

    [Flags]
    enum TouchAction
    {
        Left = 1, Right = 2, Crouch = 4, Up = 8, Jump = 16, Attack = 32,
        Block = 64, Dash = 128, Use = 256, Pause = 512, Heal = 1024, Rewind = 2048
    }

    TouchAction touchActions = 0;
    bool TouchActive(TouchAction action) => (touchActions & action) != 0;

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern int SevenReadTouch(int mode);
#endif

    void UpdateSeven()
    {
        if (sevenTesting) return;
#if UNITY_WEBGL && !UNITY_EDITOR
        // Keep native menu taps separate from gameplay and lesson taps.
        int mode = 0;
        if (sevenScreen == SevenScreen.Play && started && hp > 0 && sevenCutTime <= 0 && sevenEndingRemaining <= 0)
        {
            if (sevenBriefing == SevenBriefing.Archive) mode = 3;
            else if (sevenBriefing != SevenBriefing.None || sevenOutskirtsLessonOpen) mode = 2;
            else if (!SevenWhiteboxInputLocked && !SevenOutskirtsControlLocked && !R07ControlLocked) mode = 1;
        }
        touchActions = (TouchAction)SevenReadTouch(mode);
#endif
        bool doorUp = Input.GetAxisRaw("Vertical") > .65f;
        bool enterDoorPressed = Input.GetKeyDown(KeyCode.W) || (doorUp && !sevenDoorUpHeld);
        sevenDoorUpHeld = doorUp;
        PrepareSevenUnderground();
        if (StepSevenNewGameTransition(Time.unscaledDeltaTime, Application.isFocused && Input.GetKey(KeyCode.Escape),
                Application.isFocused && Input.GetKeyDown(KeyCode.F)) ||
            StepSevenScreenGlitch(Mathf.Min(Time.unscaledDeltaTime, .05f)))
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
            if (TouchActive(TouchAction.Left | TouchAction.Right)) inputMove = TouchActive(TouchAction.Left) ? -1 : 1;
            sevenCrouchHeld = TouchActive(TouchAction.Crouch) || Input.GetKey(KeyCode.S) || Input.GetKey(SevenPadCrouch);
            jumpHeld = TouchActive(TouchAction.Up) || Input.GetKey(KeyCode.Space) || Input.GetKey(SevenPadJump);
            jumpPressed |= TouchActive(TouchAction.Jump) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(SevenPadJump);
            bool shiftHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(SevenPadDodge);
            rollPressed |= TouchActive(TouchAction.Dash) || Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift) ||
                Input.GetKeyDown(SevenPadDodge) || shiftHeld && (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(SevenPadCrouch));
            if (started && sevenCutTime == 0 && (TouchActive(TouchAction.Attack) || Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(SevenPadAttack)))
                QueueSevenSlash(Time.unscaledTimeAsDouble);
            sevenParryPressed |= TouchActive(TouchAction.Block) || Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(SevenPadParry);
            interactPressed |= TouchActive(TouchAction.Use) || Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(SevenPadInteract);
            sevenDoorEnterPressed |= enterDoorPressed || TouchActive(TouchAction.Use);
            sevenUsePressed |= TouchActive(TouchAction.Heal) || Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(SevenPadGel);
        }
        if (started && !paused && (hp > 0 || sevenHitStop > 0 || sevenShakeRemaining > 0 || r07ShakeRemaining > 0 ||
            sevenSlashEffects.Count > 0 || sevenEnemyHitEffects.Count > 0))
        {
            accumulator += Mathf.Min(Time.deltaTime, .1f);
            while (accumulator >= SevenStep && !paused)
            {
                accumulator -= SevenStep;
                bool holdsInput = sevenHitStop > 0 || SevenParryHoldsInput;
                if (!holdsInput && !SevenOutskirtsControlLocked && !SevenWhiteboxInputLocked && hp > 0 && sevenCutTime == 0 && sevenUsePressed)
                    UseSevenGel();
                StepSeven(SevenStep, inputMove, sevenCrouchHeld, jumpPressed, jumpHeld,
                    rollPressed, sevenParryPressed, interactPressed, sevenDoorEnterPressed);
                if (!holdsInput)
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
        if (sevenHitStop > 0) return false;
        bool wasReady = sevenDeathAge >= SevenDeathReady;
        sevenDeathAge += dt;
        if (!wasReady)
        {
            sevenDeathArmed = !held;
            return false;
        }
        if (!held) sevenDeathArmed = true;
        if (sevenRestartRemaining > 0)
        {
            sevenRestartRemaining -= dt;
            if (sevenRestartRemaining > 0) return false;
            RetrySeven();
            return true;
        }
        if (sevenDeathArmed && pressed)
        {
            SevenSound(SevenTone.Accept);
            sevenRestartRemaining = SevenRestartDelay;
        }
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
        if (!started || paused || sevenOutskirtsLessonOpen) return;
        if (sevenStage > 1) TickSevenLamps(SevenCurrent);
        sevenHudHurtTime = Mathf.Max(0, sevenHudHurtTime - dt);
        if (AdvanceSevenBossDefeatStatus(ref sevenBossDefeatAge, dt)) SevenSound(SevenTone.StatusLock);
        if (SevenOutskirtsIntroPlaying)
        {
            TickSevenOutskirtsScene(dt);
            return;
        }
        if (TryOpenSevenOutskirtsLesson() || TickSevenWhiteboxScript(dt, interact)) return;
        sevenStageTitleTime = Mathf.Max(0, sevenStageTitleTime - dt);
        sevenDirectionCueTime = Mathf.Max(0, sevenDirectionCueTime - dt);
        // Camera timing uses the regular tick. Sprite playback shares the slowed world tick.
        float slowedDt = dt * SevenParryWorldRate;
        float worldDt = sevenHitStop > 0 ? 0 : slowedDt;
        bool holdsInput = SevenParryHoldsInput;
        bool bossReactionLocked = R07ControlLocked;
        if (bossReactionLocked)
        {
            jumpPressed = rollPressed = interactPressed = sevenParryPressed = sevenDoorEnterPressed = sevenUsePressed = false;
            sevenSlashInputs.Clear();
        }
        TickSevenParryFeedback(dt, worldDt);
        TickSevenEnemyHitEffects(slowedDt);
        sevenShakeRemaining = Mathf.Max(0, sevenShakeRemaining - dt);
        sevenCrescentShakeRemaining = Mathf.Max(0, sevenCrescentShakeRemaining - dt);
        sevenCleaveShakeRemaining = Mathf.Max(0, sevenCleaveShakeRemaining - dt);
        r07ShakeRemaining = Mathf.Max(0, r07ShakeRemaining - dt);
        if (sevenHitStop > 0)
        {
            sevenHitStop = sevenHitStop <= dt + .0001f ? 0 : sevenHitStop - dt;
            if (sevenHitStop == 0) r07CannonHitFlash = false;
            return;
        }
        if (R07PhaseLocked)
        {
            ClearSevenInput();
            CancelSevenSlash();
            CancelSevenDodge();
            ClearSevenSlashEffects();
            sevenParry = sevenParryFeedbackAge = -1;
            TickBoss(r07PhaseActor, dt);
            return;
        }
        if (holdsInput || bossReactionLocked) jump = dodge = parry = interact = enterDoor = false;
        dt = worldDt;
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
        TickSevenHealEffects(dt);
        sevenHurtRemaining = Mathf.Max(0, sevenHurtRemaining - dt);
        sevenMessageTime = Mathf.Max(0, sevenMessageTime - dt);
        inv = Mathf.Max(0, inv - dt);
        previousX = x;
        previousY = y;
        if (sevenStage == 6 && lift.gameObject.activeSelf && !sevenSaved && SevenClear() &&
            (liftTime > 0 || x >= lift.transform.position.x - 2.15f))
            TickLift(dt);
        TickSevenMapLifts(SevenCurrent, dt);
        if (parry && TrySevenTutorialParry()) return;
        bool slashStarted = MoveSeven(dt, move, crouch, jump, held, dodge, parry);
        TickSevenSlashEffects(dt);
        TrackSevenLesson(jump, dodge);
        if (Mathf.Abs(x - previousX) > .01f || Mathf.Abs(y - previousY) > .01f || slashStarted || parry) sevenDirty = true;
        if (y < SevenCurrent.fallBaseY - 5)
        {
            hp = 0;
            CancelSevenSlash();
            return;
        }
        TickSevenMapTraps(dt);
        if (hp > 0) TickSevenCrescent(dt);
        TickSevenCombat(dt);
        if (hp <= 0 || sevenHitStop > 0 || sevenParryFeedbackAge == 0 ||
            SevenWhiteboxInputLocked || bossReactionLocked || R07ControlLocked) return;
        CollectCoins();
        CollectSevenMapGels();
        if (enteringOpenDoor && AtSevenUndergroundDoor())
        {
            if (sevenLowerReady) BeginSevenCut(6, "進入地下通道");
            else SevenMessage("正在準備地下通道，請稍後再試。");
            return;
        }
        if (interact) InteractSeven();
        if (SevenWhiteboxInputLocked) return;
        if (sevenStage == 6 && !sevenSaved && !sevenBossSaveAttempted && NearbySevenMapSavePoint() == sevenBossSave &&
            sevenBossSave != null)
            SaveSevenBossApproach(sevenBossSave);
        TickSevenWorldPrompts(dt);
        TickSevenRouteReminder(dt);
        CheckSevenPortals();
    }

    void BeginSevenImpact(bool playerHurt = true)
    {
        sevenHitStop = playerHurt ? SevenPlayerHitStopDuration : SevenHitStopDuration;
        sevenDirty = true;
        if (playerHurt) SevenSound(SevenTone.Hit);
        sevenShakeRemaining = SevenShakeDuration;
        previousX = x;
        previousY = y;
    }

    bool MoveSeven(float dt, float move, bool crouch, bool jump, bool held, bool dodge, bool parry)
    {
        var room = SevenCurrent;
        bool knocked = R07KnockbackActive;
        bool recovering = r07WallRecovery != R07WallRecovery.None;
        bool reactionLocked = knocked || R07ControlLocked;
        if (reactionLocked)
        {
            move = 0;
            jump = dodge = parry = crouch = false;
            held = true;
            if (knocked) sevenHurtRemaining = Mathf.Max(sevenHurtRemaining, .08f);
        }
        bool wasGrounded = grounded, wasLow = sevenLow;
        int requestedFace = Mathf.Abs(move) > .05f ? (move > 0 ? 1 : -1) : face;
        if (roll < 0) face = requestedFace;
        sevenParryCooldown = Mathf.Max(0, sevenParryCooldown - dt);
        sevenDodgeCooldown = Mathf.Max(0, sevenDodgeCooldown - dt);
        bool underTunnel = SevenUnderTunnel(room);
        bool wantsSlide = grounded && (crouch || underTunnel);
        buffer = jump ? .14f : Mathf.Max(0, buffer - dt);
        if (grounded) coyote = SevenCoyoteDuration;

        if (buffer > 0 && coyote > 0 && !underTunnel)
        {
            CancelSevenDodge();
            face = requestedFace;
            CancelSevenSlash(keepFreshInput: true, keepCombo: true);
            sevenHurtRemaining = 0;
            vy = jumpSpeed;
            sevenHeroJumpAt = clock;
            grounded = false;
            coyote = buffer = 0;
            Debug.Log("SEVEN_JUMP stage=" + sevenStage);
        }
        else if (!grounded) coyote = Mathf.Max(0, coyote - dt);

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
                sevenPipeSlideRecoveryAt = -1;
                sevenSlide = grounded && wantsSlide;
                sevenDodgeCooldown = .6f;
                startedDodge = true;
                SevenSound(SevenTone.Dash);
                if (sevenStage == 2)
                    SevenMessage(sevenSlide ? "滑鏟成功。滑鏟與短衝共用閃避判定。" : "短衝成功。下一段可用 S＋Shift 滑過柱底。");
                Debug.Log(sevenSlide ? "SEVEN_SLIDE" : "SEVEN_DODGE");
            }
        }
        if (parry && roll < 0 && atk < 0 && sevenCrescentAge < 0 && sevenHurtRemaining <= 0 && sevenParryCooldown <= 0)
        {
            sevenParry = 0;
            sevenParryCooldown = .54f;
        }
        // Keep a counterattack buffered through a successful parry's hit stop and recovery.
        if (sevenParry >= 0 && sevenParryFeedbackAge < 0 || startedDodge && combo == 0) sevenSlashInputs.Clear();
        bool slashStarted = !reactionLocked && !startedDodge && sevenParry < 0 &&
            sevenHurtRemaining <= 0 && TryStartSevenSlash(requestedFace);

        sevenLow = grounded && (wantsSlide || sevenSlide);
        float travel = move * speed * (sevenLow ? .5f : 1f) * dt;
        sevenDodgeFrom = sevenDodgeTo = -1;
        sevenDodgeStepExtends = sevenDodgeStepSlide = false;
        if (roll >= 0)
        {
            sevenDodgeStepSlide = sevenSlide;
            sevenDodgeStepExtends = sevenStage == 1 && crouch && sevenSlide && underTunnel;
            sevenDodgeFrom = roll;
            float next = roll + dt * SevenDodgePlaybackSpeed;
            sevenDodgeTo = !sevenDodgeStepExtends && next >= tuning.dodgeDuration - .0001f
                ? Mathf.Max(roll, tuning.dodgeDuration) : next;
            float startProgress = SevenDodgeTravelProgress(sevenDodgeFrom);
            float endProgress = SevenDodgeTravelProgress(sevenDodgeTo);
            travel = face * tuning.dodgeSpeed * tuning.dodgeDuration * (endProgress - startProgress);
            if (grounded && startProgress == 0 && endProgress > 0)
                BeginSevenHeroDodgeLaunch();
        }
        else if (SevenPipeSlideRecoveryPhase >= 0)
            travel = 0;
        if (sevenCrescentAge >= 0) travel = 0;
        if (knocked) travel = R07KnockbackTravel(dt);

        float minX = sevenStage == 6 ? room.entryX : sevenStage == 7 ? 118.5f : room.entryX - .25f;
        if (sevenStage == 1 || room.entryX != room.defaultEntryX) minX = Mathf.Min(minX, room.entryX - .25f);
        if (room.recorder != null) minX = Mathf.Min(minX, room.recorder.position.x);
        if (sevenStage == 6 && sevenSaved && x >= sevenLiftExitX + .35f) minX = sevenLiftExitX + .35f;
        x = Mathf.Clamp(x + travel, minX, room.lastX);
        BlockSevenMapObstacles(room);
        if (sevenStage == 4 && room.ramDoorPanel.gameObject.activeSelf)
            x = Mathf.Min(x, room.ramDoorBounds.xMin - tuning.playerHalfWidth);
        if (sevenStage == 6 && lift.gameObject.activeSelf && !sevenSaved && !SevenClear())
            x = Mathf.Min(x, lift.transform.position.x - 2.15f);
        if (sevenStage == 7 && bossEngaged && !SevenClear()) x = Mathf.Max(x, SevenBossBarrierX);
        if (!sevenLow)
            foreach (Rect tunnel in room.tunnels)
            {
                if (y + tuning.playerBodyHeight <= tunnel.yMin || y >= tunnel.yMax) continue;
                float left = tunnel.xMin - tuning.playerHalfWidth;
                float right = tunnel.xMax + tuning.playerHalfWidth;
                if (previousX <= left && x > left) x = left;
                if (previousX >= right && x < right) x = right;
            }
        if (sevenStage == 6 && lift.gameObject.activeSelf && y < lift.transform.position.y - .05f)
        {
            float halfWidth = Mathf.Abs(lift.transform.lossyScale.x) * .5f + tuning.playerHalfWidth;
            float left = lift.transform.position.x - halfWidth, right = lift.transform.position.x + halfWidth;
            if (previousX <= left && x > left) x = left;
            else if (previousX >= right && x < right) x = right;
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
        if (grounded && !wasGrounded)
        {
            sevenHeroJumpAt = -1;
            sevenHeroLandedAt = clock;
        }
        if (sevenStage == 6 && !liftCrossed && x >= sevenLiftExitX && y >= sevenUpperY - .05f)
        {
            liftCrossed = true;
            Debug.Log("SEVEN_LIFT_CROSSED");
        }
        bool stillUnderTunnel = (grounded || sevenStage == 1 && sevenSlide) && SevenUnderTunnel(room);
        // The long tutorial pipe carries an initiated slide while the player holds crouch.
        bool carryPipeSlide = sevenStage == 1 && crouch && sevenSlide &&
            stillUnderTunnel && Mathf.Abs(x - previousX) > .005f;
        if (roll >= 0)
        {
            roll = sevenDodgeTo;
            bool finishedExtendedSlide = sevenDodgeStepExtends && !carryPipeSlide &&
                roll >= SevenDodgeBlueEnd * tuning.dodgeDuration;
            if (finishedExtendedSlide || roll >= tuning.dodgeDuration && !carryPipeSlide)
            {
                if (finishedExtendedSlide) sevenPipeSlideRecoveryAt = clock;
                roll = -1;
                sevenSlide = false;
            }
        }
        sevenLow = grounded && (crouch || sevenSlide) || stillUnderTunnel;
        if (sevenLow != wasLow)
        {
            sevenHeroCrouchAt = sevenLow ? clock : -1;
            sevenHeroCrouchReleaseAt = !sevenLow && grounded ? clock : -1;
        }
        if (sevenParry >= 0 && (sevenParry += dt) > SevenParryDuration) sevenParry = -1;
        if (knocked) FinishR07Knockback();
        if (recovering) TickR07WallRecovery(dt);
        FinishR07AxeLaunch();
        AdvanceSevenSlash(dt);
        return slashStarted;
    }

    void CancelSevenDodge()
    {
        sevenPipeSlideRecoveryAt = -1;
        if (roll < 0) return;
        roll = -1;
        sevenSlide = false;
        sevenDodgeFrom = sevenDodgeTo = -1;
    }

    bool SevenUnderTunnel(SevenRoom room)
    {
        float standingHead = y + tuning.playerBodyBottom + tuning.playerBodyHeight;
        foreach (Rect tunnel in room.tunnels)
            if (y + SevenLowHeight < tunnel.yMin && (sevenStage != 1 || standingHead > tunnel.yMin) &&
                x + tuning.playerHalfWidth > tunnel.xMin + .005f &&
                x - tuning.playerHalfWidth < tunnel.xMax - .005f)
                return true;
        return false;
    }

    const float SevenFloorSupportMargin = .18f;

    bool SevenAboveFloor(Platform floor)
    {
        // A solid slab must support the feet until the entire body is clear of its side.
        // Otherwise letting go at the lip drops the torso inside the slab for a few ticks.
        float margin = SevenFloorSupportMargin;
        foreach (var solid in SevenCurrent.solidFloors)
            if (Mathf.Approximately(solid.yMax, floor.top) && Mathf.Approximately(solid.xMin, floor.left) &&
                Mathf.Approximately(solid.xMax, floor.right))
            {
                margin = tuning.playerHalfWidth;
                break;
            }
        return x >= floor.left - margin && x <= floor.right + margin;
    }

    void LandSeven(Platform floor, float oldY)
    {
        if (!SevenAboveFloor(floor) ||
            oldY < floor.top - .031f || y > floor.top) return;
        y = floor.top;
        vy = 0;
        grounded = true;
    }

    bool NearSeven(float px, float py, float reach = 1.15f) =>
        Mathf.Abs(x - px) <= reach && Mathf.Abs(y - py) < .85f && grounded;

    bool SevenClear()
    {
        if (sevenRamPending) return false;
        foreach (var enemy in SevenCurrent.enemies)
            if (enemy.foe.hp > 0) return false;
        return true;
    }

    bool SevenExitOpen()
    {
        if (sevenComplete) return false;
        return SevenClear() && (sevenStage != 4 || !SevenCurrent.ramDoorPanel.gameObject.activeSelf) && (sevenStage != 6 || sevenBossSave == null || sevenSaved);
    }

    float SevenArchiveGroundY()
    {
        var room = SevenCurrent;
        Vector3 device = room.recorder.position;
        float ground = float.NegativeInfinity;
        foreach (var floor in room.floors)
            if (device.x >= floor.left && device.x <= floor.right && floor.top <= device.y)
                ground = Mathf.Max(ground, floor.top);
        return float.IsFinite(ground) ? ground : room.fallBaseY;
    }

    bool AtSevenArchiveDesk()
    {
        if (SevenCurrent.recorder == null) return false;
        return NearSeven(SevenCurrent.recorder.position.x, SevenArchiveGroundY(), SevenCurrent.keyReach);
    }

    bool CanReadNewRecorder() => !sevenHasIdCard && AtSevenArchiveDesk();

    const float D1ControlOffset = 2.46f;
    bool AtD1Control() => AtSevenUndergroundDoor() ||
        (sevenStage == 2 && !sevenComplete && !SevenUndergroundDoorReady &&
         NearSeven(SevenCurrent.doorPosition.x + D1ControlOffset, SevenCurrent.doorPosition.y, 1.22f));

    bool AtSevenUndergroundDoor() => sevenStage == 2 && !sevenComplete &&
        TouchesSevenPortal(SevenCurrent.doorPosition.x, SevenCurrent.doorPosition.y, SevenUndergroundDoorHalfWidth);

    void InteractSeven()
    {
        if (AtSevenArchiveDesk())
        {
            OpenSevenBriefing(SevenBriefing.Archive);
            return;
        }
        if (!sevenDoorOpen && AtD1Control())
        {
            if (!sevenHasIdCard)
            {
                if ((sevenWhiteboxSeen & SevenDoorInspected) == 0)
                {
                    sevenWhiteboxSeen |= SevenDoorInspected;
                    sevenDirty = true;
                }
                OpenSevenBriefing(SevenBriefing.LockedDoor);
                return;
            }
            sevenDoorOpen = true;
            PlaySevenUndergroundDoorOpening();
            sevenDirty = true;
            SevenSound(SevenTone.WorldCue);
            SevenMessage("ID 卡驗證通過。D1 開啟中。");
            Debug.Log("SEVEN_DOOR_UNLOCKED");
            return;
        }
        if (AtSevenRammerReset())
        {
            ResetSevenActors(SevenCurrent, false);
            SevenMessage("已重置引撞。站在怪物與 D2 之間。");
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
            SevenSound(SevenTone.WorldCue);
            sevenMessageTime = 0;
            return;
        }
        if (!sevenSaved) SaveSevenBossApproach(point);
    }

    void SaveSevenBossApproach(SevenMapSavePoint point)
    {
        sevenBossSaveAttempted = true;
        if (!SaveSevenCheckpoint(SevenCheckpoint.BossDoor, SevenMaximumGel))
        {
            SevenMessage("存檔失敗。按 F 重試。", SevenNotice.Warning);
            return;
        }
        sevenSaved = true;
        sevenRoomRespawn = CaptureRoomRetry(point.position, sevenRoomEntry.travel);
        PlaySevenMapSave(point);
        hp = tuning.playerHP;
        SevenSound(SevenTone.WorldCue);
        SevenMessage("Boss 門前已保存。", SevenNotice.Saved);
        Debug.Log("SEVEN_BOSS_CHECKPOINT");
    }

    bool TouchesSevenPortal(float px, float py, float halfWidth = SevenPortalHalfWidth,
        float height = SevenPortalHeight)
    {
        return PlayerBody().Overlaps(new Rect(px - halfWidth, py, halfWidth * 2, height));
    }

    void CheckSevenPortals()
    {
        if (sevenComplete) return;
        var room = SevenCurrent;
        if (sevenStage >= 2 && sevenStage <= 6 && room.hasExit && SevenExitOpen())
            sevenClearedRooms |= 1 << sevenStage;
        if (SevenLeftPortalOpen && TouchesSevenPortal(room.entryX, room.startY))
        {
            BeginSevenCut(sevenStage - 1, sevenStage - 1 == SevenReturnFirst && sevenHasIdCard ? "帶 ID 卡返回 D1" : "沿原路返回",
                SevenPortalTravel.ReturnLeft);
            return;
        }
        float exitHeight = sevenStage == 4 ? SevenMapCatalog.RamDoorHeight : SevenPortalHeight;
        if (!room.hasExit || !TouchesSevenPortal(room.portalX, room.portalY, height: exitHeight) || !SevenExitOpen()) return;
        if (sevenStage == 7)
        {
            sevenEndingRemaining = SevenEndingDuration;
            ClearSevenBufferedActions();
            CancelSevenSlash();
        }
        else BeginSevenCut(sevenStage + 1, "", sevenBacktracking ? SevenPortalTravel.ReturnRight : SevenPortalTravel.Forward);
    }

    void BeginSevenCut(int next, string arrival, SevenPortalTravel travel = SevenPortalTravel.Forward,
        bool chapterPanel = false)
    {
        StopSevenCrescent();
        sevenDestination = next;
        sevenArrival = arrival;
        sevenTravel = travel;
        sevenCutChapterPanel = chapterPanel;
        sevenStageTitleTime = sevenDirectionCueTime = 0;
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
            if (SevenBossEntrancePending)
                PlaceSevenPlayer(SevenBossIntroStopX, SevenCurrent.startY);
        }
        if (sevenCutTime < SevenCutLength) return;
        sevenCutTime = 0;
        if (!sevenComplete)
        {
            if (sevenStage == 7 && !SevenClear()) StartSevenBossIntro();
            else if (!sevenCutChapterPanel) StartSevenStageIntro();
            else sevenDirectionCueTime = SevenDirectionCueDuration;
        }
        if (sevenComplete)
        {
            SevenMessage("Demo 完成。你已回到第二關的地下門。");
            SetSevenScreen(SevenScreen.Results);
        }
        else if (sevenStage == 2 && sevenHasIdCard)
            SevenMessage(sevenBacktracking ? "往左回到 D1 門禁。" : "帶 ID 卡前往 D1。");
    }

    void StartSevenStageIntro()
    {
        sevenStageTitleTime = SevenStageTitleDuration;
        sevenDirectionCueTime = SevenDirectionCueDuration;
    }

    float sevenIdleForCue, sevenWrongWayForCue;

    void TickSevenRouteReminder(float dt)
    {
        float dx = x - previousX;
        int route = SevenRouteDirection();
        bool idle = route != 0 && grounded && atk < 0 && roll < 0 && sevenParry < 0 &&
            Mathf.Abs(dx) < .0001f && Mathf.Abs(y - previousY) < .0001f;
        bool wrong = route != 0 && SevenClear() && dx * route < -.0001f;
        float idleBefore = sevenIdleForCue, wrongBefore = sevenWrongWayForCue;
        sevenIdleForCue = idle ? sevenIdleForCue + dt : 0;
        sevenWrongWayForCue = wrong ? sevenWrongWayForCue + dt : 0;
        if ((idleBefore < 3 && sevenIdleForCue >= 3) || (wrongBefore < 1 && sevenWrongWayForCue >= 1))
            sevenDirectionCueTime = SevenDirectionCueDuration;
    }

    int SevenRouteDirection()
    {
        if (sevenComplete) return 0;
        var room = SevenCurrent;
        if (sevenStage == SevenReturnFirst && (sevenHasIdCard || (sevenWhiteboxSeen & SevenDoorInspected) == 0))
            return AtD1Control() ? 0 : Math.Sign(room.doorPosition.x - x);
        if (SevenLeftPortalOpen && sevenHasIdCard) return -1;
        if (room.hasExit) return Math.Sign(room.portalX - x);
        return room.recorder != null && !sevenHasIdCard && !AtSevenArchiveDesk() ? Math.Sign(room.recorder.position.x - x) : 0;
    }

    void SevenMessage(string text, SevenNotice notice = SevenNotice.Info)
    {
        message = text;
        sevenNotice = notice;
        sevenMessageTime = 3.1f;
    }
}
