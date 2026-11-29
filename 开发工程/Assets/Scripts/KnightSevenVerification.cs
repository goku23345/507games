using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class KnightLevel
{
    double sevenVerificationInputTime;

    void SevenInput(float move = 0, bool crouch = false, bool jump = false, bool held = false,
        bool dodge = false, bool attack = false, bool parry = false, bool interact = false, bool enterDoor = false)
    {
        sevenVerificationInputTime += .02;
        if (attack && sevenCutTime == 0) QueueSevenSlash(sevenVerificationInputTime);
        StepSeven(SevenStep, move, crouch, jump, held, dodge, parry, interact, enterDoor);
    }

    void SevenWalk(float target, bool crouch = false)
    {
        for (int i = 0; i < 500 && Mathf.Abs(x - target) > .105f && hp > 0; i++)
            SevenInput(Mathf.Sign(target - x), crouch);
        Assert(Mathf.Abs(x - target) <= .105f && hp > 0, $"walk to {target:F1} in room {sevenStage}, reached {x:F2},{y:F2}, hp={hp}");
    }

    void SevenWait(int steps)
    {
        for (int i = 0; i < steps; i++) SevenInput();
    }

    void SevenPortal(int destination, string check)
    {
        for (int i = 0; i < 500 && sevenCutTime == 0 && hp > 0; i++)
            SevenInput(Mathf.Abs(x - SevenCurrent.portalX) <= .105f ? 0 : Mathf.Sign(SevenCurrent.portalX - x));
        Assert(sevenCutTime > 0, "portal contact starts cutscene without F: " + check);
        SevenWait(65);
        Assert(sevenStage == destination && sevenCutTime == 0, check);
    }

    void SevenGroundFight(Foe e)
    {
        for (int i = 0; i < 1600 && hp > 0 && e.hp > 0; i++)
        {
            float delta = e.x - x;
            float dir = Mathf.Sign(delta);
            bool turn = face != dir;
            bool close = Mathf.Abs(delta) < 1.78f;
            bool threatened = e.state == 1 && e.t >= tuning.enemyWindup - .14f && close && e.face != dir;
            SevenInput(!close || turn ? dir : 0, attack: close && (!threatened || e.state == 3),
                parry: threatened && !turn);
        }
        Assert(e.hp == 0 && hp > 0, $"defeat ground enemy in room {sevenStage}, hp={hp}, foe={e.hp}");
    }

    void SevenElevatedFight(Foe e)
    {
        for (int i = 0; i < 2100 && hp > 0 && e.hp > 0; i++)
        {
            float delta = e.x - x;
            float dir = Mathf.Sign(delta);
            float distance = Mathf.Abs(delta);
            bool close = distance < 1.75f;
            bool same = Mathf.Abs(e.y - y) < .78f;
            bool fire = sevenShots.Count > 0 && Mathf.Abs(sevenShots[0].x - x) < 1.35f &&
                Mathf.Abs(sevenShots[0].y - y - .9f) < .55f;
            bool parry = e.state == 1 && e.t >= tuning.enemyWindup - .15f && close && e.face != dir &&
                !SevenCurrent.enemies[1].shooting;
            SevenInput(!close || face != dir ? dir : 0, jump: grounded && y < e.y - .8f && distance < 3.1f,
                held: true, dodge: fire && !grounded, attack: close && same && !parry, parry: same && parry);
        }
        Assert(e.hp == 0 && hp > 0, $"defeat elevated ranged enemy, x={x:F2}, y={y:F2}, hp={hp}, foe={e.hp}");
    }

    void VerifySevenActionCancels()
    {
        BeginSeven(false);
        SevenInput(dodge: true);
        SevenWait(5);
        Assert(DodgeInvulnerable(), "dodge has reached its normal invulnerability window");
        float beforeCancel = x;
        SevenInput(attack: true);
        VisualSeven();
        Assert(atk >= 0 && animState == "Attack1" && !DodgeInvulnerable() && x > beforeCancel,
            "J starts its animation immediately during a dash while momentum tapers");
        SevenInput(dodge: true);
        Assert(atk >= 0 && !DodgeInvulnerable(), "cancelled dash still shares its original cooldown");
        SevenWait(4);
        float afterCarry = x;
        SevenWait(4);
        Assert(x == afterCarry && afterCarry - beforeCancel < tuning.dodgeSpeed * .1f,
            "dash carry is brief and stops without further input");

        BeginSeven(false);
        SevenInput(dodge: true);
        while (roll >= 0 && roll < tuning.dodgeDuration - .06f) SevenInput();
        float lateStart = x;
        SevenInput(attack: true);
        SevenWait(3);
        float lateEnd = x;
        SevenWait(4);
        Assert(atk >= 0 && x == lateEnd && lateEnd - lateStart < tuning.dodgeSpeed * .06f,
            "a late cancel never extends the original dash");

        BeginSeven(false);
        SevenInput(attack: true);
        SevenInput(dodge: true);
        Assert(atk < 0 && roll >= 0 && !sevenSlide, "Shift interrupts the active slash");
        float elapsed = roll;
        SevenInput(crouch: true, dodge: true);
        Assert(sevenSlide && roll > elapsed, "S+Shift switches a dash to slide without restarting the dodge");
        elapsed = roll;
        SevenInput(dodge: true);
        Assert(!sevenSlide && roll > elapsed, "Shift switches a slide to dash without restarting the dodge");
        SevenInput(crouch: true, dodge: true);
        SevenInput(crouch: true, jump: true, held: true);
        Assert(!grounded && !sevenSlide && vy > 0, "Space jumps out of a slide when there is headroom");
        SevenInput(attack: true, held: true);
        Assert(atk >= 0 && !grounded && vy > 0, "air slash starts during the jump and preserves the jump arc");

        BeginSeven(false);
        SevenInput(crouch: true, attack: true);
        SevenInput(crouch: true, dodge: true);
        Assert(atk < 0 && sevenSlide, "S+Shift interrupts a crouched slash");
        SevenInput(crouch: true, attack: true);
        Assert(sevenLow && atk >= 0 && !sevenSlide, "J can cancel a slide into a low slash");
        SevenInput(jump: true, held: true);
        Assert(!grounded && vy > 0 && atk < 0, "Space interrupts the slash on the ground");

        BeginSeven(false);
        SevenInput(jump: true, held: true);
        SevenInput(crouch: true, held: true, dodge: true);
        Assert(roll >= 0 && !sevenSlide && vy > 0, "S+Shift cancels airborne jump presentation into an air dash");
        SevenInput(jump: true, held: true);
        Assert(!grounded && vy < jumpSpeed - SevenStep * gravity, "cancelling cannot create an extra jump");
    }

    void VerifySevenSlashCombo()
    {
        BeginSeven(false);
        SevenInput(attack: true);
        SevenInput(attack: true);
        SevenInput(attack: true);
        Assert(combo == 1 && sevenSlashInputs.Count == 2, "both rapid follow-up presses buffer behind the first slash");
        bool firstHitFrame = false, secondHitFrame = false;
        for (int i = 0; i < 40 && combo != 3; i++)
        {
            firstHitFrame |= combo == 1 && SevenSlashHasHitbox;
            secondHitFrame |= combo == 2 && SevenSlashHasHitbox;
            SevenInput();
        }
        Assert(firstHitFrame && secondHitFrame && combo == 3 && sevenSlashInputs.Count == 0,
            "three taps play attacks 1, 2 and 3 without cutting off either preceding hit window");
        float groundImpact = SevenCurrentSlash.FrameStart(SevenCleaveGroundImpactFrame);
        while (atk + SevenStep < groundImpact) SevenInput();
        PresentSeven();
        float cameraY = cam.transform.position.y;
        Assert(sevenCleaveShakeRemaining == 0, "the finisher has no camera shake before the ground impact");
        var slam = sevenTrackingSlash;
        int pixelsBeforeGroundImpact = slam.pixels?.Count ?? 0;
        SevenInput();
        PresentSeven();
        Assert(sevenCleaveShakeRemaining == SevenCleaveShakeDuration && sevenHitStop == 0 &&
            Mathf.Abs(cam.transform.position.y - (cameraY - .06f)) < .001f,
            "the finisher contact frame shakes the camera even on a miss");
        Vector3 impactPosition = slam.renderer.transform.position;
        SevenInput(1, jump: true, held: true);
        PresentSeven();
        Assert(!grounded && x > impactPosition.x && y > impactPosition.y && slam.plantedImpact &&
            slam.renderer.transform.position == impactPosition && slam.placement.position.y == impactPosition.y,
            "the landed cleave pins its effect and hit volume even when the player jumps up and away");
        Assert(slam.pixelRoot != null && slam.pixels.Count > pixelsBeforeGroundImpact && slam.pixelRoot.position == impactPosition &&
            slam.pixelRoot.IsChildOf(slam.renderer.transform),
            "cleave emits another pixel burst on the ground and leaves it at the impact point on jumping");
        SevenWait(8);
        PresentSeven();
        Assert(sevenCleaveShakeRemaining == 0 && Mathf.Abs(cam.transform.position.y - cameraY) < .001f &&
            slam.renderer.transform.position == impactPosition,
            "finisher shake decays without retriggering during recovery");
        SevenWait(Mathf.CeilToInt(SevenCurrentSlash.Duration / SevenStep));
        Assert(atk < 0, "a three-hit combo ends without another press");

        BeginSeven(false);
        QueueSevenSlash(10);
        SevenInput();
        SevenWait(25);
        QueueSevenSlash(10.5);
        SevenInput();
        Assert(combo == 2, "the second attack still chains at 0.5 seconds");
        SevenWait(25);
        QueueSevenSlash(11);
        SevenInput();
        Assert(combo == 3, "the third attack still chains at 0.5 seconds after the second press");
        BeginSeven(false);
        QueueSevenSlash(10);
        SevenInput();
        SevenWait(26);
        QueueSevenSlash(10.501);
        SevenInput();
        Assert(combo == 1 && sevenSlashInputs.Count == 0 && atk >= 0, "the later tap starts a fresh first slash");

        for (int strike = 1; strike <= 3; strike++)
        {
            OpenSevenRoom(3);
            var foe = SevenCurrent.enemies[0].foe;
            PlaceSevenPlayer(5, 0);
            foe.x = strike == 1 ? x + 2.5f : x + 1f;
            if (strike == 3) foe.y = 2.8f;
            foe.state = 4;
            combo = strike;
            var timing = SevenCurrentSlash;
            atk = timing.HitStart - .001f;
            swingHits.Clear();
            TickSevenCombat(0);
            int before = foe.hp;
            Assert(before == foe.maxHP, $"attack {strike} cannot hit during windup");
            atk = timing.HitStart;
            TickSevenCombat(0);
            TickSevenCombat(0);
            Assert(foe.hp == before - (strike == 3 ? tuning.thirdAttackDamage : tuning.attackDamage),
                $"attack {strike} hits once during its slash frames");
            atk = timing.HitEnd;
            swingHits.Clear();
            before = foe.hp;
            TickSevenCombat(0);
            Assert(foe.hp == before, $"attack {strike} cannot hit during recovery");
        }
        var cleaveFoe = SevenCurrent.enemies[0].foe;
        cleaveFoe.x = x + 3.6f;
        cleaveFoe.y = y;
        atk = SevenCurrentSlash.HitStart;
        Assert(!SevenSlashOverlaps(cleaveFoe, ActiveSevenSlashBoxes()),
            "the overhead cleave does not hit the floor before the blade descends");
        atk = SevenCurrentSlash.FrameStart(11);
        RectInt[] impactBoxes = ActiveSevenSlashBoxes();
        Assert(!PlayerOverlaps(cleaveFoe) && SevenSlashOverlaps(cleaveFoe, impactBoxes),
            "the enlarged impact hits beyond the original sword rectangle");
        face = -1;
        Assert(!SevenSlashOverlaps(cleaveFoe, impactBoxes), "the enlarged cleave mirrors away from the right target");
        cleaveFoe.x = x - 3.6f;
        Assert(SevenSlashOverlaps(cleaveFoe, impactBoxes), "the enlarged cleave hits on its mirrored side");
        Rect standingCleave = SevenSlashWorldBox(impactBoxes[0]);
        sevenLow = true;
        Rect crouchedCleave = SevenSlashWorldBox(impactBoxes[0]);
        Assert(crouchedCleave.size == standingCleave.size, "crouching keeps the full cleave hit volume");

        sevenLow = false;
        for (int strike = 1; strike <= 2; strike++)
        {
            combo = strike;
            atk = SevenCurrentSlash.FrameStart(strike == 1 ? 1 : 4);
            RectInt[] hitBoxes = ActiveSevenSlashBoxes();
            face = 1;
            cleaveFoe.x = x + 2.6f;
            Assert(!PlayerOverlaps(cleaveFoe) && SevenSlashOverlaps(cleaveFoe, hitBoxes),
                $"attack {strike} hits with the tip of its visible effect beyond the old rectangle");
            cleaveFoe.y = y + (strike == 1 ? 3.5f : 1.8f);
            Assert(!SevenSlashOverlaps(cleaveFoe, hitBoxes), $"attack {strike} misses clear space above the tip");
            cleaveFoe.y = y;
            face = -1;
            cleaveFoe.x = x - 2.6f;
            Assert(SevenSlashOverlaps(cleaveFoe, hitBoxes), $"attack {strike} mirrors the visible effect to the left");
        }
        BeginSeven(false);
    }

    void VerifySevenSlashColors()
    {
        BeginSeven(false);
        var originalRandomState = Random.state;
        Random.InitState(3021);
        try
        {
            for (int i = 0; i < sevenSlashTimings.Length; i++)
            {
                var timing = sevenSlashTimings[i];
                var observed = new HashSet<Texture2D>();
                bool alignmentMatches = true;
                for (int attempt = 0; attempt < 64; attempt++)
                {
                    var frames = timing.PickColor();
                    observed.Add(frames[0].texture);
                    alignmentMatches &= frames.Length == timing.Sprites.Length && frames[0].rect == timing.Sprites[0].rect &&
                        frames[0].pivot == timing.Sprites[0].pivot && frames[0].pixelsPerUnit == timing.Sprites[0].pixelsPerUnit;
                }
                Assert(alignmentMatches && observed.Count == (i == 1 ? 3 : 4),
                    $"attack {i + 1} randomly samples all colors in its own atlas group with matching hit geometry");

                combo = i + 1;
                atk = timing.HitStart;
                StartSevenSlashEffect();
                TickSevenSlashEffects(0);
                var effect = sevenTrackingSlash;
                var chosen = effect.renderer.sprite.texture;
                Assert(effect.pixelRoot != null && effect.pixels.Count >= 21 && effect.pixels.TrueForAll(pixel => pixel.renderer.enabled),
                    $"attack {i + 1} emits a dense burst of visible glitch pixels without hitting a target");
                sevenLow = true;
                atk += SevenStep;
                TickSevenSlashEffects(SevenStep);
                PresentSevenSlashEffect(x, y);
                Assert(effect.renderer.sprite.texture == chosen &&
                    effect.renderer.transform.localScale == new Vector3(timing.EffectScale, timing.EffectScale, 1f),
                    $"attack {i + 1} retains its selected color and full proportions when crouching");
                atk = timing.HitStart + .045f;
                TickSevenSlashEffects(0);
                float pixelsPerUnit = effect.sprites[0].pixelsPerUnit;
                Assert(effect.pixels != null && effect.pixels.TrueForAll(pixel => pixel.born != timing.HitStart ||
                    Mathf.Abs(pixel.renderer.transform.localPosition.y * pixelsPerUnit - pixel.origin.y) >= 3f),
                    $"the opening pixels for attack {i + 1} spread away from the blade in their first 45ms");
                atk = timing.HitStart + .105f;
                TickSevenSlashEffects(0);
                Assert(effect.pixels != null && effect.pixels.TrueForAll(pixel => pixel.born != timing.HitStart ||
                    pixel.renderer.color.a <= .32f), $"the opening pixels for attack {i + 1} fade quickly");
                ClearSevenSlashEffects();
                Assert(effect.pixelRoot != null && !effect.pixelRoot.gameObject.activeInHierarchy,
                    $"clearing attack {i + 1} also hides its glitch pixels");
                sevenLow = false;
            }
        }
        finally
        {
            Random.state = originalRandomState;
        }
        BeginSeven(false);
    }

    void VerifySevenInterruptedSlash()
    {
        BeginSeven(false);
        SevenInput(attack: true);
        SevenInput(dodge: true);
        Assert(atk < 0 && sevenSlashEffects.Count == 0, "a dash can cancel an unreleased attack during windup");

        OpenSevenRoom(3);
        PlaceSevenPlayer(5, 0);
        var foe = SevenCurrent.enemies[0].foe;
        foe.x = 12;
        foe.state = 4;
        SevenInput(attack: true);
        while (!SevenSlashHasHitbox) SevenInput();
        var slash = sevenTrackingSlash;
        float start = x;
        SevenInput(-1, dodge: true);
        PresentSeven();
        VisualSeven();
        Assert(atk < 0 && animState == "Roll" && slash.IsContinuingActive && x < start &&
            slash.placement.position.x == x && slash.renderer.transform.position.x == x && !slash.renderer.flipX,
            "the dash starts while the committed blade follows the moving player with its original facing");
        Assert(slash.pixelRoot != null && slash.pixelRoot.position == slash.renderer.transform.position &&
            slash.pixels.Exists(pixel => pixel.renderer.enabled),
            "released pixels continue at the blade during an interrupting dash");
        foe.x = x + 2.15f;
        SevenInput();
        Assert(foe.hp == foe.maxHP - tuning.attackDamage && slash.continuingHits.Contains(foe),
            "the continuing blade still deals damage at the player's moved position");
        SevenWait(9);
        Assert(foe.hp == foe.maxHP - tuning.attackDamage, "the continuing blade hits each enemy only once");

        OpenSevenRoom(3);
        PlaceSevenPlayer(5, 0);
        foe.x = 7.2f;
        foe.state = 4;
        SevenInput(attack: true);
        while (!SevenSlashHasHitbox) SevenInput();
        slash = sevenTrackingSlash;
        Assert(swingHits.Contains(foe), "the uninterrupted section has already hit the enemy");
        SevenWait(5);
        ApplyPlayerDamage(tuning.enemyDamage);
        VisualSeven();
        Assert(animState == "Hurt" && atk < 0 && slash.IsContinuingActive && slash.continuingHits.Contains(foe),
            "taking damage plays Hurt and the released blade keeps its earlier hit history");
        float pausedAge = slash.age;
        SevenWait(5);
        Assert(slash.age == pausedAge, "the committed blade pauses with the rest of combat during hit stop");
        SevenWait(3);
        Assert(slash.age > pausedAge && foe.hp == foe.maxHP - tuning.attackDamage,
            "after hit stop the blade finishes without repeating damage");

        BeginSeven(false);
        SevenInput(attack: true);
        while (!SevenSlashHasHitbox) SevenInput();
        slash = sevenTrackingSlash;
        SevenInput(jump: true, held: true);
        PresentSeven();
        VisualSeven();
        Assert(animState == "Jump" && atk < 0 && slash.IsContinuingActive && y > 0 &&
            slash.placement.position.y == y && slash.renderer.transform.position.y == y,
            "the jump animation plays and the released blade follows the jump height");
        BeginSeven(false);
    }

    void VerifySevenAirCombo()
    {
        BeginSeven(false);
        QueueSevenSlash(10);
        SevenInput();
        while (!SevenSlashHasHitbox) SevenInput();
        SevenInput(1, dodge: true);
        QueueSevenSlash(10.5);
        for (int i = 0; i < 18 && combo != 2; i++) SevenInput();
        Assert(combo == 2 && atk >= 0, "a tap within 0.5s after a released slash and dash starts attack two");
        while (!SevenSlashHasHitbox) SevenInput();
        SevenInput(jump: true, held: true);
        QueueSevenSlash(11);
        for (int i = 0; i < 18 && combo != 3; i++) SevenInput(held: true);
        Assert(combo == 3 && !grounded, "a timely tap after jumping from attack two starts the aerial cleave");
        bool starLoop = false, swingBeforeLanding = false, hitInAir = false;
        bool pixelsInAir = false;
        int previousFrame = sevenTrackingSlash.frame;
        for (int i = 0; i < 110 && !grounded; i++)
        {
            hitInAir |= SevenSlashHasHitbox;
            pixelsInAir |= sevenTrackingSlash.pixelRoot != null;
            int frame = sevenTrackingSlash.frame;
            starLoop |= sevenCleaveAirCharging && frame < previousFrame;
            swingBeforeLanding |= !sevenCleaveAirCharging && frame >= SevenCleaveSwingFrame;
            previousFrame = frame;
            SevenInput(held: true);
        }
        Assert(starLoop && swingBeforeLanding && !hitInAir && grounded,
            "the aerial cleave loops only the star before releasing the swing near landing, with no aerial damage");
        Assert(!pixelsInAir, "the aerial cleave emits no pixels while charging or swinging above ground");
        for (int i = 0; i < 6 && !SevenSlashHasHitbox; i++) SevenInput();
        Assert(grounded && SevenSlashHasHitbox, "the aerial cleave enables its damage on the landing");

        for (int strike = 1; strike <= 2; strike++)
        {
            BeginSeven(false);
            OpenSevenRoom(3);
            var foe = SevenCurrent.enemies[0].foe;
            PlaceSevenPlayer(5, 2);
            grounded = false;
            foe.x = 5.45f;
            foe.y = 0;
            foe.state = 4;
            if (strike == 2)
            {
                combo = 1;
                sevenLastSlashPress = 10;
            }
            QueueSevenSlash(10.1);
            SevenInput();
            PresentSeven();
            var effect = sevenTrackingSlash;
            Assert(combo == strike && effect.placement.downward &&
                Quaternion.Angle(effect.renderer.transform.localRotation, Quaternion.Euler(0, 0, -90f)) < .01f,
                $"air attack {strike} rotates its existing effect by 90 degrees for a target below");
            for (int i = 0; i < 16 && foe.hp == foe.maxHP; i++) SevenInput();
            Assert(foe.hp == foe.maxHP - tuning.attackDamage, $"the rotated hitboxes for attack {strike} strike the target below");
        }

        OpenSevenRoom(3);
        PlaceSevenPlayer(5, 2);
        grounded = false;
        face = -1;
        var approaching = SevenCurrent.enemies[0].foe;
        approaching.x = 12;
        approaching.state = 4;
        SevenInput(attack: true);
        Assert(!sevenTrackingSlash.placement.downward, "an aerial swing stays horizontal with no enemy in its downward range");
        approaching.x = 4.55f;
        for (int i = 0; i < 12 && approaching.hp == approaching.maxHP; i++) SevenInput();
        PresentSeven();
        Assert(sevenTrackingSlash.placement.downward && sevenTrackingSlash.renderer.flipX &&
            Quaternion.Angle(sevenTrackingSlash.renderer.transform.localRotation, Quaternion.Euler(0, 0, 90f)) < .01f &&
            approaching.hp == approaching.maxHP - tuning.attackDamage,
            "a target entering range during windup gets hit by the mirrored downward swing");
        var slash = sevenTrackingSlash;
        Assert(slash.pixelRoot != null && slash.pixelRoot.localScale.x == -1f && slash.pixelRoot.IsChildOf(slash.renderer.transform) &&
            Vector3.Dot(slash.pixelRoot.TransformVector(Vector3.right).normalized, Vector3.down) > .99f,
            "pixel fragments mirror and rotate down with the left-facing blade");
        BeginSeven(false);
    }

    void VerifySevenSpikes()
    {
        BeginSeven(false);
        OpenSevenRoom(2);
        Assert(spikes != null && spikes.transform.IsChildOf(SevenCurrent.root.transform),
            "room 2 owns the timed spike trap");
        float px = spikes.transform.position.x;
        float activeAt = spikes.safeSeconds + spikes.warningSeconds;
        PlaceSevenPlayer(px, 0);
        SevenInput();
        Assert(SpikePhase() == 0 && hp == tuning.playerHP, "room 2 spikes are harmless while flat");
        spikeTime = spikes.safeSeconds + .02f;
        SevenInput();
        Assert(SpikePhase() == 1 && hp == tuning.playerHP, "room 2 warning phase is harmless");
        spikeTime = activeAt + .02f;
        PresentSeven();
        Vector3 before = cam.transform.position;
        SevenInput();
        PresentSeven();
        Assert(hp == tuning.playerHP - spikes.damage && sevenHitStop == SevenHitStopDuration &&
            cam.transform.position != before, "active spikes damage the player and trigger hit stop and shake");
        float phaseAtImpact = spikeTime;
        SevenWait(5);
        Assert(spikeTime == phaseAtImpact && sevenHitStop == 0, "ground hazards pause during the hit stop");
        inv = 0;
        SevenWait(9);
        PresentSeven();
        Assert(hp == tuning.playerHP - spikes.damage && Vector3.Distance(cam.transform.position, before) < .001f,
            "spikes hit once per extension and the camera settles");
        spikeTime = activeAt + spikes.activeSeconds + .02f;
        SevenInput();
        Assert(SpikePhase() == 3 && hp == tuning.playerHP - spikes.damage, "spike retraction is harmless");

        OpenSevenRoom(2);
        hp = tuning.playerHP;
        PlaceSevenPlayer(px - 1.8f, 0);
        spikeTime = activeAt + .02f;
        SevenInput(1, jump: true, held: true);
        for (int i = 0; i < 50; i++) SevenInput(1, held: true);
        Assert(x > SpikeRect().xMax && hp == tuning.playerHP, "Space jumps safely across active spikes");
    }

    void VerifySevenCamera()
    {
        cam.aspect = 16f / 9f;
        bool framingMatches = true;
        for (int room = 1; room <= 7; room++)
        {
            OpenSevenRoom(room);
            PresentSeven();
            float left = SevenCurrent.entryX - SevenPortalCameraPadding;
            float right = SevenCurrent.hasExit ? SevenCurrent.portalX + SevenPortalCameraPadding : SevenCurrent.lastX;
            float expectedZoom = Mathf.Min(room == 7 ? 7.4f : 7.085f, (right - left) / (2 * cam.aspect));
            float expectedHeight = Mathf.Min(room == 7 ? 3.9f : 2.25f, expectedZoom * .55f);
            framingMatches &= Mathf.Abs(cam.orthographicSize - expectedZoom) < .001f &&
                Mathf.Abs(cam.transform.position.y - y - expectedHeight) < .001f;
        }
        Assert(framingMatches, "camera keeps authored framing where it fits and zooms in for shorter rooms");

        BeginSeven(false);
        OpenSevenRoom(2);
        PresentSeven();
        Vector3 before = cam.transform.position;
        SevenWalk(1.1f);
        PresentSeven();
        Assert(Vector3.Distance(cam.transform.position, before) < .001f,
            "small movement inside the camera dead zone keeps the frame fixed");
        SevenWalk(-.7f);
        PresentSeven();
        Assert(Vector3.Distance(cam.transform.position, before) < .001f,
            "changing direction inside the dead zone does not move the camera");

        float halfWidth = SevenCameraFollowZoom * cam.aspect * SevenCameraDeadWidth;
        float targetX = before.x + halfWidth + 2f;
        FollowSevenCamera(targetX, 0, SevenStep);
        PresentSeven();
        Assert(cam.transform.position.x > before.x && cam.transform.position.x < before.x + .2f,
            "crossing the horizontal dead zone starts with a small camera step");
        for (int i = 0; i < 100; i++) FollowSevenCamera(targetX, 0, SevenStep);
        PresentSeven();
        Assert(Mathf.Abs(cam.transform.position.x - (before.x + 2f)) < .015f &&
            cam.transform.position.y == before.y, "the camera settles at the dead-zone edge rather than centering on the player");
        Vector2 settled = sevenCameraCenter;
        for (int i = 0; i < 30; i++) FollowSevenCamera(settled.x - 1f, .8f, SevenStep);
        Assert(sevenCameraCenter == settled, "returning inside the dead zone stops follow without drift");

        FollowSevenCamera(settled.x, 3.3f, SevenStep);
        Assert(sevenCameraCenter.y > settled.y && sevenCameraCenter.y < settled.y + .2f &&
            sevenCameraCenter.x == settled.x, "vertical dead-zone crossing also follows with buffering");
        OpenSevenRoom(1);
        Assert(sevenCameraVelocity == Vector2.zero && sevenCameraCenter.x > x,
            "room transitions reset the camera to the bounded frame of the new spawn");

        bool edgesContained = true;
        foreach (float aspect in new[] { 4f / 3f, 16f / 9f, 32f / 9f })
        {
            cam.aspect = aspect;
            for (int stage = 1; stage <= 7; stage++)
            {
                OpenSevenRoom(stage);
                float left = SevenCurrent.entryX - SevenPortalCameraPadding;
                float right = SevenCurrent.hasExit ? SevenCurrent.portalX + SevenPortalCameraPadding : SevenCurrent.lastX;
                PlaceSevenPlayer(left, y);
                PresentSeven();
                edgesContained &= SevenCameraShowsOnly(left, right);
                PlaceSevenPlayer(right, y);
                sevenCutSwapped = true;
                sevenCutTime = SevenCutArrival;
                sevenShakeRemaining = SevenShakeDuration;
                PresentSeven();
                edgesContained &= SevenCameraShowsOnly(left, right);
                sevenCutSwapped = false;
                sevenCutTime = sevenShakeRemaining = 0;
            }
        }
        Assert(edgesContained, "viewport stays inside the portals at 4:3, 16:9, and 32:9 even with cut and shake offsets");
        cam.aspect = 16f / 9f;
        OpenSevenRoom(7);
        PlaceSevenPlayer(136, -13.6f);
        float upperCenter = sevenCameraCenter.y;
        FollowSevenCamera(136, -13.4f, SevenStep);
        Assert(sevenCameraCenter.y == upperCenter, "the Boss camera still absorbs small upward movement");
        FollowSevenCamera(136, -13.2f, SevenStep);
        Assert(sevenCameraCenter.y > upperCenter, "the smaller upper dead zone follows a wider upward move");
        ResetSevenCamera();
        FollowSevenCamera(136, -13.68f, SevenStep);
        Assert(sevenCameraCenter.y < upperCenter, "the Boss camera starts following almost immediately on descent");
        for (int i = 0; i < 20; i++) FollowSevenCamera(136, -18, SevenStep);
        Assert(sevenCameraCenter.y < upperCenter - 4.15f, "the Boss camera quickly follows a drop from the upper tier to ground");
        PresentSeven();
        float upperBossTop = cam.WorldToViewportPoint(new Vector3(136, -13.6f + 2.9f, -1.6f)).y;
        Assert(upperBossTop < 1 - 70f / NeonUiLayout.CanvasHeight,
            "the Boss on the upper tier remains below its opaque health bar after the player's drop");
        cam.ResetAspect();
    }

    bool SevenCameraShowsOnly(float left, float right)
    {
        float viewportLeft = cam.ViewportToWorldPoint(Vector3.zero).x;
        float viewportRight = cam.ViewportToWorldPoint(Vector3.right).x;
        return viewportLeft >= left - .001f && viewportRight <= right + .001f;
    }

    void VerifySevenHealthDisplays()
    {
        var health = new SevenHealthDisplay();
        health.Reset(tuning.enemyHP);
        Assert(health.Opacity == 0 && health.Trail == tuning.enemyHP, "an untouched enemy has no visible health bar");
        int damaged = tuning.enemyHP * 2 / 3;
        health.Observe(damaged);
        health.Tick(.1f, tuning.enemyHP);
        Assert(health.Opacity == 1 && health.Trail == tuning.enemyHP, "a hit shows the bar and holds the yellow damage trail");
        health.Tick(.21f, tuning.enemyHP);
        Assert(health.Trail > damaged && health.Trail < tuning.enemyHP, "yellow drains gradually toward current red HP");
        health.Tick(2.65f, tuning.enemyHP);
        Assert(health.Trail == damaged && health.Opacity > 0 && health.Opacity < 1,
            "the trail reaches the red bar and the whole enemy bar fades after no more hits");
        health.Observe(damaged - 1);
        Assert(health.Opacity == 1 && health.Trail == damaged, "another hit restores visibility and restarts the trail");
        health.Tick(4f, tuning.enemyHP);
        Assert(health.Opacity == 0, "enemy bar fully hides after the fade");

        health.Reset(SevenBossMaxHealth);
        health.Observe(SevenBossMaxHealth / 2);
        health.Tick(.5f, SevenBossMaxHealth);
        Assert(health.Trail < SevenBossMaxHealth && health.Trail > SevenBossMaxHealth / 2, "Boss uses the same proportional yellow trail");
    }

    void VerifySevenCoins()
    {
        BeginSeven(false);
        Assert(coins.Count == SevenCoinTotal && coinsTaken == 0 && coins.Exists(coin => coin.stage == 7 && coin.spot.bonus),
            "the seven-stage demo starts with 17 guide and bonus coins");
        var first = coins[0];
        SevenWalk(first.spot.x);
        Assert(first.taken && !first.shape.gameObject.activeSelf && coinsTaken == 1 && CoinStateConsistent(),
            "walking into a coin collects it exactly once and removes its model");
        Assert(coinBurstSprites?.Length == 42 && coinBursts.Count == 1 && Mathf.Abs(coinBurstDurations[0] - .033f) < .001f &&
            coinBursts[0].renderer.sprite.texture.width == 784 &&
            Mathf.Abs(coinBursts[0].renderer.transform.position.x - first.spot.x) < .01f,
            "pickup plays the supplied 42-frame sprite sheet at the coin");
        int frame = coinBursts[0].frame;
        paused = true;
        SevenWait(20);
        paused = false;
        Assert(coinBursts[0].frame == frame, "pause freezes the collection effect");
        SevenWait(10);
        Assert(coinBursts[0].frame > frame && coinsTaken == 1, "the burst advances without collecting a second time");
        SevenWait(75);
        Assert(coinBursts.Count == 0 && coinsTaken == 1, "the collection effect finishes without looping");

        Assert(SaveSevenManually(3), "manual saves include the collected coin mask");
        var snapshot = ReadSevenSlot(3, out _);
        Assert(snapshot != null && snapshot.coinMask == 1, "the collected coin is written to disk");
        SevenWalk(4);
        Assert(coinsTaken == 2 && coinBursts.Count == 1, "separate pickups each cause their own burst");
        RetrySeven();
        Assert(coinsTaken == 2 && CoinStateConsistent() && coinBursts.Count == 0, "retry keeps collected coins and clears stale bursts");
        LoadSevenSnapshot(snapshot, false);
        Assert(coinsTaken == 1 && first.taken && !coins[1].taken && CoinStateConsistent(),
            "loading a slot restores exactly its collected coins");
        var oldSave = JsonUtility.FromJson<SevenSnapshot>(
            $"{{\"version\":2,\"health\":{tuning.playerHP},\"gel\":1,\"checkpoint\":1,\"savedAt\":1}}");
        Assert(ValidSevenSnapshot(oldSave) && oldSave.coinMask == 0, "an older save defaults to no collected coins");
        BeginSeven(false);
        Assert(coinsTaken == 0 && coinBursts.Count == 0 && CoinStateConsistent(), "new game restores every coin");
    }

    void VerifySevenTitle()
    {
        Assert(sevenScreen == SevenScreen.Title && !started, "the artwork title is the first screen on startup");
        var logo = System.Array.Find(sevenTitleArtwork?.layer ?? System.Array.Empty<SevenTitleLayer>(), layer => layer.name == "logo");
        var city = System.Array.Find(sevenTitleArtwork?.layer ?? System.Array.Empty<SevenTitleLayer>(), layer => layer.name == "city-flowers");
        Assert(sevenTitleBackground != null && sevenTitleMotion != null &&
            logo?.image != null && city?.image != null && sevenTitleOutline != null &&
            logo.width == sevenTitleOutline.width && logo.height == sevenTitleOutline.height &&
            city.width == city.image.width && city.height == city.image.height &&
            System.Array.TrueForAll(sevenTitleArtwork.layer, layer => layer.image != null),
            "the city scene, matching Logo layers and animation shader are included in the build");
        Assert(sevenTitlePromptFont != null && System.Array.TrueForAll(SevenTitlePrompt.ToCharArray(),
            character => sevenTitlePromptFont.HasCharacter(character)), "the title prompt includes the HTML body pixel glyphs");
        var black = new SevenTitleEntrance(.14f);
        var first = new SevenTitleEntrance(.21f);
        var flicker = new SevenTitleEntrance(.27f);
        var second = new SevenTitleEntrance(.35f);
        var hold = new SevenTitleEntrance(.54f);
        var opening = new SevenTitleEntrance(1.1f);
        var ready = new SevenTitleEntrance(SevenTitleIntroDuration);
        Assert(black.outline == 0 && black.background == 0 && black.logo == 0 && black.prompt == 0 &&
            black.rightFlower == 0 && black.leftFlower == 0, "the opening begins on a pure black frame");
        Assert(first.outline > .8f && flicker.outline < .1f && second.outline > .7f &&
            hold.outline > .85f && hold.logo == 0 && hold.background == 0 && hold.leftFlower == 0 && hold.rightFlower == 0,
            "only the white wordmark outline flickers before the artwork enters");
        Assert(opening.rightFlower > opening.leftFlower && opening.leftFlower > 0 && opening.rightFlower < 1 &&
            opening.logo > 0 && opening.logo < 1 && opening.prompt == 0,
            "the corner artwork enters on separate tracks while the Logo colors are revealed");
        Assert(SevenTitleIntroDuration == 2f && ready.background == 1 && ready.logo == 1 && ready.rightFlower == 1 &&
            ready.leftFlower == 1 && ready.outline == 0 && ready.prompt == 1 && ready.idle == 1,
            "the title finishes its entrance in two seconds");
        var wide = SevenTitleViewport(21f / 9);
        var tall = SevenTitleViewport(4f / 3);
        Assert(wide.x > 0 && wide.height == 720 && tall.y > 0 && tall.width == 1280,
            "the title keeps its 16:9 artwork proportions at other window ratios");
        StepSevenTitle(SevenTitleIntroDuration + 5, false);
        Assert(sevenScreen == SevenScreen.Title, "the title waits indefinitely for a new press");
        StepSevenTitle(0, true);
        StepSevenScreenGlitch(SevenGlitchSwap * .5f);
        Assert(sevenScreen == SevenScreen.Title && !started, "pressing a key starts a glitch on the title screen");
        StepSevenScreenGlitch(SevenGlitchSwap);
        Assert(sevenScreen == SevenScreen.Main && !started && sevenUiSubmit < 0 && sevenGlitchAge == SevenGlitchSwap,
            "the title hands off to the main menu at the glitch peak without submitting its selected option");
        StepSevenScreenGlitch(SevenGlitchDuration);
    }

    void VerifySevenMainEntrance()
    {
        ResetSevenMainMotion();
        Rect panel = neonUiLayout == null ? SevenTitleCanvas : neonUiLayout.Resolve("screen.Main", SevenTitleCanvas);
        var placement = SevenFrontEndFit() * NeonUiLayout.Transform(SevenTitleCanvas, panel);
        Vector2 firstRow = placement.MultiplyPoint3x4(SevenMainResolvedRow(0).center);
        Assert(SevenMainHitRow(firstRow) == -1, "main menu rows cannot be clicked before they enter");
        Assert(SevenMainCharacterEntrance(0) == 0 && SevenMainCharacterEntrance(.18f) > 0 &&
            SevenMainLogoEntrance(.18f) > 0 && SevenMainRowEntrance(0, .18f) == 0 &&
            SevenMainRowEntrance(0, .38f) > SevenMainRowEntrance(1, .38f) && SevenMainRowEntrance(2, .38f) == 0 &&
            SevenMainRowEntrance(3, 1) == 1, "the character, logo and staggered options have distinct entrance timing");
        StepSevenMainMotion(1, firstRow, true);
        Assert(SevenMainHitRow(firstRow) == 0, "the first menu row is interactive once the entrance ends");

        Vector2 corner = SevenFrontEndFit().MultiplyPoint3x4(SevenTitleCanvas.max - Vector2.one);
        StepSevenMainMotion(.25f, corner, true);
        Vector2 character = SevenMainCharacterParallax;
        Vector2 flower = SevenMainFlowerParallax;
        Assert(character.x > flower.x && flower.x > 0 && character.x <= 10 &&
            character.y > flower.y && flower.y > 0 && character.y <= 6,
            "both layers follow the pointer with smaller movement on the flowers");
        StepSevenMainMotion(.1f, default, false);
        Assert(SevenMainCharacterParallax.x > 0 && SevenMainCharacterParallax.x < character.x,
            "the character eases back to its resting position when the pointer leaves");
        ResetSevenMainMotion();
    }

    void VerifySevenInterface()
    {
        Assert(neonPanelFrame != null && neonPanelFrame.width == 120 && neonPanelFrame.height == 120 &&
            neonRowFrame != null && neonRowFrame.width == 40 && neonDisabledRow != null && neonDisabledRow.width == 40 &&
            neonPrimary != null && neonPrimary.width == 48 &&
            neonDropdown != null && neonDropdown.width == 40 && neonHpFrame != null && neonHpFrame.width == 24 &&
            neonDisplayFont != null, "the original example frames and display font are included at native pixel sizes");
        Assert(neonUiLayout != null, "the Unity editor layout is loaded through the normal game launch");
        var layout = ScriptableObject.CreateInstance<NeonUiLayout>();
        Rect button = new Rect(443, 240, 394, 44);
        Rect adjusted = new Rect(480, 260, 410, 56);
        layout.SetBounds("main.button", button, adjusted);
        Assert((layout.Resolve("main.button", button).position - adjusted.position).sqrMagnitude < .001f &&
            (layout.Resolve("main.button", button).size - adjusted.size).sqrMagnitude < .001f &&
            layout.Resolve("main.other-button", button) == button,
            "layout edits move and resize their own control");
        Rect alternate = new Rect(443, 300, 394, 44);
        Assert(Mathf.Abs(layout.Resolve("main.button", alternate).y - 320) < .01f,
            "layout offsets are preserved across responsive variants");
        Rect frame = new Rect(425, 151, 430, 417);
        Rect movedFrame = new Rect(425, 171, 645, 417);
        Matrix4x4 transform = NeonUiLayout.Transform(frame, movedFrame);
        var child = new NeonUiBox("main.button", "Button", "main", button, adjusted, transform);
        Assert(Vector2.Distance(child.canvas.position, new Vector2(507.5f, 280)) < .01f &&
            Vector2.Distance(child.canvas.size, new Vector2(615, 56)) < .01f,
            "preview positions and sizes compose with edited parent panels");
        layout.SetBounds("main.button", button, button);
        Assert(!layout.HasPlacement("main.button"), "resetting an element removes its override");
        Destroy(layout);
        BeginSeven(false);
        Assert(sevenScreen == SevenScreen.Play && sevenGel == 1 && hp == tuning.playerHP &&
            ReadSevenSlot(0, out _).checkpoint == SevenCheckpoint.Entrance, "new game creates a safe automatic entry snapshot");
        UseSevenGel();
        Assert(sevenGel == 1, "Q at full health does not consume gel");
        hp = 30;
        UseSevenGel();
        Assert(sevenGel == 0 && hp == 65, "Q spends one gel and heals 35");
        UseSevenGel();
        Assert(sevenGel == 0 && hp == 65, "empty gel supply does not heal or consume");

        OpenSevenInventory(SevenScreen.Play);
        float before = clock;
        SevenInput(1, attack: true);
        Assert(paused && clock == before, "inventory freezes gameplay and the simulation clock");
        OpenSevenEvidence(SevenScreen.Inventory);
        BackSevenScreen();
        BackSevenScreen();
        Assert(sevenScreen == SevenScreen.Play && !paused, "closing the inventory and evidence returns to the exact source");
        SetSevenScreen(SevenScreen.Main);
        OpenSevenSettings();
        BackSevenScreen();
        Assert(sevenScreen == SevenScreen.Main, "settings returns to the main menu when opened there");

        BeginSeven(false);
        SetSevenScreen(SevenScreen.Pause);
        OpenSevenSettings();
        BackSevenScreen();
        Assert(sevenScreen == SevenScreen.Pause, "settings returns to pause when opened there");
        float previousVolume = sevenMaster;
        bool previousSubtitles = sevenSubtitles;
        OpenSevenSettings();
        sevenMaster = .2f;
        sevenSubtitles = !sevenSubtitles;
        CancelSevenSettings();
        Assert(sevenScreen == SevenScreen.Pause && sevenMaster == previousVolume && sevenSubtitles == previousSubtitles,
            "Example A cancel restores the pre-preview settings and returns to its source");
        OpenSevenSlots(true);
        Assert(sevenScreen == SevenScreen.Save, "manual save is available from pause in a safe area");
        SelectSevenSave(1);
        var saved = ReadSevenSlot(1, out _);
        Assert(saved != null && saved.health == tuning.playerHP && saved.gel == 1 && sevenScreen == SevenScreen.Pause,
            "manual save stores the stable checkpoint and returns to pause");
        Assert(MostRecentSevenSave().savedAt == saved.savedAt, "continue selects the latest valid manual or auto slot");
        System.IO.File.WriteAllText(SevenSlotPath(3), "{ corrupt }");
        Assert(ReadSevenSlot(3, out bool corrupt) == null && corrupt, "corrupt slots are reported without replacing valid saves");
        OpenSevenSlots(true);
        SelectSevenSave(1);
        Assert(sevenScreen == SevenScreen.Confirm, "occupied manual slots require overwrite confirmation");
        BackSevenScreen();
        Assert(sevenScreen == SevenScreen.Save && ReadSevenSlot(1, out _).savedAt == saved.savedAt,
            "cancelling overwrite retains the previous save");
        string obstructedWrite = SevenSlotPath(1) + ".tmp";
        System.IO.Directory.CreateDirectory(obstructedWrite);
        Assert(!SaveSevenManually(1) && ReadSevenSlot(1, out _).savedAt == saved.savedAt,
            "failed atomic save preserves the last valid slot");
        System.IO.Directory.Delete(obstructedWrite);
        BackSevenScreen();

        sevenDirty = true;
        OpenSevenSlots(false);
        SelectSevenLoad(1);
        Assert(sevenScreen == SevenScreen.Confirm, "loading over unsaved play asks for confirmation");
        BackSevenScreen();
        Assert(sevenScreen == SevenScreen.Load && sevenDirty, "cancelled load keeps the current run");
        PerformSevenLoad(1);
        Assert(sevenScreen == SevenScreen.Play && !sevenDirty && sevenStage == 1, "load restores the stable checkpoint");
        OpenSevenRoom(3);
        Assert(!CanSaveSevenManually(), "an active encounter blocks manual saving");

        sevenEvidence |= SevenArchive;
        sevenLessons |= 32;
        hp = 0;
        sevenHitStop = SevenHitStopDuration;
        Assert(!TickSevenDeath(.02f, true, true) && sevenRestartRemaining == 0,
            "a held button and hit stop do not skip the death screen");
        SevenWait(5);
        TickSevenDeath(.02f, false, false);
        Assert(SevenDeathHintOpacity(0) == 1 && Mathf.Abs(SevenDeathHintOpacity(.6f) - .28f) < .001f &&
            neonDeathBackground != null, "death uses the HTML glow and stepped 1.2-second prompt blink");
        Assert(!TickSevenDeath(.02f, true, true) && sevenRestartRemaining == SevenRestartDelay && hp == 0,
            "any fresh press enters visual restart feedback before restoring the checkpoint");
        Assert(TickSevenDeath(SevenRestartDelay, true, false) && sevenRestartRemaining == 0,
            "restart feedback ends with a single retry and resets its animation");
        Assert(sevenScreen == SevenScreen.Play && sevenStage == 1 && hp == tuning.playerHP && sevenGel == 1 &&
            (sevenEvidence & SevenArchive) != 0 && (sevenLessons & 32) != 0,
            "retry restores health and gel at the last successful checkpoint and keeps evidence and lessons");
    }

    void VerifySevenSavePointAnimation()
    {
        BeginSeven(false);
        var room = SevenCurrent;
        var floor = room.floors[0];
        var addition = new SevenMapLayout.Addition
        {
            stage = 1, id = "verify-save-animation", type = SevenMapPrefab.Checkpoint,
            position = new Vector2(floor.left + Mathf.Min(2.5f, (floor.right - floor.left) * .5f), floor.top)
        };
        var item = SevenMapCatalog.CreateAddition(addition);
        BuildSevenMapItem(1, room, item, SevenMapLayout.Resolve(null, 1, item), true);
        var point = room.savePoints.Find(candidate => candidate.id == item.Id);
        PlaceSevenPlayer(item.Position.x + 1.25f, item.Position.y);
        SevenWait(12);
        Assert(point.promptPower == 0, "the checkpoint panel stays off outside interaction range");
        PlaceSevenPlayer(item.Position.x, item.Position.y);
        var terminal = point.visual;
        Assert(terminal != null && terminal.sprite != null &&
            terminal.sprite.texture.filterMode == FilterMode.Point,
            "a map-editor checkpoint starts with pixel-art idle sprites");
        Assert(Mathf.Abs(terminal.bounds.size.y * (96f / 112f) - 1.45f * 2.25f) < .001f &&
            Mathf.Abs(item.Size.y - 1.45f * 2.25f) < .001f &&
            Mathf.Abs(terminal.bounds.min.y + terminal.bounds.size.y * (8f / 112f) - item.Position.y) < .001f,
            "the checkpoint artwork and map footprint are 2.25 times taller with the original floor anchor");

        var idle = terminal.sprite;
        SevenWait(10);
        Assert(terminal.sprite != idle && terminal.sprite.texture == idle.texture,
            "an unsaved checkpoint advances through its idle loop");
        Rect panel = SevenWorldPromptBounds(new Vector2(500, 200));
        Rect beam = SevenWorldPromptRaster(panel, .18f);
        Rect open = SevenWorldPromptRaster(panel, 1);
        Assert(point.promptPower == 1 && panel.yMax < 200 && panel.center.x == 500 &&
            beam.height == 2 && beam.width < panel.width && open == panel && beam.center == panel.center,
            "approaching opens a centered CRT beam into a panel above the checkpoint");

        string blockedWrite = SevenSlotPath(SevenAutomaticSlot) + ".tmp";
        System.IO.Directory.CreateDirectory(blockedWrite);
        try
        {
            SevenInput(interact: true);
            Assert(sevenCheckpoint.mapPoint != item.Id && terminal.sprite.texture == idle.texture,
                "a failed F save does not start the interaction animation");
        }
        finally { System.IO.Directory.Delete(blockedWrite); }

        SevenInput(interact: true);
        var interaction = terminal.sprite;
        Assert(sevenCheckpoint.mapPoint == item.Id &&
            ReadSevenSlot(SevenAutomaticSlot, out _)?.mapPoint == item.Id && interaction.texture != idle.texture,
            "a successful F save writes the placed checkpoint and starts the one-shot");
        Assert(sevenMessageTime == 0, "the checkpoint panel replaces the HUD notice after a successful save");
        SevenWait(20);
        var writing = terminal.sprite;
        Assert(writing.texture == interaction.texture && writing != interaction,
            "the save animation progresses before the active loop starts");
        paused = true;
        SevenWait(10);
        Assert(terminal.sprite == writing, "pausing holds the save animation on its current frame");
        paused = false;
        SevenInput(interact: true);
        Assert(terminal.sprite != interaction, "repeated F does not rewind a save animation in progress");
        SevenWait(65);
        var active = terminal.sprite;
        Assert(active.texture == idle.texture && active.rect.y == 0,
            "the one-shot finishes in the active loop");
        SevenWait(10);
        Assert(terminal.sprite != active && terminal.sprite.rect.y == 0, "the active state keeps looping");
        PlaceSevenPlayer(item.Position.x + 1.25f, item.Position.y);
        SevenInput();
        Assert(point.promptPower > 0 && point.promptPower < 1 && SevenMapPointSaved(point),
            "leaving a saved checkpoint starts closing its panel");
        SevenWait(10);
        Assert(point.promptPower == 0, "the CRT panel powers off completely when the player leaves");
        LoadSevenSnapshot(ReadSevenSlot(SevenAutomaticSlot, out _), false);
        Assert(terminal.sprite.texture == idle.texture && terminal.sprite.rect.y == 0,
            "loading the saved checkpoint enters the active loop without replaying the interaction");
        room.savePoints.Remove(point);
        terminal.gameObject.SetActive(false);
        Destroy(terminal.gameObject);

        sevenHasKey = sevenDoorOpen = true;
        OpenSevenRoom(6);
        foreach (var enemy in SevenCurrent.enemies) enemy.foe.hp = 0;
        var bossTerminal = sevenBossSave.visual;
        Assert(bossTerminal.sprite == sevenSaveLoopSprites[0],
            "the authored Boss checkpoint starts on the first frame of the shared idle loop");
        PlaceSevenPlayer(sevenSaveX, sevenSaveY);
        SevenInput(interact: true);
        Assert(sevenSaved && bossTerminal.sprite == interaction,
            "saving at the Boss checkpoint starts the same one-shot");
        RetrySeven();
        Assert(bossTerminal.sprite == sevenSaveLoopSprites[4],
            "Boss retry restores the active sprite without replaying the save");
        BeginSeven(false);
    }

    void VerifySevenKeyAndDoorPrompts()
    {
        BeginSeven(false);
        OpenSevenRoom(2);
        Vector2 lockedDoor = SevenCurrent.doorPosition;
        float lockedDoorEdge = SevenUndergroundDoorHalfWidth + tuning.playerHalfWidth * .5f;
        float outsideLockedDoor = SevenUndergroundDoorHalfWidth + tuning.playerHalfWidth + .12f;
        PlaceSevenPlayer(lockedDoor.x - lockedDoorEdge, lockedDoor.y);
        SevenInput();
        Assert(sevenDoorPromptPower > 0 && sevenDoorPromptPower < 1,
            "the locked door starts its CRT prompt at the jamb even without the key");
        SevenWait(11);
        Assert(SevenUndergroundDoorPrompt() == ("檢查地下門", "F"),
            "the closed door offers inspection before the player has the key");
        SevenInput(interact: true, enterDoor: true);
        Assert(!sevenDoorOpen && sevenDoorFrame < 4 && sevenCutTime == 0 && sevenDoorPromptPower == 1 &&
            SevenUndergroundDoorPrompt() == ("需要鑰匙", null),
            "F shows the key requirement in the open CRT prompt while the door stays locked");
        PlaceSevenPlayer(lockedDoor.x - outsideLockedDoor, lockedDoor.y);
        SevenInput();
        Assert(sevenDoorPromptPower > 0 && sevenDoorPromptPower < 1 &&
            SevenUndergroundDoorPrompt() == ("需要鑰匙", null), "the key requirement stays visible as the CRT powers down");
        SevenWait(10);
        Assert(sevenDoorPromptPower == 0 && SevenUndergroundDoorPrompt() == ("檢查地下門", "F"),
            "leaving the locked door turns its prompt off and resets it for the next approach");

        OpenSevenRoom(5);
        SevenWait(12);
        Assert(sevenKeyPromptPower == 0, "the key prompt is off outside pickup range");
        PlaceSevenKeyReturn();
        SevenInput();
        Assert(sevenKeyPromptPower > 0 && sevenKeyPromptPower < 1 && SevenTutorialPrompt().key == null,
            "approaching the key powers on its object prompt in place of the old keycap");
        SevenWait(10);
        Assert(sevenKeyPromptPower == 1, "the key prompt finishes opening");
        SevenInput(interact: true);
        Assert(sevenHasKey && sevenKeyPromptPower > 0 && sevenKeyPromptPower < 1,
            "picking up the key starts closing its prompt");
        SevenWait(10);
        Assert(sevenKeyPromptPower == 0, "the collected key prompt powers off completely");

        OpenSevenRoom(2, SevenPortalTravel.ReturnRight);
        Vector2 door = SevenCurrent.doorPosition;
        var doorVisual = SevenCurrent.doorVisual;
        Assert(doorVisual != null && doorVisual.sprite != null && doorVisual.sprite.texture.filterMode == FilterMode.Point,
            "stage 2 builds the pixel-art underground door from its sprite sheet");
        float doorHeight = doorVisual.bounds.size.y * 128 / 144;
        float doorWidth = doorVisual.bounds.size.x * 78 / 96;
        Assert(Mathf.Abs(doorHeight - 1.875f * 3) < .001f &&
            Mathf.Abs(doorWidth / doorHeight - 78f / 128) < .001f &&
            Mathf.Abs(doorVisual.bounds.center.x - door.x) < .001f &&
            SevenCurrent.floors.Exists(floor => door.x >= floor.left && door.x <= floor.right &&
                Mathf.Abs(doorVisual.bounds.min.y + doorVisual.bounds.size.y * 8f / 144f - floor.top) < .001f),
            "the door has doubled in height with its original proportions, mapped position and floor anchor");
        PlaceSevenPlayer(door.x, door.y);
        PresentSeven();
        Vector3 doorTop = cam.WorldToViewportPoint(doorVisual.transform.position + Vector3.up * doorHeight);
        var doorTopOnCanvas = new Vector2(doorTop.x * NeonUiLayout.CanvasWidth, (1 - doorTop.y) * NeonUiLayout.CanvasHeight);
        Rect prompt = SevenWorldPromptBounds(doorTopOnCanvas);
        Rect coinsHud = neonUiLayout.Resolve("hud.coins", new Rect(239, 115, 102, 48));
        Rect inputsHud = neonUiLayout.Resolve("hud.inputs", new Rect(833, 661, 428, 40));
        Assert(Mathf.Abs(prompt.center.x - doorTopOnCanvas.x) < .001f && prompt.yMax < doorTopOnCanvas.y &&
            coinsHud.yMax < prompt.yMin && inputsHud.yMax < prompt.yMin,
            "the centered door prompt has room below the relocated coins and controls");
        float besideFrame = doorWidth * .5f + tuning.playerHalfWidth * .5f;
        float beyondReach = doorWidth * .5f + tuning.playerHalfWidth + .12f;
        var closedFrame = doorVisual.sprite;
        PlaceSevenPlayer(door.x - beyondReach, door.y);
        SevenWait(12);
        Assert(sevenDoorPromptPower == 0, "the underground door prompt is off outside its interaction range");
        Assert(!SevenUndergroundDoorReady && doorVisual.sprite != closedFrame && sevenDoorFrame < 4,
            "the locked door advances through its closed loop");
        PlaceSevenPlayer(door.x + besideFrame, door.y);
        SevenWait(11);
        Assert(AtSevenUndergroundDoor() && sevenDoorPromptPower == 1 && SevenUndergroundDoorPrompt() == ("解鎖地下門", "F"),
            "the unlock prompt appears beside the right jamb after getting the key");
        PlaceSevenPlayer(door.x - besideFrame, door.y);
        SevenWait(11);
        Assert(!sevenDoorOpen && sevenDoorPromptPower == 1 && SevenTutorialPrompt().key == null,
            "the locked door's prompt is also visible beside the left jamb");
        SevenInput(interact: true, enterDoor: true);
        Assert(sevenDoorOpen && SevenUndergroundDoorOpening && !SevenUndergroundDoorReady &&
            sevenDoorFrame == 4 && sevenDoorPromptPower == 1 && sevenCutTime == 0,
            "F unlocks and starts the first opening frame without accepting simultaneous W");
        SevenInput(enterDoor: true);
        Assert(SevenUndergroundDoorOpening && sevenCutTime == 0, "W is ignored during the opening one-shot");
        var openingFrame = doorVisual.sprite;
        paused = true;
        SevenWait(25);
        paused = false;
        Assert(doorVisual.sprite == openingFrame, "pausing holds the opening animation and its entry gate");
        PlaceSevenPlayer(door.x - beyondReach, door.y);
        SevenInput();
        Assert(sevenDoorPromptPower > 0 && sevenDoorPromptPower < 1,
            "walking away starts closing the door prompt");
        SevenWait(10);
        Assert(sevenDoorPromptPower == 0, "leaving powers off the door prompt completely");

        PlaceSevenPlayer(door.x + besideFrame, door.y);
        SevenWait(11);
        Assert(SevenUndergroundDoorOpening && sevenDoorFrame > 4 && sevenDoorFrame < 16,
            "the opening advances through its interaction frames");
        SevenWait(26);
        Assert(SevenUndergroundDoorOpening, "the door is still opening before the last animation tick");
        SevenInput(enterDoor: true);
        Assert(SevenUndergroundDoorReady && sevenDoorFrame >= 16 && sevenCutTime == 0,
            "W on the last opening tick is ignored as the door switches to its open loop");
        var openFrame = doorVisual.sprite;
        SevenWait(10);
        Assert(doorVisual.sprite != openFrame && sevenDoorFrame >= 16, "the unlocked door keeps looping its open frames");

        LoadSevenSnapshot(MakeSevenSnapshot(SevenCheckpoint.TutorialLanding, sevenGel), false);
        Assert(sevenStage == 2 && SevenUndergroundDoorReady && sevenDoorFrame == 16,
            "loading an unlocked door goes directly to the open loop");
        PlaceSevenPlayer(door.x + beyondReach, door.y);
        SevenInput(enterDoor: true);
        Assert(sevenCutTime == 0 && sevenDoorPromptPower == 0, "W stays inactive beyond the outside edge");
        PlaceSevenPlayer(door.x + besideFrame, door.y);
        SevenWait(11);
        SevenInput(enterDoor: true);
        SevenInput();
        Assert(sevenCutTime > 0 && sevenDestination == 6 && sevenDoorPromptPower > 0 && sevenDoorPromptPower < 1,
            "entering the underground starts the door prompt's power-off animation");
        SevenWait(10);
        Assert(sevenDoorPromptPower == 0, "the door prompt is off before the room swap");
        BeginSeven(false);
    }

    IEnumerator VerifySeven()
    {
        while (!PrepareSevenUnderground()) yield return null;
        VerifySevenTitle();
        VerifySevenMainEntrance();
        VerifySevenInterface();
        VerifySevenSavePointAnimation();
        VerifySevenKeyAndDoorPrompts();
        VerifySevenCoins();
        VerifySevenHealthDisplays();
        VerifySevenActionCancels();
        VerifySevenSlashCombo();
        VerifySevenSlashColors();
        VerifySevenInterruptedSlash();
        VerifySevenAirCombo();
        VerifySevenCamera();
        VerifySevenSpikes();
        BeginSeven(false);
        Assert(SevenTutorialPrompt().key == "A" && SevenTutorialPrompt().second == "D", "room 1 shows A and D at the entrance");
        SevenWalk(-1.45f);
        Assert(sevenStage == 1 && sevenCutTime == 0, "the left entrance never sends the player back");
        SevenInput(1, jump: true, held: true);
        Assert(!grounded && vy > 0, "Space can jump in the first room");
        SevenWait(65);
        SevenInput(parry: true);
        Assert(sevenParry >= 0, "K can guard in the first room");
        SevenWait(30);
        SevenInput(attack: true);
        Assert(atk >= 0, "J can attack in the first room");
        SevenWait(35);
        SevenInput(dodge: true);
        Assert(roll >= 0 && !sevenSlide, "Shift can dodge in the first room");
        SevenWait(35);
        SevenInput(crouch: true, dodge: true);
        Assert(roll >= 0 && sevenSlide, "S+Shift can slide in the first room");
        BeginSeven(false);
        SevenWalk(3);
        SevenWalk(1);
        for (int i = 0; i < 90; i++) SevenInput(1);
        Assert(x < 6.4f && !sevenLow, "room 1 standing cannot enter the low tunnel");
        Assert(SevenTutorialPrompt().key == "S", "room 1 shows S near the low tunnel");
        Assert(SevenCurrent.tunnels[0].yMax > cam.transform.position.y + cam.orthographicSize,
            "room 1 low passage column extends above the entire camera");
        SevenInput(1, jump: true, held: true);
        for (int i = 0; i < 55; i++) SevenInput(1, held: true);
        Assert(x < 6.4f && grounded, "jump cannot bypass the hanging column");
        SevenWalk(8, true);
        SevenWait(6);
        Assert(sevenLow && PlayerBody().height < 1, "room 1 release S inside tunnel keeps the low stance");
        SevenInput(crouch: true, attack: true);
        VisualSeven();
        Assert(sevenLow && atk >= 0 && animState == "Attack1" && PlayerAttack().yMax < SevenCurrent.tunnels[0].yMin,
            "J plays the low slash under the tunnel ceiling while S is held");
        SevenWalk(12.5f, true);
        SevenPortal(2, "room 1 to room 2");
        yield return null;

        Assert(spikes != null && spikes.transform.IsChildOf(SevenCurrent.root.transform),
            "room 2 contains the timed spike trap");
        SevenWalk(4);
        SevenInput(interact: true, enterDoor: true);
        Assert(!sevenDoorOpen && sevenCutTime == 0, "the room 2 door stays locked without the key, including on input");
        SevenWalk(9.5f);
        Assert(SevenTutorialPrompt().key == "Space", "room 2 shows Space at the jumping area");
        SevenInput(1, jump: true, held: true);
        for (int i = 0; i < 55; i++) SevenInput(1, held: true);
        Assert(x > 13 && y >= -.01f, "room 2 jump crosses the gap safely");
        Assert(coins.Exists(coin => coin.stage == 2 && coin.spot.x > 10f && coin.spot.x < 13f && coin.taken),
            "the gap's bonus coin can be picked up during the practice jump");
        SevenWalk(18.2f);
        Assert(SevenTutorialPrompt().key == "Shift", "room 2 shows Shift at the dash marks");
        int beforeSpikes = hp;
        spikeTime = spikes.safeSeconds + spikes.warningSeconds + .02f;
        SevenInput(1, dodge: true);
        SevenWait(34);
        Assert(x > 22.5f && roll < 0 && hp == beforeSpikes, "room 2 Shift short dash crosses active spikes");
        SevenWalk(25);
        var slidePrompt = SevenTutorialPrompt();
        Assert(slidePrompt.key == "S" && slidePrompt.second == "Shift" && slidePrompt.chord,
            "room 2 shows the compound slide input before the pipe");
        SevenInput(1, crouch: true, dodge: true);
        Assert(sevenSlide && sevenLow, "room 2 S+Shift ground slide");
        SevenWait(35);
        Assert(x > 28.8f && !sevenLow, "slide clears the tunnel with the same dodge distance");
        SevenPortal(3, "room 2 to room 3");
        yield return null;

        var melee = SevenCurrent.enemies[0];
        var enemy = melee.foe;
        Assert(melee.health.Opacity == 0, "the first melee enemy begins with a hidden bar");
        for (int i = 0; i < 280 && enemy.state == 0; i++) SevenInput(1);
        Assert(enemy.state == 1, "room 3 wakes the first melee enemy");
        int before = hp;
        Assert(SevenTutorialPrompt().key != "K", "room 3 does not display K at the start of the windup");
        SevenInput(parry: true);
        Assert(enemy.state == 1 && hp == before, "early K does not interrupt the melee windup");
        for (int i = 0; i < 70 && enemy.state == 1 && enemy.t < tuning.enemyWindup - .19f; i++) SevenInput();
        Assert(SevenTutorialPrompt().key == "K", "room 3 shows K while the melee attack is in range");
        SevenInput(parry: true);
        Assert(enemy.state == 3 && hp == before && sevenParry >= .25f && SevenTutorialPrompt().key != "K",
            "room 3 K during the melee cue parries immediately and clears the cue");
        int meleeHP = enemy.hp;
        while (sevenParry >= 0) SevenInput();
        Assert(SevenTutorialPrompt().key != "J" && !message.Contains("按 J"),
            "room 3 recovery and tutorial feedback do not request the attack key");
        SevenInput(crouch: true, attack: true);
        for (int i = 0; i < 14 && enemy.hp == meleeHP; i++) SevenInput(crouch: true);
        Assert(sevenLow && enemy.hp < meleeHP, "crouched J lands a recovery counterattack on the melee enemy");
        Assert(melee.health.Opacity == 1 && melee.health.Trail == meleeHP, "a real melee hit reveals its bar and preserves the pre-hit total in yellow");
        float contactX = x, contactAttack = atk, contactEnemyTime = enemy.t;
        for (int i = 0; i < 5; i++) SevenInput(-1, crouch: true);
        Assert(x == contactX && atk == contactAttack && enemy.t == contactEnemyTime,
            "enemy hit freezes both fighters for 0.10 seconds");
        SevenInput(-1, crouch: true);
        Assert(x < contactX, "movement returns on the next simulation step after hit stop");
        SevenGroundFight(enemy);
        SevenPortal(4, "room 3 to room 4");
        yield return null;

        var shooter = SevenCurrent.enemies[0];
        SevenWalk(5);
        SevenWait(85);
        Assert(hp == before && shooter.shooting, "room 4 distant enemy uses projectiles and cover protects player");
        SevenWalk(13.5f);
        before = hp;
        bool showedShift = false, showedParry = false;
        for (int i = 0; i < 175 && hp == before; i++)
        {
            string key = SevenTutorialPrompt().key;
            showedShift |= key == "Shift";
            showedParry |= key == "K";
            bool incoming = sevenShots.Exists(shot => Mathf.Abs(shot.x - x) < 1.15f);
            SevenInput(parry: incoming && sevenParry < 0);
        }
        Assert(showedShift && !showedParry, "room 4 shows Shift for the approaching projectile and never K");
        Assert(hp < before && sevenParry >= 0 && sevenHitStop == SevenHitStopDuration,
            "K fails to parry an incoming projectile and the hit triggers the freeze");
        int projectileHP = hp;
        bool dodgedProjectile = false;
        for (int i = 0; i < 240 && !dodgedProjectile && hp == projectileHP; i++)
        {
            bool incoming = sevenShots.Exists(shot => Mathf.Abs(shot.x - x) < 2.05f);
            bool hadShot = sevenShots.Count > 0;
            SevenInput(dodge: incoming);
            dodgedProjectile = hadShot && sevenShots.Count == 0 && DodgeInvulnerable();
        }
        Assert(dodgedProjectile && hp == projectileHP, "Shift avoids damage from an incoming projectile");
        for (int i = 0; i < 240 && (shooter.shooting || shooter.foe.state != 1) && hp > 0; i++)
            SevenInput(Mathf.Abs(shooter.foe.x - x) > 1.45f ? Mathf.Sign(shooter.foe.x - x) : 0);
        Assert(shooter.foe.state == 1 && !shooter.shooting && hp > 0, "room 4 same enemy switches to melee in close range");
        int meleeBefore = hp;
        for (int i = 0; i < 70 && shooter.foe.state == 1 && shooter.foe.t < tuning.enemyWindup - .19f; i++) SevenInput();
        Assert(SevenTutorialPrompt().key == "K", "room 4 shows K once the ranged enemy winds up a melee attack");
        SevenInput(parry: true);
        Assert(shooter.foe.state == 3 && hp == meleeBefore, "room 4 K during the melee cue parries immediately");
        while (sevenParry >= 0) SevenInput();
        Assert(SevenTutorialPrompt().key != "J" && !message.Contains("按 J"),
            "room 4 recovery and tutorial feedback do not request the attack key");
        SevenGroundFight(shooter.foe);
        SevenPortal(5, "room 4 to room 5");
        yield return null;

        SevenWalk(-1.45f);
        Assert(sevenCutTime == 0, "the key room left portal stays closed before pickup");
        SevenInput(parry: true);
        Assert(sevenParry >= 0, "K remains available in the key room");
        SevenWait(30);
        SevenInput(attack: true);
        Assert(atk >= 0, "J remains available in the key room");

        SevenWalk(SevenCurrent.lastX);
        Assert(sevenCutTime == 0 && !SevenCurrent.hasExit, "the key room has no shortcut portal at its far end");
        SevenWalk(SevenCurrent.key.position.x);
        Assert(sevenKeyPromptPower > 0 && CanPickUpSevenKey(), "room 5 shows the key prompt within pickup range");
        SevenInput(interact: true);
        Assert(sevenHasKey && sevenBacktracking && sevenStage == 5 && sevenCutTime == 0 && !CanPickUpSevenKey(),
            "room 5 F picks up the key and opens the walking route without moving the player");
        SevenWalk(SevenCurrent.lastX);
        Assert(sevenStage == 5 && sevenCutTime == 0, "there is no teleport at the far end after taking the key");
        Assert(SaveSevenManually(3), "the key return can be saved in a manual slot");
        var returnSave = ReadSevenSlot(3, out _);
        Assert(returnSave.keyReturn, "manual save records the unfinished walking return");
        LoadSevenSnapshot(returnSave, false);
        Assert(sevenStage == 5 && sevenBacktracking && sevenHasKey && !sevenDoorOpen,
            "loading a key-return save resumes on the walking route");

        for (int target = 4; target >= 2; target--)
        {
            int origin = sevenStage;
            Assert(SevenLeftPortalOpen && SevenCurrent.root.activeInHierarchy &&
                !sevenRooms[target - 1].root.activeSelf, "return uses an active portal between separate rooms");
            for (int i = 0; i < 500 && sevenCutTime == 0; i++) SevenInput(-1);
            Assert(sevenStage == origin && sevenCutTime > 0 && sevenDestination == target,
                $"walking into room {origin}'s left portal immediately starts the cutscene to room {target}");
            SevenWait(24);
            Assert(sevenStage == target && sevenCutSwapped && sevenCutTime > 0 && x < SevenCurrent.portalX &&
                x > SevenCurrent.portalX - 2 && face == -1 && SevenClear() && !sevenRooms[origin - 1].root.activeSelf,
                $"return cutscene arrives just inside room {target}'s right portal without resetting its defeated enemies");
            SevenWait(45);
            Assert(sevenStage == target && sevenCutTime == 0, "arrival does not immediately retrigger the portal");
        }

        SevenPortal(3, "the return route also allows turning around through the right portal");
        Assert(sevenBacktracking && SevenClear(), "turning back to a cleared room keeps return progress");
        for (int i = 0; i < 70 && sevenCutTime == 0; i++) SevenInput(-1);
        SevenWait(65);
        Assert(sevenStage == 2 && sevenBacktracking && sevenHasKey, "walking back through the portal returns to room 2 again");
        Assert(Mathf.Abs(SpikeRect().center.x - spikes.transform.position.x) < .01f, "the spike hitbox remains aligned on return");
        SevenWalk(29.4f);
        Assert(SevenTutorialPrompt().key == "S", "the return shows S on the right side of the low tunnel");
        SevenInput(-1, crouch: true, dodge: true);
        SevenWait(35);
        Assert(x < 25.4f && !sevenLow, "return slides left through the same low tunnel");
        SevenWalk(22.1f);
        int returnHP = hp;
        spikeTime = spikes.safeSeconds + spikes.warningSeconds + .02f;
        SevenInput(-1, dodge: true);
        SevenWait(35);
        Assert(x < SpikeRect().xMin && hp == returnHP, "return dodge crosses the same active spikes leftward");
        SevenWalk(13.55f);
        Assert(SevenTutorialPrompt().key == "Space", "the return shows Space from the other side of the gap");
        SevenInput(-1, jump: true, held: true);
        for (int i = 0; i < 52; i++) SevenInput(-1, held: true);
        Assert(x < 9.95f && x > 5.3f && y >= 0 && sevenCutTime == 0,
            "return jumps back across the gap without a teleport");
        SevenWalk(SevenCurrent.doorPosition.x);
        SevenWait(16);
        Assert(!sevenDoorOpen && sevenCutTime == 0 && sevenDoorPromptPower == 1,
            "touching the door with the key offers interaction without unlocking");
        SevenInput(enterDoor: true);
        Assert(!sevenDoorOpen && sevenCutTime == 0, "W cannot enter the locked door");
        SevenInput(interact: true, enterDoor: true);
        Assert(SevenUndergroundDoorOpening && sevenCutTime == 0 && sevenDoorPromptPower == 1,
            "interacting unlocks the door and starts opening");
        SevenInput(enterDoor: true);
        Assert(sevenCutTime == 0, "W cannot enter before the opening animation finishes");
        SevenWait(51);
        Assert(SevenUndergroundDoorReady && sevenCutTime == 0, "remaining inside the open doorway does not trigger travel");
        SevenInput(enterDoor: true);
        Assert(sevenCutTime > 0 && sevenDestination == 6, "W enters the unlocked underground door");
        SevenWait(65);
        Assert(sevenStage == 6 && sevenCutTime == 0, "room 2 underground portal enters room 6");
        Assert(sevenCheckpoint.checkpoint == SevenCheckpoint.Underground && sevenGel == 2,
            "the underground safe arrival saves and supplies one gel");
        Assert(SevenCurrent.enemies.Count == 2 && !SevenCurrent.enemies[0].ranged && SevenCurrent.enemies[1].ranged,
            "room 6 spawns one melee and one ranged enemy");
        yield return null;

        SevenWalk(lift.transform.position.x);
        for (int i = 0; i < 430 && y < lift.top - .02f; i++) SevenInput();
        Assert(Mathf.Abs(y - lift.top) < .04f, $"room 6 rides authored lift up 4.4m at x={x:F2}, y={y:F2}");
        SevenInput(1, jump: true, held: true);
        for (int i = 0; i < 48; i++) SevenInput(1, held: true);
        Assert(liftCrossed && x > sevenLiftExitX, "room 6 jumps from lift past the anti-bypass wall");

        SevenGroundFight(SevenCurrent.enemies[0].foe);
        SevenElevatedFight(SevenCurrent.enemies[1].foe);
        var ledgeCoin = coins.Find(coin => coin.stage == 6 && coin.spot.y > lift.top);
        if (!ledgeCoin.taken)
        {
            SevenWalk(ledgeCoin.spot.x - 4.5f);
            SevenWait(40);
            SevenInput(1, jump: true, held: true);
            for (int i = 0; i < 54 && !ledgeCoin.taken; i++)
                SevenInput(x < ledgeCoin.spot.x ? 1 : 0, held: true);
        }
        Assert(ledgeCoin.taken, "the elevated underground coin can be collected with a normal jump");
        SevenWalk(SevenCurrent.portalX);
        Assert(sevenCutTime == 0, "Boss portal requires the save point");
        SevenWalk(sevenSaveX);
        SevenInput(interact: true);
        Assert(sevenSaved && SevenSaveState == 1 && hp == tuning.playerHP && SevenCurrent.portalX > sevenSaveX,
            "room 6 stores the checkpoint immediately before the Boss portal");
        SevenPortal(7, "room 6 to Boss arena");
        yield return null;

        enemy = SevenCurrent.enemies[0].foe;
        Assert(enemy.hp == enemy.maxHP && enemy.maxHP == tuning.bossHP * 3, "the seven-stage Boss enters with triple its original HP");
        int activeMoves = 0;
        for (int i = 0; i < 3000 && hp > 0; i++)
        {
            SevenInput();
            if (enemy.state == 2) activeMoves |= 1 << enemy.bossMove;
        }
        Assert(hp == 0 && activeMoves == 7 && sevenHitStop == SevenHitStopDuration,
            "Boss cycles all three attacks and lethal hits still trigger hit stop");
        SevenWait(5);
        Assert(sevenHitStop == 0, "lethal hit stop still expires before retry");
        RetrySeven();
        Assert(sevenStage == 6 && Mathf.Abs(x - sevenSaveX) < .01f && SevenClear() && hp == tuning.playerHP && sevenGel == 2,
            "Boss defeat retries from checkpoint with cleared room 6");
        BeginSeven(true);
        Assert(sevenStage == 6 && Mathf.Abs(x - sevenSaveX) < .01f && sevenDoorOpen,
            "Continue restores the persisted Boss-door checkpoint");
        SevenPortal(7, "retry re-enters Boss arena through the same portal");
        yield return null;

        var boss = SevenCurrent.enemies[0];
        enemy = boss.foe;
        bool bossTrailObserved = false;
        for (int i = 0; i < 6200 && hp > 0 && enemy.hp > 0; i++)
        {
            if (hp <= tuning.playerHP - 35 && sevenGel > 0 && sevenHitStop == 0) UseSevenGel();
            float delta = enemy.x - x;
            float dir = Mathf.Sign(delta);
            float distance = Mathf.Abs(delta);
            bool close = distance < 1.75f;
            bool same = Mathf.Abs(y - enemy.y) < 1.1f;
            bool wave = enemy.bossMove == 1 && enemy.state == 1 && enemy.t >= tuning.bossWaveWindup - .28f;
            bool charge = enemy.bossMove == 0 && enemy.state == 2 && same && distance < 2.48f &&
                (x - enemy.x) * enemy.face >= -.6f;
            bool fightOnHigherTier = enemy.y > y + .7f && distance < 2.7f;
            float move = close && face == dir ? 0 : dir;
            bool slam = enemy.bossMove == 2 && (enemy.state == 1 || enemy.state == 2);
            if (slam)
            {
                float away = enemy.targetX < 121 ? 1 : enemy.targetX > 154 ? -1 : x >= enemy.targetX ? 1 : -1;
                move = Mathf.Abs(x - enemy.targetX) < 2.35f ? away : 0;
            }
            int beforeBossHit = enemy.hp;
            SevenInput(move, jump: grounded && (wave || fightOnHigherTier && !slam), held: true, dodge: charge,
                attack: close && same && enemy.state == 3);
            if (enemy.hp < beforeBossHit)
                bossTrailObserved |= boss.health.Trail >= beforeBossHit;
            boss.health.Tick(SevenStep, enemy.maxHP);
        }
        Assert(bossTrailObserved, "actual Boss damage leaves the previous health in the yellow trail");
        Assert(enemy.hp == 0 && hp > 0 && SevenExitOpen(), $"defeat Boss and open portal, hp={hp}, boss={enemy.hp}, x={x:F2}, y={y:F2}");
        var arenaCoin = coins.Find(coin => coin.stage == 7);
        if (!arenaCoin.taken)
        {
            SevenWalk(arenaCoin.spot.x);
            SevenInput(jump: true, held: true);
            for (int i = 0; i < 45 && !arenaCoin.taken; i++) SevenInput(held: true);
            SevenWait(35);
        }
        // Drop through the far end of the upper platforms before approaching the ground-level exit.
        if (y > -17.6f)
        {
            for (int i = 0; i < 430 && y > -17.6f; i++) SevenInput(-1);
            SevenWait(30);
        }
        SevenPortal(2, "room 7 returns to room 2");
        Assert(sevenComplete && SevenSaveState == 2 && Mathf.Abs(x - SevenHubSpawn) < .01f && sevenDoorOpen,
            "Boss victory returns beside the same underground door with completion state");
        Assert(sevenScreen == SevenScreen.Results && sevenEvidence == (SevenArchive | SevenFootage | SevenSample),
            "final return opens the result screen with all unlocked evidence");
        Assert(coinsTaken == SevenCoinTotal && CoinStateConsistent() &&
            ReadSevenSlot(SevenAutomaticSlot, out _).coinMask == (1 << SevenCoinTotal) - 1,
            "all 17 coins can be collected with normal controls and written to the completion save");
        OpenSevenEvidence(SevenScreen.Results);
        BackSevenScreen();
        Assert(sevenScreen == SevenScreen.Results, "evidence opened from results returns to results");
        Debug.Log($"SEVEN_VERIFY_OK checks={passedChecks} failed={failedChecks}");
        Application.Quit(failedChecks == 0 ? 0 : 2);
    }
}
