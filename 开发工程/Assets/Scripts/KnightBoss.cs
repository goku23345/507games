using System.Collections;
using UnityEngine;

public partial class KnightLevel
{
    enum R07Move { Ram, Triglav, Sweep, Palm, RamAxe, Shockwave, Ultimate, Rift }
    static readonly string[] R07Clips = { "ram", "triglav", "sweep", "palm", "ram-axe", "shockwave", "ultimate", "rift" };
    static readonly string[] R07Names = { "機械肩撞", "三頭神", "風神橫掃", "機械拍掌", "肩撞・轉身火斧", "衝擊波", "變形雷射炮", "裂隙位移" };
    const float R07MeleeDistance = 2.56f, R07SameLevel = .65f;
    internal const float R07WindScale = 1.3f;
    internal static readonly Vector2 R07WindOrigin = new Vector2(.52f, 1.5f);
    internal static readonly Vector2 R07WindCrystalOrigin = new Vector2(2.20f, 1.5f);
    internal const float R07WindCrystalStart = .67f;
    const float R07WindCrystalHitStart = .71f, R07WindCrystalEnd = .88f;

    const float R07RamStart = .310f, R07RamEnd = .425f;
    const float R07WarningSeconds = .24f;
    const float R07UprightHold = .32f;
    const int R07Transforming = 6;
    const float R07BeamCharge = .36f, R07BeamLock = R07BeamCharge + 1f;
    const float R07BeamStart = R07BeamLock + .4f, R07BeamEnd = R07BeamStart + .32f;
    const float R07AuthoredBeamStart = 1.36f;
    static float R07AxeFrameTime(int frame) => R07View.Get("ram-axe").frames[frame].start * .001f;
    static float R07AxeStart => R07AxeFrameTime(9);
    static float R07AxeImpact => R07AxeFrameTime(13);
    static float R07AxeEnd => R07AxeFrameTime(14);
    const float R07AxeAngle10 = 1.15f, R07AxeAngle11 = 1.90f;
    static float R07AxeApex => Mathf.Lerp(R07AxeFrameTime(10), R07AxeFrameTime(11),
        Mathf.InverseLerp(R07AxeAngle10, R07AxeAngle11, Mathf.PI * .5f));
    const float R07PalmStart = .300f, R07PalmEnd = .410f;
    internal const float R07SweepStart = .390f, R07SweepEnd = .550f;
    static float R07AxeGroundX => R07View.Get("ram-axe").Blade(R07AxeImpact).x / R07View.PixelsPerUnit;
    const float R07AxeRadius = 5.65f, R07AxePivotHeight = .60f;
    const float R07RiftMinDistance = 6f, R07RiftCooldown = 4.5f, R07RiftApproach = 1.75f;
    internal const float R07RiftVanish = .56f, R07RiftAppear = .84f, R07RiftLand = 1.10f, R07RiftPoseEnd = 1.50f;

    R07Move BossMove(Foe b) => (R07Move)b.bossMove;
    R07View.Clip BossClip(Foe b) => R07View.Get(R07Clips[b.bossMove]);
    bool BossIsRam(Foe b) => BossMove(b) == R07Move.Ram || BossMove(b) == R07Move.RamAxe;
    bool BossIsBeam(Foe b) => BossMove(b) == R07Move.Triglav;
    bool BossCanBeParried(Foe b) => BossMove(b) switch
    {
        R07Move.RamAxe => b.t < R07RamEnd,
        R07Move.Ram or R07Move.Sweep or R07Move.Palm => true,
        _ => false
    };
    static bool BossBelowHalf(Foe b) => b.hp <= b.maxHP / 2;
    static R07Move NextR07Melee(Foe b) => b.bossMeleeCycle++ % 2 == 0 ? R07Move.Palm : R07Move.Sweep;
    bool BossIsIntangible(Foe b) => b.exitGuard && (b.state == R07Transforming ||
        BossMove(b) == R07Move.Rift && b.state == 2 && b.t < R07RiftAppear + .08f);

    int ApplyFoeHealthDamage(Foe foe, int amount, int hitDirection = 0)
    {
        if (BossIsIntangible(foe)) return 0;
        if (foe.exitGuard && BossMove(foe) == R07Move.Ultimate && (foe.state == 1 || foe.state == 2))
            amount = Mathf.CeilToInt(amount * .5f);
        int previous = foe.hp;
        int remaining = Mathf.Max(0, previous - amount);
        if (foe.exitGuard && !foe.bossHalfHealthUltimateUsed && previous > foe.maxHP / 2 && remaining <= foe.maxHP / 2)
        {
            remaining = foe.maxHP / 2;
            BeginR07Transformation(foe);
        }
        if (foe.exitGuard && remaining < previous)
        {
            foe.bossHitRemaining = MobRecoilTime;
            foe.bossHitDirection = hitDirection != 0 ? hitDirection : face;
        }
        foe.hp = remaining;
        return previous - remaining;
    }

    const float R07PhaseReturnTime = .42f;
    float r07PhaseReturn;
    Foe r07PhaseActor;
    bool R07PhaseLocked => bossEngaged && r07PhaseActor != null &&
        r07PhaseActor.hp > 0 && r07PhaseActor.state == R07Transforming;

    void FrameR07Phase(Foe boss, ref float cameraX, ref float cameraY, ref float zoom)
    {
        if (boss == null || boss != r07PhaseActor || boss.hp <= 0) return;
        bool transforming = boss.state == R07Transforming;
        float focus = Mathf.SmoothStep(0, 1, transforming ? boss.t / .38f : r07PhaseReturn / R07PhaseReturnTime);
        if (focus <= 0) return;
        cameraX = Mathf.Lerp(cameraX, boss.x, focus);
        cameraY = Mathf.Lerp(cameraY, boss.y + 1.65f, focus);
        zoom = Mathf.Lerp(zoom, 3.35f, focus);
        if (!transforming) return;
        float intensity = focus * Mathf.Lerp(.065f, .20f, Mathf.Clamp01(boss.t / R07View.Get("phase-absorption").Seconds));
        cameraX += intensity * Mathf.Sin(boss.t * 46f);
        cameraY += intensity * .8f * Mathf.Sin(boss.t * 59f);
    }

    void BeginR07Transformation(Foe b)
    {
        r07PhaseActor = b;
        r07PhaseReturn = 0;
        previousX = x;
        previousY = y;
        buffer = 0;
        b.state = R07Transforming;
        b.t = 0;
        b.bossHalfHealthUltimateUsed = true;
        b.bossGroupRemaining = 0;
        b.bossShotActive = b.bossWalking = false;
        b.r07?.TickImpacts(0, clear: true);
    }

    string BossLabel(Foe b)
    {
        if (b.hp <= 0) return "已擊敗";
        if (b.state == R07Transforming) return "能量匯聚 · 無敵";
        string move = R07Names[b.bossMove];
        if (b.state == 3) return "收招 · 可以反擊";
        if (b.state == 0) return b.bossWalking ? "接近" : "觀察";
        if (BossMove(b) == R07Move.Rift) return b.t < R07RiftVanish ? "裂隙位移 · 聚能" : "裂隙位移";
        if (BossMove(b) == R07Move.Ultimate && b.state == 1) return "變形雷射炮 · 蓄力 · 減傷 50%";
        if (BossMove(b) == R07Move.Ultimate && b.state == 2) return "變形雷射炮 · 減傷 50%";
        if (BossIsBeam(b) && b.state == 1 && b.t >= R07BeamCharge)
            return b.t < R07BeamLock ? "三頭神 · 追蹤中" : "三頭神 · 已鎖定";
        return (b.state == 1 ? "預警 · " : "攻擊 · ") + move;
    }

    float BossWindup(Foe b)
    {
        switch (BossMove(b))
        {
            case R07Move.Triglav: return R07BeamStart;
            case R07Move.Sweep: return R07SweepStart;
            case R07Move.Palm: return R07PalmStart;
            case R07Move.Shockwave: return R07ShockRelease;
            case R07Move.Ultimate: return R07UltimateRelease;
            case R07Move.Rift: return R07RiftVanish;
            default: return R07RamStart;
        }
    }

    float BossLastHit(Foe b)
    {
        switch (BossMove(b))
        {
            case R07Move.Triglav: return R07BeamEnd;
            case R07Move.Sweep: return b.bossSweepCrystals ? R07WindCrystalEnd : R07SweepEnd;
            case R07Move.Palm: return R07PalmEnd;
            case R07Move.RamAxe: return R07AxeEnd;
            case R07Move.Shockwave: return R07ShockRelease;
            case R07Move.Ultimate: return R07UltimateEnd;
            case R07Move.Rift: return R07RiftLand;
            default: return R07RamEnd;
        }
    }

    void BossBounds(out float left, out float right)
    {
        left = sevenActive ? SevenBossBarrierX + .2f : 118.7f;
        right = sevenActive ? SevenCurrent.lastX - .65f : 157.3f;
    }

    float BossSupport(float px, float feet)
    {
        float top = sevenActive ? SevenCurrent.startY : -18;
        foreach (var platform in lowerPlatforms)
            if (px >= platform.left && px <= platform.right && platform.top <= feet + .1f)
                top = Mathf.Max(top, platform.top);
        return top;
    }

    Vector2 R07RiftLanding(int direction, float arenaLeft, float arenaRight)
    {
        float desiredX = x - direction * R07RiftApproach;
        Vector2 landing = new Vector2(Mathf.Clamp(desiredX, arenaLeft, arenaRight), BossBeamGround);
        foreach (var platform in lowerPlatforms)
        {
            if (platform.top > y + .10f || platform.top <= BossBeamGround + .01f ||
                x < platform.left - .18f || x > platform.right + .18f) continue;
            float left = Mathf.Max(arenaLeft, platform.left + .40f);
            float right = Mathf.Min(arenaRight, platform.right - .40f);
            if (left > right || platform.top < landing.y) continue;
            float spot = Mathf.Clamp(desiredX, left, right);
            if (Mathf.Abs(spot - x) < .80f)
            {
                float otherSide = Mathf.Clamp(x + direction * R07RiftApproach, left, right);
                if (Mathf.Abs(otherSide - x) > Mathf.Abs(spot - x)) spot = otherSide;
            }
            if (platform.top > landing.y || Mathf.Abs(spot - desiredX) < Mathf.Abs(landing.x - desiredX))
                landing = new Vector2(spot, platform.top);
        }
        return landing;
    }

    void TickR07Rift(Foe b, float before)
    {
        if (b.t < R07RiftAppear || before >= R07RiftLand) return;
        float descent = Mathf.InverseLerp(R07RiftAppear, R07RiftLand, b.t);
        b.x = b.bossRiftLanding.x - b.face * .52f * (1 - descent);
        b.y = b.bossRiftLanding.y + 1.65f * (1 - descent * descent);
        if (b.t >= R07RiftLand)
        {
            b.face = x >= b.x ? 1 : -1;
            R07ImpactShake(.20f);
        }
    }

    static Rect BossLocalBox(Foe boss, float near, float far, float bottom, float top)
    {
        float a = boss.x + boss.face * near;
        float b = boss.x + boss.face * far;
        return Rect.MinMaxRect(Mathf.Min(a, b), boss.y + bottom, Mathf.Max(a, b), boss.y + top);
    }

    static Rect BossUnion(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin),
        Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

    Rect BossRamBox(Foe b) => BossLocalBox(b, .35f, 1.19f, 1.02f, 2.44f);
    Rect BossPalmBox(Foe b) => BossLocalBox(b, .72f, 2.37f, .96f, 2.05f);

    float BossBeamGround => sevenActive ? SevenCurrent.startY : -18f;

    Rect BossBeamBox(float targetX, float age)
    {
        float power = Mathf.Clamp01((age - R07BeamStart) / .083f);
        float halfWidth = 2 * Mathf.Lerp(.38f, .69f, power);
        float floor = BossBeamGround;
        return Rect.MinMaxRect(targetX - halfWidth, floor + .08f,
            targetX + halfWidth, floor + 2 * Mathf.Lerp(1.56f, 2.97f, power));
    }

    Rect BossAxeGroundBox(Foe b) => BossLocalBox(b, R07AxeGroundX - 1.55f, R07AxeGroundX + 1.55f, .03f, 1.32f);

    Rect BossSweepBox(Foe b)
    {
        Vector2 origin = R07WindOrigin;
        return BossLocalBox(b, origin.x - .40f * R07WindScale, origin.x + 2.55f * R07WindScale,
            origin.y - .61f * R07WindScale, origin.y + .45f * R07WindScale);
    }

    Rect BossWindCrystalBox(Foe b)
    {
        float height = R07WindCrystalOrigin.y;
        return BossLocalBox(b, b.bossWindCrystalX - .35f, b.bossWindCrystalX + 1.50f, height - .65f, height + .62f);
    }

    float PickR07GroundSpike(float target, float other)
    {
        BossBounds(out float left, out float right);
        left += 1.38f;
        right -= 1.38f;
        for (int i = 0; i < 16; i++)
        {
            float candidate = Random.Range(left, right);
            if (Mathf.Abs(candidate - target) >= 3f && Mathf.Abs(candidate - other) >= 3f) return candidate;
        }
        float leftGap = Mathf.Min(Mathf.Abs(left - target), Mathf.Abs(left - other));
        float rightGap = Mathf.Min(Mathf.Abs(right - target), Mathf.Abs(right - other));
        return leftGap >= rightGap ? left : right;
    }

    static void AdvanceR07WanderingMark(ref float position, ref float velocity, ref float nextTurn,
        float from, float to, float left, float right)
    {
        while (from < to)
        {
            if (from >= nextTurn)
            {
                velocity = Random.Range(3.4f, 6.8f) * (Random.value < .5f ? -1 : 1);
                nextTurn = from + Random.Range(.38f, .72f);
            }

            float end = Mathf.Min(to, nextTurn);
            position += velocity * (end - from);
            if (position < left)
            {
                position = left + (left - position);
                velocity = Mathf.Abs(velocity);
            }
            else if (position > right)
            {
                position = right - (position - right);
                velocity = -Mathf.Abs(velocity);
            }
            from = end;
        }
    }

    static float BossAxeAngle(float age)
    {
        // Ease through the angles of the authored axe poses, from the front to the floor behind R-07.
        if (age <= R07AxeFrameTime(10))
            return Mathf.Lerp(0, R07AxeAngle10, Mathf.InverseLerp(R07AxeStart, R07AxeFrameTime(10), age));
        if (age <= R07AxeFrameTime(11))
            return Mathf.Lerp(R07AxeAngle10, R07AxeAngle11, Mathf.InverseLerp(R07AxeFrameTime(10), R07AxeFrameTime(11), age));
        if (age <= R07AxeFrameTime(12))
            return Mathf.Lerp(R07AxeAngle11, 2.72f, Mathf.InverseLerp(R07AxeFrameTime(11), R07AxeFrameTime(12), age));
        return Mathf.Lerp(2.72f, Mathf.PI, Mathf.InverseLerp(R07AxeFrameTime(12), R07AxeImpact, age));
    }

    static Vector2 BossAxePivot(Foe boss) => new Vector2(boss.x, boss.y + R07AxePivotHeight);
    static Vector2 BossAxeSpoke(Foe boss, float angle) =>
        new Vector2(Mathf.Cos(angle) * boss.face, Mathf.Sin(angle)) * R07AxeRadius;

    Rect BossDanger(Foe b)
    {
        if (b.t < 0 || b.state != 1 && b.state != 2) return new Rect();
        switch (BossMove(b))
        {
            case R07Move.Palm: return BossPalmBox(b);
            case R07Move.Sweep:
                if (b.t < R07SweepEnd) return BossSweepBox(b);
                return b.bossSweepCrystals && b.t >= R07WindCrystalStart ? BossWindCrystalBox(b) : new Rect();
            case R07Move.Triglav:
                return b.t < R07BeamCharge ? new Rect() : BossBeamBox(b.beamTargetX, b.state == 1 ? R07BeamStart + .083f : b.t);
            case R07Move.Shockwave:
            case R07Move.Rift:
                return new Rect();
            case R07Move.Ultimate:
                return BossCannonBox(b);
        }
        if (b.state == 1)
        {
            BossBounds(out float left, out float right);
            float end = Mathf.Clamp(x, left, right);
            Rect body = BossRamBox(b);
            body.x += end - b.x;
            return BossUnion(BossRamBox(b), body);
        }
        if (b.t < R07RamEnd) return BossRamBox(b);
        if (BossMove(b) != R07Move.RamAxe || b.t < R07AxeStart || b.t >= R07AxeEnd) return new Rect();
        if (b.t >= R07AxeImpact) return BossAxeGroundBox(b);
        return new Rect(b.x - R07AxeRadius, b.y + R07AxePivotHeight, R07AxeRadius * 2, R07AxeRadius);
    }

    bool BossAxeOverlaps(Foe b, float before, float after, Rect player, out bool launch)
    {
        launch = before < R07AxeApex && after >= R07AxeStart &&
            BossAxeSweepOverlaps(b, before, Mathf.Min(after, R07AxeApex), player);
        if (launch) return true;
        return after >= R07AxeApex && before < R07AxeImpact &&
                BossAxeSweepOverlaps(b, Mathf.Max(before, R07AxeApex), after, player) ||
            after >= R07AxeImpact && before < R07AxeEnd && BossAxeGroundBox(b).Overlaps(player);
    }

    bool BossAxeSweepOverlaps(Foe b, float before, float after, Rect player)
    {
        Vector2 pivot = BossAxePivot(b);
        float start = BossAxeAngle(before), end = BossAxeAngle(after);
        // A fixed tick sweeps the whole blade from pivot to edge, including the gap between poses.
        int steps = Mathf.Max(1, Mathf.CeilToInt((end - start) * R07AxeRadius / .10f));
        for (int i = 0; i <= steps; i++)
        {
            Vector2 spoke = BossAxeSpoke(b, Mathf.Lerp(start, end, (float)i / steps));
            float enter = 0, exit = 1;
            if (BossClipShotAxis(pivot.x, spoke.x, player.xMin, player.xMax, ref enter, ref exit) &&
                BossClipShotAxis(pivot.y, spoke.y, player.yMin, player.yMax, ref enter, ref exit)) return true;
        }
        return false;
    }

    void BossDamage(Foe b, int hit, int amount, bool overlap, bool parry = false, bool launch = false)
    {
        // The second part of the same Wind cast can carry a player who already took the slash damage.
        bool windFollowup = BossMove(b) == R07Move.Sweep && hit == 2 && (b.bossHits & 1) != 0;
        bool chainedAxe = BossMove(b) == R07Move.RamAxe && hit == 2 && !b.bossCancelled && (b.bossHits & 1) != 0;
        if ((b.bossHits & hit) != 0 || hp <= 0) return;
        if (!chainedAxe && (!overlap || (inv > 0 && !windFollowup) || EvadeContact())) return;
        b.bossHits |= hit;
        if (parry && sevenActive && TrySevenParry(b))
        {
            b.bossCancelled = true;
            b.state = 3;
            b.t = BossClip(b).Seconds;
            return;
        }
        amount = ApplyPlayerDamage(amount, fromEnemy: true);
        BeginR07SkillHitStop(SevenPlayerHitStopDuration);
        if (hp > 0) BeginR07Knockback(b, hit, launch || chainedAxe);
        if (BossMove(b) == R07Move.Sweep && hit == 1 && b.bossSweepCrystals)
        {
            // Keep the burst aligned with the end of the slash's push, even near an arena edge.
            float end = R07KnockbackActive && !R07ControlLocked ? r07KnockTo : x;
            b.bossWindCrystalX = Mathf.Clamp((end - b.x) * b.face - .20f, .9f, 6f);
        }
        message = "R-07 " + R07Names[b.bossMove] + " 命中 -" + amount;
        if (sevenActive) SevenMessage(message, SevenNotice.Warning);
        Debug.Log("R07_HIT " + BossMove(b) + " segment=" + hit + " damage=" + amount);
    }

    static bool BossInWindow(float before, float after, float start, float end) => before < end && after >= start;

    void BossResolveHits(Foe b, float before, Rect previousRamBox)
    {
        Rect player = PlayerBody();
        switch (BossMove(b))
        {
            case R07Move.Triglav:
                if (!BossInWindow(before, b.t, R07BeamStart, R07BeamEnd)) break;
                for (int column = 0; column < (b.beamSplit ? 3 : 1); column++)
                {
                    float target = column == 0 ? b.beamTargetX : b.beamExtras[column - 1];
                    Rect area = BossBeamBox(target, b.t);
                    BossWallImpact(b, area, column * 2);
                    if (before < R07BeamStart)
                        b.r07.AddImpact("ground-impact-crater", new Vector2(target, BossBeamGround), b.face, 7);
                    BossDamage(b, 1, tuning.r07BeamDamage, area.Overlaps(player));
                }
                break;
            case R07Move.Sweep:
                if (BossInWindow(before, b.t, R07SweepStart, R07SweepEnd))
                {
                    Rect sweep = BossSweepBox(b);
                    BossDamage(b, 1, tuning.r07SweepDamage, sweep.Overlaps(player), parry: true);
                    if (!b.bossCancelled) BossWallImpact(b, sweep, 0);
                }
                if (!b.bossCancelled && b.bossSweepCrystals &&
                    BossInWindow(before, b.t, R07WindCrystalHitStart, R07WindCrystalEnd))
                {
                    Rect crystals = BossWindCrystalBox(b);
                    bool followsSlash = (b.bossHits & 1) != 0;
                    BossDamage(b, 2, tuning.r07SweepCrystalDamage, followsSlash || crystals.Overlaps(player), parry: true);
                    if (!b.bossCancelled) BossWallImpact(b, crystals, 2);
                }
                break;
            case R07Move.Palm:
                if (BossInWindow(before, b.t, R07PalmStart, R07PalmEnd))
                {
                    Rect palm = BossPalmBox(b);
                    BossDamage(b, 1, tuning.r07PalmDamage, palm.Overlaps(player), parry: true);
                    if (!b.bossCancelled) BossWallImpact(b, palm, 0);
                }
                break;
            case R07Move.Shockwave:
            case R07Move.Rift:
                break; // The projectile has its own lifetime after the release frame.
            case R07Move.Ultimate:
                if (BossInWindow(before, b.t, R07UltimateRelease, R07UltimateEnd))
                {
                    Rect beam = BossCannonBox(b);
                    if (b.t >= R07UltimateRelease + R07CannonTravelTime) BossWallImpact(b, beam, 0);
                    BossCannonDamage(b, before, player);
                }
                break;
            default:
                if (BossInWindow(before, b.t, R07RamStart, R07RamEnd))
                {
                    Rect charge = BossUnion(previousRamBox, BossRamBox(b));
                    int shoulderDamage = BossMove(b) == R07Move.RamAxe ? tuning.r07ComboShoulderDamage : tuning.r07RamDamage;
                    BossDamage(b, 1, shoulderDamage, charge.Overlaps(player), parry: true);
                    if (!b.bossCancelled) BossWallImpact(b, charge, 0);
                }
                if (!b.bossCancelled && BossMove(b) == R07Move.RamAxe && BossInWindow(before, b.t, R07AxeStart, R07AxeEnd))
                {
                    BossAxeSurfaceImpacts(b, before);
                    bool overlap = BossAxeOverlaps(b, before, b.t, player, out bool launch);
                    BossDamage(b, 2, tuning.r07AxeDamage, overlap, launch: launch);
                }
                break;
        }
    }

    void BeginR07Move(Foe b, R07Move move, int aim)
    {
        b.bossMove = (int)move;
        b.face = aim;
        b.bossOrigin = b.x;
        b.bossOriginY = b.y;
        b.beamTargetX = x;
        b.beamSplit = move == R07Move.Triglav && BossBelowHalf(b);
        b.bossSweepCrystals = move == R07Move.Sweep && BossBelowHalf(b);
        b.bossWindCrystalX = R07WindCrystalOrigin.x;
        if (b.beamSplit)
        {
            float first = PickR07GroundSpike(x, x);
            b.beamExtras = new Vector2(first, PickR07GroundSpike(x, first));
            b.beamWanderVelocity = b.beamWanderUntil = Vector2.zero;
        }
        if (move == R07Move.Ultimate)
        {
            b.bossGroupRemaining = 0;
            b.bossGroupsUntilUltimate = Random.Range(1, 4);
        }
        b.bossHits = b.bossSurfaceHits = 0;
        b.bossShotActive = false;
        b.bossCancelled = b.bossWalking = false;
        b.state = 1;
        b.t = -R07WarningSeconds;
        if (move == R07Move.Rift)
        {
            BossBounds(out float left, out float right);
            b.bossRiftLanding = R07RiftLanding(aim, left + .52f, right - .52f);
            b.bossRiftCooldown = R07RiftCooldown;
        }
    }

    void BeginR07Defeat(Foe b)
    {
        b.state = 4;
        b.t = 0;
        b.bossWalking = false;
        b.bossCancelled = true;
        b.bossShotActive = false;
    }

    void ResetR07(Foe b)
    {
        r07PhaseActor = null;
        r07PhaseReturn = 0;
        b.bossMeleeCycle = b.bossRangedCycle = b.bossGroundCycle = b.bossMove = b.bossHits = b.bossSurfaceHits = 0;
        b.bossPoseTime = b.bossHitRemaining = 0;
        b.bossRiftCooldown = 0;
        b.bossGroupRemaining = b.bossGroupsUntilUltimate = 0;
        b.bossCancelled = b.bossWalking = b.bossShotActive = b.bossHalfHealthUltimateUsed = b.bossSweepCrystals = false;
        b.r07?.TickImpacts(0, clear: true);
        b.r07?.Show("idle", 0, b.face);
    }

    // Re-evaluate range at each link. A rift and its forced follow-up occupy one slot.
    void BeginR07GroupSkill(Foe b)
    {
        float distance = Mathf.Abs(x - b.x);
        bool sameLevel = Mathf.Abs(y - b.y) <= R07SameLevel;
        R07Move move;
        if (sameLevel && distance <= R07MeleeDistance)
            move = NextR07Melee(b);
        else if (!sameLevel && distance >= R07RiftMinDistance && b.bossRiftCooldown <= 0)
            move = R07Move.Rift;
        else if (sameLevel && b.bossGroundCycle++ % 3 == 2)
            move = BossBelowHalf(b) ? R07Move.RamAxe : R07Move.Ram;
        else
            move = b.bossRangedCycle++ % 2 == 0 ? R07Move.Triglav : R07Move.Shockwave;

        b.bossGroupRemaining--;
        BeginR07Move(b, move, x >= b.x ? 1 : -1);
    }

    void TickBoss(Foe b, float dt)
    {
        b.bossHitRemaining = Mathf.Max(0, b.bossHitRemaining - dt);
        // The counter freezes boss actions, but each strike can still flash separately.
        if (sevenActive && b.hp > 0 && sevenCrescentHeld.Contains(b) && !BossIsIntangible(b)) return;
        r07PhaseReturn = Mathf.Max(0, r07PhaseReturn - dt);
        b.r07?.TickImpacts(dt);
        if (b.hp <= 0) { b.t += dt; return; }
        BossBounds(out float left, out float right);
        if (!bossEngaged)
        {
            b.bossPoseTime += dt;
            if (sevenActive || x < left + .3f || x > right + .2f) return;
            bossEngaged = true;
            lowerRespawnX = left;
            message = "進入 R-07 戰場。留意攻擊預警，收招時反擊。";
        }

        b.bossRiftCooldown = Mathf.Max(0, b.bossRiftCooldown - dt);
        if (b.state == R07Transforming)
        {
            b.t += dt;
            b.y = Mathf.Max(BossSupport(b.x, b.y), b.y - 12f * dt);
            if (b.t >= R07View.Get("phase-absorption").Seconds + R07UprightHold)
            {
                r07PhaseReturn = R07PhaseReturnTime;
                BeginR07Move(b, R07Move.Ultimate, x >= b.x ? 1 : -1);
            }
            return;
        }
        if (BossMove(b) != R07Move.Rift || b.state == 0 || b.state == 3)
            b.y = Mathf.Max(BossSupport(b.x, b.y), b.y - 12f * dt);
        if (b.state == 0)
        {
            b.t += dt;
            b.bossPoseTime += dt;
            int aim = x >= b.x ? 1 : -1;
            b.face = aim;
            float distance = Mathf.Abs(x - b.x);
            bool sameLevel = Mathf.Abs(y - b.y) <= R07SameLevel;
            bool phaseTwo = BossBelowHalf(b);
            if (phaseTwo && !b.bossHalfHealthUltimateUsed)
            {
                BeginR07Transformation(b);
                return;
            }
            b.bossWalking = false;
            if (b.t < .20f)
            {
                if (sameLevel && distance > 2f)
                {
                    b.x = Mathf.Clamp(b.x + aim * 3.8f * dt, left, right);
                    b.bossWalking = true;
                }
                return;
            }
            if (b.bossGroupRemaining == 0)
            {
                if (phaseTwo && b.bossGroupsUntilUltimate == 0)
                {
                    BeginR07Move(b, R07Move.Ultimate, aim);
                    return;
                }
                b.bossGroupRemaining = Random.Range(1, 4);
                if (phaseTwo) b.bossGroupsUntilUltimate--;
            }
            BeginR07GroupSkill(b);
            return;
        }

        float before = b.t;
        b.t += dt;
        if (BossIsBeam(b) && b.state == 1 && before < R07BeamLock)
        {
            b.beamTargetX = x;
            if (b.beamSplit)
            {
                float from = Mathf.Max(R07BeamCharge, before);
                float to = Mathf.Min(R07BeamLock, b.t);
                AdvanceR07WanderingMark(ref b.beamExtras.x, ref b.beamWanderVelocity.x, ref b.beamWanderUntil.x,
                    from, to, left + 1.38f, right - 1.38f);
                AdvanceR07WanderingMark(ref b.beamExtras.y, ref b.beamWanderVelocity.y, ref b.beamWanderUntil.y,
                    from, to, left + 1.38f, right - 1.38f);
            }
        }
        // The telegraph can turn. Lock the destination exactly once on the release step.
        if (BossIsRam(b) && !b.bossCancelled && before < R07RamStart)
        {
            if (x != b.x) b.face = x > b.x ? 1 : -1;
            if (b.t >= R07RamStart) b.bossRamTargetX = Mathf.Clamp(x, left, right);
        }
        var previousRam = BossRamBox(b);
        if (BossIsRam(b) && !b.bossCancelled && b.t >= R07RamStart && before < R07RamEnd)
        {
            var clip = BossClip(b);
            float progress = Mathf.InverseLerp(clip.Motion(R07RamStart), clip.Motion(R07RamEnd), clip.Motion(b.t));
            b.x = Mathf.Lerp(b.bossOrigin, b.bossRamTargetX, progress);
        }
        if (BossMove(b) == R07Move.Ultimate)
            b.x = Mathf.Clamp(b.bossOrigin + b.face * BossClip(b).Motion(b.t) / R07View.PixelsPerUnit, left, right);
        if (BossMove(b) == R07Move.Shockwave) TickR07Shockwave(b, before);
        if (BossMove(b) == R07Move.Rift) TickR07Rift(b, before);

        if (b.state == 1 || b.state == 2)
        {
            if (b.t >= BossWindup(b)) b.state = 2;
            BossResolveHits(b, before, previousRam);
            if (b.t >= BossLastHit(b)) b.state = 3;
        }
        if (BossMove(b) == R07Move.Rift)
        {
            if (b.state == 3 && b.t >= R07RiftPoseEnd)
            {
                // The forced melee is part of the rift move for the ultimate counter.
                BeginR07Move(b, NextR07Melee(b), x >= b.x ? 1 : -1);
            }
            return;
        }

        // Keep both the retimed pullout and the detached effect in recovery.
        float poseEnd = BossClip(b).Seconds + (BossIsBeam(b) ? R07BeamStart - R07AuthoredBeamStart : 0);
        if (b.state != 3 || b.bossShotActive || b.t < poseEnd) return;
        if (b.bossGroupRemaining > 0 && !b.bossCancelled)
        {
            BeginR07GroupSkill(b);
            return;
        }
        if (b.t >= BossLastHit(b) + tuning.bossRecovery)
        {
            b.state = 0;
            b.t = 0;
            b.bossPoseTime = 0;
        }
    }

    void PresentR07(Foe b)
    {
        PresentR07Pose(b);
        if (b.bossHitRemaining <= 0) return;
        float age = MobRecoilTime - b.bossHitRemaining;
        // Recoil only the drawn body. The root, telegraphs and attack geometry stay put.
        b.r07.ShowHit(age < MobFlashTime, b.bossHitDirection * EnemyRecoilOffset(age) * .4f);
    }

    void PresentR07Pose(Foe b)
    {
        b.root.position = new Vector3(b.x, b.y, -1.6f);
        if (sevenActive && sevenStage == 7 && (SevenBossEntrancePending || sevenBossIntroRemaining > 0) && b.hp > 0)
        {
            b.root.gameObject.SetActive(true);
            b.r07.ShowEntrance(SevenBossEntrancePending ? 0 : SevenBossIntroAge, x < b.x ? -1 : 1);
            b.r07.ShowWarning(-1);
            b.warning.gameObject.SetActive(false);
            return;
        }
        if (b.state == R07Transforming && b.hp > 0)
        {
            b.root.gameObject.SetActive(true);
            float riseEnd = R07View.Get("phase-absorption").Seconds;
            if (b.t < riseEnd) b.r07.Show("phase-absorption", b.t, b.face);
            else
            {
                b.r07.Show("idle", b.t - riseEnd, b.face);
                b.r07.ShowPhaseTwoGlow();
            }
            b.r07.ShowWarning(-1);
            b.warning.gameObject.SetActive(false);
            return;
        }
        if (b.hp <= 0)
        {
            float fall = R07View.Get("fall").Seconds;
            float dissolve = R07View.Get("dissolve").Seconds;
            b.root.gameObject.SetActive(b.state == 4 && b.t < fall + dissolve);
            b.r07.Show(b.t < fall ? "fall" : "dissolve", b.t < fall ? b.t : b.t - fall, b.face);
        }
        else
        {
            b.root.gameObject.SetActive(true);
            string id = b.state == 0 || b.bossCancelled ? b.bossWalking ? "walk" : "idle" : R07Clips[b.bossMove];
            float time = b.state == 0 ? b.bossPoseTime : b.t;
            if (id == "rift")
            {
                b.r07.ShowRift(time, b.face, new Vector2(b.bossOrigin, b.bossOriginY), b.bossRiftLanding);
            }
            else if (id == "triglav")
            {
                float poseTime = time >= R07BeamStart ? time - (R07BeamStart - R07AuthoredBeamStart) :
                    Mathf.Min(time, R07AuthoredBeamStart - .001f);
                b.r07.Show(id, poseTime, b.face);
                int columns = b.beamSplit ? 3 : 1;
                for (int i = 0; i < columns; i++)
                {
                    float target = i == 0 ? b.beamTargetX : b.beamExtras[i - 1];
                    Vector2 offset = new Vector2(target - b.x, BossBeamGround - b.y);
                    b.r07.ShowEruption(i, time - R07BeamStart + .125f, b.face, offset);
                    b.r07.ShowGroundWarning(i, time >= R07BeamCharge && time < R07BeamStart, offset,
                        time >= R07BeamLock);
                }
            }
            else
            {
                b.r07.Show(id, time, b.face);
                if (id == "sweep") b.r07.ShowWind(time, b.face, b.bossSweepCrystals, b.bossWindCrystalX);
                if (id == "shockwave" && b.bossShotActive)
                    b.r07.ShowShockwave(time - R07ShockRelease, b.bossShotPosition, b.bossShotVelocity, b.face);
                if (id == "ultimate") PresentR07Cannon(b, time);
            }
            if (b.bossHalfHealthUltimateUsed) b.r07.ShowPhaseTwoGlow();
        }

        bool cannon = BossMove(b) == R07Move.Ultimate;
        PresentR07AttackTell(b);
        Rect area = BossDanger(b);
        b.warning.gameObject.SetActive(b.hp > 0 && !cannon && !BossIsBeam(b) && area.width > 0);
        if (!b.warning.gameObject.activeSelf) return;
        // Keep the attack readable while leaving the sprite and its effects unobstructed.
        b.warning.position = new Vector3(area.center.x, b.y + .07f, -.32f);
        b.warning.localScale = new Vector3(area.width, .16f, .1f);
        bool parry = BossCanBeParried(b) && b.state == 1 && b.t >= BossWindup(b) - .13f;
        b.warning.GetComponent<Renderer>().sharedMaterial.color = b.state == 2
            ? new Color(1, .14f, .43f) : parry ? Color.white : new Color(1, .67f, .16f);
    }

    void PresentR07AttackTell(Foe b)
    {
        float remaining = -1, duration = .46f, scale = 1.12f;
        Vector2 anchor = new Vector2(.38f, 1.65f);
        if (b.hp > 0 && !b.bossCancelled && b.state == 1)
        {
            remaining = BossWindup(b) - b.t;
            switch (BossMove(b))
            {
                case R07Move.Palm: anchor = new Vector2(.85f, 1.45f); break;
                case R07Move.Sweep: anchor = R07WindOrigin; break;
                case R07Move.Shockwave: anchor = R07ShockAnchor; break;
                case R07Move.Ultimate: anchor = R07CannonAnchor; scale = 1.55f; break;
                case R07Move.Triglav: duration = R07BeamStart - R07BeamLock; break;
                case R07Move.Rift: anchor = new Vector2(0, 1.3f); scale = .76f; break;
            }
        }
        else if (b.hp > 0 && !b.bossCancelled && b.state == 2)
        {
            if (BossMove(b) == R07Move.RamAxe && b.t >= R07RamEnd)
            {
                remaining = R07AxeStart - b.t;
                duration = R07AxeStart - R07RamEnd;
                anchor = new Vector2(1f, 1.05f);
                if (b.t >= R07AxeFrameTime(7) && remaining > 0)
                    anchor = Vector2.Lerp(anchor, BossClip(b).Blade(b.t) / R07View.PixelsPerUnit, .6f);
            }
            else if (BossMove(b) == R07Move.Sweep && b.bossSweepCrystals && b.t >= R07SweepEnd)
            {
                remaining = R07WindCrystalHitStart - b.t;
                duration = R07WindCrystalHitStart - R07SweepEnd;
                anchor = new Vector2(b.bossWindCrystalX, R07WindCrystalOrigin.y);
                scale = .8f;
            }
        }
        anchor.x *= b.face;
        bool rift = BossMove(b) == R07Move.Rift;
        bool danger = !rift && !BossCanBeParried(b);
        b.r07.ShowWarning(remaining, duration, anchor, scale,
            rift ? SevenPurple : danger ? EnemyAttackTell.Magenta : Color.white);
    }

    void DrawR07Debug(Foe b)
    {
        var area = BossDanger(b);
        Color color = b.state == 2 ? Color.red : SevenGold;
        if (b.bossShotActive)
            DrawCombatRect(new Rect(b.bossShotPosition - Vector2.one * R07ShotRadius,
                Vector2.one * (R07ShotRadius * 2f)), Color.red);
        if (BossMove(b) == R07Move.RamAxe && b.state == 2 && b.t >= R07AxeStart && b.t < R07AxeImpact)
        {
            Vector2 pivot = BossAxePivot(b);
            Vector2 previous = pivot + BossAxeSpoke(b, 0);
            for (int i = 1; i <= 24; i++)
            {
                Vector2 next = pivot + BossAxeSpoke(b, Mathf.PI * i / 24f);
                DrawCombatLine(previous, next, color);
                previous = next;
            }
            DrawCombatLine(previous, pivot + BossAxeSpoke(b, 0), color);
            DrawCombatLine(pivot, pivot + BossAxeSpoke(b, BossAxeAngle(b.t)), Color.white);
            return;
        }
        if (area.width <= 0) return;
        DrawCombatRect(area, color);
        if (BossIsBeam(b) && b.beamSplit)
        {
            float time = b.state == 1 ? R07BeamStart + .083f : b.t;
            DrawCombatRect(BossBeamBox(b.beamExtras.x, time), color);
            DrawCombatRect(BossBeamBox(b.beamExtras.y, time), color);
        }
    }
}
