using System.Collections;
using UnityEngine;

public partial class KnightLevel
{
    void PlaceR07Test(Foe boss, R07Move move, float age, float dx, float dy = 0, int aim = 1)
    {
        ClearR07PlayerReaction();
        sevenHitStop = 0;
        sevenParryFeedbackAge = -1;
        hp = tuning.playerHP;
        inv = 0;
        roll = sevenParry = -1;
        boss.x = boss.home;
        boss.y = sevenActive ? SevenCurrent.startY : -18;
        x = boss.x + dx;
        y = boss.y + dy;
        BeginR07Move(boss, move, aim);
        boss.t = age;
        if (BossIsRam(boss) && age >= R07RamEnd) boss.bossRamTargetX = boss.x;
    }

    void VerifyR07Combat(Foe boss)
    {
        bossEngaged = true;
        Assert(boss.r07 != null && boss.anim == null && boss.root.GetComponentInChildren<MeshRenderer>() == null,
            "R-07 uses the new pixel actor, with no placeholder mesh or old Animator");
        Assert(R07View.Get("idle").Count == 4 && R07View.Get("walk").Count == 8 &&
            R07View.Get("fall").Count == 6 && R07View.Get("dissolve").Count == 6 &&
            R07View.Get("ram").Count == 10 && R07View.Get("ram-axe").Count == 18,
            "installed animation clips match the authored sprite counts");

        foreach (R07Move move in System.Enum.GetValues(typeof(R07Move)))
        {
            PlaceR07Test(boss, move, -R07WarningSeconds, 1);
            PresentR07(boss);
            var ring = boss.root.Find("R-07 skill warning").GetComponent<SpriteRenderer>();
            var lane = boss.root.Find("R-07 cannon warning lane").GetComponent<SpriteRenderer>();
            var reticle = boss.root.Find("R-07 cannon charge reticle").GetComponent<SpriteRenderer>();
            bool cannon = move == R07Move.Ultimate;
            Assert(!ring.enabled && lane.enabled == cannon && reticle.enabled == cannon &&
                !boss.warning.gameObject.activeSelf, "no premature release flash before " + move);
            boss.t = BossWindup(boss) - .18f;
            PresentR07(boss);
            var bright = ring.sprite;
            Assert(System.Array.TrueForAll(boss.root.GetComponentsInChildren<SpriteRenderer>(true),
                layer => layer == ring || layer.sharedMaterial.shader != ring.sharedMaterial.shader),
                "only the release flash uses the signal shader for " + move);
            if (boss.warning.gameObject.activeSelf)
                Assert(boss.warning.GetComponent<Renderer>().sharedMaterial.color != EnemyAttackTell.Magenta,
                    "the ground indicator keeps its own palette for " + move);
            bool danger = move is R07Move.Triglav or R07Move.Shockwave or R07Move.Ultimate;
            Assert(ring.color == (move == R07Move.Rift ? SevenPurple :
                danger ? EnemyAttackTell.Magenta : Color.white), "warning matches the opening hit of " + move);
            float scale = cannon ? 1.55f : move == R07Move.Rift ? .76f : 1.12f;
            Assert(ring.enabled && bright != null && Mathf.Approximately(ring.transform.localScale.x, scale * 1.5f) &&
                lane.enabled == cannon && hp == tuning.playerHP,
                "an anchored, harmless tell precedes " + move);
            boss.t = BossWindup(boss) - .015f;
            PresentR07(boss);
            Assert(ring.enabled && bright != ring.sprite, "the flash recedes during the final pose of " + move);
            TickBoss(boss, .02f);
            PresentR07(boss);
            Assert(!ring.enabled, "the tell ends on release of " + move);
        }

        foreach (var move in new[] { R07Move.RamAxe, R07Move.Sweep })
        {
            float release = move == R07Move.Sweep ? R07WindCrystalHitStart : R07AxeStart;
            PlaceR07Test(boss, move, release - .08f, 2, aim: -1);
            boss.state = 2;
            boss.bossSweepCrystals = true;
            PresentR07(boss);
            var cue = boss.root.Find("R-07 skill warning").GetComponent<SpriteRenderer>();
            Assert(cue.color == (move == R07Move.RamAxe ? EnemyAttackTell.Magenta : Color.white),
                "axe flash turns magenta while the second wind hit stays parryable");
            Assert(cue.enabled && cue.transform.localPosition.x < 0, "follow-up tell faces left for " + move);
            boss.bossCancelled = true;
            PresentR07(boss);
            Assert(!cue.enabled, "parry removes the follow-up tell for " + move);
        }

        PlaceR07Test(boss, R07Move.Palm, .275f, 1.4f);
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP && boss.state == 1, "palm warning is harmless");
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP - tuning.r07PalmDamage, "one palm strike hits at frame five");
        inv = 0;
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP - tuning.r07PalmDamage, "palm can only hit once");
        PlaceR07Test(boss, R07Move.Palm, .29f, -1.1f);
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP, "palm cannot hit behind its reach");
        PlaceR07Test(boss, R07Move.Palm, .29f, -1.4f, aim: -1);
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP - tuning.r07PalmDamage, "leftward palm mirrors the renderer and geometry");

        PlaceR07Test(boss, R07Move.Sweep, .38f, 1.5f);
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP - tuning.r07SweepDamage, "sweep connects with the visible terminal arc");
        PlaceR07Test(boss, R07Move.Sweep, .66f, 1.5f);
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP && boss.state == 3 && BossClip(boss).Index(.68f) == 8,
            "sweep's half-second hold outlasts its hit window");

        PlaceR07Test(boss, R07Move.Triglav, R07BeamCharge, 4);
        x += 2;
        TickBoss(boss, .02f);
        Assert(Mathf.Abs(boss.beamTargetX - x) < .001f && hp == tuning.playerHP,
            "the harmless ground warning follows player X after the claw plants");
        boss.t = R07BeamLock - .01f;
        x += 2;
        TickBoss(boss, .02f);
        float lockedX = boss.beamTargetX;
        x += 3;
        TickBoss(boss, .36f);
        Assert(boss.beamTargetX == lockedX && hp == tuning.playerHP && boss.t < R07BeamStart &&
            Mathf.Abs(R07BeamLock - R07BeamCharge - 1f) < .001f &&
            Mathf.Abs(R07BeamStart - R07BeamLock - .4f) < .001f,
            "the marker locks after one second and stays harmless for another 0.4 seconds");
        boss.t = R07BeamStart - .01f;
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP, "moving away from the locked position avoids the eruption");
        PresentR07(boss);
        var eruption = boss.root.Find("R-07 attack FX");
        Assert(Mathf.Abs(eruption.position.x - lockedX) < .001f && eruption.localScale.x == 2 && eruption.localScale.y == 2,
            "eruption art is centered on the locked mark at twice the original scale");
        PlaceR07Test(boss, R07Move.Triglav, R07BeamStart - .01f, 6);
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP - tuning.r07BeamDamage, "the locked column erupts after one second of tracking and the lock cue");
        PlaceR07Test(boss, R07Move.Triglav, R07BeamStart + .09f, 6);
        x += 1.2f;
        y += 4.4f;
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP - tuning.r07BeamDamage, "doubled beam reaches inside the enlarged width and height");
        PlaceR07Test(boss, R07Move.Triglav, R07BeamStart + .09f, 6, 6.02f);
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP, "standing above the enlarged beam still avoids the column");

        boss.hp = boss.maxHP / 2;
        PlaceR07Test(boss, R07Move.Triglav, R07BeamCharge + .15f, 4);
        Vector2 initialTargets = boss.beamExtras;
        x += 1.5f;
        TickBoss(boss, .02f);
        PresentR07(boss);
        var marker = boss.root.Find("R-07 ground danger 0").GetComponent<SpriteRenderer>();
        var randomOne = boss.root.Find("R-07 ground danger 1").GetComponent<SpriteRenderer>();
        var randomTwo = boss.root.Find("R-07 ground danger 2").GetComponent<SpriteRenderer>();
        Assert(boss.beamSplit && Mathf.Abs(initialTargets.x - initialTargets.y) >= 3 &&
            Mathf.Abs(boss.beamExtras.x - initialTargets.x) > .05f &&
            Mathf.Abs(boss.beamExtras.y - initialTargets.y) > .05f &&
            Mathf.Abs(boss.beamTargetX - x) < .001f && marker.enabled &&
            Mathf.Abs(marker.transform.position.x - x) < .001f &&
            randomOne.enabled && Mathf.Abs(randomOne.transform.position.x - boss.beamExtras.x) < .001f &&
            randomTwo.enabled && Mathf.Abs(randomTwo.transform.position.x - boss.beamExtras.y) < .001f,
            "half-health Triglav shows one player tracker and two moving random warnings");
        boss.t = R07BeamLock - .01f;
        TickBoss(boss, .02f);
        Vector2 lockedExtras = boss.beamExtras;
        float lastTrack = boss.beamTargetX;
        x += 2.5f;
        TickBoss(boss, .2f);
        Assert(boss.beamExtras == lockedExtras && boss.beamTargetX == lastTrack &&
            hp == tuning.playerHP, "all three warnings stop at lock and remain harmless until eruption");
        boss.t = R07BeamStart - .01f;
        x = lockedExtras.y;
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP - tuning.r07BeamDamage, "the roaming spike hits at its own locked ground position");
        boss.hp = boss.maxHP;

        foreach (int aim in new[] {-1, 1})
        {
            PlaceR07Test(boss, R07Move.Sweep, R07SweepStart + .035f, aim * 3, aim: aim);
            TickBoss(boss, .02f);
            PresentR07(boss);
            var wind = boss.root.Find("R-07 wind FX").GetComponent<SpriteRenderer>();
            var actor = boss.root.Find("R-07 body").GetComponent<SpriteRenderer>();
            var crystals = boss.root.Find("R-07 wind crystals").GetComponent<SpriteRenderer>();
            Assert(boss.face == aim && actor.flipX == (aim < 0) && actor.sprite == R07View.Get("palm").sprites[0, 4] &&
                wind.sprite != null && crystals.sprite == null && wind.sortingOrder > actor.sortingOrder &&
                wind.flipX == (aim > 0) && (wind.transform.position.x - boss.x) * aim > 0 &&
                (BossSweepBox(boss).center.x - boss.x) * aim > 0 && r07KnockDirection == aim &&
                hp == tuning.playerHP - tuning.r07SweepDamage, "boss pose, wind, hitbox and knockback agree on facing " + aim);
            PlaceR07Test(boss, R07Move.Sweep, R07WindCrystalHitStart - .01f, aim * 2.5f, aim: aim);
            TickBoss(boss, .02f);
            PresentR07(boss);
            Assert(!boss.bossSweepCrystals && crystals.sprite == null && hp == tuning.playerHP,
                "Wind has no crystal visuals or hit above half health " + aim);
            boss.hp = boss.maxHP / 2;
            PlaceR07Test(boss, R07Move.Sweep, R07WindCrystalStart, aim * 2.5f, aim: aim);
            foreach (float age in new[] { .70f, .78f, .94f })
            {
                boss.t = age;
                PresentR07(boss);
                Assert(actor.flipX == (aim < 0) && wind.sprite != null && crystals.sprite != null &&
                    wind.flipX == (aim > 0) && crystals.flipX == (aim < 0) &&
                    (crystals.bounds.center.x - crystals.transform.position.x) * aim > .35f &&
                    (crystals.transform.position.x - boss.x) * aim > 0 &&
                    hp == tuning.playerHP,
                    "late wind crystals face outward with the boss while the residual trail keeps its direction " + aim);
            }
            PlaceR07Test(boss, R07Move.Sweep, R07WindCrystalHitStart - .01f, aim * 2.5f, aim: aim);
            TickBoss(boss, .02f);
            Assert(boss.bossHits == 2 && hp == tuning.playerHP - tuning.r07SweepCrystalDamage && R07WallControlLocked,
                "crystals can deal their own damage and launch even if the slash missed " + aim);
            boss.hp = boss.maxHP;
            PlaceR07Test(boss, R07Move.Sweep, R07SweepStart - .01f, -aim * 1.7f, aim: aim);
            TickBoss(boss, .02f);
            Assert(hp == tuning.playerHP, "wind cannot hit behind the boss in direction " + aim);
        }
        if (sevenActive) VerifyR07MeleeParries(boss);

        foreach (int aim in new[] {-1, 1})
        {
            boss.x = boss.home;
            boss.y = BossBeamGround;
            y = boss.y;
            hp = tuning.playerHP;
            inv = 0;
            x = boss.x + 5f * aim;
            BeginR07Move(boss, R07Move.Ram, aim);
            while (boss.t + SevenStep < R07RamStart) TickBoss(boss, SevenStep);
            Assert(boss.x == boss.home, "the shoulder does not slide before release " + aim);
            float target = x = boss.home + aim * 6.25f;
            TickBoss(boss, SevenStep);
            while (boss.t < R07RamEnd) TickBoss(boss, SevenStep);
            Assert(Mathf.Abs(boss.x - target) < .001f && hp == tuning.playerHP - tuning.r07RamDamage,
                "the shoulder hits and stops at the release position " + aim);

            PlaceR07Test(boss, R07Move.RamAxe, R07RamStart - .01f, 3 * aim, aim: aim);
            target = x = boss.home - aim * 4f;
            TickBoss(boss, SevenStep);
            x = boss.home + aim * 2;
            while (boss.t < R07RamEnd + .05f) TickBoss(boss, SevenStep);
            Assert(boss.face == -aim && Mathf.Abs(boss.x - target) < .001f && hp == tuning.playerHP,
                "combo turns before launch and cannot home after release " + aim);
        }

        var axe = R07View.Get("ram-axe");
        Assert(axe.frames[7].ms == 150 && axe.frames[15].ms == 120 &&
            axe.frames[8].ms == 43 && axe.frames[13].ms == 60,
            "axe hold frames are longer and its six swing frames are retimed");
        PlaceR07Test(boss, R07Move.Ram, .30f, 1.92f);
        TickBoss(boss, .05f);
        Assert(boss.x > boss.home && hp == tuning.playerHP - tuning.r07RamDamage,
            "shoulder hit is swept along the authored root motion");
        PlaceR07Test(boss, R07Move.RamAxe, .30f, 1.92f);
        TickBoss(boss, .05f);
        Assert(Mathf.Approximately(sevenActive ? sevenHitStop : r07LegacyHitStop, .12f),
            "phase-two shoulder contact freezes for 0.12 seconds");
        Assert(hp == tuning.playerHP - tuning.r07ComboShoulderDamage, "combo shoulder uses reduced damage");
        for (int i = 0; i < 110 && boss.bossHits != 3; i++) TickR07TestWithInputs(-boss.face);
        int comboHealth = tuning.playerHP - tuning.r07ComboShoulderDamage - tuning.r07AxeDamage;
        Assert(boss.bossHits == 3 && hp == comboHealth && r07AxeAirborne,
            "a shoulder hit guarantees the rising axe through hurt immunity and attempted escape");
        while (boss.t < R07AxeEnd + .01f) TickBoss(boss, SevenStep);
        Assert(hp == comboHealth, "the rest of the axe sweep cannot score a third hit");
        PlaceR07Test(boss, R07Move.Ram, .30f, 2f);
        TickBoss(boss, .02f);
        x = boss.home - .6f;
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP, "shoulder afterimages behind the boss are harmless");
        PlaceR07Test(boss, R07Move.Ram, .30f, 1.92f);
        roll = .15f;
        TickBoss(boss, .05f);
        Assert(hp == tuning.playerHP, "dodge i-frames still block the shoulder");
        if (sevenActive)
        {
            PlaceR07Test(boss, R07Move.RamAxe, .30f, 1.92f);
            sevenParry = .09f;
            face = -1;
            TickBoss(boss, .05f);
            Assert(hp == tuning.playerHP && boss.bossCancelled && boss.state == 3,
                "parrying the shoulder interrupts the entire axe follow-up");
        }

        PlaceR07Test(boss, R07Move.RamAxe, R07AxeStart - .005f, 1.5f);
        x = boss.x + 1.5f;
        grounded = true;
        vy = 0;
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP - tuning.r07AxeDamage && r07AxeAirborne && R07ControlLocked &&
            !grounded && vy == R07AxeLaunchSpeed, "the forward upswing launches the player and locks control");
        float launchY = y, peak = y;
        bool acceptedInput = false;
        for (int i = 0; i < 85 && R07ControlLocked; i++)
        {
            TickR07TestWithInputs(-1);
            peak = Mathf.Max(peak, y);
            acceptedInput |= roll >= 0 || atk >= 0 || sevenParry >= 0;
        }
        Assert(Mathf.Abs(peak - launchY - 3.34f) < .08f && grounded && !R07ControlLocked && !acceptedInput &&
            (!sevenActive || sevenSlashInputs.Count == 0),
            "the axe launch reaches twice its previous height and discards pressed commands through landing");
        float landedX = x;
        if (sevenActive) SevenInput(-1);
        else Tick(.02f, -1, false, false, false, false);
        Assert(x < landedX, "the first fresh movement input works after landing from the axe launch");

        PlaceR07Test(boss, R07Move.RamAxe, R07AxeFrameTime(11) + .004f, -.8f, 1.1f);
        x = boss.x - .8f;
        vy = -1f;
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP - tuning.r07AxeDamage && r07ShakeRemaining == 0 &&
            R07KnockbackActive && !r07AxeAirborne && r07WallSlamBoss == boss &&
            vy > 0 && r07KnockTo < x - 6f,
            "the descending half keeps the angle and targets the wall from mid-arena");
        Rect below = new Rect(boss.x - 1f, boss.y + .1f, .35f, .25f);
        Assert(!BossAxeOverlaps(boss, R07AxeStart, R07AxeImpact - .01f, below, out _),
            "space below the upper semicircle remains safe during the swing");
        PlaceR07Test(boss, R07Move.RamAxe, R07AxeImpact - .009f, 0);
        x = boss.x + R07AxeGroundX;
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP - tuning.r07AxeDamage && r07ShakeRemaining > 0 && !r07AxeAirborne &&
            R07CameraOffset(boss).sqrMagnitude > 0, "axe ground impact hits behind the turn and shakes the camera");
        PlaceR07Test(boss, R07Move.RamAxe, R07AxeEnd + .005f, 0);
        x = boss.x + R07AxeGroundX;
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP, "the lingering axe flames do not keep dealing damage");
        VerifyR07AxeWallSlam(boss);

        VerifyR07MoveSelectionAndEffects(boss);
        VerifyR07Rift(boss);
        VerifyR07CannonConnection(boss);
        boss.hp = 0;
        BeginR07Defeat(boss);
        PresentR07(boss);
        Assert(boss.root.gameObject.activeSelf, "defeat first plays the fall");
        TickBoss(boss, .8f);
        PresentR07(boss);
        Assert(boss.root.gameObject.activeSelf, "defeat continues into dissolve without disappearing early");
        TickBoss(boss, .6f);
        PresentR07(boss);
        Assert(!boss.root.gameObject.activeSelf && !boss.warning.gameObject.activeSelf, "dissolve clears the body and warning");
        boss.hp = boss.maxHP;
        boss.state = 0;
        ResetR07(boss);
        PresentR07(boss);
        Assert(boss.bossMeleeCycle == 0 && boss.bossRangedCycle == 0 && boss.bossGroupRemaining == 0 && boss.bossGroupsUntilUltimate == 0 &&
            !boss.bossHalfHealthUltimateUsed &&
            boss.bossHits == 0 && boss.root.gameObject.activeSelf,
            "reset restores a fresh R-07");
    }

    void VerifyR07MeleeParries(Foe boss)
    {
        sevenBriefing = SevenBriefing.None;
        sevenWhiteboxSeen |= SevenHealRead;
        boss.hp = boss.maxHP / 2;
        foreach (R07Move move in new[] { R07Move.Sweep, R07Move.Palm })
        foreach (int aim in new[] { -1, 1 })
        {
            float start = move == R07Move.Sweep ? R07SweepStart : R07PalmStart;
            PlaceR07Test(boss, move, start - .09f, aim * 1.55f, aim: aim);
            grounded = true;
            vy = 0;
            face = -aim;
            sevenParryCooldown = sevenHurtRemaining = 0;
            CancelSevenSlash();
            SevenInput(parry: true);
            for (int tick = 0; tick < 8 && !boss.bossCancelled; tick++) SevenInput();
            PresentR07(boss);
            Assert(hp == tuning.playerHP && boss.bossCancelled && boss.state == 3 &&
                !R07KnockbackActive && !R07WallControlLocked && sevenParryFeedbackAge >= 0 &&
                boss.root.Find("R-07 wind crystals").GetComponent<SpriteRenderer>().sprite == null,
                "a timed frontal guard stops damage, knockback and the rest of " + move + " facing " + aim);

            PlaceR07Test(boss, move, start - .01f, aim * 1.55f, aim: aim);
            sevenParry = .09f;
            face = aim;
            TickBoss(boss, .02f);
            Assert(hp < tuning.playerHP && !boss.bossCancelled,
                "guarding away from R-07 cannot block " + move + " facing " + aim);
        }
        PlaceR07Test(boss, R07Move.Sweep, R07WindCrystalHitStart - .01f, 2.5f);
        sevenParry = .09f;
        face = -1;
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP && boss.bossCancelled && !R07WallControlLocked,
            "a separate frontal guard can stop the crystal burst after the slash missed");
        boss.hp = boss.maxHP;
    }

    void VerifyR07AxeWallSlam(Foe boss)
    {
        BossWallFaces(out float left, out float right);
        foreach (int direction in new[] { -1, 1 })
        {
            PlaceR07Test(boss, R07Move.RamAxe, R07AxeFrameTime(12) + .004f, 0, .65f, aim: -direction);
            boss.x = (left + right) * .5f;
            boss.bossOrigin = boss.x - boss.face * BossClip(boss).Motion(boss.t) / R07View.PixelsPerUnit;
            x = boss.x + 3f * direction;
            grounded = false;
            TickBoss(boss, .02f);
            Assert(hp == tuning.playerHP - tuning.r07AxeDamage && r07WallSlamBoss == boss &&
                r07KnockDirection == direction && vy > 0 && Mathf.Abs(r07KnockTo - x) > 12f,
                "a diagonal axe knockback can reach either wall across the arena " + direction);
            Assert(Mathf.Approximately(sevenActive ? sevenHitStop : r07LegacyHitStop, SevenPlayerHitStopDuration),
                "the follow-up axe keeps its regular hit stop");
            for (int i = 0; i < 45 && R07KnockbackActive; i++) TickR07TestWithInputs(-direction);
            Assert(r07WallRecovery == R07WallRecovery.Falling && r07WallSlamBoss == null &&
                Mathf.Abs(x - r07KnockTo) < .001f && r07ShakeRemaining > 0,
                "the axe uses the wall impact and recovery only when it reaches the wall " + direction);
            for (int i = 0; i < 100 && R07ControlLocked; i++) TickR07TestWithInputs(-direction);
            Assert(!R07ControlLocked && grounded && roll < 0 && atk < 0,
                "the axe wall slam keeps control locked until the get-up is finished " + direction);
        }
    }

    R07Move SelectR07TestMove(Foe boss, float dx, float dy)
    {
        PlaceR07Test(boss, R07Move.Palm, .39f, dx, dy);
        boss.state = 0;
        TickBoss(boss, .02f);
        return BossMove(boss);
    }

    void VerifyR07MoveSelectionAndEffects(Foe boss)
    {
        ResetR07(boss);
        boss.hp = boss.maxHP / 2 + 1;
        Assert(SelectR07TestMove(boss, 1.6f, 0) == R07Move.Palm &&
            SelectR07TestMove(boss, 1.6f, 0) == R07Move.Sweep,
            "close targets receive the two melee attacks");
        Assert(SelectR07TestMove(boss, 1.6f, 3) == R07Move.Triglav &&
            SelectR07TestMove(boss, 4, 3) == R07Move.Shockwave &&
            SelectR07TestMove(boss, 4, 3) == R07Move.Triglav && boss.bossGroupsUntilUltimate == 0,
            "elevated players get only ranged moves above half health");
        int groundMoves = 0;
        for (int i = 0; i < 3; i++) groundMoves |= 1 << (int)SelectR07TestMove(boss, 9, 0);
        Assert(groundMoves == ((1 << (int)R07Move.Ram) | (1 << (int)R07Move.Triglav) | (1 << (int)R07Move.Shockwave)),
            "distant same-level targets add the long shoulder charge to the rotation");
        PlaceR07Test(boss, R07Move.Palm, R07PalmEnd, 9);
        boss.state = 3;
        var transformation = R07View.Get("phase-absorption");
        int thresholdDamage = ApplyFoeHealthDamage(boss, boss.maxHP);
        Assert(thresholdDamage == 1 && BossIsIntangible(boss) && boss.hp == boss.maxHP / 2 &&
            boss.state == R07Transforming && transformation.Count == 30,
            "a threshold-crossing hit immediately interrupts and starts the protected transformation");
        for (int i = 0; i < transformation.Count; i++)
        {
            PresentR07(boss);
            var actor = boss.root.Find("R-07 body").GetComponent<SpriteRenderer>();
            Assert(actor.sprite == transformation.sprites[0, i] && ApplyFoeHealthDamage(boss, 20) == 0 &&
                hp == tuning.playerHP, "transformation frame stays visible and harmless " + i);
            float frameTime = transformation.frames[i].ms * .001f + .00001f;
            if (i == 12)
            {
                Vector2 heldPosition = new Vector2(x, y);
                if (sevenActive) PresentSeven(); else Present();
                Vector3 focused = cam.transform.position;
                TickR07TestWithInputs(-1);
                if (sevenActive) PresentSeven(); else Present();
                Assert(R07PhaseLocked && new Vector2(x, y) == heldPosition && atk < 0 && roll < 0 &&
                    (!sevenActive || sevenSlashInputs.Count == 0),
                    "movement, dodge and attack input are discarded during the phase cutscene");
                Assert(Mathf.Abs(focused.x - boss.x) < .25f && Mathf.Abs(cam.orthographicSize - 3.35f) < .01f &&
                    Vector3.Distance(focused, cam.transform.position) > .005f,
                    "the phase cutscene frames R-07 and shakes during absorption");
                frameTime -= SevenStep;
            }
            TickBoss(boss, frameTime);
        }
        PresentR07(boss);
        Assert(R07PhaseLocked && BossIsIntangible(boss) &&
            boss.root.Find("R-07 body").GetComponent<SpriteRenderer>().sprite == R07View.Get("idle").sprites[0, 0],
            "R-07 reaches a fully upright protected pose before preparing the cannon");
        TickBoss(boss, R07UprightHold);
        Assert(BossMove(boss) == R07Move.Ultimate && boss.state == 1 && !BossIsIntangible(boss) &&
            boss.bossHalfHealthUltimateUsed && boss.bossGroupRemaining == 0 && ApplyFoeHealthDamage(boss, 20) == 10,
            "the transformation chains into the compulsory armored cannon without spending a rotation slot");
        PresentR07(boss);
        var phaseMaterial = new MaterialPropertyBlock();
        boss.root.Find("R-07 body").GetComponent<SpriteRenderer>().GetPropertyBlock(phaseMaterial);
        Assert(!R07PhaseLocked && phaseMaterial.GetFloat("_PhaseGlow") == 1,
            "the finished transformation unlocks input and lights the phase-two body");
        boss.state = 2;
        Assert(ApplyFoeHealthDamage(boss, 20) == 10, "the firing cannon takes half damage");
        boss.state = 3;
        Assert(ApplyFoeHealthDamage(boss, 20) == 20, "cannon recovery restores full damage");
        // Let each attack play through, including recovery. Only the group boundary returns to idle.
        for (int cycle = 0; cycle < 3; cycle++)
        {
            int groups = boss.bossGroupsUntilUltimate;
            Assert(groups >= 1 && groups <= 3, "each cannon schedules one to three groups");
            for (int group = 0; group < groups; group++)
            {
                var move = SelectR07TestMove(boss, 1.6f, 0);
                int expected = boss.bossGroupRemaining + 1;
                int attacks = 1;
                inv = 10;
                for (int i = 0; i < 400 && boss.state != 0; i++)
                {
                    float age = boss.t;
                    TickBoss(boss, SevenStep);
                    if (boss.state == 1 && boss.t < age) attacks++;
                }
                Assert(move != R07Move.Ultimate && boss.state == 0 && attacks == expected &&
                    attacks >= 1 && attacks <= 3 && boss.bossGroupRemaining == 0 &&
                    boss.bossGroupsUntilUltimate == groups - group - 1,
                    "an uninterrupted group chains its rolled number of skills before resting");
            }
            Assert(SelectR07TestMove(boss, 1.6f, 0) == R07Move.Ultimate,
                "the next cannon waits for the final group to finish");
        }

        PlaceR07Test(boss, R07Move.Shockwave, R07ShockRelease - .03f, 7, 2);
        TickBoss(boss, .02f);
        Assert(!boss.bossShotActive && hp == tuning.playerHP, "shockwave charging is harmless");
        TickBoss(boss, .02f);
        Assert(boss.bossShotActive && boss.bossShotVelocity.y > 0 && Mathf.Abs(boss.bossShotVelocity.magnitude - 14f) < .001f, "shockwave fires toward a player on a higher tier");
        for (int i = 0; i < 25; i++) TickBoss(boss, .02f);
        Assert(!boss.bossShotActive && hp == tuning.playerHP - tuning.r07ShockwaveDamage &&
            boss.bossSurfaceHits == 0, "the projectile stops on the player without fabricating wall damage");

        PlaceR07Test(boss, R07Move.Shockwave, R07ShockRelease - .01f, 7, 0);
        y += boss.y + R07ShockAnchor.y - PlayerBody().center.y;
        inv = 2;
        for (int i = 0; i < 200 && (i < 2 || boss.bossShotActive); i++) TickBoss(boss, .02f);
        Assert(!boss.bossShotActive && boss.bossSurfaceHits == 1,
            "a missed shockwave hitting the arena wall triggers a fracture");

        PlaceR07Test(boss, R07Move.Ultimate, R07UltimateRelease - .03f, 5);
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP && boss.x == boss.home && R07CameraOffset(boss) == Vector2.zero,
            "the cannon has harmless, steady windup");
        for (int i = 0; i < 25; i++) TickBoss(boss, .02f);
        PresentR07(boss);
        Assert(boss.x < boss.home && hp == tuning.playerHP - 8 && boss.bossSurfaceHits == 2 &&
            inv == 0 && R07CameraOffset(boss).sqrMagnitude > 0 &&
            !boss.root.Find("R-07 cannon warning lane").GetComponent<SpriteRenderer>().enabled &&
            !boss.root.Find("R-07 cannon charge reticle").GetComponent<SpriteRenderer>().enabled &&
            boss.root.Find("R-07 cannon beam").GetComponent<SpriteRenderer>().sprite != null &&
            Mathf.Abs(boss.root.Find("R-07 recoil furrow").position.x - boss.home) < .001f,
            "the cannon fires, recoils, cracks the far wall and leaves a world-anchored furrow");
        for (int i = 0; i < 87; i++) TickBoss(boss, .02f);
        Assert(boss.t > R07UltimateEnd && hp == tuning.playerHP - 40 && R07CameraOffset(boss) == Vector2.zero &&
            Mathf.Abs(boss.home - boss.x - 104f / R07View.PixelsPerUnit) < .002f,
            "twenty two-point cannon pulses preserve the recoil distance and cease with the beam");

        PlaceR07Test(boss, R07Move.Ultimate, R07UltimateRelease + .09f, 5);
        roll = (tuning.dodgeInvStart + tuning.dodgeInvEnd) * .5f;
        TickBoss(boss, .02f);
        Assert(hp == tuning.playerHP && sevenHitStop == 0 && r07LegacyHitStop == 0,
            "an invulnerable dodge avoids both the cannon pulse and its hit stop");
        roll = -1;
        TickBoss(boss, .10f);
        Assert(hp == tuning.playerHP - 2 && (sevenActive ? sevenHitStop : r07LegacyHitStop) == R07CannonHitStop,
            "a connected cannon pulse deals two damage and sets the brief hit stop");
        float cannonAge = boss.t;
        TickR07TestWithInputs(0);
        Assert(boss.t == cannonAge, "a cannon hit stop freezes the battle simulation");

        BossWallFaces(out _, out float rightWall);
        PlaceR07Test(boss, R07Move.Palm, R07PalmStart - .01f, 1);
        boss.x = rightWall - 1;
        TickBoss(boss, .02f);
        Assert(boss.bossSurfaceHits == 2, "a palm overlapping the right wall triggers a fracture");
        PlaceR07Test(boss, R07Move.Sweep, R07SweepStart - .01f, 1);
        boss.x = rightWall - 1;
        TickBoss(boss, .02f);
        Assert(boss.bossSurfaceHits == 2, "a sweep overlapping the right wall triggers a fracture");
        PlaceR07Test(boss, R07Move.Triglav, R07BeamStart - .01f, 1);
        boss.beamTargetX = rightWall - .5f;
        boss.beamSplit = false;
        TickBoss(boss, .02f);
        Assert(boss.bossSurfaceHits == 2, "a Triglav column fractures a wall only when its radius reaches it");
        PlaceR07Test(boss, R07Move.Ram, R07RamStart - .01f, 1);
        BossBounds(out _, out float chargeLimit);
        x = chargeLimit + 1;
        boss.bossOrigin = chargeLimit;
        boss.x = chargeLimit;
        TickBoss(boss, .02f);
        Assert(boss.bossSurfaceHits == 2, "the shoulder's swept hitbox fractures the wall at the end of the charge");
        PlaceR07Test(boss, R07Move.RamAxe, R07AxeStart - .01f, 1, aim: -1);
        boss.bossOrigin = chargeLimit - BossClip(boss).Motion(boss.t) * boss.face / R07View.PixelsPerUnit;
        boss.x = chargeLimit;
        for (int i = 0; i < 12; i++) TickBoss(boss, .02f);
        Assert(boss.bossSurfaceHits == 8, "an axe striking back toward the wall triggers its own fracture");

        boss.hp = boss.maxHP;
        PlaceR07Test(boss, R07Move.Palm, R07PalmStart - .01f, 1.4f);
        float beforePalm = x;
        TickBoss(boss, .02f);
        Assert(R07KnockbackActive && r07WallSlamBoss == null && Mathf.Abs(r07KnockTo - beforePalm - 1.9f) < .001f,
            "a close-range palm hit starts a short knockback");
        float palmAge = boss.t;
        Assert((sevenActive ? sevenHitStop : r07LegacyHitStop) == SevenPlayerHitStopDuration,
            "a discrete skill hit uses the standard hit stop on both routes");
        TickR07TestWithInputs(1);
        Assert(boss.t == palmAge && x == beforePalm, "a discrete skill hit freezes both the player and boss");
        boss.hp = boss.maxHP / 2;
        foreach (int direction in new[] { -1, 1 })
        {
            PlaceR07Test(boss, R07Move.Sweep, R07SweepStart - .01f, direction * 1.6f, aim: direction);
            grounded = true;
            vy = 0;
            TickBoss(boss, .02f);
            Assert(hp == tuning.playerHP - tuning.r07SweepDamage && boss.bossHits == 1 &&
                r07WallSlamBoss == null && R07KnockbackActive && Mathf.Abs(r07KnockTo - x) <= 1.66f,
                "the phase-two slash only applies its own damage and light knockback " + direction);
            for (int i = 0; i < 40 && boss.bossHits != 3; i++)
            {
                if (sevenActive) SevenInput();
                else Tick(.02f, 0, false, false, false, false);
            }
            float destination = r07KnockTo;
            Assert(r07WallSlamBoss == boss && R07KnockbackActive && (destination - x) * direction > 5 &&
                hp == tuning.playerHP - tuning.r07SweepDamage - tuning.r07SweepCrystalDamage && boss.bossHits == 3,
                "crystal follow-up deals separate damage through the slash's hit immunity and launches to the wall " + direction);
            float contactX = x, contactAge = boss.t;
            Assert(Mathf.Approximately(sevenActive ? sevenHitStop : r07LegacyHitStop, .12f),
                "phase-two Wind burst freezes for 0.12 seconds");
            for (int i = 0; i < 5; i++) TickR07TestWithInputs(-direction);
            Assert(x == contactX && boss.t == contactAge, "Wind holds both actors before wall launch");
            for (int i = 0; i < 45 && R07KnockbackActive; i++) TickR07TestWithInputs(-direction);
            Assert(Mathf.Abs(x - destination) < .001f && r07WallSlamBoss == null &&
                !R07KnockbackActive && r07ShakeRemaining > 0 && !grounded &&
                r07WallRecovery == R07WallRecovery.Falling && R07WallControlLocked &&
                hp == tuning.playerHP - tuning.r07SweepDamage - tuning.r07SweepCrystalDamage,
                "wind reaches the wall airborne and starts the locked fall " + direction);
            SampleR07WallRecovery();
            Sprite fallPose = hero.sprite;
            float wallY = y;
            for (int i = 0; i < 35 && r07WallRecovery == R07WallRecovery.Falling; i++)
                TickR07TestWithInputs(-direction);
            SampleR07WallRecovery();
            Sprite downPose = hero.sprite;
            Assert(grounded && y < wallY - .05f && Mathf.Abs(x - destination) < .001f &&
                r07WallRecovery == R07WallRecovery.GettingUp && downPose != fallPose && roll < 0 && atk < 0,
                "wall drop lands on the real floor and selects the down pose " + direction);

            for (int i = 0; i < 23; i++) TickR07TestWithInputs(-direction);
            SampleR07WallRecovery();
            Assert(R07WallControlLocked && Mathf.Abs(x - destination) < .001f &&
                grounded && roll < 0 && atk < 0 && hero.sprite != downPose,
                "get-up poses animate while movement, jump, dodge and attack are locked " + direction);
            for (int i = 0; i < 20 && R07WallControlLocked; i++) TickR07TestWithInputs(-direction);
            Assert(!R07WallControlLocked && Mathf.Abs(x - destination) < .001f && grounded &&
                roll < 0 && atk < 0 && (!sevenActive || sevenSlashInputs.Count == 0),
                "get-up completion discards buffered commands and releases the input lock " + direction);
            if (sevenActive) SevenInput(-direction);
            else Tick(.02f, -direction, false, false, false, false);
            Assert((x - destination) * direction < 0, "normal movement resumes after get-up " + direction);
        }
    }

    void VerifyR07Rift(Foe boss)
    {
        BossBounds(out float arenaLeft, out float arenaRight);
        foreach (int aim in new[] { -1, 1 })
        {
            ResetR07(boss);
            boss.hp = boss.maxHP;
            float startX = aim > 0 ? arenaLeft + 1f : arenaRight - 1f;
            Platform deck = System.Array.Find(lowerPlatforms, p =>
                p.right - p.left > 1.2f && p.top > BossBeamGround + R07SameLevel &&
                ((p.left + p.right) * .5f - startX) * aim > R07RiftMinDistance &&
                p.left > arenaLeft && p.right < arenaRight);
            Assert(deck.right > deck.left, "Rift fixture uses a real elevated arena platform " + aim);

            PlaceR07Test(boss, R07Move.Palm, .40f, 0);
            boss.state = 0;
            boss.x = startX;
            x = (deck.left + deck.right) * .5f;
            y = deck.top;
            TickBoss(boss, .02f);
            Vector2 landing = boss.bossRiftLanding;
            Assert(BossMove(boss) == R07Move.Rift && boss.face == aim && boss.bossRiftCooldown == R07RiftCooldown &&
                landing.x >= deck.left + .39f && landing.x <= deck.right - .39f && landing.y == deck.top,
                "a distant player on a different level triggers a rift to their platform " + aim);

            while (boss.t < R07RiftVanish + .04f) TickBoss(boss, .02f);
            PresentR07(boss);
            Assert(boss.x == startX && BossIsIntangible(boss) &&
                boss.root.Find("R-07 body").GetComponent<SpriteRenderer>().sprite == null && hp == tuning.playerHP,
                "the boss disappears at departure without a damaging hitbox " + aim);
            x = landing.x - aim * 1.4f;
            while (boss.t < R07RiftAppear + .04f) TickBoss(boss, .02f);
            PresentR07(boss);
            Assert(Mathf.Abs(boss.x - landing.x) < .55f && boss.y > landing.y + .7f &&
                boss.root.Find("R-07 arrival rift").GetComponent<SpriteRenderer>().enabled &&
                boss.root.Find("R-07 body").GetComponent<SpriteRenderer>().sprite != null,
                "the boss rematerializes above the committed spot when the player moves " + aim);
            while (boss.t < R07RiftLand) TickBoss(boss, .02f);
            Assert(boss.x == landing.x && boss.y == landing.y && !BossIsIntangible(boss) &&
                boss.face == -aim && hp == tuning.playerHP, "Rift lands on support, faces the player, and deals no damage " + aim);
            for (int i = 0; i < 26 && BossMove(boss) == R07Move.Rift; i++) TickBoss(boss, .02f);
            PresentR07(boss);
            Assert(BossMove(boss) == R07Move.Palm && boss.state == 1 && boss.t < 0 &&
                !boss.root.Find("R-07 arrival rift").GetComponent<SpriteRenderer>().enabled,
                "the landing chains directly into a telegraphed melee attack " + aim);
            while (boss.t < R07PalmStart + .01f) TickBoss(boss, .02f);
            Assert(hp == tuning.playerHP - tuning.r07PalmDamage && boss.bossHits == 1,
                "only the immediate melee follow-up can deal damage " + aim);

            Assert(SelectR07TestMove(boss, aim * 9f, 4f) != R07Move.Rift,
                "the rift cooldown preserves ranged options when re-engaging across levels " + aim);
        }
    }

    void VerifyR07CannonConnection(Foe boss)
    {
        BossWallFaces(out float left, out float right);
        foreach (int aim in new[] { -1, 1 })
        {
            float wall = aim > 0 ? right : left;
            PlaceR07Test(boss, R07Move.Ultimate, R07UltimateRelease + .62f, aim * 6, aim: aim);
            var ring = boss.root.Find("R-07 cannon muzzle").GetComponent<SpriteRenderer>();
            var shaft = boss.root.Find("R-07 cannon beam").GetComponent<SpriteRenderer>();
            foreach (float distance in new[] { 4f, 20f })
            {
                boss.x = wall - aim * distance;
                PresentR07(boss);
                float ringEdge = aim > 0 ? ring.bounds.max.x : ring.bounds.min.x;
                float shaftEdge = aim > 0 ? shaft.bounds.min.x : shaft.bounds.max.x;
                Assert(ring.sprite != null && shaft.sprite != null && ring.flipX == (aim < 0) &&
                    ring.transform.localScale.x == 1f && Mathf.Abs(ringEdge - shaftEdge) < .001f &&
                    Mathf.Abs(ring.transform.position.x - BossMuzzle(boss, R07CannonAnchor).x) < .001f,
                    "cannon muzzle stays at native width and the beam joins without a gap " + aim + " distance=" + distance);
            }
            boss.x = wall - aim * 2f;
            PresentR07(boss);
            Assert(ring.sprite != null && shaft.sprite == null && ring.transform.localScale.x == 1f,
                "the muzzle stays visible when a nearby wall leaves no room for the shaft " + aim);
        }
    }

    void TickR07TestWithInputs(int move)
    {
        if (sevenActive) SevenInput(move, crouch: true, jump: true, held: true,
            dodge: true, attack: true, parry: true, interact: true);
        else Tick(.02f, move, true, true, true, true, interact: true);
    }

    void VerifySevenCrescentCounter(Foe boss)
    {
        // This combat fixture enters the arena directly, bypassing the earlier healing lesson.
        sevenWhiteboxSeen |= SevenHealRead;
        foreach (int aim in new[] { -1, 1 })
        {
            boss.hp = boss.maxHP;
            ResetR07(boss);
            PlaceSevenPlayer(boss.home + aim * 1.1f, SevenCurrent.startY);
            PlaceR07Test(boss, R07Move.Palm, .29f, aim * 1.1f, aim: aim);
            face = -aim;
            sevenParry = .10f;
            TickBoss(boss, SevenStep);
            Assert(boss.bossCancelled && SevenParryHoldsInput, "a guarded palm opens the counter window " + aim);
            SevenInput(attack: true);
            SevenInput(attack: true);
            Assert(sevenCrescentQueued && sevenSlashInputs.Count == 0, "repeat presses reserve a single crescent " + aim);
            int contacts = 0, previous = boss.hp;
            bool turned = false, stayedHeld = true;
            float frozenTime = -1;
            int frozenState = -1;
            for (int i = 0; i < 210 && (sevenCrescentQueued || sevenCrescentAge >= 0); i++)
            {
                // Turn for one live tick between contacts, then turn back toward the target.
                bool turn = contacts == 1 && !turned && sevenHitStop <= 0;
                SevenInput(turn ? aim : turned && sevenCrescentAge >= 0 ? -aim : 0);
                if (turn) turned = face == aim && sevenCrescentRenderer.flipX == (aim < 0);
                if (boss.hp < previous) contacts++;
                if (contacts > 0 && sevenCrescentAge >= 0)
                {
                    if (frozenState < 0) { frozenState = boss.state; frozenTime = boss.t; }
                    stayedHeld &= boss.state == frozenState && boss.t == frozenTime;
                }
                previous = boss.hp;
            }
            Assert(turned && stayedHeld && sevenCrescentHeld.Count == 0,
                "a struck boss stays frozen while the player turns, then releases with the combo " + aim);
            Assert(contacts == 4 && sevenCrescentAge < 0 && !sevenCrescentQueued && atk < 0,
                "crescent resolves four distinct contacts and returns control " + aim + " hits=" + contacts);
        }
        ResetR07(boss);
        boss.hp = boss.maxHP;
        PlaceSevenPlayer(SevenBossIntroStopX, SevenCurrent.startY);
    }

    void VerifySevenCloseCombat(SevenEnemy chef)
    {
        var foe = chef.foe;
        float start = foe.x;
        PlaceSevenPlayer(start - 11f, foe.y);
        for (int i = 0; i < 250 && foe.state == 0 && !EnemyOverlaps(foe); i++) TickSevenEnemy(chef, SevenStep);
        Assert(foe.state == 0 && foe.x < start && EnemyOverlaps(foe),
            "a chef closes from eleven units without swinging out of reach");
        TickSevenEnemy(chef, SevenStep);
        Assert(foe.state == 1 && !chef.shooting && EnemyOverlaps(foe),
            "the chef winds up as soon as the melee rectangle reaches the player");
        for (int strike = 1; strike <= 3; strike++)
        foreach (int aim in new[] { -1, 1 })
        {
            ResetSevenActor(chef, false);
            face = aim;
            combo = strike;
            swingHits.Clear();
            foe.x = x + aim * .8f;
            atk = SevenCurrentSlash.HitStart - .001f;
            TickSevenCombat(0);
            Assert(foe.hp == foe.maxHP, "close contact is harmless before release");
            atk = SevenCurrentSlash.HitStart;
            bool connected = true;
            for (int step = 0; step <= 30; step++)
            {
                foe.x = x + aim * step * .05f;
                bool overlaps = SevenSlashOverlaps(foe, ActiveSevenSlashBoxes(), out var hit);
                connected &= overlaps && EnemyBody(foe).Contains(hit);
            }
            foe.x = x - aim * 1.5f;
            Assert(connected && !SevenSlashOverlaps(foe, ActiveSevenSlashBoxes(), out _),
                $"close strike {strike} covers the forward gap without a back hit, facing {aim}");
            foe.x = x + aim * .8f;
            TickSevenCombat(0);
            TickSevenCombat(0);
            int damage = strike == 3 ? tuning.thirdAttackDamage : tuning.attackDamage;
            Assert(foe.hp == Mathf.Max(0, foe.maxHP - damage), "one close slash damages once across multiple ticks");
            sevenHitStop = 0;
        }
        CancelSevenSlash();
        ClearSevenEnemyHitEffects();
        ResetSevenActor(chef, false);
    }

    void VerifyR07HitFeedback(SevenEnemy actor)
    {
        var boss = actor.foe;
        var body = boss.root.Find("R-07 body").GetComponent<SpriteRenderer>();
        var properties = new MaterialPropertyBlock();
        foreach (bool phaseTwo in new[] { false, true })
        {
            ResetR07(boss);
            boss.bossHalfHealthUltimateUsed = phaseTwo;
            boss.hp = phaseTwo ? boss.maxHP / 2 : boss.maxHP;
            PlaceR07Test(boss, R07Move.Palm, 0, -1.25f, aim: -1);
            var sound = SevenSlashContact.None;
            float start = boss.x;
            ApplySevenSlashDamage(actor, 1, EnemyBody(boss).center, 1, ref sound);
            PresentR07(boss);
            body.GetPropertyBlock(properties);
            Assert(boss.bossHitRemaining > 0 && properties.GetFloat("_BodyFlash") == 1 &&
                sevenEnemyHitEffects.Count == 1 && boss.state == 1 && boss.x == start,
                "a damaging slash flashes the boss body with one spark and preserves the windup");
            TickBoss(boss, .08f);
            PresentR07(boss);
            body.GetPropertyBlock(properties);
            Assert(body.transform.localPosition.x > 0 && boss.x == start && properties.GetFloat("_BodyFlash") == 0 &&
                (!phaseTwo || properties.GetFloat("_PhaseGlow") == 1),
                "the visual recoil preserves the hitbox and restores the phase glow");
            TickBoss(boss, MobRecoilTime - .08f + .001f);
            PresentR07(boss);
            Assert(body.transform.localPosition.x == 0, "recoil settles at the original sprite anchor");
            ClearSevenEnemyHitEffects();
            boss.state = R07Transforming;
            int health = boss.hp;
            ApplySevenSlashDamage(actor, 1, EnemyBody(boss).center, 1, ref sound);
            Assert(boss.hp == health && boss.bossHitRemaining == 0 && sevenEnemyHitEffects.Count == 0,
                "an invulnerable boss takes no damage and shows no hit effect");
        }
        ResetSevenActor(actor, false);
        sevenHitStop = 0;
        ClearR07PlayerReaction();
    }

    IEnumerator VerifyR07Seven()
    {
        while (!PrepareSevenUnderground()) yield return null;
        BeginSeven(false);
        VerifySevenMultiEnemyCamera();
        OpenSevenRoom(2);
        var chef = SevenCurrent.enemies.Find(e => e.foe.hp > 0 && !e.ranged);
        VerifySevenCloseCombat(chef);
        VerifySevenContactTell(chef);
        OpenSevenRoom(3);
        VerifySevenShotVisibility();
        var shooter = SevenCurrent.enemies.Find(e => e.foe.hp > 0 && e.ranged);
        VerifySevenContactTell(shooter);
        OpenSevenRoom(4);
        var rammer = SevenCurrent.enemies.Find(e => e.rammer);
        ResetSevenActor(rammer, false);
        VerifySevenContactTell(rammer);
        OpenSevenRoom(6);
        UpdateSevenCombatMusic(.5f);
        Assert(!sevenMenuMusic.isPlaying && sevenStageMusicScheduled && sevenStageMusic.loop &&
            sevenStageMusic.clip != null && sevenStageMusic.clip.samples > 0 && sevenStageMusicGain == 1f,
            "the regular stage plays a looping track at full music gain without menu overlap");
        Assert(System.Array.TrueForAll(sevenTones, tone => tone != null),
            "menu, combat, UI and entrance audio remain available");
        BeginSevenCut(7, "");
        TickSevenCut(.18f);
        UpdateSevenCombatMusic(.18f);
        Assert(sevenStage == 6 && sevenStageMusicScheduled && sevenStageMusicGain > 0 && sevenStageMusicGain < 1 &&
            sevenBossMusicState == SevenBossMusicState.Stopped, "the stage loop fades before the Boss entrance");
        TickSevenCut(.19f);
        UpdateSevenCombatMusic(.02f);
        Assert(sevenStage == 7 && !sevenStageMusicScheduled && sevenBossMusicState == SevenBossMusicState.Playing &&
            sevenBossMusicIntro.clip != null && !sevenBossMusicIntro.loop && sevenMusic.clip != null && sevenMusic.loop &&
            sevenBossMusicIntro.clip != sevenMusic.clip && !bossEngaged && SevenBossEntrancePending,
            "the Boss entrance starts a one-shot intro followed by looping music");
        TickSevenCut(1f);
        PresentSeven();
        Assert(SevenBossWalkingIn && cam.WorldToViewportPoint(hero.transform.position).x < 0,
            "the cinematic starts with the player off the left edge");
        float entryCamera = cam.transform.position.x;
        SevenWait(90);
        VisualSeven();
        PresentSeven();
        Assert(!SevenBossWalkingIn && animState == "Idle" && Mathf.Abs(hero.transform.position.x - SevenBossIntroStopX) < .01f &&
            Mathf.Abs(cam.transform.position.x - entryCamera) < .01f, "player stops before the camera pans");
        SevenWait(100);
        PresentSeven();
        Assert(Mathf.Abs(cam.transform.position.x - SevenCurrent.enemies[0].foe.x) < .1f && !bossEngaged,
            "the camera gives R-07 a reveal before combat");
        SevenWait(125);
        Assert(bossEngaged && sevenBossIntroRemaining == 0, "the reveal returns controls and starts combat");
        var boss = SevenCurrent.enemies[0].foe;
        Assert(boss.maxHP == tuning.bossHP * 3, "stage seven keeps its authored health multiplier");
        VerifyR07HitFeedback(SevenCurrent.enemies[0]);
        VerifySevenCrescentCounter(boss);
        VerifyR07Combat(boss);
        PlaceR07Test(boss, R07Move.RamAxe, R07AxeFrameTime(12) + .01f, -2.7f);
        boss.state = 2;
        sevenBriefing = SevenBriefing.None;
        sevenHitStop = 0;
        sevenHurtRemaining = 0;
        sevenParryFeedbackAge = -1;
        sevenMessageTime = 0;
        x = boss.x - 5.6f;
        inv = 0;
        transitionFade = 0;
        VisualSeven();
        PresentSeven();
        yield return null;
        ScreenCapture.CaptureScreenshot(RootPath + "r07-stage-seven-verified.png");
        yield return new WaitForSeconds(.3f);
        PlaceR07Test(boss, R07Move.Shockwave, R07ShockRelease - .01f, 6);
        for (int i = 0; i < 6; i++) TickBoss(boss, .02f);
        VisualSeven();
        PresentSeven();
        yield return null;
        ScreenCapture.CaptureScreenshot(RootPath + "r07-shockwave-verified.png");
        yield return new WaitForSeconds(.3f);

        PlaceR07Test(boss, R07Move.Ultimate, R07UltimateRelease - .01f, 5);
        BossWallFaces(out _, out float rightWall);
        boss.x = boss.bossOrigin = rightWall - 7.2f;
        x = rightWall - 3.2f;
        inv = 2;
        for (int i = 0; i < 16; i++) TickBoss(boss, .02f);
        VisualSeven();
        PresentSeven();
        yield return null;
        ScreenCapture.CaptureScreenshot(RootPath + "r07-ultimate-verified.png");
        yield return new WaitForSeconds(.3f);
        Debug.Log("R07_VERIFY_OK route=seven passed=" + passedChecks + " failed=" + failedChecks);
        Application.Quit(failedChecks == 0 ? 0 : 1);
    }

    IEnumerator VerifyBoss()
    {
        yield return null;
        PrepareLower();
        ResetAll();
        EnterLower();
        var boss = lowerFoes.Find(e => e.exitGuard);
        Assert(boss != null && boss.maxHP == tuning.bossHP && lowerModules.Count == 20,
            "standalone preview keeps the authored arena and HP");
        x = 120;
        TickBoss(boss, .02f);
        Assert(bossEngaged, "entry engages the same boss in the standalone arena");
        VerifyR07Combat(boss);
        inv = 0;
        boss.state = 3;
        boss.hp = 20;
        boss.x = 125;
        boss.y = -18;
        x = 123.8f;
        y = -18;
        face = 1;
        atk = .15f;
        combo = 1;
        swingHits.Clear();
        AttackHit();
        Assert(lowerCleared && boss.state == 4, "defeat still unlocks the lower archive");
        x = lowerStoryX;
        CollectStoryItem();
        x = lowerReturnX;
        UseLowerInteraction();
        Assert(!inLower && storyItemOwned, "archive pickup and surface return still work");
        EnterLower();
        Respawn();
        Assert(storyItemOwned && lowerCleared, "checkpoint retry preserves a defeated boss and archive");
        ResetAll();
        Assert(!bossEngaged && !storyItemOwned && boss.hp == boss.maxHP, "full restart re-arms the arena");
        Debug.Log("R07_VERIFY_OK route=standalone passed=" + passedChecks + " failed=" + failedChecks);
        Application.Quit(failedChecks == 0 ? 0 : 1);
    }
}
