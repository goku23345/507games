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
        Assert(hp == tuning.playerHP - spikes.damage && sevenHitStop == SevenPlayerHitStopDuration &&
            cam.transform.position != before, "active spikes damage the player and trigger hit stop and shake");
        float phaseAtImpact = spikeTime;
        SevenWait(6);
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

        bool edgesContained = true;
        foreach (float aspect in new[] { 4f / 3f, 16f / 9f, 32f / 9f })
        {
            cam.aspect = aspect;
            for (int stage = 1; stage <= 7; stage++)
            {
                OpenSevenRoom(stage);
                float left = SevenCurrent.entryX - SevenPortalCameraPadding;
                float right = SevenCurrent.hasExit ? SevenCurrent.portalX + SevenPortalCameraPadding : SevenCurrent.lastX;
                if (stage == 1)
                {
                    left -= 1.25f;
                    right += 2.6f;
                }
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

    void VerifySevenEncounterFraming()
    {
        BeginSevenWithControlsForVerification();
        foreach (float aspect in new[] { 4f / 3f, 16f / 9f, 21f / 9f })
        {
            cam.aspect = aspect;
            OpenSevenRoom(3);
            var melee = SevenCurrent.enemies[0].foe;
            PlaceSevenPlayer(1, 0);
            melee.x = 17;
            PresentSeven();
            bool bothInFrame = SevenCameraContainsFighter(x, y, 2.5f) && SevenCameraContainsFighter(melee.x, melee.y, 2.8f);

            OpenSevenRoom(7);
            var boss = SevenCurrent.enemies[0].foe;
            bossEngaged = true;
            PlaceSevenPlayer(119.1f, -18);
            boss.x = 157.3f;
            boss.y = -13.6f;
            PresentSeven();
            bothInFrame &= SevenCameraContainsFighter(x, y, 2.5f) && SevenCameraContainsFighter(boss.x, boss.y, 3.3f);
            boss.x = 118.7f;
            boss.y = -18;
            PlaceSevenPlayer(157.5f, -13.6f);
            PresentSeven();
            bothInFrame &= SevenCameraContainsFighter(x, y, 2.5f) && SevenCameraContainsFighter(boss.x, boss.y, 3.3f);
            Assert(bothInFrame, $"both fighters stay on screen at opposite sides and tiers, aspect {aspect:F2}");
        }
        cam.ResetAspect();
        BeginSevenWithControlsForVerification();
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
        OpenSevenRoom(2);
        PlaceSevenPlayer(9.98f, 0);
        for (int i = 0; i < 5 && grounded; i++) SevenInput(1);
        Assert(!grounded && vy < 0, "walking off the platform begins a fall");
        SevenWait(14);
        SevenInput(jump: true, held: true);
        Assert(!grounded && vy > 0 && coyote == 0, "a jump near the end of the 0.3-second grace period succeeds");
        float risingSpeed = vy;
        SevenInput(jump: true, held: true);
        Assert(vy < risingSpeed, "leaving the platform grants only one jump");

        PlaceSevenPlayer(9.98f, 0);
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
        SevenWalk(coins[1].spot.x);
        Assert(coinsTaken == 2 && coinBursts.Count == 1, "separate pickups each cause their own burst");
        RetrySeven();
        Assert(coinsTaken == 2 && CoinStateConsistent() && coinBursts.Count == 0, "retry keeps collected coins and clears stale bursts");
        LoadSevenSnapshot(snapshot, false);
        Assert(coinsTaken == 1 && first.taken && !coins[1].taken && CoinStateConsistent(),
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
        BeginSevenWithControlsForVerification();
    }

    void VerifySevenKeyAndDoorPrompts()
    {
        BeginSevenWithControlsForVerification();
        OpenSevenRoom(2);
        Vector2 door = SevenCurrent.doorPosition;
        PlaceSevenPlayer(door.x, door.y);
        SevenWait(12);
        Assert(sevenDoorPromptPower == 1 && SevenUndergroundDoorPrompt() == ("檢查地下門", "F"),
            "D1 offers inspection by its whitebox frame");
        SevenInput(interact: true, enterDoor: true);
        Assert(!sevenDoorOpen && sevenCutTime == 0 && sevenBriefing == SevenBriefing.LockedDoor,
            "D1 opens a blocking prompt before the key");
        AdvanceSevenBriefing();
        sevenHasKey = true;
        SevenInput(interact: true, enterDoor: true);
        Assert(SevenUndergroundDoorOpening && sevenCutTime == 0, "F unlocks without accepting simultaneous W");
        SevenInput(enterDoor: true);
        Assert(sevenCutTime == 0, "W is ignored during the opening animation");
        SevenWait(45);
        Assert(SevenUndergroundDoorReady && !SevenCurrent.doorVisual.gameObject.activeSelf, "D1 opening clears the panel");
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
        RequestSevenRestart();
        Assert(sevenScreen == SevenScreen.Confirm && paused && !SevenUsesOpeningBackdrop(sevenScreen),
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
        RequestSevenRestart();
        Assert(sevenScreen == SevenScreen.Confirm && sevenConfirmOverMain && SevenUsesOpeningBackdrop(sevenScreen),
            "Restart from Main keeps the main menu artwork behind its confirmation");
        BackSevenScreen();
        BeginSevenWithControlsForVerification();
    }

    void VerifySevenParryFeedback()
    {
        BeginSevenWithControlsForVerification();
        OpenSevenRoom(3);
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
        BeginSeven(false);
        SevenWait(225);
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
        SevenWait(115);
        Assert(sevenStageTitleTime == 0 && sevenDirectionCueTime == 0, "the arrival cues time out during play");

        OpenSevenRoom(5);
        Assert(SevenRouteDirection() == 1, "the key room initially points toward the key");
        PlaceSevenPlayer(SevenCurrent.key.position.x, .48f);
        InteractSeven();
        Assert(sevenHasKey && SevenRouteDirection() == -1 && sevenDirectionCueTime == SevenDirectionCueDuration,
            "taking the key triggers the left-side return cue");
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

    IEnumerator VerifySeven()
    {
        while (!PrepareSevenUnderground()) yield return null;
        VerifySevenTitle();
        VerifySevenMainEntrance();
        VerifySevenDifficulty();
        VerifySevenInterface();
        VerifySevenSavePointAnimation();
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
        VerifySevenOutskirts();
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
        Assert(hp < before && sevenParry >= 0 && sevenHitStop == SevenPlayerHitStopDuration,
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
        // The intro can finish while the player remains outside the boss's initial reach.
        SevenWait(320);
        Assert(hp == tuning.playerHP && bossEngaged, "R-07 engages without a room-wide hit");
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
        RetrySeven();
        Assert(sevenStage == 7 && hp == tuning.playerHP && sevenGel == SevenMaximumGel,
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
            bool danger = enemy.state == 1 && enemy.t >= BossWindup(enemy) - .17f;
            bool charge = danger && !BossIsBeam(enemy) && distance < 4.4f;
            bool fightOnHigherTier = enemy.y > y + .7f && distance < 2.7f;
            float move = close && face == dir ? 0 : dir;
            if (enemy.state == 1 && BossIsBeam(enemy) && danger)
            {
                Rect column = BossDanger(enemy);
                if (column.Overlaps(PlayerBody())) move = x < column.center.x ? -1 : 1;
            }
            int beforeBossHit = enemy.hp;
            SevenInput(move, jump: grounded && fightOnHigherTier, held: true, dodge: charge,
                attack: close && same && enemy.state == 3);
            if (enemy.hp < beforeBossHit)
                bossTrailObserved |= boss.health.Trail >= beforeBossHit;
            boss.health.Tick(SevenStep, enemy.maxHP);
        }
        Assert(bossTrailObserved, "actual Boss damage leaves the previous health in the yellow trail");
        Assert(enemy.hp == 0 && hp > 0 && SevenExitOpen(), $"defeat Boss and open portal, hp={hp}, boss={enemy.hp}, x={x:F2}, y={y:F2}");
        VerifySevenCombatStatus();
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
