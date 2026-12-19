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

    void BeginSevenWithControlsForVerification()
    {
        BeginSeven(false);
        int introTicks = Mathf.CeilToInt(SevenOutskirtsIntroDuration / SevenStep) + 1;
        SevenWait(introTicks);
    }

    void SevenWalk(float target, bool crouch = false)
    {
        for (int i = 0; i < 500 && Mathf.Abs(x - target) > .105f && hp > 0; i++)
            SevenInput(Mathf.Sign(target - x), crouch, interact: sevenBriefing == SevenBriefing.Combat);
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

    void VerifySevenActionCancels()
    {
        BeginSevenWithControlsForVerification();
        SevenInput(dodge: true);
        SevenWait(5);
        Assert(DodgeInvulnerable(), "dodge has reached its normal invulnerability window");
        float beforeCancel = x;
        SevenInput(attack: true);
        VisualSeven();
        Assert(atk >= 0 && animState == "Attack1" && !DodgeInvulnerable() && x == beforeCancel,
            "J starts its animation immediately and ends the cancelled dash displacement");
        SevenInput(dodge: true);
        Assert(atk >= 0 && !DodgeInvulnerable(), "cancelled dash still shares its original cooldown");
        SevenWait(8);
        Assert(x == beforeCancel, "a cancelled dash stays stopped without further input");

        BeginSevenWithControlsForVerification();
        SevenInput(dodge: true);
        while (roll >= 0 && roll < tuning.dodgeDuration - .06f) SevenInput();
        float lateStart = x;
        SevenInput(attack: true);
        SevenWait(3);
        float lateEnd = x;
        SevenWait(4);
        Assert(atk >= 0 && x == lateEnd && lateEnd - lateStart < tuning.dodgeSpeed * .06f,
            "a late cancel never extends the original dash");

        BeginSevenWithControlsForVerification();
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

        BeginSevenWithControlsForVerification();
        SevenInput(crouch: true, attack: true);
        SevenInput(crouch: true, dodge: true);
        Assert(atk < 0 && sevenSlide, "S+Shift interrupts a crouched slash");
        SevenInput(crouch: true, attack: true);
        Assert(sevenLow && atk >= 0 && !sevenSlide, "J can cancel a slide into a low slash");
        SevenInput(jump: true, held: true);
        Assert(!grounded && vy > 0 && atk < 0, "Space interrupts the slash on the ground");

        BeginSevenWithControlsForVerification();
        SevenInput(jump: true, held: true);
        SevenInput(crouch: true, held: true, dodge: true);
        Assert(roll >= 0 && !sevenSlide && vy > 0, "S+Shift cancels airborne jump presentation into an air dash");
        SevenInput(jump: true, held: true);
        Assert(!grounded && vy < jumpSpeed - SevenStep * gravity, "cancelling cannot create an extra jump");
    }

    void VerifySevenEnemyHitFeedback()
    {
        BeginSevenWithControlsForVerification();
        OpenSevenRoom(3);
        PlaceSevenPlayer(5, 0);
        var foe = SevenCurrent.enemies[0].foe;
        foe.x = 12;
        foe.state = 4;
        combo = 1;
        atk = SevenCurrentSlash.HitStart;
        TickSevenCombat(0);
        Assert(foe.hp == foe.maxHP && sevenEnemyHitEffects.Count == 0, "a missed swing does not spawn an enemy hit effect");

        foe.x = 7.2f;
        bool overlaps = SevenSlashOverlaps(foe, ActiveSevenSlashBoxes(), out Vector2 contact);
        TickSevenCombat(0);
        TickSevenCombat(0);
        Assert(overlaps && foe.hp == foe.maxHP - tuning.attackDamage && sevenEnemyHitEffects.Count == 1,
            "one damaging swing creates exactly one enemy hit effect");
        var hit = sevenEnemyHitEffects[0].renderer;
        Assert(hit.sprite == sevenEnemyHitSprites[0] && hit.sprite.texture.filterMode == FilterMode.Point &&
            EnemyBody(foe).Contains(contact) && Mathf.Abs(hit.transform.position.x - contact.x) < .001f &&
            Mathf.Abs(hit.transform.position.y + 31f / hit.sprite.pixelsPerUnit - contact.y) < .001f,
            "the first blue-white spark is centered on the actual enemy contact point");
        SevenWait(2);
        Assert(hit.sprite != sevenEnemyHitSprites[0] && sevenHitStop > 0, "the hit spark plays through ordinary hit stop");
        SetSevenScreen(SevenScreen.Pause);
        Sprite pausedFrame = hit.sprite;
        SevenWait(8);
        Assert(hit.sprite == pausedFrame, "pausing holds the enemy hit animation");
        BackSevenScreen();

        OpenSevenRoom(3);
        Assert(sevenEnemyHitEffects.Count == 0 && !hit.gameObject.activeSelf, "changing rooms clears active enemy hit effects");
        PlaceSevenPlayer(5, 0);
        foe.x = 2.8f;
        foe.hp = 1;
        foe.state = 3;
        face = -1;
        combo = 1;
        atk = SevenCurrentSlash.HitStart;
        swingHits.Clear();
        TickSevenCombat(0);
        Assert(foe.hp == 0 && sevenEnemyHitEffects.Count == 1 &&
            sevenEnemyHitEffects[0].renderer.sprite == sevenStrongHitSprites[0] && sevenEnemyHitEffects[0].renderer.flipX,
            "a mirrored killing counter plays the strong hit effect");
        SevenWait(40);
        Assert(sevenEnemyHitEffects.Count == 0, "the impact animation plays once and removes itself");

        // Killing the last guard persists the cleared room until a fresh run.
        BeginSevenWithControlsForVerification();

        OpenSevenRoom(3);
        PlaceSevenPlayer(5, 0);
        foe.x = 12;
        foe.state = 4;
        SevenInput(attack: true);
        while (!SevenSlashHasHitbox) SevenInput();
        var slash = sevenTrackingSlash;
        SevenInput(-1, dodge: true);
        foe.x = x + 2.15f;
        SevenInput();
        Assert(slash.continuingHits.Contains(foe) && sevenEnemyHitEffects.Count == 1,
            "a continuing slash uses the same impact feedback");
        BeginSevenWithControlsForVerification();
    }

    void VerifySevenSlashCombo()
    {
        BeginSevenWithControlsForVerification();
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

        BeginSevenWithControlsForVerification();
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
        BeginSevenWithControlsForVerification();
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
            float tipX = foe.x, tipY = foe.y;
            foreach (int facing in new[] { -1, 1 })
            {
                face = facing;
                foe.x = x - facing * .12f;
                foe.y = y;
                Assert(SevenSlashOverlaps(foe, ActiveSevenSlashBoxes(), out Vector2 inside) &&
                    EnemyBody(foe).Contains(inside), $"attack {strike} connects inside an overlapping enemy facing {facing}");
                foe.x = x - facing * 1.5f;
                Assert(!SevenSlashOverlaps(foe, ActiveSevenSlashBoxes(), out _),
                    $"attack {strike} misses a separate enemy behind the player facing {facing}");
            }
            foe.x = tipX;
            foe.y = tipY;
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
        Assert(!SevenSlashOverlaps(cleaveFoe, ActiveSevenSlashBoxes(), out _),
            "the overhead cleave does not hit the floor before the blade descends");
        atk = SevenCurrentSlash.FrameStart(11);
        RectInt[] impactBoxes = ActiveSevenSlashBoxes();
        Assert(!PlayerOverlaps(cleaveFoe) && SevenSlashOverlaps(cleaveFoe, impactBoxes, out _),
            "the enlarged impact hits beyond the original sword rectangle");
        face = -1;
        Assert(!SevenSlashOverlaps(cleaveFoe, impactBoxes, out _), "the enlarged cleave mirrors away from the right target");
        cleaveFoe.x = x - 3.6f;
        Assert(SevenSlashOverlaps(cleaveFoe, impactBoxes, out _), "the enlarged cleave hits on its mirrored side");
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
            Assert(!PlayerOverlaps(cleaveFoe) && SevenSlashOverlaps(cleaveFoe, hitBoxes, out _),
                $"attack {strike} hits with the tip of its visible effect beyond the old rectangle");
            cleaveFoe.y = y + (strike == 1 ? 3.5f : 1.8f);
            Assert(!SevenSlashOverlaps(cleaveFoe, hitBoxes, out _), $"attack {strike} misses clear space above the tip");
            cleaveFoe.y = y;
            face = -1;
            cleaveFoe.x = x - 2.6f;
            Assert(SevenSlashOverlaps(cleaveFoe, hitBoxes, out _), $"attack {strike} mirrors the visible effect to the left");
        }
        BeginSevenWithControlsForVerification();
    }

    void VerifySevenSlashColors()
    {
        BeginSevenWithControlsForVerification();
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
                int expectedColors = i == 0 ? 4 : 3;
                Assert(observed.Count == expectedColors,
                    $"attack {i + 1} samples {expectedColors} distinct colors, observed {observed.Count}");
                Assert(alignmentMatches, $"attack {i + 1} colors share the same frame layout and hit geometry");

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
        BeginSevenWithControlsForVerification();
    }

    void VerifySevenInterruptedSlash()
    {
        BeginSevenWithControlsForVerification();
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
        // Travel begins with the blue frames, after the dash startup.
        Assert(roll >= 0 && atk < 0 && slash.IsContinuingActive && x == start,
            "the released blade stays active during dash startup");
        int startupSteps = Mathf.FloorToInt(tuning.dodgeDuration * SevenDodgeBlueStart / (SevenStep * SevenDodgePlaybackSpeed));
        SevenWait(startupSteps);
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

        BeginSevenWithControlsForVerification();
        SevenInput(attack: true);
        while (!SevenSlashHasHitbox) SevenInput();
        slash = sevenTrackingSlash;
        SevenInput(jump: true, held: true);
        PresentSeven();
        VisualSeven();
        Assert(animState == "Jump" && atk < 0 && slash.IsContinuingActive && y > 0 &&
            slash.placement.position.y == y && slash.renderer.transform.position.y == y,
            "the jump animation plays and the released blade follows the jump height");
        BeginSevenWithControlsForVerification();
    }

    void VerifySevenAirCombo()
    {
        BeginSevenWithControlsForVerification();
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
            BeginSevenWithControlsForVerification();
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
        BeginSevenWithControlsForVerification();
    }

    void VerifySevenSpikes()
    {
        BeginSevenWithControlsForVerification();
        OpenSevenRoom(3);
        sevenWhiteboxSeen |= SevenSpikesRead;
        Assert(SevenCurrent.traps.Count > 0, "stage 3 has a timed spike trap");
        var trap = SevenCurrent.traps[0];
        var module = trap.module;
        var position = module.transform.position;
        float px = position.x;
        float activeAt = module.safeSeconds + module.warningSeconds;
        PlaceSevenPlayer(px, position.y);
        SevenInput();
        Assert(SpikePhaseAt(module, trap.time) == 0 && hp == tuning.playerHP, "stage 3 spikes are harmless while flat");
        trap.time = module.safeSeconds + .02f;
        SevenInput();
        Assert(SpikePhaseAt(module, trap.time) == 1 && hp == tuning.playerHP, "stage 3 warning phase is harmless");
        trap.time = activeAt + .02f;
        PresentSeven();
        Vector3 before = cam.transform.position;
        SevenInput();
        PresentSeven();
        Assert(hp == tuning.playerHP - module.damage && sevenHitStop == SevenPlayerHitStopDuration &&
            cam.transform.position != before, "active spikes damage the player and trigger hit stop and shake");
        float phaseAtImpact = trap.time;
        SevenWait(6);
        Assert(trap.time == phaseAtImpact && sevenHitStop == 0, "ground hazards pause during the hit stop");
        inv = 0;
        SevenWait(9);
        PresentSeven();
        Assert(hp == tuning.playerHP - module.damage && Vector3.Distance(cam.transform.position, before) < .001f,
            "spikes hit once per extension and the camera settles");
        trap.time = activeAt + module.activeSeconds + .02f;
        SevenInput();
        Assert(SpikePhaseAt(module, trap.time) == 3 && hp == tuning.playerHP - module.damage, "spike retraction is harmless");

        OpenSevenRoom(3);
        hp = tuning.playerHP;
        PlaceSevenPlayer(SpikeBounds(module).xMin - tuning.playerHalfWidth - .65f, SevenCurrent.startY);
        trap.time = activeAt + .02f;
        SevenInput(1, jump: true, held: true);
        for (int i = 0; i < 50; i++) SevenInput(1, held: true);
        Assert(x > SpikeBounds(module).xMax && hp == tuning.playerHP, $"Space jumps safely across active spikes, x={x:F2}, y={y:F2}, hp={hp}");
    }

    void VerifySevenCamera()
    {
        // The artwork extends past the doors. Use its visible edges for framing checks.
        (float left, float right, float top) ArtworkEdges()
        {
            if (sevenStage == 1)
                return (SevenMapCatalog.OutskirtsLeft, SevenMapCatalog.OutskirtsRight, float.PositiveInfinity);
            var bounds = SevenCurrent.stageArt.Find("background").GetComponent<SpriteRenderer>().bounds;
            return (bounds.min.x, bounds.max.x, bounds.max.y);
        }

        cam.aspect = 16f / 9f;
        for (int room = 1; room <= 7; room++)
        {
            OpenSevenRoom(room);
            PresentSeven();
            var (left, right, top) = ArtworkEdges();
            float expectedZoom = Mathf.Min(room == 7 ? 7.4f : 7.085f, (right - left) / (2 * cam.aspect));
            float expectedHeight = Mathf.Min(room == 7 ? 3.9f : 2.25f, expectedZoom * .55f);
            expectedHeight = Mathf.Min(expectedHeight, top - expectedZoom - y);
            float height = cam.transform.position.y - y;
            Assert(Mathf.Abs(cam.orthographicSize - expectedZoom) < .001f && Mathf.Abs(height - expectedHeight) < .001f,
                $"stage {room} camera zoom {cam.orthographicSize:F3} and height {height:F3} match expected {expectedZoom:F3} and {expectedHeight:F3}");
        }

        BeginSevenWithControlsForVerification();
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

        foreach (float aspect in new[] { 4f / 3f, 16f / 9f, 32f / 9f })
        {
            cam.aspect = aspect;
            for (int stage = 1; stage <= 7; stage++)
            {
                OpenSevenRoom(stage);
                var (left, right, top) = ArtworkEdges();
                PlaceSevenPlayer(left, y);
                PresentSeven();
                Assert(SevenCameraShowsOnly(left, right, top), $"stage {stage} left view fits artwork at aspect {aspect:F3}");
                PlaceSevenPlayer(right, y);
                sevenCutSwapped = true;
                sevenCutTime = SevenCutArrival;
                sevenShakeRemaining = SevenShakeDuration;
                PresentSeven();
                Assert(SevenCameraShowsOnly(left, right, top), $"stage {stage} right view fits artwork during cut and shake at aspect {aspect:F3}");
                sevenCutSwapped = false;
                sevenCutTime = sevenShakeRemaining = 0;
            }
        }
        cam.aspect = 16f / 9f;
        OpenSevenRoom(7);
        PlaceSevenPlayer(136, -13.6f);
        // The upper tier is already at the artwork ceiling. Test free tracking lower down.
        float ceiling = ArtworkEdges().top - 7.4f;
        Assert(Mathf.Abs(sevenCameraCenter.y - ceiling) < .001f, "Boss upper tier is framed at the background ceiling");
        for (int i = 0; i < 20; i++) FollowSevenCamera(136, -13.2f, SevenStep);
        Assert(Mathf.Abs(sevenCameraCenter.y - ceiling) < .001f, "jumping above the upper tier cannot reveal empty space");

        float ground = SevenCurrent.startY;
        PlaceSevenPlayer(136, ground);
        float groundCenter = sevenCameraCenter.y;
        FollowSevenCamera(136, ground + .2f, SevenStep);
        Assert(sevenCameraCenter.y == groundCenter, "the Boss camera still absorbs small upward movement");
        FollowSevenCamera(136, ground + .4f, SevenStep);
        Assert(sevenCameraCenter.y > groundCenter, "the smaller upper dead zone follows a wider upward move");
        PlaceSevenPlayer(136, ground + .5f);
        float freeCenter = sevenCameraCenter.y;
        FollowSevenCamera(136, y - .08f, SevenStep);
        Assert(sevenCameraCenter.y < freeCenter, "the Boss camera starts following almost immediately on descent");
        PlaceSevenPlayer(136, -13.6f);
        for (int i = 0; i < 20; i++) FollowSevenCamera(136, ground, SevenStep);
        Assert(ceiling > groundCenter + 1 && Mathf.Abs(sevenCameraCenter.y - groundCenter) < .1f,
            "the Boss camera settles near its ground framing within 0.4 seconds of a drop");
        PresentSeven();
        float upperBossTop = cam.WorldToViewportPoint(new Vector3(136, -13.6f + 2.9f, -1.6f)).y;
        Assert(upperBossTop < 1 - 70f / NeonUiLayout.CanvasHeight,
            "the Boss on the upper tier remains below its opaque health bar after the player's drop");
        cam.ResetAspect();
    }

    bool SevenCameraShowsOnly(float left, float right, float top)
    {
        float viewportLeft = cam.ViewportToWorldPoint(Vector3.zero).x;
        float viewportRight = cam.ViewportToWorldPoint(Vector3.right).x;
        return viewportLeft >= left - .001f && viewportRight <= right + .001f &&
            cam.ViewportToWorldPoint(Vector3.up).y <= top + .001f;
    }

    void VerifySevenEncounterFraming()
    {
        BeginSevenWithControlsForVerification();
        foreach (float aspect in new[] { 4f / 3f, 16f / 9f, 21f / 9f })
        {
            cam.aspect = aspect;
            OpenSevenRoom(3);
            var shooter = SevenCurrent.enemies[0].foe;
            PlaceSevenPlayer(1, 0);
            shooter.x = 17;
            PresentSeven();
            Assert(SevenCameraContainsFighter(x, y, 2.5f), $"stage 3 keeps the player visible at aspect {aspect:F2}");
            // Stage 3 follows the player, so approach the shooter before checking the pair.
            for (int i = 0; i < 100; i++) FollowSevenCamera(11, y, SevenStep);
            x = 11;
            PresentSeven();
            Assert(SevenCameraContainsFighter(x, y, 2.5f) && SevenCameraContainsFighter(shooter.x, shooter.y, 2.8f),
                "the player and nearby shooter are both visible");

            OpenSevenRoom(7);
            var boss = SevenCurrent.enemies[0].foe;
            bossEngaged = true;
            BossBounds(out float left, out float right);
            var art = SevenCurrent.stageArt.Find("background").GetComponent<SpriteRenderer>().bounds;
            float maxZoom = Mathf.Min(art.extents.x / aspect, 482f / SevenMapCatalog.StageArtPixelsPerUnit(7));
            float maxWidth = 2 * maxZoom * aspect;
            foreach (int direction in new[] { 1, -1 })
            {
                // Check both tiers at a separation that fits, including the fighters' margins.
                float playerX = direction > 0 ? left : right;
                float playerY = direction > 0 ? -18 : -13.6f;
                boss.y = direction > 0 ? -13.6f : -18;
                PlaceSevenPlayer(playerX, playerY);
                boss.x = x + direction * Mathf.Min(right - left, maxWidth - 3.2f);
                PresentSeven();
                Assert(SevenCameraContainsFighter(x, y, 2.5f) && SevenCameraContainsFighter(boss.x, boss.y, 3.3f),
                    $"both fighters fit across tiers at aspect {aspect:F2}, direction {direction}");

                if (right - left <= maxWidth - 3.2f) continue; // Already tested wall to wall above.
                // At opposite walls a narrow viewport must stop zooming at the artwork boundary.
                boss.x = direction > 0 ? right : left;
                PresentSeven();
                Assert(SevenCameraShowsOnly(art.min.x, art.max.x, art.max.y) &&
                    Mathf.Abs(cam.orthographicSize - maxZoom) < .001f,
                    $"opposite walls use the full available view at aspect {aspect:F2}");
                if (!SevenCameraContainsFighter(x, y, 2.5f) || !SevenCameraContainsFighter(boss.x, boss.y, 3.3f))
                    Debug.LogWarning($"At opposite walls the fighters exceed the visible area at aspect {aspect:F2}");
            }
        }
        cam.ResetAspect();
        BeginSevenWithControlsForVerification();
    }

    void VerifySevenMultiEnemyCamera()
    {
        foreach (float aspect in new[] { 4f / 3f, 16f / 9f })
        {
            cam.aspect = aspect;
            OpenSevenRoom(2);
            var actors = SevenCurrent.enemies.FindAll(enemy => enemy.foe.hp > 0);
            Assert(actors.Count >= 2, "stage two supplies a multi-enemy encounter");
            var left = actors[0].foe;
            var right = actors[1].foe;
            foreach (var actor in actors) actor.foe.hp = 0;
            left.hp = right.hp = 1;
            left.x = 2;
            right.x = 24;
            PlaceSevenPlayer(10, SevenCurrent.startY);
            float largestPan = 0, largestZoom = 0;
            bool playerVisible = true;
            PresentSeven();
            for (int frame = 0; frame < 240; frame++)
            {
                // Approach from the left, cross the nearest-enemy tie repeatedly, then defeat each side.
                x = frame < 90 ? Mathf.Lerp(10, 12.99f, frame / 89f) :
                    frame < 160 && frame % 2 == 0 ? 13.01f : 12.99f;
                if (frame == 160) left.hp = 0;
                if (frame == 200) right.hp = 0;
                var before = cam.transform.position;
                float zoomBefore = cam.orthographicSize;
                FollowSevenCamera(x, y, SevenStep);
                PresentSeven();
                largestPan = Mathf.Max(largestPan, Vector2.Distance(before, cam.transform.position));
                largestZoom = Mathf.Max(largestZoom, Mathf.Abs(zoomBefore - cam.orthographicSize));
                if (frame == 159)
                    Assert(SevenCameraContainsFighter(left.x, left.y, 2.8f) &&
                        SevenCameraContainsFighter(right.x, right.y, 2.8f),
                        "both nearby mobs remain visible after group framing settles");
                playerVisible &= SevenCameraContainsFighter(x, y, 2.5f);
            }
            Debug.Log($"MOB_CAMERA aspect={aspect:F2} maxPan={largestPan:F3} maxZoom={largestZoom:F3}");
            Assert(largestPan < .3f && largestZoom < .22f && playerVisible,
                "opposite-side enemies, target ties and defeats keep camera motion continuous");
        }
        cam.ResetAspect();
    }

    bool SevenCameraContainsFighter(float px, float feet, float height)
    {
        Vector3 bottom = cam.WorldToViewportPoint(new Vector3(px, feet, -1.7f));
        Vector3 top = cam.WorldToViewportPoint(new Vector3(px, feet + height, -1.7f));
        return bottom.x > 0 && bottom.x < 1 && bottom.y > .03f && top.y < .94f;
    }

    void VerifySevenCoyoteJump()
    {
        BeginSevenWithControlsForVerification();
        // Use the high platform in the outskirts. The loading bay now has a continuous floor.
        float edge = SevenMapCatalog.OutskirtsX(6870);
        float top = SevenMapCatalog.OutskirtsY(1485);
        PlaceSevenPlayer(edge - .02f, top);
        for (int i = 0; i < 5 && grounded; i++) SevenInput(1);
        Assert(!grounded && vy < 0, "walking off the platform begins a fall");
        SevenWait(14);
        SevenInput(jump: true, held: true);
        Assert(!grounded && vy > 0 && coyote == 0, "a jump near the end of the 0.3-second grace period succeeds");
        float risingSpeed = vy;
        SevenInput(jump: true, held: true);
        Assert(vy < risingSpeed, "leaving the platform grants only one jump");

        PlaceSevenPlayer(edge - .02f, top);
        for (int i = 0; i < 5 && grounded; i++) SevenInput(1);
        SevenWait(16);
        SevenInput(jump: true, held: true);
        Assert(!grounded && vy < 0 && coyote == 0, "the player keeps falling after the grace period expires");
        BeginSevenWithControlsForVerification();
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
        var defeated = new SevenEnemy { foe = new Foe { hp = 0 }, health = health };
        defeated.health.Observe(0);
        Assert(defeated.health.Opacity > 0 && !SevenEnemyBarVisible(defeated),
            "death immediately hides the bar despite the damage trail");
        sevenEnemyBars.Clear();
        var first = PlaceSevenEnemyBar(new Rect(500, 100, 114, 12));
        var second = PlaceSevenEnemyBar(new Rect(540, 102, 114, 12));
        var third = PlaceSevenEnemyBar(first);
        Assert(second.yMax <= first.yMin - 4 && third.yMax <= second.yMin - 4,
            "overlapping enemies stack three separate bars");
        Assert(PlaceSevenEnemyBar(new Rect(700, 100, 114, 12)).y == first.y,
            "distant enemies keep their own bar height");
        sevenEnemyBars.Clear();
        var top = PlaceSevenEnemyBar(new Rect(500, 1, 114, 12));
        Assert(PlaceSevenEnemyBar(top).yMin >= top.yMax + 4, "top edge stacks downward");
        sevenEnemyBars.Clear();
        Assert(PlaceSevenEnemyBar(first) == first, "survivor returns to its anchor on the next frame");
        sevenEnemyBars.Clear();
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
        BeginSevenWithControlsForVerification();
        Assert(sevenBaseCoinCount == SevenCoinTotal && coinsTaken == 0 && coins.Exists(coin => coin.stage == 7 && coin.spot.bonus),
            "the seven-stage demo starts with its guide, bonus and map-authored coins");
        var first = coins[0];
        Assert(first.renderer.sprite.texture.name == "coin-spin" && PickupArt.Coin(0) != PickupArt.Coin(.1f) &&
            PickupArt.Coin(2) == PickupArt.Coin(0) && PickupArt.Potion(3) == PickupArt.Potion(0),
            "coins and potions loop through the populated frames of their sprite sheets");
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
        // Editor-placed coins are appended after the base coins, not in walking order.
        WorldCoin next = null;
        foreach (var coin in coins)
            if (coin.stage == sevenStage && coin.spot.x > first.spot.x && (next == null || coin.spot.x < next.spot.x))
                next = coin;
        Assert(next != null && next.mapKey != null, "the next pickup in the drain is a placed coin");
        SevenWalk(next.spot.x);
        Assert(next.taken && coinsTaken == 2 && coinBursts.Count == 1, "separate pickups each cause their own burst");
        RetrySeven();
        Assert(coinsTaken == 2 && CoinStateConsistent() && coinBursts.Count == 0, "retry keeps collected coins and clears stale bursts");
        LoadSevenSnapshot(snapshot, false);
        Assert(coinsTaken == 1 && first.taken && !next.taken && !coins[1].taken && CoinStateConsistent(),
            "loading a slot restores exactly its collected coins");
        var oldSave = JsonUtility.FromJson<SevenSnapshot>(
            $"{{\"version\":2,\"health\":{tuning.playerHP},\"gel\":1,\"checkpoint\":1,\"savedAt\":1}}");
        Assert(ValidSevenSnapshot(oldSave) && oldSave.coinMask == 0, "an older save defaults to no collected coins");
        BeginSevenWithControlsForVerification();
        Assert(coinsTaken == 0 && coinBursts.Count == 0 && CoinStateConsistent(), "new game restores every coin");
    }

    void VerifySevenBootWarnings()
    {
        sevenBootPage = 0;
        sevenBootAge = 0;
        StepSevenTitle(SevenBootBlack + 1, true);
        Assert(sevenBootPage == 0 && sevenTitleAge == 0, "input during the visible first warning leaves it playing");
        StepSevenTitle(SevenBootPageDuration - sevenBootAge, false);
        Assert(sevenBootPage == 1 && Mathf.Approximately(sevenBootAge, 0), "the first warning automatically returns to black");
        StepSevenTitle(SevenBootPageDuration - 1, true);
        Assert(sevenBootPage == 1 && sevenTitleAge == 0, "input during the second warning leaves it playing");
        StepSevenTitle(1, true);
        Assert(!SevenBootActive && sevenTitleAge == 0 && !SevenScreenGlitchActive,
            "the second warning finishes automatically without forwarding input to the title");
        var entrance = sevenTones[(int)SevenTone.BossEntrance];
        Assert(entrance != null && entrance.length > 5f && entrance.length < 6.1f, "the boss entrance voice is included with its silence trimmed");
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
        VerifySevenBootWarnings();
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
        if (menuLoop == null)
        {
            AudioClip music = sevenMenuMusic.clip;
            Assert(sevenMenuMusic.loop && music != null && music.name == "polargraph-loop" &&
                Mathf.Abs(music.samples - 480 * SevenMainMusicBeat * music.frequency) <= 1,
                "Polargraph loops on a complete 480-beat phrase at 170 BPM");
        }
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

    void VerifySevenCombatStatus()
    {
        var atlas = LoadNeonTexture("combat-status-glyphs");
        Assert(atlas != null && atlas.width == SevenStatusAlphabet.Length * 6 && atlas.height == 7 &&
            atlas.filterMode == FilterMode.Point && sevenTones[(int)SevenTone.StatusLock] != null,
            "the status glyph cells load at their authored size and the lock cue is available");
        string titles = SevenBossStatusText + SevenDeathStatusText;
        for (int i = 0; i < titles.Length; i++)
        {
            char c = titles[i];
            if (c == ' ') continue;
            Assert(SevenStatusAlphabet.IndexOf(c) >= 0 && SevenStatusLetter(c, i, 19, 0) == c,
                $"resolved status includes the authored glyph {c}");
        }

        Assert(sevenBossDefeatAge == 0 && sevenEndingRemaining == 0,
            "the killing hit immediately starts the boss status before entering the portal");
        float age = sevenBossDefeatAge;
        Assert(!AdvanceSevenBossDefeatStatus(ref age, .29f) &&
            AdvanceSevenBossDefeatStatus(ref age, .011f) &&
            !AdvanceSevenBossDefeatStatus(ref age, .10f),
            "the lock cue fires once on crossing 0.30 seconds");
        float originalAge = sevenBossDefeatAge;
        sevenBossDefeatAge = age;
        var sound = (SevenSlashContact)0;
        ApplySevenSlashDamage(SevenCurrent.enemies[0], 1, Vector2.zero, 1, ref sound);
        Assert(sevenBossDefeatAge == age, "another hit on the defeated boss preserves the ongoing overlay");
        sevenBossDefeatAge = originalAge;
        Assert(!AdvanceSevenBossDefeatStatus(ref age, SevenStatusEnd) && age < 0 &&
            !AdvanceSevenBossDefeatStatus(ref age, .5f), "the expired status stays clear");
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
        Matrix4x4 parentTransform = NeonUiLayout.Transform(frame, movedFrame);
        var child = new NeonUiBox("main.button", "Button", "main", button, adjusted, parentTransform);
        Assert(Vector2.Distance(child.canvas.position, new Vector2(507.5f, 280)) < .01f &&
            Vector2.Distance(child.canvas.size, new Vector2(615, 56)) < .01f,
            "preview positions and sizes compose with edited parent panels");
        layout.SetBounds("main.button", button, button);
        Assert(!layout.HasPlacement("main.button"), "resetting an element removes its override");
        Destroy(layout);
        BeginSevenWithControlsForVerification();
        Assert(sevenScreen == SevenScreen.Play && sevenGel == SevenMaximumGel && hp == tuning.playerHP &&
            ReadSevenSlot(0, out _).checkpoint == SevenCheckpoint.Entrance, "new game creates a safe automatic entry snapshot");
        UseSevenGel();
        Assert(sevenGel == SevenMaximumGel, "Q at full health does not consume gel");
        sevenGel = 1; // Exercise spending the last bottle.
        Assert(this.transform.Find("Heal feedback") == null, "Q at full health does not start healing effects");
        hp = 30;
        UseSevenGel();
        Assert(sevenGel == 0 && hp == 65, "Q spends one gel and heals 35");
        PresentSeven();
        var healFeedback = this.transform.Find("Heal feedback");
        Assert(healFeedback != null && healFeedback.childCount == 2,
            "a successful gel heal starts both sprite effects together");
        var area = healFeedback.GetChild(0).GetComponent<SpriteRenderer>();
        var personal = healFeedback.GetChild(1).GetComponent<SpriteRenderer>();
        Assert(area.sprite != null && personal.sprite != null && area.sortingOrder < personal.sortingOrder &&
            Mathf.Abs(healFeedback.position.x - x) < .001f && Mathf.Abs(healFeedback.position.y - y) < .001f,
            "the two healing sprites are layered around the same player foot pivot");
        var firstPersonal = personal.sprite;
        var firstArea = area.sprite;
        SevenWait(1);
        Assert(personal.sprite == firstPersonal && area.sprite == firstArea,
            "healing sprites preserve fractional millisecond frame durations");
        SevenInput(1);
        SevenInput(1);
        PresentSeven();
        Assert(personal.sprite != firstPersonal && area.sprite != firstArea &&
            Mathf.Abs(healFeedback.position.x - x) < .001f && Mathf.Abs(healFeedback.position.y - y) < .001f,
            "both healing animations advance and follow the player");
        var activePersonal = personal.sprite;
        var activeArea = area.sprite;
        UseSevenGel();
        Assert(sevenGel == 0 && hp == 65, "empty gel supply does not heal or consume");
        Assert(personal.sprite == activePersonal && area.sprite == activeArea,
            "an empty gel supply leaves the running effects alone");
        SevenWait(45);
        Assert(!personal.enabled && area.enabled, "the personal effect ends while the longer healing ring continues");
        SevenWait(110);
        Assert(!healFeedback.gameObject.activeSelf, "both healing effects finish after one play");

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

        BeginSevenWithControlsForVerification();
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
        // The difficulty test already owns manual slot 1.
        const int menuSaveSlot = 2;
        OpenSevenSlots(true);
        Assert(sevenScreen == SevenScreen.Save, "manual save is available from pause in a safe area");
        SelectSevenSave(menuSaveSlot);
        var saved = ReadSevenSlot(menuSaveSlot, out _);
        Assert(saved != null && saved.health == tuning.playerHP && saved.gel == SevenMaximumGel && sevenGel == SevenMaximumGel && sevenScreen == SevenScreen.Pause,
            "manual save stores the stable checkpoint and returns to pause");
        Assert(MostRecentSevenSave().savedAt == saved.savedAt, "continue selects the latest valid manual or auto slot");
        System.IO.File.WriteAllText(SevenSlotPath(3), "{ corrupt }");
        Assert(ReadSevenSlot(3, out bool corrupt) == null && corrupt, "corrupt slots are reported without replacing valid saves");
        OpenSevenSlots(true);
        SelectSevenSave(menuSaveSlot);
        Assert(sevenScreen == SevenScreen.Confirm, "occupied manual slots require overwrite confirmation");
        BackSevenScreen();
        Assert(sevenScreen == SevenScreen.Save && ReadSevenSlot(menuSaveSlot, out _).savedAt == saved.savedAt,
            "cancelling overwrite retains the previous save");
        string obstructedWrite = SevenSlotPath(menuSaveSlot) + ".tmp";
        System.IO.Directory.CreateDirectory(obstructedWrite);
        Assert(!SaveSevenManually(menuSaveSlot) && ReadSevenSlot(menuSaveSlot, out _).savedAt == saved.savedAt,
            "failed atomic save preserves the last valid slot");
        System.IO.Directory.Delete(obstructedWrite);
        BackSevenScreen();

        sevenDirty = true;
        OpenSevenSlots(false);
        SelectSevenLoad(menuSaveSlot);
        Assert(sevenScreen == SevenScreen.Confirm, "loading over unsaved play asks for confirmation");
        BackSevenScreen();
        Assert(sevenScreen == SevenScreen.Load && sevenDirty, "cancelled load keeps the current run");
        PerformSevenLoad(menuSaveSlot);
        Assert(sevenScreen == SevenScreen.Play && !sevenDirty && sevenStage == 1, "load restores the stable checkpoint");
        OpenSevenRoom(3);
        Assert(!CanSaveSevenManually(), "an active encounter blocks manual saving");

        sevenEvidence |= SevenArchive;
        Assert(SaveSevenCheckpoint(sevenCheckpoint.checkpoint, sevenGel), "the current checkpoint stores collected evidence");
        sevenLessons |= 32;
        hp = 0;
        sevenHitStop = SevenHitStopDuration;
        Assert(!TickSevenDeath(.02f, true, true) && sevenRestartRemaining == 0,
            "a held button and hit stop do not skip the death screen");
        SevenWait(5);
        VerifySevenDeathTransition();
        Assert(SevenDeathHintOpacity(0) == 1 && Mathf.Abs(SevenDeathHintOpacity(.6f) - .28f) < .001f &&
            neonDeathBackground != null, "death uses the HTML glow and stepped 1.2-second prompt blink");
        Assert(!TickSevenDeath(.02f, true, true) && sevenRestartRemaining == SevenRestartDelay && hp == 0,
            "any fresh press enters visual restart feedback before restoring the checkpoint");
        Assert(TickSevenDeath(SevenRestartDelay, true, false) && sevenRestartRemaining == 0,
            "restart feedback ends with a single retry and resets its animation");
        Assert(sevenScreen == SevenScreen.Play && sevenStage == 3 && hp == tuning.playerHP && sevenGel == SevenMaximumGel && (sevenLessons & 32) != 0,
            "retry restores health and gel at the last successful checkpoint and keeps evidence and lessons");
    }

    void VerifySevenDeathTransition()
    {
        sevenDeathAge = sevenRestartRemaining = 0;
        TickSevenDeath(SevenDeathFade, true, true);
        Assert(sevenDeathAge < SevenDeathGlitchStart && sevenRestartRemaining == 0,
            "fading to black blocks restart input before the death panel");
        TickSevenDeath(SevenDeathReady - SevenDeathFade + .01f, true, true);
        TickSevenDeath(.02f, true, false);
        Assert(sevenDeathAge >= SevenDeathReady && !sevenDeathArmed && sevenRestartRemaining == 0,
            "holding through the glitch cannot submit the retry");
        TickSevenDeath(.02f, false, false);
        Assert(sevenDeathArmed && SevenDeathPanelGlitch(1) == 0 && SevenDeathPanelGlitch(2.62f) > 0 &&
            SevenDeathPanelGlitch(3) == 0, "the settled panel glitches briefly between readable intervals");
    }

    void VerifySevenSavePointAnimation()
    {
        BeginSevenWithControlsForVerification();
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

        sevenHasIdCard = sevenDoorOpen = true;
        OpenSevenRoom(6);
        foreach (var enemy in SevenCurrent.enemies) enemy.foe.hp = 0;
        var bossTerminal = sevenBossSave?.visual;
        Assert(bossTerminal != null && bossTerminal.sprite == sevenSaveLoopSprites[0],
            "the authored Boss checkpoint starts on the first frame of the shared idle loop");
        sevenGel = 0;
        PlaceSevenPlayer(sevenSaveX, sevenSaveY);
        SevenInput();
        Assert(liftCrossed && sevenSaved && bossTerminal.sprite == interaction,
            "saving at the Boss checkpoint starts the same one-shot");
        var saved = ReadSevenSlot(SevenAutomaticSlot, out _);
        Assert(saved?.checkpoint == SevenCheckpoint.BossDoor && saved.gel == SevenMaximumGel && sevenGel == SevenMaximumGel,
            "the automatic Boss checkpoint writes the correct location and refills gel");
        SevenWait(65);
        Assert(!sevenBossSave.playingSave && bossTerminal.sprite.texture == idle.texture && bossTerminal.sprite.rect.y == 0,
            "the Boss checkpoint switches to its active loop");
        RetrySeven();
        Assert(bossTerminal.sprite == sevenSaveLoopSprites[4],
            "Boss retry restores the active sprite without replaying the save");
        BeginSevenWithControlsForVerification();
    }

    void VerifySevenLamps()
    {
        Assert(sevenRooms[0].lampMaterial == null && sevenRooms[0].sceneryMaterial == null &&
            sevenRooms[0].actorMaterial == null, "the open-air skyline, entrance and hero keep their original brightness");
        if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
        {
            for (int i = 1; i < sevenRooms.Length; i++)
            {
                var room = sevenRooms[i];
                int stage = i + 1;
                Assert(room.lampMaterial != null && room.lampMaterial.shader.isSupported &&
                    room.sceneryMaterial != null && room.sceneryMaterial.IsKeywordEnabled("SCENERY") &&
                    room.actorMaterial != null && room.actorMaterial.shader.isSupported,
                    $"stage {stage} has working wall, floor and actor shaders");
                if (room.actorMaterial == null || room.sceneryMaterial == null || room.lampMaterial == null) continue;
                Assert(room.actorMaterial.GetVector("_Room") == room.sceneryMaterial.GetVector("_Room") &&
                    room.actorMaterial.GetVector("_Room").z == SevenMapCatalog.StageArtPixelsPerUnit(stage),
                    $"stage {stage} actors and scenery sample the same wall coordinates");
                VerifySevenFixturePower(room, stage);
            }
        }

        // Exercise three independent fixtures through a minute of simulated play.
        var sample = new SevenRoom { artStage = 3 };
        foreach (int slot in new[] { 1, 3, -1 }) sample.lamps.Add(new SevenLamp(sample, slot));
        int lastStart = -100, recoveries = 0, repeats = 0;
        var starts = new int[3];
        for (int tick = 0; tick < 3000; tick++)
        {
            TickSevenLamps(sample);
            for (int i = 0; i < starts.Length; i++)
            {
                var lamp = sample.lamps[i];
                if (lamp.step == 0)
                {
                    if (tick - lastStart < 20) Assert(false, "two fixtures started within 400 ms");
                    lastStart = tick;
                    if (starts[i] > 0)
                    {
                        int gap = tick - starts[i] - 125;
                        if (gap == 0) repeats++;
                        else if (gap >= 75) recoveries++;
                        else Assert(false, "a playing pattern was cut short or had a partial rest");
                    }
                    starts[i] = tick;
                }
                int letter = starts[i] > 0 ? (tick - starts[i]) / 5 : -1;
                bool outage = letter is 2 or 4 or 9 or 12 or 14 or 16 or 17 or 18 or 20 or 24;
                if (lamp.lit == outage) Assert(false, $"fixture {i} missed the original pattern at step {tick}");
            }
        }
        Assert(Mathf.Approximately(5 * SevenStep, .1f) && repeats > 0 && recoveries > 0 &&
            System.Array.TrueForAll(starts, start => start > 2500),
            "staggered lamps play full 10 Hz cycles, occasionally repeating before steady power");
    }

    void VerifySevenFixturePower(SevenRoom room, int stage)
    {
        int[] activeWalls = { 0, 0b001, 0b1010, 0b01, 0b1, 0b10, 0b111 };
        int[] doorways = { 0, 1, 1, 1, 0, 1, 2 };
        int walls = 0, tubes = 0;
        foreach (var lamp in room.lamps)
            if (lamp.slot >= 0) walls |= 1 << lamp.slot;
            else tubes++;
        Assert(walls == activeWalls[stage - 1] && tubes == doorways[stage - 1],
            $"stage {stage} registers only working lights, including {tubes} independent doorway tubes");

        var properties = new MaterialPropertyBlock();
        bool separate = false;
        for (int tick = 0; tick < (stage == 7 ? 3000 : 450); tick++)
        {
            TickSevenLamps(room);
            PresentSevenLamps(room);
            Vector4 loss = room.lampMaterial.GetVector(LampLossId);
            if (stage == 7 && loss.x + loss.y + loss.z > 1)
                Assert(false, "fewer than two arena strips remained lit");
            if (room.actorMaterial.GetVector(LampLossId) != loss || room.sceneryMaterial.GetVector(LampLossId) != loss)
                Assert(false, $"stage {stage} actor lighting diverged at step {tick}");
            for (int slot = 0; slot < 4; slot++)
                if ((walls & (1 << slot)) == 0 && loss[slot] != 1)
                    Assert(false, $"stage {stage} unpowered fixture {slot} lit up");
            foreach (var lamp in room.lamps)
            {
                separate |= lamp.lit != room.lamps[0].lit;
                if (lamp.slot < 0) lamp.tube.GetPropertyBlock(properties);
                bool powered = lamp.slot < 0 ? properties.GetFloat(TubeOffId) == 0 : loss[lamp.slot] == 0;
                if (powered != lamp.lit) Assert(false, $"stage {stage} fixture power diverged at step {tick}");
            }
        }
        Assert(separate || room.lamps.Count == 1, $"stage {stage} working fixtures have independent outages");
    }

    void VerifyBasementStairs()
    {
        BeginSevenWithControlsForVerification();
        sevenHasIdCard = sevenDoorOpen = true;
        OpenSevenRoom(6);
        var room = SevenCurrent;
        var stair = room.stairs[0].bounds;
        var deck = room.floors.Find(f => Mathf.Abs(f.top - stair.yMax) < .01f);
        float ground = room.startY;
        float ceiling = deck.top - room.stageSprites["platform"].rect.height / SevenMapCatalog.StagePixelsPerUnit;
        void Step(float direction, bool jump = false, bool dodge = false, bool slide = false)
        {
            previousX = x;
            previousY = y;
            MoveSeven(SevenStep, direction, slide, jump, true, dodge, false);
        }

        // Isolate locomotion from damage, hit stop, pickup collection and combat input.
        var guard = room.enemies.Find(e => !e.ranged && e.foe.x < stair.xMin);
        PlaceSevenPlayer(stair.xMax + 1, ground);
        for (int i = 0; i < 240; i++) TryApproachSevenPlayer(guard, SevenStep);
        Assert(EnemyBody(guard.foe).xMax <= stair.xMin + .001f, "melee pursuit cannot cross the bottom stair");
        var heavy = room.enemies.Find(e => !e.ranged && e.foe.x > deck.right);
        for (int i = 0; i < 360; i++) TryApproachSevenPlayer(heavy, SevenStep);
        Assert(EnemyBody(heavy.foe).xMin >= deck.right - .001f,
            "a guard taller than the opening stops at the right lip of the deck");

        PlaceSevenPlayer(deck.right - 1, ground);
        float highest = ground;
        for (int i = 0; i < 50; i++)
        {
            Step(0, jump: i == 0);
            highest = Mathf.Max(highest, PlayerBody().yMax);
        }
        Assert(highest <= ceiling + .001f && grounded && Mathf.Abs(y - ground) < .001f,
            "a jump beside the potion hits the underside and returns to ground");
        foreach (bool slide in new[] { false, true })
        {
            PlaceSevenPlayer(stair.xMax + 2, ground);
            for (int i = 0; i < 45; i++) Step(-1, dodge: i == 0, slide: slide);
            Assert(PlayerBody().xMin >= stair.xMax && x > stair.xMax + 1.1f && x < stair.xMax + 1.35f &&
                Mathf.Abs(y - ground) < .001f, "dash and slide leave the idle sword clear of the last riser");
        }

        PlaceSevenPlayer(deck.right + .12f, deck.top);
        Step(1);
        Assert(grounded && x < deck.right + tuning.playerHalfWidth, "the outermost toe still supports the player");
        Step(1);
        bool clearedLip = !grounded;
        for (int i = 0; i < 45; i++)
        {
            Step(i < 4 ? 0 : -1);
            if (PlayerBody().yMax > ceiling + .001f && PlayerBody().yMin < deck.top)
                clearedLip &= PlayerBody().xMin >= deck.right - .001f;
        }
        Assert(clearedLip && grounded && y == ground && x < deck.right - 1,
            "reversing during a drop clears the deck edge before entering the lower passage");

        PlaceSevenPlayer(stair.xMin - .5f, ground);
        for (int i = 0; i < 44; i++) Step(1);
        Assert(x > stair.xMax && grounded && Mathf.Abs(y - deck.top) < .001f,
            "the stairs still carry the player onto the ledge");
        for (int i = 0; i < 48; i++) Step(-1);
        Assert(x < stair.xMin && grounded && Mathf.Abs(y - ground) < .001f,
            "the same stairs can be walked back down");

        // Vary the jump start in small increments to catch a missed riser between ticks.
        bool clear = true;
        for (int start = 0; start < 40; start++)
        {
            PlaceSevenPlayer(stair.xMin - 3.5f + start * .085f, ground);
            for (int i = 0; i < 70; i++)
            {
                Step(1, jump: i == 0);
                if (x >= stair.xMin && x <= stair.xMax)
                    clear &= y >= room.stairs[0].TopAt(x) - .032f;
            }
            clear &= x > stair.xMax && Mathf.Abs(y - deck.top) < .01f;
        }
        Assert(clear, "jumping into any riser never drops the player through the stair flight");
        BeginSevenWithControlsForVerification();
    }

    void VerifySevenOneWayProps()
    {
        BeginSevenWithControlsForVerification();
        // Exercise the real motion step in isolation from enemy hits and room transitions.
        void Step(float direction, bool jump = false)
        {
            previousX = x;
            previousY = y;
            MoveSeven(SevenStep, direction, false, jump, true, false, false);
        }
        void CheckTop(float center, float height, float upper = 0)
        {
            float ground = SevenCurrent.startY;
            PlaceSevenPlayer(center - .75f, ground);
            for (int i = 0; i < 14; i++) Step(1);
            Assert(x > center + .5f && grounded && Mathf.Abs(y - ground) < .01f,
                $"room {sevenStage} can walk through prop at {center:F2}");
            PlaceSevenPlayer(center, ground);
            void JumpTo(float top)
            {
                Step(0, true);
                for (int i = 0; i < 60 && !grounded; i++) Step(0);
                Assert(grounded && Mathf.Abs(y - ground - top) < .01f,
                    $"room {sevenStage} lands on prop at {center:F2} height {top:F2}, got {y - ground:F2}");
            }
            JumpTo(height);
            if (upper > 0) JumpTo(upper);
            for (int i = 0; i < 3; i++) Step(1);
            Assert(grounded && x > center + .2f && Mathf.Abs(y - ground - Mathf.Max(height, upper)) < .01f,
                $"room {sevenStage} can walk on top");
        }

        const float ppu = SevenMapCatalog.StagePixelsPerUnit;
        OpenSevenRoom(2);
        CheckTop(SevenArtLeft(SevenCurrent) + 860 / ppu, 119 / ppu, 203 / ppu);
        CheckTop(SevenArtLeft(SevenCurrent) + 980 / ppu, 78 / ppu);
        for (int i = 0; i < 40; i++) Step(1);
        Assert(grounded && Mathf.Abs(y - SevenCurrent.startY) < .01f, "walking off a crate drops to the floor");
        PlaceSevenPlayer(SevenArtLeft(SevenCurrent) + 740 / ppu, SevenCurrent.startY);
        for (int i = 0; i < 66; i++) Step(1);
        Assert(grounded && x > SevenArtLeft(SevenCurrent) + 1020 / ppu && Mathf.Abs(y - SevenCurrent.startY) < .01f,
            "the full stack can be crossed without jumping");
        CheckTop(SevenArtLeft(SevenCurrent) + 1640 / ppu, 103 / ppu, 167 / ppu);
        OpenSevenRoom(3);
        CheckTop(30.083334f, 2.125f);
        CheckTop(12.5f, 2.25f);
        CheckTop(25.5f, 2.25f);
        OpenSevenRoom(4);
        CheckTop(SevenArtLeft(SevenCurrent) + 269 / ppu, 123 / ppu, 224 / ppu);
        CheckTop(SevenArtLeft(SevenCurrent) + 1037 / ppu, 123 / ppu, 224 / ppu);
        CheckTop(SevenArtLeft(SevenCurrent) + 1564 / ppu, 122 / ppu, 209 / ppu);
        OpenSevenRoom(6);
        PlaceSevenPlayer(SevenCurrent.startX + 2, SevenCurrent.startY);
        Step(0, true);
        for (int i = 0; i < 60 && !grounded; i++) Step(0);
        Assert(grounded && Mathf.Abs(y - SevenCurrent.startY) < .01f, "no invisible foothold at the old supply marker");
        CheckTop(SevenArtLeft(SevenCurrent) + 484 / ppu, 102 / ppu);
        // The basement ledge is now solid. Reach its top by dropping onto it, never from below.
        float center = SevenArtLeft(SevenCurrent) + 970 / ppu;
        float top = SevenCurrent.startY + 122 / ppu;
        PlaceSevenPlayer(center - .75f, SevenCurrent.startY);
        for (int i = 0; i < 14; i++) Step(1);
        Assert(x > center + .5f && grounded && Mathf.Abs(y - SevenCurrent.startY) < .01f,
            "the lower corridor remains walkable beneath the deck");
        PlaceSevenPlayer(center, top + 1);
        grounded = false;
        for (int i = 0; i < 24; i++) Step(0);
        Assert(grounded && Mathf.Abs(y - top) < .01f, "the solid deck still catches landings from above");
        for (int i = 0; i < 3; i++) Step(1);
        Assert(grounded && x > center + .2f && Mathf.Abs(y - top) < .01f, "the deck is walkable on top");
    }

    void VerifySevenKeyAndDoorPrompts()
    {
        BeginSevenWithControlsForVerification();
        OpenSevenRoom(2);
        var melee = SevenCurrent.enemies.Find(e => !e.ranged && !e.rammer && e.foe.hp > 0).foe;
        PlaceSevenPlayer(melee.x - 6.5f, SevenCurrent.startY);
        float start = clock;
        SevenInput();
        for (int page = 0; page < CombatPageCount; page++)
        {
            SevenInput(1, jump: true);
            Assert(sevenBriefing == SevenBriefing.Combat && sevenCombatPage == page && clock == start,
                $"combat lesson page {page + 1} pauses the encounter");
            SevenInput(interact: true);
        }
        SevenInput();
        Assert(sevenBriefing == SevenBriefing.None && clock > start &&
            (MakeSevenSnapshot(SevenCheckpoint.TutorialLanding, sevenGel).whiteboxSeen & SevenCombatRead) != 0,
            "combat lesson resumes once and records completion");
        Vector2 door = SevenCurrent.doorPosition;
        PlaceSevenPlayer(door.x, door.y);
        SevenWait(12);
        var doorArt = SevenCurrent.doorVisual;
        Assert(doorArt != null && doorArt.GetComponent<SpriteRenderer>().sprite.name == "d1-closed" &&
            !SevenCurrent.doorOpenArt.enabled && SevenCurrent.doorLamp != null &&
            sevenDoorPromptPower == 1 && SevenUndergroundDoorPrompt() == ("檢查門禁", "F"),
            "D1 shows the original locked entrance and inspection prompt");
        SevenInput(interact: true, enterDoor: true);
        Assert(!sevenDoorOpen && sevenCutTime == 0 && sevenBriefing == SevenBriefing.LockedDoor,
            "inspecting D1 opens the card reader without travelling");
        AdvanceSevenBriefing();
        VerifySevenLoadingFight(false);
        OpenSevenRoom(5);
        PlaceSevenPlayer(SevenCurrent.recorder.position.x, SevenArchiveGroundY());
        InteractSeven();
        VerifyRecorderPlayback();
        OpenSevenRoom(2, SevenPortalTravel.ReturnLeft);
        VerifySevenLoadingFight(true);
        OpenSevenRoom(2, SevenPortalTravel.ReturnLeft);
        Assert(SevenClear(), "re-entering stage 2 keeps both waves defeated");
        SevenWalk(door.x + D1ControlOffset);
        Assert(AtD1Control() && !AtSevenUndergroundDoor() && SevenHint().Contains("刷卡"),
            "player can swipe at the edge of the door frame without standing in the doorway");
        SevenInput(interact: true, enterDoor: true);
        Assert(SevenUndergroundDoorOpening && sevenCutTime == 0, "F unlocks without accepting simultaneous W");
        SevenInput(enterDoor: true);
        Assert(sevenCutTime == 0, "W is ignored during the opening animation");
        SevenWait(19);
        var panels = doorArt.GetComponent<SpriteRenderer>();
        float swing = sevenDoorHinges != null ? sevenDoorHinges.GetFloat(DoorSwingId) : 1 - panels.color.a;
        Assert(SevenUndergroundDoorOpening && swing > .4f && swing < .6f && SevenCurrent.doorOpenArt.enabled &&
            (sevenDoorHinges == null || (panels.sharedMaterial == sevenDoorHinges && panels.color.a == 1)),
            "D1 opens halfway with opaque hinged leaves or the fallback transition");
        for (int i = 0; i < 25 && SevenUndergroundDoorOpening; i++) SevenInput(enterDoor: true);
        Assert(SevenUndergroundDoorReady && sevenCutTime == 0 && !doorArt.gameObject.activeSelf &&
            SevenUndergroundDoorPrompt() == ("進入地下通道", "W"), "W during opening cannot trigger travel");
        SevenInput(enterDoor: true);
        Assert(sevenCutTime == 0, "standing beside the frame cannot enter the underground passage");
        SevenWalk(door.x);
        SevenInput(enterDoor: true);
        Assert(sevenDestination == 6 && sevenCutTime > 0, "a fresh W enters the basement");
        BeginSevenWithControlsForVerification();
    }

    void VerifySevenPauseDialogBackdrop()
    {
        BeginSevenWithControlsForVerification();
        SetSevenScreen(SevenScreen.Pause);
        OpenSevenSettings();
        Assert(sevenScreen == SevenScreen.Settings && paused && !SevenUsesOpeningBackdrop(sevenScreen),
            "opening Settings from Pause keeps the paused gameplay backdrop");
        CancelSevenSettings();
        Assert(sevenScreen == SevenScreen.Pause && paused, "cancelling Settings returns to the paused game menu");
        OpenSevenSlots(false);
        Assert(sevenScreen == SevenScreen.Load && paused && !SevenUsesOpeningBackdrop(sevenScreen),
            "opening Load from Pause keeps the paused gameplay backdrop");
        sevenDirty = true;
        SelectSevenLoad(SevenAutomaticSlot);
        Assert(sevenScreen == SevenScreen.Confirm && paused && !SevenUsesOpeningBackdrop(sevenScreen),
            "the load confirmation inherits the pause backdrop");
        BackSevenScreen();
        BackSevenScreen();
        SelectSevenPause(6);
        Assert(sevenScreen == SevenScreen.Confirm && !sevenConfirmOverMain && paused && !SevenUsesOpeningBackdrop(sevenScreen),
            "Restart from Pause uses the paused gameplay backdrop");
        BackSevenScreen();
        Assert(sevenScreen == SevenScreen.Pause && paused, "back returns from restart confirmation to Pause");

        started = false;
        SetSevenScreen(SevenScreen.Main);
        OpenSevenSettings();
        Assert(sevenScreen == SevenScreen.Settings && SevenUsesOpeningBackdrop(sevenScreen),
            "opening Settings from Main uses the opening artwork");
        CancelSevenSettings();
        Assert(sevenScreen == SevenScreen.Main, "cancelling Settings from Main returns to the main menu");
        OpenSevenSlots(false);
        Assert(sevenScreen == SevenScreen.Load && SevenUsesOpeningBackdrop(sevenScreen),
            "opening Load from Main uses the opening artwork");
        BackSevenScreen();
        StepSevenMainMotion(1, default, false);
        SelectSevenMain(3);
        Assert(sevenScreen == SevenScreen.Confirm && sevenConfirmSource == SevenScreen.Main &&
            sevenConfirmOverMain && SevenUsesOpeningBackdrop(sevenScreen) && SevenMainOptionsReady,
            "Exit from Main keeps the main menu artwork behind its confirmation");
        BackSevenScreen();
        Assert(sevenScreen == SevenScreen.Main && SevenMainOptionsReady && sevenConfirm == null,
            "cancelling Exit returns to the ready menu without replaying its entrance");
        BeginSevenWithControlsForVerification();
    }

    void VerifySevenParryFeedback()
    {
        BeginSevenWithControlsForVerification();
        OpenSevenRoom(3);
        sevenWhiteboxSeen |= SevenSpikesRead;
        var enemy = SevenCurrent.enemies[0].foe;
        PlaceSevenPlayer(enemy.x - 1.1f, enemy.y);
        SevenInput(parry: true);
        Assert(sevenParryFeedbackAge < 0 && sevenHitStop == 0,
            "guarding without a successful parry does not play the success effect");
        PlaceSevenPlayer(enemy.x - 1.1f, enemy.y);
        enemy.face = -1;
        enemy.state = 1;
        enemy.t = tuning.enemyWindup - .1f;
        PresentSeven();
        float restingZoom = cam.orthographicSize;
        Vector3 restingCamera = cam.transform.position;
        var heroFocus = new Vector2(x, y + 1.15f);
        int health = hp;
        SevenInput(parry: true);
        Assert(enemy.state == 3 && hp == health && sevenParryFeedbackAge == 0 && sevenMessageTime == 0,
            "a confirmed parry starts the feedback without the old success prompt");
        Assert(SevenParryWorldRate == .01f && animState == "Block", "parry slows gameplay at contact in the guard pose");
        Assert(sevenParryShieldSprites.Length > 0 && sevenParryBurstSprites.Length > 0 &&
            sevenParryShieldSprites[0].texture.filterMode == FilterMode.Point &&
            sevenParryBurstSprites[0].texture.filterMode == FilterMode.Point &&
            Mathf.Approximately(sevenParryShieldSprites[0].pixelsPerUnit, 25f) &&
            Mathf.Approximately(sevenParryBurstSprites[0].pixelsPerUnit, 24.8f),
            "both parry atlases keep point filtering with only the burst enlarged");
        var impactBurst = SevenParryBurstFrame();
        var impactShield = SevenParryShieldFrame();
        float contactClock = clock, contactEnemyTime = enemy.t;
        SevenInput(attack: true);
        SevenWait(9);
        VisualSeven();
        PresentSeven();
        float impactZoom = cam.orthographicSize;
        Assert(impactZoom < restingZoom * .95f && Vector2.Distance(cam.transform.position, heroFocus) <
            Vector2.Distance(restingCamera, heroFocus),
            "a successful parry brings the camera closer to the hero during the impact");
        Assert(SevenParryWorldRate == .01f && heroAnim.speed == .01f && Mathf.Abs(enemy.t - contactEnemyTime - (clock - contactClock)) < .0001f &&
            impactBurst != null && impactShield != null && SevenParryBurstFrame() == impactBurst &&
            SevenParryShieldFrame() == impactShield && Mathf.Abs(sevenParrySpriteTime - .002f) < .0001f,
            "the impact sprites appear immediately and slow down with both combatants");
        SevenWait(25);
        PresentSeven();
        Assert(cam.orthographicSize < impactZoom && Mathf.Abs(cam.orthographicSize / restingZoom - .88f) < .01f,
            "the camera eases toward its reduced zoom during the hold");
        SevenWait(14);
        Assert(SevenParryWorldRate == .01f && Mathf.Abs(clock - contactClock - .0098f) < .0001f &&
            Mathf.Abs(enemy.t - contactEnemyTime - .0098f) < .0001f && Mathf.Abs(sevenParrySpriteTime - .0098f) < .0001f,
            "the world, enemy, and effect playback clocks run at one percent through the first .98 seconds");
        SevenWait(1);
        Assert(SevenParryWorldRate > .45f && SevenParryWorldRate < .55f,
            "the gameplay rate is ramping back up at the one-second mark");
        SevenWait(2);
        VisualSeven();
        Assert(SevenParryWorldRate == 1 && heroAnim.speed == 1,
            "the world and both animations have returned to full speed after the short ramp");
        float resumedClock = clock, resumedEnemyTime = enemy.t;
        float resumedSpriteTime = sevenParrySpriteTime;
        SevenWait(1);
        Assert(Mathf.Abs(clock - resumedClock - SevenStep) < .0001f &&
            Mathf.Abs(enemy.t - resumedEnemyTime - SevenStep) < .0001f &&
            Mathf.Abs(sevenParrySpriteTime - resumedSpriteTime - SevenStep) < .0001f &&
            SevenParryBurstFrame() != impactBurst && SevenParryShieldFrame() != impactShield,
            "the world and both effect animations resume at full speed after the ramp");
        SevenWait(5);
        PresentSeven();
        Assert(sevenCrescentAge >= 0 && atk < 0 && !sevenCrescentQueued && sevenSlashInputs.Count == 0,
            "a press during perfect guard releases one crescent combo after the guard");
        Assert(cam.orthographicSize == restingZoom && cam.transform.position == restingCamera &&
            SevenParryBurstFrame() != null,
            "the camera returns to its original framing while particles still disperse");
        SevenWait(20);
        Assert(sevenParryFeedbackAge < 0 && SevenParryWorldRate == 1, "the parry effects expire after the release");

        OpenSevenRoom(6);
        enemy = SevenCurrent.enemies[0].foe;
        PlaceSevenPlayer(enemy.x - 1.1f, enemy.y);
        sevenParry = .10f;
        Assert(TrySevenParry(enemy) && sevenParryFeedbackAge == 0,
            "regular combat uses the same confirmed parry feedback as the tutorial");
        BeginSevenWithControlsForVerification();
        Assert(sevenParryFeedbackAge < 0, "leaving a room clears active parry feedback");
    }

    void VerifySevenTravelPresentation()
    {
        BeginSevenWithControlsForVerification();
        Assert(sevenStageTitleTime > 0 && sevenDirectionCueTime > 0 &&
            SevenRouteDirection() == 1 && neonGoArrow != null && neonGoArrow.filterMode == FilterMode.Point,
            "new game introduces the room and points right using the pixel arrow");
        Assert(SevenCueOpacity(SevenStageTitleDuration, SevenStageTitleDuration, .28f, .52f) == 0 &&
            SevenCueOpacity(1, SevenStageTitleDuration, .28f, .52f) == 1 &&
            SevenCueOpacity(.14f, SevenStageTitleDuration, .28f, .52f) is > 0 and < 1,
            "the title fades in, holds, and fades out");

        BeginSevenCut(2, "");
        SevenWait(20);
        Assert(sevenCutSwapped && !sevenCutChapterPanel && sevenStageTitleTime == 0,
            "an ordinary portal swap does not show the chapter panel");
        SevenWait(36);
        Assert(sevenCutTime == 0 && sevenStageTitleTime > 0 && SevenRouteDirection() == 1,
            "the destination title and route cue begin after the transition");
        for (int i = 0; i < 115; i++) SevenInput(interact: sevenBriefing is SevenBriefing.Heal or SevenBriefing.Combat);
        Assert(sevenStageTitleTime == 0 && sevenDirectionCueTime == 0, "the arrival cues time out during play");

        OpenSevenRoom(5);
        Assert(SevenRouteDirection() == 1, "the office initially points toward the recorder");
        PlaceSevenPlayer(SevenCurrent.recorder.position.x, .48f);
        InteractSeven();
        VerifyRecorderPlayback();
        Assert(sevenHasIdCard && SevenRouteDirection() == -1 && sevenDirectionCueTime == SevenDirectionCueDuration,
            "receiving the ID card triggers the left-side return cue");
        OpenSevenRoom(2, SevenPortalTravel.ReturnLeft);
        Assert(SevenRouteDirection() == -1, "the returning route points toward the underground door");
        PlaceSevenPlayer(SevenCurrent.doorPosition.x, SevenCurrent.doorPosition.y);
        Assert(SevenRouteDirection() == 0, "the door's own interaction prompt takes over in range");

        BeginSevenCut(3, "章節", chapterPanel: true);
        SevenWait(20);
        Assert(sevenCutSwapped && sevenCutChapterPanel, "a chapter can explicitly use the framed panel");
        BeginSevenWithControlsForVerification();
    }

    void FinishSevenOpeningForDifficultyTest()
    {
        OnSevenOpeningEnded(openingMovie);
        StepSevenNewGameTransition(SevenNewGameBlackIn);
        StepSevenNewGameTransition(SevenNewGameBlackOut);
    }

    void VerifySevenDifficulty()
    {
        BeginSevenWithControlsForVerification();
        started = false;
        SetSevenScreen(SevenScreen.Main);
        StepSevenMainMotion(1, default, false);
        SetSevenDifficultyPicker(true);
        StepSevenMainMotion(.20f, default, false);
        Assert(sevenScreen == SevenScreen.Main && !SevenMainOptionsReady && !SevenDifficultyOptionsReady,
            "Start switches to the difficulty rows on the main artwork without a modal or active outgoing rows");
        StepSevenMainMotion(.40f, default, false);
        Assert(SevenDifficultyOptionsReady && sevenUiFocus == 1, "the three difficulty choices fade in with Hard focused");
        Rect mainPanel = neonUiLayout == null ? SevenTitleCanvas : neonUiLayout.Resolve("screen.Main", SevenTitleCanvas);
        Matrix4x4 placement = SevenFrontEndFit() * NeonUiLayout.Transform(SevenTitleCanvas, mainPanel);
        bool sharedSelection = true;
        for (int row = 0; row < SevenDifficultyOptions.Length; row++)
        {
            sevenMainParticles.Clear();
            Vector2 pointer = placement.MultiplyPoint3x4(SevenMainResolvedRow(row, difficulty: true).center);
            StepSevenMainMotion(.06f, pointer, true);
            sharedSelection &= sevenMainHoveredRow == row && sevenUiFocus == row &&
                sevenMainRowEmphasis[row] > .5f && sevenMainParticles.Count > 0;
        }
        Assert(sharedSelection, "all difficulty rows use the main menu hover emphasis and particle burst");
        Assert(sevenMainParticles.TrueForAll(particle => particle.color == NeonCyan || particle.color == NeonMagenta ||
            particle.color == (Color)new Color32(198, 100, 255, 255)), "Nightmare retains the original selection particle palette");
        int nightmareRow = SevenDifficultyOptions.Length - 1;
        Assert(SevenMainRowSelected(nightmareRow), "the Nightmare row is selected by mouse hover");
        StepSevenMainMotion(.06f, Vector2.zero, false);
        Assert(sevenUiFocus == nightmareRow && !SevenMainRowSelected(nightmareRow),
            "leaving the row removes the mouse selection even though navigation remembers the last row");
        sevenMainKeyboardFocus = true;
        Assert(SevenMainRowSelected(nightmareRow), "the keyboard can select Nightmare without the mouse hovering it");
        sevenUiFocus = 1;
        Assert(!SevenMainRowSelected(nightmareRow), "moving keyboard focus off Nightmare deselects it");
        BackSevenScreen();
        StepSevenMainMotion(.60f, default, false);
        Assert(SevenMainOptionsReady && !SevenDifficultyOptionsReady, "back returns to the original main menu rows");

        foreach (var (difficulty, damage, multiplier) in new[]
        {
            (SevenDifficulty.Easy, 10, 1), (SevenDifficulty.Hard, 20, 1), (SevenDifficulty.Nightmare, 30, 2)
        })
        {
            StartSevenDifficulty(difficulty);
            FinishSevenOpeningForDifficultyTest();
            var saved = ReadSevenSlot(SevenAutomaticSlot, out _);
            Assert(started && sevenScreen == SevenScreen.Play && saved?.difficulty == difficulty &&
                SlotSevenDetails(saved).Contains(SevenDifficultyLabel(difficulty)),
                $"{difficulty} begins after the opening transition and is displayed in the autosave details");
            Assert(ApplyPlayerDamage(20) == damage && hp == tuning.playerHP - damage,
                $"{difficulty} scales incoming damage at the shared damage entry point");
            OpenSevenRoom(3);
            var melee = SevenCurrent.enemies[0].foe;
            OpenSevenRoom(7);
            var boss = SevenCurrent.enemies[0].foe;
            Assert(melee.hp == tuning.enemyHP * multiplier && melee.maxHP == melee.hp &&
                boss.hp == SevenBossMaxHealth * multiplier && boss.maxHP == boss.hp,
                $"{difficulty} initializes regular enemies and bosses at the appropriate maximum health");
        }

        var nightmare = ReadSevenSlot(SevenAutomaticSlot, out _);
        sevenDifficulty = SevenDifficulty.Easy;
        LoadSevenSnapshot(nightmare, false);
        Assert(sevenDifficulty == SevenDifficulty.Nightmare, "loading restores saved difficulty before resetting the room");
        Assert(SaveSevenManually(1) && ReadSevenSlot(1, out _)?.difficulty == SevenDifficulty.Nightmare,
            "manual slots store the current difficulty as well");
        var legacy = JsonUtility.FromJson<SevenSnapshot>(JsonUtility.ToJson(nightmare).Replace("\"difficulty\":2,", ""));
        Assert(ValidSevenSnapshot(legacy) && legacy.difficulty == SevenDifficulty.Hard && SlotSevenDetails(legacy).Contains("困難"),
            "old snapshots with no difficulty use the original Hard balance and label");
        StartSevenDifficulty(SevenDifficulty.Hard);
        FinishSevenOpeningForDifficultyTest();
    }

    void VerifySevenOutskirts()
    {
        BeginSeven(false);
        var room = SevenCurrent;
        Assert(room.enemies.Count == 0 && room.traps.Count == 0 && room.savePoints.Count == 0 &&
            sevenOutskirtsShadow.GetComponent<Collider>() == null,
            "the outskirts are safe and the opening silhouette is only a visual");
        Assert(System.Array.TrueForAll(room.outskirtsArt.GetComponentsInChildren<SpriteRenderer>(),
            sprite => sprite.sprite != null && sprite.sprite.texture.filterMode == FilterMode.Point),
            "the outskirts use imported point-filtered pixel sprites");
        VisualSeven();
        PresentSeven();
        Vector3 opening = cam.transform.position;
        float feet = cam.WorldToViewportPoint(hero.transform.position).y;
        Assert(feet > .3f && feet < .38f && opening.y - cam.orthographicSize >= SevenMapCatalog.OutskirtsFoundationBottom - .001f,
            "the stage-one entrance frames the hero near the lower third above the foundation edge");
        float walkFrom = hero.transform.position.x;
        Assert(cam.WorldToViewportPoint(hero.transform.position).x < 0,
            "the stage-one walk begins outside the left edge of the camera");
        Vector3 farOpening = sevenOutskirtsSky.localPosition;
        Vector3 middleOpening = sevenOutskirtsStreet.localPosition;
        float openingClock = clock;
        for (int i = 0; i < 40; i++) SevenInput(-1, jump: true, dodge: true, interact: true);
        VisualSeven();
        PresentSeven();
        Assert(hero.transform.position.x > walkFrom && hero.transform.position.x < room.startX &&
            heroAnim.GetCurrentAnimatorStateInfo(0).IsName("Run") && cam.transform.position == opening &&
            x == room.startX && y == room.startY && clock == openingClock,
            "the hero walks into the shot while the camera, input, and world stay locked");
        SevenWait(41);
        VisualSeven();
        PresentSeven();
        Assert(hero.transform.position.x == room.startX && heroAnim.GetCurrentAnimatorStateInfo(0).IsName("Idle"),
            "the hero stops at the authored spawn point and returns to idle");
        SevenWait(70);
        PresentSeven();
        Assert(cam.transform.position == opening && !sevenOutskirtsShadow.gameObject.activeSelf,
            "the camera holds for about 1.5 seconds after the hero arrives");
        SevenWait(66);
        PresentSeven();
        Assert(sevenOutskirtsShadow.gameObject.activeSelf && cam.transform.position.x > opening.x + 20 &&
            x == room.startX, "the camera reaches the exit and the shadow runs without moving the player");
        float pan = cam.transform.position.x - opening.x;
        Assert(cam.transform.position.y - cam.orthographicSize >= SevenMapCatalog.OutskirtsFoundationBottom - .001f,
            "the stage-one camera stays above the foundation edge during the opening pan");
        float farTravel = pan - (sevenOutskirtsSky.localPosition.x - farOpening.x);
        float middleTravel = pan - (sevenOutskirtsStreet.localPosition.x - middleOpening.x);
        Assert(farTravel > 0 && farTravel < middleTravel && middleTravel < pan && room.outskirtsArt.localPosition == Vector3.zero,
            "the foreground is anchored and the middle and far layers scroll at different speeds");
        float shadowX = sevenOutskirtsShadow.transform.position.x;
        Vector3 doorCamera = cam.transform.position;
        SevenWait(18);
        Assert(sevenOutskirtsShadow.transform.position.x > shadowX, "the shadow runs toward the second-stage entrance");
        SevenWait(34);
        PresentSeven();
        Assert(!sevenOutskirtsShadow.gameObject.activeSelf && cam.transform.position == doorCamera,
            "the shadow disappears into the doorway while the camera stays on the door");
        SevenWait(33);
        PresentSeven();
        Assert(cam.transform.position == doorCamera, "the empty doorway holds for about 0.8 seconds");
        SevenWait(11);
        PresentSeven();
        Assert(cam.transform.position.x < doorCamera.x && cam.transform.position.x > opening.x,
            "the camera pans back to the hero after the empty doorway hold");
        SevenWait(57);
        PresentSeven();
        Assert(!SevenOutskirtsControlLocked && cam.transform.position == opening &&
            sevenStageTitleTime > 0 && sevenDirectionCueTime > 0, "the camera returns before movement and arrival cues resume");
        Assert(SevenTutorialPrompt().key == "A" && SevenTutorialPrompt().second == "D",
            "the spawn introduces movement");
        SevenWalk(room.entryX);
        Assert(sevenStage == 1 && sevenCutTime == 0, "the left entrance does not send the player back");

        float drainSeam = SevenMapCatalog.OutskirtsX(2010);
        float drainTop = SevenMapCatalog.OutskirtsY(2853);
        PlaceSevenPlayer(drainSeam + .65f, drainTop);
        SevenInput(-1, dodge: true);
        for (int i = 0; i < 28; i++) SevenInput(-1);
        Assert(grounded && x >= drainSeam + tuning.playerHalfWidth - .01f && Mathf.Abs(y - drainTop) < .02f,
            "dashing back into the higher ground meets a solid wall and cannot slip below it");
        PlaceSevenPlayer(room.startX, room.startY);

        Rect bank = room.obstacles[0];
        SevenWalk(bank.xMin - tuning.playerHalfWidth - .01f);
        SevenWait(24);
        Assert(y < bank.yMax - .6f, "the shallow drain has a safe floor");
        for (int i = 0; i < 25; i++) SevenInput(1);
        Assert(x <= bank.xMin - tuning.playerHalfWidth + .01f, "running into the drain bank requires a jump");
        for (int index = 0; index < room.obstacles.Count - 1; index++)
        {
            Rect ledge = room.obstacles[index];
            SevenWalk(ledge.xMin - tuning.playerHalfWidth - .01f);
            SevenWait(30);
            SevenInput(1, jump: true, held: true);
            for (int i = 0; i < 13; i++) SevenInput(1, held: true);
            for (int i = 0; i < 44; i++) SevenInput(held: true);
            Assert(grounded && Mathf.Abs(y - ledge.yMax) < .02f, "the player can land on the next authored ledge");
        }

        Rect rooftop = room.obstacles[room.obstacles.Count - 2];
        Rect island = room.obstacles[room.obstacles.Count - 1];
        SevenWalk(rooftop.xMax - .42f);
        SevenInput(1, jump: true, held: true);
        for (int i = 0; i < 32; i++) SevenInput(1, held: true);
        for (int i = 0; i < 40; i++) SevenInput(held: true);
        Assert(grounded && Mathf.Abs(y - island.yMax) < .02f, "jumping across the first gap reaches the isolated platform");
        SevenWalk(island.xMax - .42f);
        SevenInput(1, jump: true, held: true);
        for (int i = 0; i < 32; i++) SevenInput(1, held: true);
        for (int i = 0; i < 48; i++) SevenInput(held: true);
        Assert(grounded && x > island.xMax && y < island.yMax, "jumping off the platform reaches the maintenance approach");

        Rect pipe = room.tunnels[0];
        for (int i = 0; i < 180 && !sevenOutskirtsLessonOpen; i++) SevenInput(1);
        Assert(sevenOutskirtsLessonOpen && x < pipe.xMin, "the first approach opens the pipe lesson before the obstacle");
        Assert(SevenTutorialPrompt() == ("S", "Shift", true), "the pipe lesson shows the crouch and dodge keys above the hero");
        float lessonX = x, lessonY = y, lessonClock = clock;
        SevenInput(1, jump: true, dodge: true, interact: true, enterDoor: true);
        Assert(x == lessonX && y == lessonY && clock == lessonClock && sevenOutskirtsLessonOpen,
            "the lesson freezes the world and blocks gameplay inputs");
        CloseSevenOutskirtsLesson();
        Assert(!interactPressed && !sevenDoorEnterPressed && sevenCutTime == 0 &&
            (sevenLessons & SevenOutskirtsPipeRead) != 0, "closing the lesson consumes the interaction and remembers it");
        Assert(SevenTutorialPrompt() == ("S", "Shift", true), "the overhead chord remains after closing the pipe lesson");
        for (int i = 0; i < 100; i++) SevenInput(1);
        Assert(x <= pipe.xMin - tuning.playerHalfWidth + .02f && grounded && !sevenLow,
            "standing is blocked at the edge below the pipe");
        SevenInput(1, jump: true, held: true);
        for (int i = 0; i < 58; i++) SevenInput(1, held: true);
        Assert(x <= pipe.xMin - tuning.playerHalfWidth + .02f, "jumping cannot bypass the pipe");
        SevenWalk(pipe.xMin + 1, true);
        SevenWait(6);
        Assert(SevenTutorialPrompt().key == null, "the overhead chord clears after the hero enters the pipe");
        Assert(sevenLow && PlayerBody().height < 1, "releasing crouch inside keeps the player in the low stance");
        SevenInput(crouch: true, attack: true);
        VisualSeven();
        Assert(sevenLow && atk >= 0 && animState == "Attack1" && PlayerAttack().yMax < pipe.yMin,
            "the low slash still works under the pipe");
        float pipeStep = SevenMapCatalog.OutskirtsX(SevenMapCatalog.OutskirtsPipeStepPixel);
        SevenWalk(pipeStep + .65f, true);
        SevenWait(12);
        Assert(grounded && !sevenLow && PlayerBody().height == tuning.playerBodyHeight &&
            x < SevenMapCatalog.OutskirtsX(SevenMapCatalog.OutskirtsPipeEndPixel),
            "the hero can stand before the visible end of the pipe");
        SevenInput(jump: true, held: true);
        Assert(PlayerBody().yMax <= room.tunnels[1].yMin + .01f,
            "the raised rear pipe still blocks upward motion");
        SevenWait(12);
        SevenWalk(pipe.xMax + 1f, true);
        Assert(x > pipe.xMax && !sevenOutskirtsLessonOpen, "the player can crouch through and exit without a second lesson");

        RetrySeven();
        Assert(!SevenOutskirtsIntroPlaying && (sevenLessons & SevenOutskirtsPipeRead) != 0,
            "retry keeps the completed lesson and does not replay the cinematic");
        PlaceSevenPlayer(pipe.xMin - .55f, SevenMapCatalog.OutskirtsY(2623));
        SevenInput(1, crouch: true, dodge: true);
        for (int i = 0; i < 100 && x < pipe.xMax; i++) SevenInput(1, crouch: true);
        Assert(sevenSlide && x >= pipe.xMax && !sevenOutskirtsLessonOpen,
            "one slide carries the player across the low part of the pipe while holding crouch");
        for (int i = 0; i < 10 && sevenSlide; i++) SevenInput(1, crouch: true);
        Assert(!sevenSlide, "the slide releases as the player clears the pipe");
        SevenWalk(pipe.xMax + .8f, true);
        SevenWalk(pipeStep - .65f, true);
        Assert(grounded && Mathf.Abs(y - SevenMapCatalog.OutskirtsY(2623)) < .02f,
            "crouching back over the pipe's small step stays on solid ground");
        SevenWalk(pipe.xMax + .8f, true);
        SevenPortal(2, "the lit maintenance entrance leads to stage 2");
    }

    void VerifySevenCrateReach()
    {
        BeginSevenWithControlsForVerification();
        OpenSevenRoom(2);
        var chef = SevenCurrent.enemies.Find(e => e.foe.hp > 0 && !e.ranged);
        var shooter = SevenCurrent.enemies.Find(e => e.ranged);
        const float ppu = SevenMapCatalog.StagePixelsPerUnit;
        float left = SevenArtLeft(SevenCurrent);
        float ground = SevenCurrent.startY;
        float reach = tuning.enemyAttackReach + tuning.playerHalfWidth;
        float top = ground + tuning.enemyAttackBottom + tuning.enemyAttackHeight - tuning.playerBodyBottom;
        PlaceSevenPlayer(left + 980 / ppu, top - .01f);
        chef.foe.x = x - reach - .01f;
        TickSevenEnemy(chef, SevenStep);
        Assert(chef.foe.state == 0 && chef.foe.x > x - reach - .01f,
            "just outside horizontal reach the chef approaches without attacking");
        TickSevenEnemy(chef, SevenStep);
        Assert(chef.foe.state == 1 && chef.foe.face == 1, "a sliver of vertical overlap starts a swing");
        y = top + .01f;
        int hpBeforeJump = hp;
        TickSevenEnemy(chef, tuning.enemyWindup);
        TickSevenEnemy(chef, SevenStep);
        Assert(hp == hpBeforeJump && !chef.foe.ramHit, "jumping clear during windup avoids the hit");

        foreach (var actor in new[] { chef, shooter })
        {
            ResetSevenActor(actor, false);
            var foe = actor.foe;
            PlaceSevenPlayer(left + 860 / ppu, ground + 119 / ppu);
            foe.x = x - 2;
            PresentSeven();
            TickSevenEnemy(actor, SevenStep);
            if (actor.ranged)
            {
                Assert(foe.state == 1 && actor.shooting, "the shooter aims up at the high crate");
                var origin = SevenThrowOrigin(foe);
                var line = SevenThrowDirection(foe);
                var barrier = new Rect(origin + line - Vector2.one * .2f, Vector2.one * .4f);
                SevenCurrent.cover.Add(barrier);
                bool canAim = CanAimSevenShot(foe);
                SevenCurrent.cover.RemoveAt(SevenCurrent.cover.Count - 1);
                Assert(!canAim && CanAimSevenShot(foe), "solid cover intercepts the diagonal path to the crate");
                TickSevenEnemy(actor, SevenEnemyWindup(actor));
                var shot = sevenShots[0];
                var sprite = shot.visual.GetComponent<SpriteRenderer>();
                var edge = shot.visual.GetChild(0).GetComponent<SpriteRenderer>();
                Assert(sprite.sprite == rangedArt.projectile && edge.sprite == sprite.sprite &&
                    edge.enabled && edge.color == EnemyAttackTell.Magenta, "the thrown sprite has a magenta outline");
                Assert(shot.direction.x > 0 && shot.direction.y > 0 && SevenProjectileApproaching(),
                    "the diagonal throw triggers the dodge cue");
                int onCrate = hp;
                for (int i = 0; i < 30 && sevenShots.Count > 0; i++) TickSevenShots(SevenStep);
                Assert(hp < onCrate && sevenShots.Count == 0, "the diagonal throw hits the high crate player");
                ResetSevenActor(actor, false);
            }
            else Assert(foe.state == 0 && !EnemyOverlaps(foe), "the high crate remains above melee reach");

            PlaceSevenPlayer(left + 980 / ppu, ground + 78 / ppu);
            if (actor.ranged)
            {
                foe.x = x - reach - .01f;
                TickSevenEnemy(actor, SevenStep);
                Assert(foe.state == 0 && !actor.shooting && EnemyOverlaps(foe),
                    "a nearby shooter steps into melee range below the crate");
            }
            foe.x = x;
            TickSevenEnemy(actor, SevenStep);
            Assert(foe.state == 1 && !actor.shooting, "an enemy directly below the low crate can swing");
            ResetSevenActor(actor, false);
            foe.x = x + reach - .01f;
            TickSevenEnemy(actor, SevenStep);
            Assert(foe.state == 1 && !actor.shooting && EnemyOverlaps(foe),
                "both enemy types start melee at the edge of reach on the low crate");
            TickSevenEnemy(actor, tuning.enemyWindup);
            int before = hp;
            TickSevenEnemy(actor, SevenStep);
            Assert(hp < before, "the low crate hit connects on the active frame");
        }
    }

    void VerifySevenStageThreeCombat()
    {
        BeginSevenWithControlsForVerification();
        OpenSevenRoom(3);
        var shooter = VerifySevenStageThreeEntry();
        var enemy = shooter.foe;
        // Isolate the shooting platform. The full route tests the spike briefing and jumps.
        sevenWhiteboxSeen |= SevenSpikesRead | SevenHealRead;
        var cover = SevenCurrent.cover.Find(rect => rect.xMax < enemy.x && rect.yMin < enemy.y + SevenShotHeight &&
            rect.yMax > enemy.y + SevenShotHeight);
        Assert(cover.width > 0, "stage 3 has cover in the shooter's line of fire");
        PlaceSevenPlayer(cover.xMin - .8f, enemy.y);
        PresentSeven();
        TickSevenEnemy(shooter, SevenStep);
        Assert(enemy.state == 0 && !shooter.shooting, "the shooter cannot target a player behind cover");
        enemy.face = -1;
        FireSevenShot(enemy);
        int coveredHP = hp;
        Assert(!SevenProjectileApproaching(), "cover suppresses the dodge cue for a blocked shot");
        for (int i = 0; i < 120 && sevenShots.Count > 0; i++) TickSevenShots(SevenStep);
        Assert(sevenShots.Count == 0 && hp == coveredHP, "stage 3 cover stops the projectile");
        PlaceSevenPlayer(enemy.x - 3.5f, enemy.y);
        PresentSeven();
        TickSevenEnemy(shooter, SevenStep);
        Assert(enemy.state == 1 && shooter.shooting, "a clear horizontal shot starts a windup");
        y = cover.yMax;
        TickSevenEnemy(shooter, SevenStep);
        Assert(enemy.state == 1 && shooter.shooting && sevenShots.Count == 0,
            "the shooter adjusts aim as the player rises during windup");
        TickSevenEnemy(shooter, SevenEnemyWindup(shooter));
        var trail = sevenShots[0].trail;
        Assert(!trail.enabled, "reusing a projectile starts with no previous trail");
        Vector2 flight = sevenShots[0].direction;
        Assert(flight.x < 0 && flight.y > 0, "the left-facing throw travels up toward the player");
        y = enemy.y;
        int afterLanding = hp;
        TickSevenShots(SevenStep);
        Vector2 streak = trail.GetPosition(0) - trail.GetPosition(1);
        Assert(trail.enabled && trail.startColor == EnemyAttackTell.Magenta && trail.endColor.a == 0 &&
            trail.startWidth > trail.endWidth && (streak - flight * SevenShotSpeed * SevenStep).sqrMagnitude < .000001f,
            "a tapered magenta trail follows the first step of the diagonal throw");
        Assert(sevenShots[0].direction == flight, "an airborne projectile keeps its release direction");
        for (int i = 0; i < 130 && sevenShots.Count > 0; i++) TickSevenShots(SevenStep);
        Assert(!trail.gameObject.activeInHierarchy, "the trail disappears with the recycled projectile");
        Assert(hp == afterLanding && sevenShots.Count == 0, "dropping under the throw avoids the hit");
        ResetSevenActor(shooter, false);
        int before = hp;
        Assert(shooter.health.Opacity == 0, "stage 3 shooter starts with a hidden bar");
        bool showedShift = false, showedParry = false;
        for (int i = 0; i < 120 && hp == before; i++)
        {
            string key = SevenTutorialPrompt().key;
            showedShift |= key == "Shift";
            showedParry |= key == "K";
            bool incoming = sevenShots.Exists(shot => Vector2.Distance(shot.position, PlayerBody().center) < 1.15f);
            SevenInput(parry: incoming && sevenParry < 0);
        }
        Assert(showedShift && !showedParry, "stage 3 shows Shift for an approaching projectile and never K");
        Assert(hp < before && sevenParry >= 0 && sevenHitStop == SevenPlayerHitStopDuration,
            "K cannot parry a shot and the projectile hit triggers hit stop");
        int projectileHP = hp;
        bool dodged = false;
        for (int i = 0; i < 240 && !dodged && hp == projectileHP; i++)
        {
            bool incoming = sevenShots.Exists(shot => Vector2.Distance(shot.position, PlayerBody().center) < 2.05f);
            SevenInput(dodge: incoming);
            dodged = incoming && sevenShots.Count == 0 && DodgeInvulnerable();
        }
        Assert(dodged && hp == projectileHP, "Shift avoids damage from an incoming projectile");

        PlaceSevenPlayer(enemy.x - 1.2f, enemy.y);
        for (int i = 0; i < 160 && (shooter.shooting || enemy.state != 1); i++) SevenInput();
        Assert(enemy.state == 1 && !shooter.shooting, "the same stage 3 shooter switches to melee at close range");
        before = hp;
        Assert(SevenTutorialPrompt().key != "K", "no K prompt at the start of melee windup");
        SevenInput(parry: true);
        Assert(enemy.state == 1 && hp == before, "early K does not interrupt the melee windup");
        for (int i = 0; i < 70 && enemy.state == 1 && enemy.t < tuning.enemyWindup - .19f; i++) SevenInput();
        Assert(SevenTutorialPrompt().key == "K", "stage 3 shows K in melee range");
        SevenInput(parry: true);
        Assert(enemy.state == 3 && hp == before && sevenParry >= .25f && SevenTutorialPrompt().key != "K",
            "K during the melee cue parries immediately and clears the cue");
        int meleeHP = enemy.hp;
        for (int i = 0; i < 120 && sevenParry >= 0; i++) SevenInput();
        Assert(sevenParry < 0 && SevenTutorialPrompt().key != "J" && !message.Contains("按 J"),
            "recovery and tutorial feedback do not request the attack key");
        SevenInput(crouch: true, attack: true);
        for (int i = 0; i < 14 && enemy.hp == meleeHP; i++) SevenInput(crouch: true);
        Assert(sevenLow && enemy.hp < meleeHP, "crouched J lands a recovery counterattack");
        Assert(shooter.health.Opacity == 1 && shooter.health.Trail == meleeHP, "a hit reveals the bar with its pre-hit yellow trail");
        float contactX = x, contactAttack = atk, contactEnemyTime = enemy.t;
        for (int i = 0; i < 5; i++) SevenInput(-1, crouch: true);
        Assert(x == contactX && atk == contactAttack && enemy.t == contactEnemyTime,
            "enemy hit freezes both fighters for 0.10 seconds");
        SevenInput(-1, crouch: true);
        Assert(x < contactX, "movement returns on the next simulation step after hit stop");
    }

    void VerifySevenKeyReturnSave()
    {
        Assert(sevenStage == 5 && sevenHasIdCard && sevenBacktracking && !CanReadNewRecorder(),
            "receiving the card starts the walking return without leaving the office");
        SevenWalk(SevenCurrent.lastX);
        Assert(sevenStage == 5 && sevenCutTime == 0, "there is no teleport at the far end after receiving the card");
        Assert(SaveSevenManually(3), "the card return can be saved in a manual slot");
        var returnSave = ReadSevenSlot(3, out _);
        Assert(returnSave.keyReturn, "manual save records the unfinished walking return");
        LoadSevenSnapshot(returnSave, false);
        Assert(sevenStage == 5 && sevenBacktracking && sevenHasIdCard && !sevenDoorOpen,
            "loading a card-return save resumes on the walking route");
    }

    void VerifySevenReturnReentry()
    {
        SevenPortal(3, "revisit stage 3 through the right portal after clearing the return guards");
        Assert(sevenBacktracking && sevenHasIdCard && SevenClear() &&
            SevenCurrent.enemies.TrueForAll(e => e.foe.hp == 0 && !e.foe.root.gameObject.activeSelf),
            "neither stage 3 wave respawns on re-entry");
        SevenWhiteboxBack(2);
        Assert(SevenClear() && sevenHasIdCard, "the defeated stage 2 guards stay down on re-entry");
    }

    void VerifySevenLethalPalm()
    {
        var enemy = SevenCurrent.enemies[0].foe;
        hp = tuning.r07PalmDamage;
        inv = 0;
        x = enemy.x + 1.4f;
        y = enemy.y;
        BeginR07Move(enemy, R07Move.Palm, 1);
        enemy.t = R07PalmStart - SevenStep * .5f;
        SevenInput();
        Assert(hp == 0 && sevenHitStop == SevenPlayerHitStopDuration,
            "a lethal R-07 palm strike still triggers hit stop");
        SevenWait(6);
        Assert(sevenHitStop == 0, "lethal hit stop still expires before retry");
    }

    void VerifySevenArenaCoin()
    {
        var arenaCoin = coins.Find(coin => coin.stage == 7);
        if (!arenaCoin.taken)
        {
            SevenWalk(arenaCoin.spot.x);
            SevenInput(jump: true, held: true);
            for (int i = 0; i < 45 && !arenaCoin.taken; i++) SevenInput(held: true);
            SevenWait(35);
        }
        Assert(arenaCoin.taken, "the arena coin is reachable with normal controls");
    }

    IEnumerator VerifySeven()
    {
        while (!PrepareSevenUnderground()) yield return null;
        VerifySevenTitle();
        VerifySevenMainEntrance();
        VerifySevenDifficulty();
        VerifySevenInterface();
        VerifySevenSavePointAnimation();
        VerifySevenLamps();
        VerifyBasementStairs();
        VerifySevenOneWayProps();
        VerifySevenKeyAndDoorPrompts();
        VerifySevenPauseDialogBackdrop();
        VerifySevenParryFeedback();
        VerifySevenTravelPresentation();
        VerifySevenCoins();
        VerifySevenHealthDisplays();
        VerifySevenActionCancels();
        VerifySevenEnemyHitFeedback();
        VerifySevenSlashCombo();
        VerifySevenSlashColors();
        VerifySevenInterruptedSlash();
        VerifySevenAirCombo();
        VerifySevenCamera();
        VerifySevenEncounterFraming();
        VerifySevenCoyoteJump();
        VerifySevenSpikes();
        VerifySevenCrateReach();
        VerifySevenStageThreeCombat();
        VerifySevenOutskirts();
        yield return null;

        SevenWalk(SevenCurrent.doorPosition.x);
        SevenInput(interact: true, enterDoor: true);
        Assert(!sevenDoorOpen && sevenCutTime == 0 && sevenBriefing == SevenBriefing.LockedDoor,
            "D1 stays locked before the ID card handoff");
        AdvanceSevenBriefing();
        VerifySevenLoadingFight(false);
        SevenPortal(3, "room 2 to room 3");
        yield return null;

        yield return VerifySevenRouteFromStageThree(reloadSaves: true);
        Debug.Log($"SEVEN_VERIFY_OK checks={passedChecks} failed={failedChecks}");
        Application.Quit(failedChecks == 0 ? 0 : 2);
    }
}
