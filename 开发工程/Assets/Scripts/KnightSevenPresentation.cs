using UnityEngine;

public partial class KnightLevel
{
    const float SevenCameraDeadWidth = .32f, SevenCameraDeadHeight = .36f, SevenCameraSmoothTime = .32f;
    const float SevenBossCameraUpDeadZone = .30f, SevenBossCameraDownDeadZone = .04f, SevenBossCameraDropSmoothing = .10f;
    const float SevenBossCameraEdgeMargin = 1.8f;
    const float SevenHeroFeetRenderOffset = .06f;
    Vector2 sevenCameraCenter, sevenCameraVelocity;
    float SevenCameraFollowZoom => sevenStage == 7 ? 7.4f : 4.75f;
    float SevenCameraZoom => sevenStage == 7 ? SevenCameraFollowZoom : 7.085f;
    float SevenCameraHeight => sevenStage == 7 ? 3.9f : 2.25f;

    float ClampSevenCameraY(float center, float zoom)
    {
        if (sevenStage == 1) return Mathf.Max(center, SevenMapCatalog.OutskirtsFoundationBottom + zoom);
        if (SevenCurrent.artStage < 2) return center;
        float groundRow = SevenMapCatalog.StageGroundPixel(sevenStage);
        float scale = SevenMapCatalog.StageArtPixelsPerUnit(sevenStage);
        float top = SevenCurrent.startY + groundRow / scale;
        float bottom = SevenCurrent.startY - (964f - groundRow) / scale;
        return Mathf.Clamp(center, bottom + zoom, top - zoom);
    }

    Vector2 SevenCameraCenterRange(float requestedZoom, out float zoom)
    {
        var room = SevenCurrent;
        float left = room.entryX - SevenPortalCameraPadding;
        float right = Mathf.Max(room.lastX, room.entryX + SevenPortalCameraPadding);
        if (room.hasExit)
        {
            left = Mathf.Min(room.entryX, room.portalX) - SevenPortalCameraPadding;
            right = Mathf.Max(room.entryX, room.portalX) + SevenPortalCameraPadding;
        }
        if (sevenStage == 1)
        {
            left = Mathf.Min(left, SevenMapCatalog.OutskirtsLeft);
            right = Mathf.Max(right, SevenMapCatalog.OutskirtsRight);
        }
        if (room.artStage >= 2)
        {
            left = SevenArtLeft(room);
            right = left + SevenMapCatalog.StageCanvasWidth / SevenMapCatalog.StageArtPixelsPerUnit(room.artStage);
        }
        else if (sevenStage == 7 && bossEngaged)
        {
            left = Mathf.Min(left, room.entryX - SevenBossCameraEdgeMargin);
            right = Mathf.Max(right, room.lastX + SevenBossCameraEdgeMargin);
        }
        float halfSpan = (right - left) * .5f;
        float aspect = cam.aspect;
        zoom = Mathf.Min(requestedZoom, halfSpan / aspect);
        if (room.artStage >= 2) zoom = Mathf.Min(zoom, 482f / SevenMapCatalog.StageArtPixelsPerUnit(room.artStage));
        float halfView = zoom * aspect;
        float midpoint = left + halfSpan;
        return new Vector2(Mathf.Min(left + halfView, midpoint), Mathf.Max(right - halfView, midpoint));
    }

    void ResetSevenCamera()
    {
        Vector2 range = SevenCameraCenterRange(SevenCameraZoom, out float zoom);
        float focus = sevenStage == 7 ? Mathf.Clamp(x, 129, 146) : x;
        sevenCameraCenter = new Vector2(Mathf.Clamp(focus, range.x, range.y),
            ClampSevenCameraY(y + Mathf.Min(SevenCameraHeight, zoom * .55f), zoom));
        sevenCameraVelocity = Vector2.zero;
    }

    void FollowSevenCamera(float playerX, float playerY, float dt)
    {
        if (dt <= 0) return;
        Vector2 range = SevenCameraCenterRange(SevenCameraZoom, out float zoom);
        float followZoom = Mathf.Min(SevenCameraFollowZoom, zoom);
        float halfWidth = followZoom * cam.aspect * SevenCameraDeadWidth;
        float halfHeight = followZoom * SevenCameraDeadHeight;
        // Limit the target so the boss viewport eases to its authored horizontal bounds.
        if (sevenStage == 7 && bossEngaged && !SevenClear())
            playerX = Mathf.Clamp(playerX, SevenCurrent.entryX + 10.5f - halfWidth,
                SevenCurrent.lastX - 11.5f + halfWidth);
        playerX = Mathf.Clamp(playerX, range.x - halfWidth, range.y + halfWidth);
        float boundedCenter = Mathf.Clamp(sevenCameraCenter.x, range.x, range.y);
        if (boundedCenter != sevenCameraCenter.x) sevenCameraVelocity.x = 0;
        sevenCameraCenter.x = boundedCenter;
        sevenCameraCenter.x = FollowSevenCameraAxis(sevenCameraCenter.x, playerX, halfWidth, dt, ref sevenCameraVelocity.x);
        float focusY = ClampSevenCameraY(playerY + Mathf.Min(SevenCameraHeight, zoom * .55f), zoom);
        bool followDown = focusY < sevenCameraCenter.y;
        if (sevenStage == 7)
            halfHeight = Mathf.Min(halfHeight, followDown ? SevenBossCameraDownDeadZone : SevenBossCameraUpDeadZone);
        float verticalSmoothing = sevenStage == 7 && followDown ? SevenBossCameraDropSmoothing : SevenCameraSmoothTime;
        sevenCameraCenter.y = FollowSevenCameraAxis(sevenCameraCenter.y, focusY, halfHeight, dt,
            ref sevenCameraVelocity.y, verticalSmoothing);
    }

    static float FollowSevenCameraAxis(float center, float focus, float halfZone, float dt, ref float velocity,
        float smoothing = SevenCameraSmoothTime)
    {
        float delta = focus - center;
        if (Mathf.Abs(delta) <= halfZone + .005f)
        {
            velocity = 0;
            return center;
        }
        float target = focus - Mathf.Sign(delta) * halfZone;
        return Mathf.SmoothDamp(center, target, ref velocity, smoothing, Mathf.Infinity, dt);
    }

    void FrameSevenEncounter(float playerX, float playerY, ref float cameraX, ref float cameraY, ref float zoom)
    {
        bool bossFight = sevenStage == 7 && bossEngaged;
        if (sevenStage != 2 && !bossFight) return;
        Foe opponent = null;
        foreach (var enemy in SevenCurrent.enemies)
        {
            Foe foe = enemy.foe;
            if (foe.hp <= 0 || (bossFight && !foe.exitGuard)) continue;
            if (opponent == null || Mathf.Abs(foe.x - playerX) < Mathf.Abs(opponent.x - playerX)) opponent = foe;
        }
        if (opponent == null) return;

        float opponentHalfWidth = opponent.exitGuard ? 1.28f : .75f;
        float left = Mathf.Min(playerX - .85f, opponent.x - opponentHalfWidth) - .48f;
        float right = Mathf.Max(playerX + .85f, opponent.x + opponentHalfWidth) + .48f;
        float bottom = Mathf.Min(playerY, opponent.y) - .25f;
        float top = Mathf.Max(playerY + 2.5f, opponent.y + (opponent.exitGuard ? 3.3f : 2.8f));
        const float belowCenter = .82f, aboveCenter = .76f;
        float requiredZoom = Mathf.Max((right - left) / (2 * cam.aspect), (top - bottom) / (belowCenter + aboveCenter));
        Vector2 range = SevenCameraCenterRange(Mathf.Max(zoom, requiredZoom), out zoom);
        float halfView = zoom * cam.aspect;

        // Keep the usual follow position whenever both fighters fit inside the frame.
        float leftCenter = Mathf.Clamp(right - halfView, range.x, range.y);
        float rightCenter = Mathf.Clamp(left + halfView, range.x, range.y);
        cameraX = Mathf.Clamp(cameraX, leftCenter, Mathf.Max(leftCenter, rightCenter));
        float lowCenter = top - zoom * aboveCenter;
        float highCenter = bottom + zoom * belowCenter;
        cameraY = lowCenter <= highCenter ? Mathf.Clamp(cameraY, lowCenter, highCenter) : (lowCenter + highCenter) * .5f;
    }

    void VisualSeven()
    {
        var room = SevenCurrent;
        float motionRate = sevenHitStop > 0 || SevenPromptOpen ? 0 : SevenParryWorldRate;
        PresentSevenHero(motionRate);
        if (room.exitGate != null) SevenColor(room.exitGate, SevenExitOpen() ? SevenReady : SevenFrameColor);
        foreach (var trap in room.traps)
            PresentSpikeVisuals(trap.module, trap.time, trap.strip, trap.teeth);
        PresentCoins();
        foreach (var gel in room.gels)
        {
            if (!gel.visual.gameObject.activeSelf) continue;
            gel.visual.sprite = PickupArt.Potion(clock);
            float pulse = .88f + .12f * Mathf.Sin(clock * Mathf.PI);
            gel.halo.color = new Color(1, 1, 1, pulse);
        }
        if (room.key != null)
        {
            room.key.gameObject.SetActive(!sevenHasKey);
            if (!sevenHasKey && room.keyGlint != null)
            {
                room.keyGlint.sprite = SevenKeyGlintFrame;
                if (room.keyHalo != null) room.keyHalo.color = new Color(1, 1, 1, .9f + .1f * Mathf.Sin(clock * 3.8f));
            }
        }
        var tutorialParry = SevenTutorialParryTarget();
        foreach (var enemy in room.enemies)
        {
            var e = enemy.foe;
            if (e.exitGuard) { PresentR07(e); continue; }
            PresentSevenMob(enemy);
            e.warning.gameObject.SetActive(e.hp > 0 && (e.state == 1 || e.state == 2));
            if (e.hp <= 0 || e.state != 1 && e.state != 2) continue;
            Rect area = EnemyAttack(e);
            if (enemy.rammer)
            {
                float end = e.face > 0 ? room.ramDoorBounds.xMin : room.entryX;
                area = e.state == 1 ? Rect.MinMaxRect(Mathf.Min(e.x, end), e.y + .035f, Mathf.Max(e.x, end), e.y + .15f) :
                    new Rect(e.x - .58f, e.y + .035f, 1.16f, .13f);
            }
            else if (enemy.shooting)
            {
                float end = e.x + e.face * 4.8f;
                area = new Rect(Mathf.Min(e.x, end), e.y + SevenShotHeight - .08f, 4.8f, .16f);
            }
            else area = new Rect(area.x, e.y + .06f, area.width, .13f);
            e.warning.position = new Vector3(area.center.x, area.center.y, -.3f);
            e.warning.localScale = new Vector3(area.width, area.height, .12f);
            bool parryCue = tutorialParry == e || e.state == 1 && sevenStage == 6 &&
                !enemy.shooting && e.t > tuning.enemyWindup - .16f;
            SevenColor(e.warning, enemy.shooting ? SevenPurple : parryCue ? Color.white :
                e.state == 2 ? new Color(1, .17f, .1f) : SevenGold);
        }
        if (sevenStage == 7)
        {
            var boss = room.enemies[0].foe;
            float age = sevenBossIntroRemaining > 0 ? SevenBossIntroAge : 0;
            room.arenaGate.gameObject.SetActive((bossEngaged || age >= SevenBossLatch) && boss.hp > 0);
            if (room.entranceChain != null)
            {
                float swing = Mathf.Max(0, age - SevenBossLatch);
                room.entranceChain.localRotation = Quaternion.Euler(0, 0,
                    7 * Mathf.Sin(swing * 8) * Mathf.Exp(-swing * 2.7f));
            }
        }
    }

    float SevenRenderInterpolation => sevenTesting || SevenPromptOpen ? 1 : Mathf.Clamp01(accumulator / SevenStep);

    void PresentSeven()
    {
        float interpolation = SevenRenderInterpolation;
        float px = SevenDodgeRenderX(interpolation), py = Mathf.Lerp(previousY, y, interpolation);
        if (SevenOutskirtsWalkingIn)
        {
            SevenCameraCenterRange(SevenCameraZoom, out float openingZoom);
            float offscreen = sevenCameraCenter.x - openingZoom * cam.aspect - 1.15f;
            px = Mathf.Lerp(offscreen, px, sevenOutskirtsIntroAge / SevenOutskirtsWalkIn);
        }
        bool bossIntro = SevenBossEntrancePending || sevenBossIntroRemaining > 0;
        float entranceZoom = 0;
        Vector2 entranceRange = bossIntro ? SevenCameraCenterRange(4.75f, out entranceZoom) : Vector2.zero;
        if (bossIntro && (SevenBossEntrancePending || SevenBossWalkingIn))
        {
            float offscreen = entranceRange.x - entranceZoom * cam.aspect - 1.15f;
            px = Mathf.Lerp(offscreen, px, SevenBossEntrancePending ? 0 : SevenBossIntroAge / SevenBossWalkIn);
        }
        hero.transform.position = new Vector3(px, py - SevenHeroFeetRenderOffset, -1.7f);
        PresentSevenSlashEffect(px, py);
        PresentSevenHealEffects(px, py);
        if (!sevenTesting && !paused && !SevenOutskirtsControlLocked && !SevenWhiteboxInputLocked && sevenCutTime == 0 && sevenHitStop == 0 && hp > 0)
            FollowSevenCamera(px, py, Time.unscaledDeltaTime * SevenParryWorldRate);
        float cameraX = sevenCameraCenter.x;
        float cameraY = sevenCameraCenter.y;
        float zoom = SevenCameraZoom;
        if (SevenOutskirtsIntroPlaying)
        {
            Vector2 focus = SevenOutskirtsIntroCamera();
            cameraX = focus.x;
            cameraY = focus.y;
        }
        if (sevenCutSwapped && sevenCutTime > 0 && !bossIntro)
        {
            float settle = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(SevenCutArrival, SevenCutLength, sevenCutTime));
            cameraX += 1.9f * settle;
            zoom += .58f * settle;
        }
        float pull = SevenParryCameraPull;
        if (pull > 0)
        {
            // Blend the rendered camera toward the hero without moving the underlying follow target.
            cameraX = Mathf.Lerp(cameraX, px, .72f * pull);
            cameraY = Mathf.Lerp(cameraY, py + 1.15f, .68f * pull);
            SevenCameraCenterRange(zoom, out float normalZoom);
            zoom = normalZoom * Mathf.Lerp(1, .88f, pull);
        }
        float remaining = sevenShakeRemaining / SevenShakeDuration;
        float shakeAge = SevenShakeDuration - sevenShakeRemaining;
        float shake = remaining * remaining;
        cameraX += Mathf.Cos(shakeAge * 93) * .19f * shake;
        cameraY += Mathf.Sin(shakeAge * 127 + .5f) * .12f * shake;
        float cleaveAge = SevenCleaveShakeDuration - sevenCleaveShakeRemaining;
        float cleaveStrength = sevenCleaveShakeRemaining / SevenCleaveShakeDuration;
        cameraY -= Mathf.Cos(cleaveAge * 100f) * .06f * cleaveStrength * cleaveStrength;
        float crescentAge = CrescentShakeDuration - sevenCrescentShakeRemaining;
        float crescentStrength = sevenCrescentShakeRemaining / CrescentShakeDuration;
        cameraX += Mathf.Cos(crescentAge * 78) * .38f * crescentStrength * crescentStrength;
        cameraY += Mathf.Sin(crescentAge * 97 + .8f) * .24f * crescentStrength * crescentStrength;
        float parryKick = SevenParryCameraKick;
        cameraX += sevenParryImpactDirection * Mathf.Cos(sevenParryFeedbackAge * 68) * .15f * parryKick;
        cameraY += Mathf.Cos(sevenParryFeedbackAge * 79) * .09f * parryKick;
        if (bossIntro)
        {
            var boss = SevenCurrent.enemies[0].foe;
            float age = SevenBossEntrancePending ? 0 : SevenBossIntroAge;
            float push = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(SevenBossPanStart, 2.82f, age));
            float settle = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(4.70f, SevenBossIntroDuration, age));
            float startY = ClampSevenCameraY(y + entranceZoom * .55f, entranceZoom);
            cameraX = Mathf.Lerp(Mathf.Lerp(entranceRange.x, boss.x, push), cameraX, settle);
            cameraY = Mathf.Lerp(Mathf.Lerp(startY, boss.y + 1.55f, push), cameraY, settle);
            float air = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(3.10f, 3.60f, age));
            cameraY += air * push * 1.48f;
            float impact = age - R07View.EntranceLand;
            if (impact >= 0 && impact < .36f)
            {
                float recoil = .28f * Mathf.Pow(1 - impact / .36f, 2);
                cameraY -= recoil * Mathf.Cos(impact * 70);
                cameraX += recoil * .52f * Mathf.Sin(impact * 84);
            }
            zoom = Mathf.Lerp(Mathf.Lerp(entranceZoom, 3.35f, push), zoom, settle);
        }
        else if (sevenCutTime == 0 && hp > 0) FrameSevenEncounter(px, py, ref cameraX, ref cameraY, ref zoom);
        if (sevenStage == 7 && bossEngaged)
        {
            var boss = SevenCurrent.enemies[0].foe;
            FrameR07Phase(boss, ref cameraX, ref cameraY, ref zoom);
            Vector2 offset = R07CameraOffset(boss);
            cameraX += offset.x;
            cameraY += offset.y;
        }
        // Confine the rendered view after the transition and impact offsets.
        Vector2 range = SevenCameraCenterRange(zoom, out float fittedZoom);
        cam.orthographicSize = fittedZoom;
        cameraX = Mathf.Clamp(cameraX, range.x, range.y);
        cameraY = ClampSevenCameraY(cameraY, fittedZoom);
        cam.transform.position = new Vector3(cameraX, cameraY, -10);
        cam.backgroundColor = sevenStage >= 6 ? new Color(.095f, .10f, .17f) : new Color(.085f, .125f, .17f);
        if (sevenStage == 1) PresentSevenOutskirtsBackdrop(cameraX, cameraY, fittedZoom * cam.aspect);
    }

    string SevenHint()
    {
        string move = sevenControllerCues ? "左搖桿" : "A／D";
        string crouch = SevenGameKey("S"), jump = SevenGameKey("Space"), dodge = SevenGameKey("Shift");
        string parry = SevenGameKey("K");
        if (sevenHasKey && AtSevenUndergroundDoor())
            return "前往地下通道";
        if (sevenHasKey && SevenLeftPortalOpen)
            return "持有地下室鑰匙 · 穿過左側傳送門，返回 D1";
        switch (sevenStage)
        {
            case 1: return SevenOutskirtsHint(move, jump, dodge, crouch);
            case 2:
                if (sevenComplete) return "Demo 完成 · 已回到地下門旁";
                if (sevenHasKey) return "帶著鑰匙往左，前往地下室 D1";
                return SevenClear() ? "搬運區已清場。走進右側傳送門。" : $"D1 暫時上鎖。向右擊敗近戰怪，留意 {parry} 招架提示。";
            case 3: return SevenClear() ? "右往搬運區 2，或從左側折返。" :
                $"跨過兩段地刺。用掩體或 {dodge} 避開彈體，跳上低台接近射手。";
            case 4:
                if (sevenRamPending) return "向右查看 D2 破損門。";
                if (AtSevenRammerReset()) return $"按 {SevenGameKey("F")} 重試引撞";
                return SevenExitOpen() ? "D2 已破。向右進入值班室。" : "站在怪物與 D2 中間的橙線，引牠朝門衝撞。";
            case 5: return $"走到桌旁按 {SevenGameKey("F")} 查看文件。左門可折返。";
            case 6:
                if (!SevenClear()) return "清理三隻敵人，開啟升降台通路。";
                if (x < sevenLiftExitX) return "搭乘升降台。到頂後向右跳到安全平台。";
                return sevenBossSave == null || sevenSaved ? "從右側傳送門進入 R-07 戰場。" : "前往 Boss 門前的存檔終端。";
            default: return SevenClear() ? "走進右側出口，查看戰後劇情。" : "避開肩撞、風斬與噴發柱，趁 R-07 收招反擊。";
        }
    }

    void DrawSeven()
    {
        if ((SevenScreenGlitchActive || SevenNewGameTransitionActive) &&
            Event.current.type != EventType.Repaint) return;
        DrawSevenScreen();
        if (SevenScreenGlitchActive)
            DrawSevenScreenGlitch(sevenGlitchAge, SevenGlitchSwap, SevenGlitchDuration, sevenGlitchAge >= SevenGlitchSwap);
        if (SevenNewGameTransitionActive) DrawSevenNewGameTransition();
    }

    void DrawSevenScreen()
    {
        if (sevenScreen == SevenScreen.Title)
        {
            DrawSevenTitle();
            return;
        }
        if (hero == null) return;
        if (started && hp <= 0 && sevenHitStop == 0)
        {
            DrawSevenDeath();
            return;
        }
        if (started)
        {
            if (sevenScreen == SevenScreen.Play && sevenCutTime == 0) DrawSevenParryFeedback();
            float strength = sevenHudHurtTime / SevenHudHurtDuration;
            float age = SevenHudHurtDuration - sevenHudHurtTime;
            Vector3 offset = new Vector3(Mathf.Round(Mathf.Cos(age * 92f) * 7f * strength),
                Mathf.Round(Mathf.Sin(age * 115f) * 4f * strength), 0);
            using (new NeonLayoutScope(this, "hud", Matrix4x4.Translate(offset))) DrawSevenHud();
        }

        var room = SevenCurrent;
        if (started)
        {
            foreach (var enemy in room.enemies)
            {
                var e = enemy.foe;
                if (e.hp > 0 && (!e.exitGuard || bossEngaged))
                    SevenWorldText(e.x, e.y + 2.65f, e.exitGuard ? "R-07" : enemy.ranged ? "遠程" : enemy.rammer ? "衝撞" : "近戰",
                        e.exitGuard ? SevenGold : enemy.ranged ? SevenPurple : Color.white);
                if (!e.exitGuard) DrawSevenEnemyHealth(enemy);
                if (showHitboxes && e.hp > 0)
                {
                    if (e.exitGuard) DrawR07Debug(e);
                    else DrawCombatRect(EnemyAttack(e), e.state == 2 ? Color.red : SevenGold);
                }
            }
            if (!paused && hp > 0 && sevenScreen == SevenScreen.Play && !SevenOutskirtsControlLocked && !SevenWhiteboxInputLocked)
            {
                if (sevenCutTime == 0 || !sevenCutSwapped) DrawSevenWorldPrompts(room);
                if (sevenCutTime == 0) DrawSevenTutorialPrompt();
            }
            if (showHitboxes)
            {
                foreach (var trap in room.traps)
                    DrawCombatRect(SpikeBounds(trap.module), SpikePhaseAt(trap.module, trap.time) == 2 ? Color.red : SevenGold);
                DrawCombatRect(PlayerBody(), Color.cyan);
                RectInt[] slashBoxes = ActiveSevenSlashBoxes();
                if (slashBoxes != null)
                    foreach (RectInt box in slashBoxes) DrawCombatRect(SevenSlashWorldBox(box), Color.red);
                else if (SevenSlashHasHitbox)
                    DrawCombatRect(PlayerAttack(), Color.red);
                foreach (var effect in sevenSlashEffects)
                    if (effect.IsContinuingActive)
                        foreach (RectInt box in effect.timing.HitBoxes(effect.age))
                            DrawCombatRect(SlashWorldBox(box, effect.timing, effect.placement), Color.red);
                foreach (var shot in sevenShots)
                    DrawCombatRect(new Rect(shot.x - SevenShotRadius, shot.y - SevenShotRadius,
                        SevenShotRadius * 2, SevenShotRadius * 2), SevenPurple);
            }
        }
        if (sevenCutTime > 0)
        {
            if (sevenCutChapterPanel && sevenCutSwapped && sevenCutTime < SevenCutLength - .03f)
                DrawSevenTransitionPanel();
            DrawSevenScreenGlitch(sevenCutTime, SevenCutArrival, .73f, sevenCutSwapped);
        }
        else if (sevenScreen != SevenScreen.Play) DrawSevenMenu();
        else if (started && !paused && Event.current.type == EventType.Repaint)
        {
            if (sevenEndingRemaining > 0)
            {
                DrawSevenCredits();
                return;
            }
            if (sevenOutskirtsLessonOpen)
            {
                DrawSevenOutskirtsLesson();
                DrawSevenTutorialPrompt();
            }
            else if (SevenWhiteboxInputLocked) DrawSevenWhiteboxScript();
            else if (!SevenOutskirtsIntroPlaying)
            {
                if (sevenStageTitleTime > 0) DrawSevenStageTitle();
                if (sevenDirectionCueTime > 0) DrawSevenDirectionCue(SevenRouteDirection());
            }
            DrawSevenBossDefeatStatus();
        }
    }

    static float SevenCueOpacity(float remaining, float duration, float fadeIn, float fadeOut) =>
        Mathf.SmoothStep(0, 1, Mathf.Min((duration - remaining) / fadeIn, remaining / fadeOut));

    void DrawSevenStageTitle()
    {
        using var display = new NeonLayoutScope(this, null, SevenFrontEndFit());
        Rect title = new Rect(140, 305, NeonUiLayout.CanvasWidth - 280, 110);
        float opacity = SevenCueOpacity(sevenStageTitleTime, SevenStageTitleDuration, .28f, .52f);
        Rect shadow = new Rect(title.position + new Vector2(2, 2), title.size);
        GUI.color = NeonOpacity(Color.white, opacity);
        NeonLabel(shadow, SevenTitles[sevenStage - 1], 56, NeonBackground, TextAnchor.MiddleCenter);
        NeonLabel(title, SevenTitles[sevenStage - 1], 56, Color.white, TextAnchor.MiddleCenter);
        GUI.color = Color.white;
    }

    void DrawSevenDirectionCue(int direction)
    {
        if (direction == 0) return;
        bool right = direction > 0;
        Matrix4x4 fit = SevenFrontEndFit();
        float canvasWidth = NeonUiLayout.CanvasWidth;
        Rect safe = Screen.safeArea;
        fit.m03 = right ? canvasWidth * (safe.xMax / Screen.width - fit.m00) : canvasWidth * safe.xMin / Screen.width;
        using var display = new NeonLayoutScope(this, null, fit);
        const float inset = 30, width = 262;
        float x = right ? canvasWidth - width - inset : inset;
        var frame = new Rect(x, 310, width, 100);
        var label = new Rect(x + (right ? 8 : 88), 310, 166, 100);
        var arrow = new Rect(x + (right ? 179 : 8), 322, 76, 76);
        float opacity = SevenCueOpacity(sevenDirectionCueTime, SevenDirectionCueDuration, .16f, .36f);

        NeonStroke(Rect.MinMaxRect(frame.xMin - 8, frame.yMin - 8, frame.xMax + 8, frame.yMax + 8),
            NeonOpacity(NeonMagenta, opacity * .14f), 8);
        NeonFill(frame, NeonOpacity(NeonBackground, opacity * .88f));
        NeonStroke(frame, NeonOpacity(NeonCyan, opacity * .83f), 6);
        DrawSevenDirectionFrameLight(frame, opacity);

        GUI.color = NeonOpacity(Color.white, opacity);
        NeonLabel(new Rect(label.position + new Vector2(3, 3), label.size), "GO!", 46, NeonMagenta,
            TextAnchor.MiddleCenter, display: true);
        NeonLabel(label, "GO!", 46, NeonInk, TextAnchor.MiddleCenter, display: true);
        if (neonGoArrow != null)
            GUI.DrawTextureWithTexCoords(NeonPaintRect(arrow), neonGoArrow, right ? new Rect(0, 0, 1, 1) : new Rect(1, 0, -1, 1));
        GUI.color = Color.white;
    }

    void DrawSevenDirectionFrameLight(Rect frame, float opacity)
    {
        const int segments = 20, step = 6;
        float halfPerimeter = frame.width + frame.height;
        float perimeter = 2 * halfPerimeter;
        float distance = (SevenDirectionCueDuration - sevenDirectionCueTime) * 760f;
        for (int i = segments - 1; i >= 0; i--)
        {
            float position = Mathf.Repeat(distance - i * step, perimeter);
            Rect stripe;
            if (position < frame.width)
                stripe = new Rect(frame.x + position, frame.y, Mathf.Min(step, frame.width - position), 6);
            else if (position < halfPerimeter)
                stripe = new Rect(frame.xMax - 6, frame.y + position - frame.width, 6,
                    Mathf.Min(step, halfPerimeter - position));
            else if (position < halfPerimeter + frame.width)
                stripe = new Rect(Mathf.Max(frame.x, frame.xMax - (position - halfPerimeter) - step), frame.yMax - 6,
                    Mathf.Min(step, halfPerimeter + frame.width - position), 6);
            else
                stripe = new Rect(frame.x, Mathf.Max(frame.y, frame.y + perimeter - position - step), 6,
                    Mathf.Min(step, perimeter - position));
            float intensity = 1f - i / (float)segments;
            NeonFill(stripe, NeonOpacity(Color.Lerp(NeonMagenta, Color.white, intensity), opacity * intensity));
        }
    }

    void DrawSevenTransitionPanel()
    {
        Rect panel = new Rect(328, 262, 624, 171);
        using var display = new NeonLayoutScope(this, null, SevenFrontEndFit());
        using var layout = NeonMoveGroup("screen.Transition", "過場面板", panel);
        NeonPanelHeader(panel, $"{sevenStage:00}   {SevenTitles[sevenStage - 1]}", "NEON DISTRICT");
        if (sevenSubtitles)
            NeonLabel(NeonPlace("screen.Transition.subtitle", "過場字幕", new Rect(354, 357, 572, 52)),
                sevenArrival.Length > 0 ? sevenArrival : SevenArrivals[sevenStage - 1],
                21, NeonInk, TextAnchor.MiddleLeft);
    }

    static Rect SevenWorldPromptBounds(Vector2 objectTop) =>
        new Rect(objectTop.x - 76, objectTop.y - 52, 152, 42);

    static Rect SevenWorldPromptRaster(Rect panel, float power)
    {
        const float beamStage = .28f;
        float sweep = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, beamStage, power));
        float spread = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(beamStage, 1, power));
        var size = new Vector2(Mathf.Lerp(2, panel.width, sweep), Mathf.Lerp(2, panel.height, spread));
        return new Rect(panel.center - size * .5f, size);
    }

    void DrawSevenWorldPrompts(SevenRoom room)
    {
        if (Event.current.type != EventType.Repaint) return;
        foreach (var point in room.savePoints)
        {
            if (point.promptPower <= 0) continue;
            bool saved = SevenMapPointSaved(point);
            var top = new Vector3(point.position.x, point.position.y + (point.lamp == null ? SevenMapCatalog.CheckpointHeight : 1.45f), -1.35f);
            DrawSevenWorldPrompt(top, point.promptPower, saved ? "已存檔" : "存檔", saved ? "SAVED" : SevenGameKey("F"));
        }
        if (sevenKeyPromptPower > 0 && room.key != null)
        {
            Vector3 top = room.key.position + Vector3.up * (SevenMapCatalog.KeyFrameSize.y * .5f + .2f);
            DrawSevenWorldPrompt(top, sevenKeyPromptPower, sevenHasKey ? "重讀文件" : "查看桌面", SevenGameKey("F"));
        }
        if (sevenDoorPromptPower > 0)
        {
            float doorHeight = room.doorOpenArt == null ? SevenUndergroundDoorHeight : 5f;
            var top = new Vector3(room.doorPosition.x, room.doorPosition.y + doorHeight, -1.7f);
            var (label, binding) = SevenUndergroundDoorPrompt();
            DrawSevenWorldPrompt(top, sevenDoorPromptPower, label, SevenGameKey(binding),
                displaySecondary: binding != "W" || !sevenControllerCues);
        }
        if (AtSevenRammerReset())
            DrawSevenWorldPrompt(new Vector3(room.ramDoorBounds.center.x, room.ramDoorBounds.yMax + .45f, -.7f), 1,
                "重試引撞", SevenGameKey("F"));
        if (sevenStage == 2 && Mathf.Abs(x - room.doorPosition.x) < 10)
            SevenWorldText(room.doorPosition.x, room.doorPosition.y + 3.38f, "D1 地下室", SevenGold);
    }

    (string label, string binding) SevenUndergroundDoorPrompt()
    {
        if (SevenUndergroundDoorOpening) return ("開門中", null);
        if (SevenUndergroundDoorReady) return ("進入地下通道", "W");
        if (sevenHasKey) return ("解鎖地下門", "F");
        return ("檢查地下門", "F");
    }

    void DrawSevenWorldPrompt(Vector3 objectTop, float power, string label, string secondary, bool displaySecondary = true,
        float warningAge = -1)
    {
        var anchor = cam.WorldToViewportPoint(objectTop);
        if (anchor.z <= 0 || anchor.x < 0 || anchor.x > 1 || anchor.y < 0 || anchor.y > 1) return;

        Rect panel = SevenWorldPromptBounds(new Vector2(anchor.x * NeonUiLayout.CanvasWidth,
            (1 - anchor.y) * NeonUiLayout.CanvasHeight));
        Rect raster = SevenWorldPromptRaster(panel, power);
        bool warning = warningAge >= 0;
        if (raster.height > 2)
        {
            NeonSlice(raster, warning ? neonDanger : neonPrimary, 12, Color.white);
            Color scanline = warning ? NeonOpacity(NeonRed, .13f) : new Color(.025f, .08f, .12f, .12f);
            for (float y = raster.y + 4; y < raster.yMax - 3; y += 4)
                NeonFill(new Rect(raster.x + 12, y, raster.width - 24, 1), scanline);
            if (warning) DrawSevenDoorWarningGlitch(raster, warningAge);
        }

        float beam = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.28f, .72f, power));
        if (beam > 0)
        {
            NeonFill(new Rect(raster.x, raster.center.y - 2, raster.width, 4),
                NeonOpacity(warning ? NeonRed : NeonCyan, .42f * beam));
            NeonFill(new Rect(raster.x, raster.center.y - 1, raster.width, 2),
                NeonOpacity(warning ? new Color32(255, 181, 190, 255) : new Color32(191, 255, 255, 255), beam));
        }

        float textOpacity = Mathf.InverseLerp(.72f, .96f, power);
        if (textOpacity > 0)
        {
            Color previous = GUI.color;
            GUI.color = NeonOpacity(previous, textOpacity);
            Color ink = warning ? new Color32(255, 173, 184, 255) : new Color32(6, 18, 26, 255);
            if (secondary == null) NeonLabel(panel, label, 13, ink, TextAnchor.MiddleCenter);
            else DrawNeonCenteredButtonLabel(panel, label, secondary, ink, displaySecondary: displaySecondary);
            GUI.color = previous;
        }
    }

    void DrawSevenDoorWarningGlitch(Rect raster, float age)
    {
        float strength = 1 - Mathf.InverseLerp(.04f, .29f, age);
        if (strength <= 0 || raster.height < 10) return;
        int tick = Mathf.FloorToInt(age * 35);
        float jitter = tick % 2 == 0 ? -3 : 3;
        float y = Mathf.Round(raster.y + raster.height * (.20f + .13f * (tick % 5)));
        NeonFill(new Rect(raster.x + jitter + 6, y, raster.width * .42f, 2), NeonOpacity(NeonRed, .9f * strength));
        NeonFill(new Rect(raster.x + raster.width * .58f - jitter, y + 4, raster.width * .34f, 1),
            NeonOpacity(NeonMagenta, .72f * strength));
        NeonFill(new Rect(raster.x + raster.width * .23f + jitter, raster.yMax - 7, raster.width * .15f, 1),
            NeonOpacity(NeonRed, .65f * strength));
    }

    void SevenWorldText(float px, float py, string label, Color color)
    {
        var p = cam.WorldToViewportPoint(new Vector3(px, py, -1.7f));
        if (p.x < 0 || p.x > 1 || p.y < 0 || p.y > 1) return;
        var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, font = font, fontSize = 17 };
        style.normal.textColor = color;
        GUI.Label(new Rect(p.x * 1280 - 122, (1 - p.y) * 720 - 15, 244, 30), label, style);
    }

    void SevenShade(float alpha) =>
        NeonFill(new Rect(0, 0, NeonUiLayout.CanvasWidth, NeonUiLayout.CanvasHeight), new Color(0, 0, 0, alpha));
}
