using UnityEngine;

public partial class KnightLevel
{
    const float R07ShockRelease = .483f, R07ShockSpeed = 14f, R07ShockLifetime = 3.8f;
    const float R07UltimateRelease = 1.235f, R07UltimateEnd = 3.235f, R07CannonTravelTime = .133f;
    const float R07CannonTick = .10f, R07ImpactShakeDuration = .30f;
    const float R07CannonHitStop = .04f, R07WallFallPoseDuration = .24f, R07WallGetUpDuration = .66f;
    const int R07CannonDamage = 2, R07CannonPulses = 20;
    const float R07ShotRadius = .32f;
    static readonly Vector2 R07ShockAnchor = new Vector2(45, 78) / R07View.PixelsPerUnit;
    static readonly Vector2 R07CannonAnchor = new Vector2(79, 51) / R07View.PixelsPerUnit;
    float r07ShakeRemaining, r07ShakeStrength;
    float r07KnockAge, r07KnockDuration, r07KnockFrom, r07KnockTo;
    float r07LegacyHitStop, r07WallRecoveryAge;
    int r07KnockDirection;
    Foe r07WallSlamBoss;
    bool r07CannonHitFlash, r07AxeAirborne, r07RadialKnockback;
    const float R07AxeKnockSpeed = 14f, R07AxeWallMaxTravelTime = .62f, R07AxeLaunchSpeed = 12.9f;
    enum R07WallRecovery { None, Falling, GettingUp }
    R07WallRecovery r07WallRecovery;
    bool R07KnockbackActive => r07KnockAge < r07KnockDuration;
    bool R07WallControlLocked => r07WallSlamBoss != null || r07WallRecovery != R07WallRecovery.None;
    bool R07ControlLocked => R07WallControlLocked || r07AxeAirborne;

    void BossWallFaces(out float left, out float right)
    {
        left = sevenActive ? SevenBossBarrierX - .31f : 118.1f;
        right = sevenActive ? SevenCurrent.lastX : 158f;
    }

    void BossWallImpact(Foe boss, Rect area, int slots)
    {
        BossWallFaces(out float left, out float right);
        if (area.xMin <= left && area.xMax >= left)
            BossSurfaceImpact(boss, 1 << slots, new Vector2(left, area.center.y), -1);
        if (area.xMax >= right && area.xMin <= right)
            BossSurfaceImpact(boss, 2 << slots, new Vector2(right, area.center.y), 1);
    }

    void BossSurfaceImpact(Foe boss, int flag, Vector2 point, int facing)
    {
        if ((boss.bossSurfaceHits & flag) != 0) return;
        boss.bossSurfaceHits |= flag;
        boss.r07.AddImpact("wall-fracture", point, facing);
    }

    void BossAxeSurfaceImpacts(Foe boss, float before)
    {
        BossWallFaces(out float left, out float right);
        float start = BossAxeAngle(before), end = BossAxeAngle(boss.t);
        BossAxeWallImpact(boss, left, -1, 4, start, end);
        BossAxeWallImpact(boss, right, 1, 8, start, end);
        if (!BossInWindow(before, boss.t, R07AxeImpact, R07AxeEnd)) return;
        BossWallImpact(boss, BossAxeGroundBox(boss), 2);
        if (before < R07AxeImpact)
        {
            float impactX = Mathf.Clamp(boss.x + boss.face * R07AxeGroundX, left, right);
            float impactY = BossSupport(impactX, boss.y);
            if (boss.y - impactY <= .15f)
            {
                boss.r07.AddImpact("ground-impact-crater", new Vector2(impactX, impactY), boss.face, 7);
                R07ImpactShake(.28f);
            }
        }
    }

    void BossAxeWallImpact(Foe boss, float wall, int direction, int flag, float start, float end)
    {
        float offset = wall - boss.x;
        if (Mathf.Abs(offset) > R07AxeRadius) return;
        float edgeAngle = Mathf.Acos(offset * boss.face / R07AxeRadius);
        if (direction == boss.face ? start > edgeAngle : end < edgeAngle) return;
        Vector2 spoke = BossAxeSpoke(boss, Mathf.Clamp(edgeAngle, start, end));
        float impactY = BossAxePivot(boss).y + spoke.y * Mathf.Clamp01(offset / spoke.x);
        BossSurfaceImpact(boss, flag, new Vector2(wall, impactY), direction);
    }

    static Vector2 BossMuzzle(Foe boss, Vector2 offset) => new Vector2(boss.x + offset.x * boss.face, boss.y + offset.y);

    Rect BossCannonBox(Foe boss) => BossCannonBox(boss, boss.t);

    Rect BossCannonBox(Foe boss, float age)
    {
        BossWallFaces(out float left, out float right);
        Vector2 muzzle = BossMuzzle(boss, R07CannonAnchor);
        float wall = boss.face > 0 ? right : left;
        muzzle.x = Mathf.Clamp(muzzle.x, left, right);
        float tip = age < R07UltimateRelease ? wall :
            Mathf.Lerp(muzzle.x, wall, (age - R07UltimateRelease) / R07CannonTravelTime);
        return Rect.MinMaxRect(Mathf.Min(muzzle.x, tip), muzzle.y - .43f,
            Mathf.Max(muzzle.x, tip), muzzle.y + .44f);
    }

    void BossCannonDamage(Foe boss, float before, Rect player)
    {
        int first = Mathf.Max(1, Mathf.FloorToInt((before - R07UltimateRelease + .00001f) / R07CannonTick) + 1);
        int last = Mathf.Min(R07CannonPulses, Mathf.FloorToInt((boss.t - R07UltimateRelease + .00001f) / R07CannonTick));
        for (int pulse = first; pulse <= last && hp > 0; pulse++)
        {
            float age = R07UltimateRelease + pulse * R07CannonTick;
            if (inv > 0 || !BossCannonBox(boss, age).Overlaps(player) || EvadeContact()) continue;
            ApplyPlayerDamage(R07CannonDamage, fromEnemy: true, sustained: true);
            if (boss.bossHits == 0)
            {
                boss.bossHits = 1;
                if (sevenActive) BeginSevenHurt(hitStop: false);
            }
            BeginR07SkillHitStop(R07CannonHitStop);
            r07CannonHitFlash = true;
            message = "R-07 變形雷射炮 命中 -" + R07CannonDamage;
            if (sevenActive) SevenMessage(message, SevenNotice.Warning);
            Debug.Log("R07_HIT Ultimate pulse=" + pulse + " damage=" + R07CannonDamage);
        }
    }

    void BeginR07SkillHitStop(float duration)
    {
        if (sevenActive) sevenHitStop = Mathf.Max(sevenHitStop, duration);
        else r07LegacyHitStop = Mathf.Max(r07LegacyHitStop, duration);
        previousX = x;
        previousY = y;
    }

    void R07ImpactShake(float strength)
    {
        r07ShakeStrength = strength;
        r07ShakeRemaining = R07ImpactShakeDuration;
    }

    Vector2 R07CameraOffset(Foe boss)
    {
        float decay = r07ShakeRemaining / R07ImpactShakeDuration;
        float age = R07ImpactShakeDuration - r07ShakeRemaining;
        Vector2 offset = new Vector2(Mathf.Cos(age * 81f) * .75f, Mathf.Sin(age * 97f + .7f)) *
            (r07ShakeStrength * decay * decay);
        if (boss == null || boss.hp <= 0 || BossMove(boss) != R07Move.Ultimate ||
            boss.t < R07UltimateRelease || boss.t >= R07UltimateEnd) return offset;
        float firing = boss.t - R07UltimateRelease;
        float kick = .29f * Mathf.Exp(-firing * 7.4f);
        float pressure = Mathf.Lerp(.18f, .115f, firing / .30f) * (.92f + .08f * Mathf.Cos(firing * 12f));
        float x = -boss.face * kick * Mathf.Cos(firing * 29f) + Mathf.Sin(firing * 49f) * pressure;
        float y = Mathf.Sin(firing * 64f + .51f) * pressure * .82f;
        return offset + new Vector2(x, y);
    }

    void BeginR07Knockback(Foe boss, int segment, bool launch)
    {
        if (R07ControlLocked) return;
        R07Move move = BossMove(boss);
        float distance = move switch
        {
            R07Move.Palm => 1.9f,
            R07Move.Sweep => 1.65f,
            R07Move.Ram => 2.6f,
            R07Move.RamAxe => segment == 1 ? 2.6f : 3.3f,
            _ => 0
        };
        if (distance == 0) return;

        bool radialAxe = move == R07Move.RamAxe && segment == 2 && !launch;
        Vector2 radialVelocity = Vector2.zero;
        if (radialAxe)
        {
            Vector2 offset = new Vector2(x - boss.x, y - boss.y);
            radialVelocity = (offset.sqrMagnitude > .0001f ? offset.normalized : Vector2.left * boss.face) *
                R07AxeKnockSpeed;
        }
        int direction = radialAxe ? (Mathf.Abs(radialVelocity.x) < .001f ? -boss.face : radialVelocity.x < 0 ? -1 : 1) :
            move == R07Move.RamAxe && segment == 2 ? (x < boss.x ? -1 : 1) : boss.face;
        bool windSlam = move == R07Move.Sweep && segment == 2;
        BossWallFaces(out float leftWall, out float rightWall);
        float left = Mathf.Max(leftWall + tuning.playerHalfWidth, sevenActive ? SevenBossBarrierX : 118.5f);
        float right = Mathf.Min(rightWall - tuning.playerHalfWidth, sevenActive ? SevenCurrent.lastX : 157.5f);
        r07KnockFrom = x;
        r07KnockDirection = direction;
        r07KnockTo = windSlam || radialAxe ? (direction < 0 ? left : right) : Mathf.Clamp(x + direction * distance, left, right);
        float wallDistance = Mathf.Abs(r07KnockTo - x);
        r07KnockAge = 0;
        r07KnockDuration = .20f;
        if (move == R07Move.RamAxe && segment == 1)
        {
            // Carry the shoulder victim just ahead of the blade until the upward swing starts.
            BossBounds(out float bossLeft, out float bossRight);
            float travel = boss.bossRamScale * BossClip(boss).Motion(R07AxeStart) / R07View.PixelsPerUnit;
            float endX = Mathf.Clamp(boss.bossOrigin + travel * boss.face, bossLeft, bossRight);
            r07KnockTo = Mathf.Clamp(endX + boss.face * 1.35f, left, right);
            r07KnockDuration = Mathf.Max(SevenStep, R07AxeStart - boss.t + SevenStep);
        }
        if (windSlam) r07KnockDuration = Mathf.Clamp(wallDistance / 52f, .16f, .66f);
        else if (radialAxe)
            r07KnockDuration = Mathf.Clamp(wallDistance / Mathf.Max(2f, Mathf.Abs(radialVelocity.x)),
                SevenStep, R07AxeWallMaxTravelTime);
        r07RadialKnockback = radialAxe;
        r07WallSlamBoss = windSlam || radialAxe ? boss : null;
        coyote = buffer = 0;
        if (sevenActive)
        {
            CancelSevenDodge();
            sevenParry = -1;
        }
        else roll = atk = -1;
        if (windSlam)
        {
            // Preserve some height on reaching either wall so the drop reads even after a long launch.
            float flight = r07KnockDuration;
            vy = Mathf.Max(vy, .62f / flight + .5f * gravity * (flight + SevenStep));
            grounded = false;
        }
        else if (launch)
        {
            r07AxeAirborne = true;
            vy = Mathf.Max(vy, R07AxeLaunchSpeed);
            grounded = sevenLow = false;
        }
        else if (radialAxe)
        {
            float horizontalSpeed = wallDistance / r07KnockDuration;
            float speedUp = Mathf.Max(1, horizontalSpeed / Mathf.Max(2f, Mathf.Abs(radialVelocity.x)));
            vy = Mathf.Clamp(radialVelocity.y * speedUp, -R07AxeKnockSpeed, R07AxeKnockSpeed);
            if (vy > 0) grounded = sevenLow = false;
        }
    }

    float R07KnockbackTravel(float dt)
    {
        r07KnockAge = Mathf.Min(r07KnockDuration, r07KnockAge + dt);
        float progress = r07KnockAge / r07KnockDuration;
        float eased = r07RadialKnockback ? progress : 1 - (1 - progress) * (1 - progress);
        return Mathf.Lerp(r07KnockFrom, r07KnockTo, eased) - x;
    }

    void FinishR07Knockback()
    {
        if (R07KnockbackActive || r07WallSlamBoss == null) return;
        Foe boss = r07WallSlamBoss;
        r07WallSlamBoss = null;
        if (Mathf.Abs(x - r07KnockTo) > .02f) return;
        int direction = r07KnockDirection;
        BossWallFaces(out float left, out float right);
        boss.r07.AddImpact("wall-fracture", new Vector2(direction > 0 ? right : left, PlayerBody().center.y), direction);
        r07WallRecovery = R07WallRecovery.Falling;
        r07WallRecoveryAge = 0;
        face = -direction;
        vy = Mathf.Min(vy, -1.3f);
        R07ImpactShake(.39f);
        if (sevenActive)
        {
            SevenSound(SevenTone.Hit);
            SevenMessage((r07RadialKnockback ? "火斧" : "風神") + " · 撞牆", SevenNotice.Warning);
        }
        Debug.Log("R07_WALL_SLAM direction=" + direction + " x=" + x);
    }

    void TickR07WallRecovery(float dt)
    {
        r07WallRecoveryAge += dt;
        if (r07WallRecovery == R07WallRecovery.Falling && grounded)
        {
            r07WallRecovery = R07WallRecovery.GettingUp;
            r07WallRecoveryAge = 0;
        }
        else if (r07WallRecovery == R07WallRecovery.GettingUp && r07WallRecoveryAge + .0001f >= R07WallGetUpDuration)
        {
            r07WallRecovery = R07WallRecovery.None;
            sevenHurtRemaining = 0;
            if (sevenActive) sevenHeroLandedAt = -1;
        }
    }

    void SampleR07WallRecovery()
    {
        bool falling = r07WallRecovery == R07WallRecovery.Falling;
        SampleHeroPose(falling ? "WallFall" : "WallGetUp",
            r07WallRecoveryAge / (falling ? R07WallFallPoseDuration : R07WallGetUpDuration));
    }

    void FinishR07AxeLaunch()
    {
        if (!r07AxeAirborne || !grounded) return;
        r07AxeAirborne = false;
        r07KnockAge = r07KnockDuration;
        sevenHurtRemaining = 0;
    }

    void SampleR07AxeLaunch() => SampleHeroPose("Hurt", vy > 0 ? .30f : .59f);

    void ClearR07PlayerReaction()
    {
        r07ShakeRemaining = r07KnockDuration = r07KnockAge = 0;
        r07LegacyHitStop = r07WallRecoveryAge = 0;
        r07WallSlamBoss = null;
        r07WallRecovery = R07WallRecovery.None;
        r07CannonHitFlash = false;
        r07AxeAirborne = r07RadialKnockback = false;
    }

    void PresentR07Cannon(Foe boss, float age)
    {
        const float fireFrameAge = .5f, sustainFrameAge = 19f / 30f, collapseFrameAge = 37f / 30f;
        float firingAge = age - R07UltimateRelease;
        float atlasAge = firingAge < 0 ? fireFrameAge + firingAge :
            firingAge < R07CannonTravelTime ? Mathf.Lerp(fireFrameAge, sustainFrameAge, firingAge / R07CannonTravelTime) :
            age < R07UltimateEnd ? Mathf.Lerp(sustainFrameAge, collapseFrameAge, Mathf.InverseLerp(
                R07UltimateRelease + R07CannonTravelTime, R07UltimateEnd, age)) : collapseFrameAge + age - R07UltimateEnd;
        Vector2 actualMuzzle = BossMuzzle(boss, R07CannonAnchor);
        BossWallFaces(out float left, out float right);
        float wall = boss.face > 0 ? right : left;
        float width = Mathf.Max(0, (wall - actualMuzzle.x) * boss.face);
        if (firingAge < 0)
        {
            float progress = Mathf.InverseLerp(-R07WarningSeconds, R07UltimateRelease, age);
            boss.r07.ShowCannonCharge(BossCannonBox(boss), actualMuzzle, progress);
        }
        // Charge art uses the atlas length. After release only the beam shaft stretches toward the wall.
        boss.r07.ShowCannon(atlasAge, actualMuzzle, firingAge < 0 ? 348f / R07View.PixelsPerUnit : width,
            new Vector2(boss.bossOrigin, boss.bossOriginY), firingAge, boss.face);
    }

    void TickR07Shockwave(Foe boss, float before)
    {
        if (before < R07ShockRelease && boss.t >= R07ShockRelease)
        {
            Vector2 muzzle = BossMuzzle(boss, R07ShockAnchor);
            BossWallFaces(out float left, out float right);
            muzzle.x = Mathf.Clamp(muzzle.x, left, right);
            Rect player = PlayerBody();
            Vector2 aim = player.center - muzzle;
            aim.x = boss.face * Mathf.Max(.75f, boss.face * aim.x);
            boss.bossShotPosition = muzzle;
            boss.bossShotVelocity = aim.normalized * R07ShockSpeed;
            boss.bossShotActive = true;
            boss.bossNextTrail = R07ShockRelease;
        }
        if (!boss.bossShotActive) return;

        Vector2 from = boss.bossShotPosition;
        float step = Mathf.Min(boss.t, R07ShockRelease + R07ShockLifetime) - Mathf.Max(before, R07ShockRelease);
        if (step <= 0) return;
        Vector2 to = from + boss.bossShotVelocity * step;
        float stop = 1;
        bool hitWall = false, hitFloor = false;
        BossWallFaces(out float wallLeft, out float wallRight);
        float wall = boss.face > 0 ? wallRight : wallLeft;
        if ((to.x - wall) * boss.face >= 0)
        {
            stop = Mathf.Clamp01((wall - from.x) / (to.x - from.x));
            hitWall = true;
        }

        // Platforms are one-way. A rising shot crosses them, a descending shot lands on top.
        if (to.y < from.y)
            foreach (var platform in lowerPlatforms)
            {
                if (from.y < platform.top || to.y > platform.top) continue;
                float fraction = (platform.top - from.y) / (to.y - from.y);
                float crossX = Mathf.Lerp(from.x, to.x, fraction);
                if (fraction >= stop || crossX < platform.left || crossX > platform.right) continue;
                stop = fraction;
                hitWall = false;
                hitFloor = true;
            }

        Rect target = PlayerBody();
        target = Rect.MinMaxRect(target.xMin - R07ShotRadius, target.yMin - R07ShotRadius,
            target.xMax + R07ShotRadius, target.yMax + R07ShotRadius);
        float enter = 0, exit = stop;
        if (BossClipShotAxis(from.x, to.x - from.x, target.xMin, target.xMax, ref enter, ref exit) &&
            BossClipShotAxis(from.y, to.y - from.y, target.yMin, target.yMax, ref enter, ref exit))
        {
            BossDamage(boss, 1, tuning.r07ShockwaveDamage, true);
            if ((boss.bossHits & 1) != 0)
            {
                EndR07Shockwave(boss, Vector2.Lerp(from, to, enter));
                return;
            }
        }

        float angle = Mathf.Atan2(boss.bossShotVelocity.y, Mathf.Abs(boss.bossShotVelocity.x)) *
            Mathf.Rad2Deg * boss.face;
        if (boss.t >= boss.bossNextTrail)
        {
            boss.r07.AddImpact("shock-trail", from, boss.face, 4, angle);
            boss.r07.AddImpact("shock-cyber-trail", from, boss.face, 5, angle);
            boss.bossNextTrail = boss.t + .075f;
        }
        boss.bossShotPosition = Vector2.Lerp(from, to, stop);
        if (hitWall || hitFloor)
        {
            Vector2 point = boss.bossShotPosition;
            if (hitWall) BossSurfaceImpact(boss, 1, point, boss.face);
            if (hitFloor) boss.r07.AddImpact("ground-impact-crater", point, boss.face, 7);
            EndR07Shockwave(boss, point);
        }
        else if (boss.t >= R07ShockRelease + R07ShockLifetime) boss.bossShotActive = false;
    }

    static bool BossClipShotAxis(float origin, float direction, float min, float max, ref float enter, ref float exit)
    {
        if (Mathf.Abs(direction) < .00001f) return origin >= min && origin <= max;
        float a = (min - origin) / direction, b = (max - origin) / direction;
        enter = Mathf.Max(enter, Mathf.Min(a, b));
        exit = Mathf.Min(exit, Mathf.Max(a, b));
        return enter <= exit;
    }

    static void EndR07Shockwave(Foe boss, Vector2 point)
    {
        boss.bossShotActive = false;
        boss.r07.AddImpact("shock-impact", point, boss.face);
        boss.r07.AddImpact("shock-cyber-impact", point, boss.face, 18);
    }
}
