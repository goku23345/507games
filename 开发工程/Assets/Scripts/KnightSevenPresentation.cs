using UnityEngine;

public partial class KnightLevel
{
    const float SevenCameraDeadWidth = .32f, SevenCameraDeadHeight = .36f, SevenCameraSmoothTime = .32f;
    const float SevenBossCameraUpDeadZone = .30f, SevenBossCameraDownDeadZone = .04f, SevenBossCameraDropSmoothing = .10f;
    Vector2 sevenCameraCenter, sevenCameraVelocity;
    float SevenCameraFollowZoom => sevenStage == 7 ? 7.4f : 4.75f;
    float SevenCameraZoom => sevenStage == 7 ? SevenCameraFollowZoom : 7.085f;
    float SevenCameraHeight => sevenStage == 7 ? 3.9f : 2.25f;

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
        float halfSpan = (right - left) * .5f;
        float aspect = cam.aspect;
        zoom = Mathf.Min(requestedZoom, halfSpan / aspect);
        float halfView = zoom * aspect;
        float midpoint = left + halfSpan;
        return new Vector2(Mathf.Min(left + halfView, midpoint), Mathf.Max(right - halfView, midpoint));
    }

    void ResetSevenCamera()
    {
        Vector2 range = SevenCameraCenterRange(SevenCameraZoom, out float zoom);
        float focus = sevenStage == 7 ? Mathf.Clamp(x, 129, 146) : x;
        sevenCameraCenter = new Vector2(Mathf.Clamp(focus, range.x, range.y),
            y + Mathf.Min(SevenCameraHeight, zoom * .55f));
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
        if (sevenStage == 7) playerX = Mathf.Clamp(playerX, 129 - halfWidth, 146 + halfWidth);
        playerX = Mathf.Clamp(playerX, range.x - halfWidth, range.y + halfWidth);
        float boundedCenter = Mathf.Clamp(sevenCameraCenter.x, range.x, range.y);
        if (boundedCenter != sevenCameraCenter.x) sevenCameraVelocity.x = 0;
        sevenCameraCenter.x = boundedCenter;
        sevenCameraCenter.x = FollowSevenCameraAxis(sevenCameraCenter.x, playerX, halfWidth, dt, ref sevenCameraVelocity.x);
        float focusY = playerY + Mathf.Min(SevenCameraHeight, zoom * .55f);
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

    void VisualSeven()
    {
        var room = SevenCurrent;
        bool frozen = sevenHitStop > 0;
        heroAnim.speed = paused || frozen ? 0 : 1;
        if (sevenStage == 2) VisualSpikes();
        foreach (var trap in room.traps)
            PresentSpikeVisuals(trap.module, trap.time, trap.strip, trap.teeth);
        PresentCoins();
        hero.flipX = face < 0;
        hero.transform.localScale = new Vector3(SevenStandingHeroScale,
            sevenLow && !sevenSlide ? .88f : SevenStandingHeroScale, SevenStandingHeroScale);
        hero.color = sevenParry >= 0 ? new Color(.73f, .95f, 1) :
            inv > 0 && Mathf.Sin(clock * 35) > 0 ? new Color(1, .55f, .55f, .68f) : Color.white;
        string animation = hp <= 0 ? "Death" : sevenHurtRemaining > 0 ? "Hurt" : roll >= 0 ? "Roll" : sevenParry >= 0 ? "Block" :
            atk >= 0 ? "Attack" + combo : !grounded ? (vy > 0 ? "Jump" : "Fall") :
            Mathf.Abs(x - previousX) > .025f ? "Run" : "Idle";
        if (atk >= 0 && hp > 0 && sevenHurtRemaining <= 0 && roll < 0 && sevenParry < 0)
        {
            // Retarget the character pose to the effect's contact time.
            animState = animation;
            heroAnim.speed = 0;
            float poseTime = sevenCleaveAirCharging ? SevenCurrentSlash.FrameStart(SevenCleaveSwingFrame) : atk;
            heroAnim.Play(animation, 0, SevenCurrentSlash.BodyTime(poseTime));
        }
        else if (!frozen) Play(animation);
        if (sevenSlide)
            hero.transform.localScale = new Vector3(1.65f, 1.05f, 1.5f);

        if (room.key != null)
        {
            room.key.gameObject.SetActive(!sevenHasKey);
            room.key.rotation = Quaternion.Euler(0, clock * 110, 45);
        }
        var tutorialParry = SevenTutorialParryTarget();
        foreach (var enemy in room.enemies)
        {
            var e = enemy.foe;
            e.anim.speed = paused || frozen ? 0 : 1;
            e.root.position = new Vector3(e.x, e.y, -1.6f);
            e.root.rotation = Quaternion.Euler(0, e.face > 0 ? 90 : -90, 0);
            e.root.gameObject.SetActive(e.hp > 0 || !sevenBacktracking && (!sevenSaved || sevenStage != 6));
            e.warning.gameObject.SetActive(e.hp > 0 && (e.state == 1 || e.state == 2));
            if (e.hp <= 0 || e.state != 1 && e.state != 2) continue;
            Rect area = e.exitGuard ? BossDanger(e) : EnemyAttack(e);
            if (enemy.shooting)
            {
                float end = e.x + e.face * 4.8f;
                area = new Rect(Mathf.Min(e.x, end), e.y + .86f, 4.8f, .16f);
            }
            else if (!e.exitGuard) area = new Rect(area.x, e.y + .06f, area.width, .13f);
            e.warning.position = new Vector3(area.center.x, area.center.y, -.3f);
            e.warning.localScale = new Vector3(area.width, area.height, .12f);
            bool parryCue = tutorialParry == e || e.state == 1 && (e.exitGuard ?
                e.bossMove == 0 && e.t > BossWindup(e) - .16f :
                sevenStage == 6 && !enemy.shooting && e.t > tuning.enemyWindup - .16f);
            SevenColor(e.warning, enemy.shooting ? SevenPurple : parryCue ? Color.white :
                e.state == 2 ? new Color(1, .17f, .1f) : SevenGold);
        }
        if (sevenStage == 7) room.enemies[0].foe.root.localScale = Vector3.one * 1.2f;
    }

    void PresentSeven()
    {
        float interpolation = sevenTesting ? 1 : Mathf.Clamp01(accumulator / SevenStep);
        float px = Mathf.Lerp(previousX, x, interpolation), py = Mathf.Lerp(previousY, y, interpolation);
        hero.transform.position = new Vector3(px, py - .06f, -1.7f);
        PresentSevenSlashEffect(px, py);
        if (!sevenTesting && !paused && sevenCutTime == 0 && sevenHitStop == 0 && hp > 0)
            FollowSevenCamera(px, py, Time.unscaledDeltaTime);
        float cameraX = sevenCameraCenter.x;
        float cameraY = sevenCameraCenter.y;
        float zoom = SevenCameraZoom;
        if (sevenCutSwapped && sevenCutTime > 0)
        {
            float settle = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(SevenCutArrival, SevenCutLength, sevenCutTime));
            cameraX += 1.9f * settle;
            zoom += .58f * settle;
        }
        float remaining = sevenShakeRemaining / SevenShakeDuration;
        float shakeAge = SevenShakeDuration - sevenShakeRemaining;
        float shake = remaining * remaining;
        cameraX += Mathf.Cos(shakeAge * 93) * .19f * shake;
        cameraY += Mathf.Sin(shakeAge * 127 + .5f) * .12f * shake;
        float cleaveAge = SevenCleaveShakeDuration - sevenCleaveShakeRemaining;
        float cleaveStrength = sevenCleaveShakeRemaining / SevenCleaveShakeDuration;
        cameraY -= Mathf.Cos(cleaveAge * 100f) * .06f * cleaveStrength * cleaveStrength;
        // Confine the rendered view after the transition and impact offsets.
        Vector2 range = SevenCameraCenterRange(zoom, out float fittedZoom);
        cam.orthographicSize = fittedZoom;
        cameraX = Mathf.Clamp(cameraX, range.x, range.y);
        cam.transform.position = new Vector3(cameraX, cameraY, -10);
        cam.backgroundColor = sevenStage >= 6 ? new Color(.095f, .10f, .17f) : new Color(.085f, .125f, .17f);
    }

    string SevenHint()
    {
        string move = sevenControllerCues ? "左搖桿" : "A／D";
        string crouch = SevenGameKey("S"), jump = SevenGameKey("Space"), dodge = SevenGameKey("Shift");
        string parry = SevenGameKey("K");
        if (sevenHasKey && AtSevenUndergroundDoor())
            return "前往地下通道";
        if (sevenBacktracking)
        {
            if (sevenStage > SevenReturnFirst) return "已取得鑰匙 · 走進左側的傳送門，沿原路返回";
            if (x > 25.2f) return $"按住 {crouch} 往左蹲過低頂";
            if (x > 16f) return $"等地刺縮回，或用 {jump}／{dodge} 向左通過";
            if (x > 10.3f) return $"按住 {jump} 向左跨過缺口";
            return "繼續向左，前往地下門";
        }
        switch (sevenStage)
        {
            case 1: return x < 5f ? $"{move} 左右移動" : x < 12.1f ? $"按住 {crouch}＋{move}，從柱底蹲行通過" : "走進右側傳送門，前往第二關";
            case 2:
                if (sevenComplete) return "Demo 完成 · 已回到地下門旁";
                if (sevenHasKey) return sevenDoorOpen ? "前往已解鎖的地下門" : "帶著鑰匙前往地下門";
                if (x < 5) return "前方地下門上鎖。先沿主路完成移動練習。";
                if (x < 15) return $"{jump} 跳上台階，再跨過缺口";
                if (x < 24) return $"地刺黃燈預警，紅燈升起。可等回縮、跳過，或用 {dodge} 閃避。";
                return x < 29.2f ? $"地面按 {crouch}＋{dodge}，滑過柱底" : "走進傳送門，前往近戰訓練場";
            case 3: return SevenClear() ? "走進傳送門，前往遠程訓練場" : $"注意角色頭頂。出現 {parry} 時按下即可彈反。";
            case 4: return SevenClear() ? "走進傳送門，前往鑰匙室" : "遠距離會射擊，近距離改為揮擊。彈體不可彈反。";
            case 5: return "前往鑰匙所在處";
            case 6:
                if (x < sevenLiftExitX) return lift.gameObject.activeSelf || SevenCurrent.lifts.Count > 0
                    ? "走上自動升降台。到頂後向右跳上出口。" : "前往上層出口。";
                if (!SevenClear()) return "擊敗近戰與遠程怪，前往安全平台";
                return sevenBossSave == null || sevenSaved ? "走進右側傳送門，前往 Boss 場" :
                    "前往 Boss 傳送門前的存檔點";
            default: return SevenClear() ? "走進出口，返回第二關地下門旁" : "跳過地波、閃開衝撞與鎖定落點，趁收招反擊";
        }
    }

    void DrawSeven()
    {
        if (SevenScreenGlitchActive && Event.current.type != EventType.Repaint) return;
        DrawSevenScreen();
        if (SevenScreenGlitchActive)
            DrawSevenScreenGlitch(sevenGlitchAge, SevenGlitchSwap, SevenGlitchDuration, sevenGlitchAge >= SevenGlitchSwap);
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
        if (started) DrawSevenHud();

        var room = SevenCurrent;
        if (started)
        {
            foreach (var enemy in room.enemies)
            {
                var e = enemy.foe;
                if (e.hp > 0)
                    SevenWorldText(e.x, e.y + 2.65f, e.exitGuard ? "Boss" : enemy.ranged ? "遠程" : "近戰",
                        e.exitGuard ? SevenGold : enemy.ranged ? SevenPurple : Color.white);
                if (!e.exitGuard) DrawSevenEnemyHealth(enemy);
                if (showHitboxes && e.hp > 0)
                    DrawCombatRect(e.exitGuard ? BossDanger(e) : EnemyAttack(e), e.state == 2 ? Color.red : SevenGold);
            }
            if (!paused && hp > 0 && sevenScreen == SevenScreen.Play)
            {
                if (sevenCutTime == 0 || !sevenCutSwapped) DrawSevenWorldPrompts(room);
                if (sevenCutTime == 0) DrawSevenTutorialPrompt();
            }
            if (showHitboxes)
            {
                if (sevenStage == 2 && spikes != null)
                    DrawCombatRect(SpikeRect(), SpikePhase() == 2 ? Color.red : SevenGold);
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
            if (sevenCutSwapped && sevenCutTime < SevenCutLength - .03f) DrawSevenTransitionPanel();
            DrawSevenScreenGlitch(sevenCutTime, SevenCutArrival, .73f, sevenCutSwapped);
        }
        else if (sevenScreen != SevenScreen.Play) DrawSevenMenu();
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
            var top = new Vector3(point.position.x, point.position.y + SevenMapCatalog.CheckpointHeight, -1.35f);
            DrawSevenWorldPrompt(top, point.promptPower, saved ? "已存檔" : "存檔", saved ? "SAVED" : SevenGameKey("F"));
        }
        if (sevenKeyPromptPower > 0 && room.key != null)
        {
            // Keep the anchor above the rotating key even while it disappears on pickup.
            Vector3 top = room.key.position + Vector3.up * (.71f * room.key.lossyScale.y);
            DrawSevenWorldPrompt(top, sevenKeyPromptPower, "拾取鑰匙", SevenGameKey("F"));
        }
        if (sevenDoorPromptPower > 0)
        {
            Vector3 top = room.doorVisual != null
                ? room.doorVisual.transform.position + Vector3.up * SevenUndergroundDoorHeight
                : new Vector3(room.doorPosition.x, room.doorPosition.y + SevenPortalHeight, -1.7f);
            var (label, binding) = SevenUndergroundDoorPrompt();
            DrawSevenWorldPrompt(top, sevenDoorPromptPower, label, SevenGameKey(binding),
                displaySecondary: binding != "W" || !sevenControllerCues);
        }
    }

    (string label, string binding) SevenUndergroundDoorPrompt()
    {
        if (SevenUndergroundDoorOpening) return ("開門中", null);
        if (SevenUndergroundDoorReady) return ("進入地下通道", "W");
        if (sevenHasKey) return ("解鎖地下門", "F");
        return sevenDoorNeedsKey ? ("需要鑰匙", null) : ("檢查地下門", "F");
    }

    void DrawSevenWorldPrompt(Vector3 objectTop, float power, string label, string secondary, bool displaySecondary = true)
    {
        var anchor = cam.WorldToViewportPoint(objectTop);
        if (anchor.z <= 0 || anchor.x < 0 || anchor.x > 1 || anchor.y < 0 || anchor.y > 1) return;

        Rect panel = SevenWorldPromptBounds(new Vector2(anchor.x * NeonUiLayout.CanvasWidth,
            (1 - anchor.y) * NeonUiLayout.CanvasHeight));
        Rect raster = SevenWorldPromptRaster(panel, power);
        if (raster.height > 2)
        {
            NeonSlice(raster, neonPrimary, 12, Color.white);
            for (float y = raster.y + 4; y < raster.yMax - 3; y += 4)
                NeonFill(new Rect(raster.x + 12, y, raster.width - 24, 1), new Color(.025f, .08f, .12f, .12f));
        }

        float beam = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.28f, .72f, power));
        if (beam > 0)
        {
            NeonFill(new Rect(raster.x, raster.center.y - 2, raster.width, 4), NeonOpacity(NeonCyan, .42f * beam));
            NeonFill(new Rect(raster.x, raster.center.y - 1, raster.width, 2),
                NeonOpacity(new Color32(191, 255, 255, 255), beam));
        }

        float textOpacity = Mathf.InverseLerp(.72f, .96f, power);
        if (textOpacity > 0)
        {
            Color previous = GUI.color;
            GUI.color = NeonOpacity(previous, textOpacity);
            var ink = new Color32(6, 18, 26, 255);
            if (secondary == null) NeonLabel(panel, label, 13, ink, TextAnchor.MiddleCenter);
            else DrawNeonCenteredButtonLabel(panel, label, secondary, ink, displaySecondary: displaySecondary);
            GUI.color = previous;
        }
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
