using UnityEngine;

public partial class KnightLevel
{
    const string SevenHeroResources = "CombatHero/";
    const float SevenHeroPixelsPerUnit = 72f;
    const float SevenHeroDodgeClipLength = .6f, SevenHeroSlideHoldPose = .43f;
    // Frames 3–5 are the fully blue travel poses in both dodge clips.
    const float SevenDodgeBlueStart = .082f / SevenHeroDodgeClipLength;
    const float SevenDodgeBlueEnd = .38f / SevenHeroDodgeClipLength;
    const float SevenParryDuration = .32f;
    SpriteRenderer sevenHeroDodgeTrail, sevenHeroDodgeLaunch;
    Material sevenHeroNormalMaterial, sevenHeroHitFlashMaterial;
    Sprite[] sevenHeroRollTrails, sevenHeroSlideTrails, sevenHeroLaunchFrames;
    float[] sevenHeroRollTrailDurations, sevenHeroSlideTrailDurations, sevenHeroLaunchDurations;
    float sevenHeroLaunchAt = -1;
    float sevenHeroJumpAt, sevenHeroLandedAt, sevenHeroCrouchAt, sevenHeroCrouchReleaseAt;
    bool sevenDodgeStepExtends, sevenDodgeStepSlide;
    float sevenPipeSlideRecoveryAt = -1;
    float sevenDodgeFrom = -1, sevenDodgeTo = -1;

    float SevenPipeSlideRecoveryPhase
    {
        get
        {
            if (sevenPipeSlideRecoveryAt < 0) return -1;
            float phase = SevenDodgeBlueEnd + (clock - sevenPipeSlideRecoveryAt) * SevenDodgePlaybackSpeed /
                tuning.dodgeDuration;
            return phase < 1f ? phase : -1;
        }
    }

    float SevenDodgeTravelProgress(float age)
    {
        float progress = (age / tuning.dodgeDuration - SevenDodgeBlueStart) /
            (SevenDodgeBlueEnd - SevenDodgeBlueStart);
        return sevenDodgeStepExtends ? Mathf.Max(0, progress) : Mathf.Clamp01(progress);
    }

    float SevenDodgeRenderAge(float interpolation) => sevenDodgeFrom < 0 ? roll :
        Mathf.Lerp(sevenDodgeFrom, sevenDodgeTo, interpolation);

    float SevenDodgeRenderX(float interpolation)
    {
        if (sevenDodgeFrom >= 0)
        {
            // A fixed tick can cross a color boundary. Interpolate only the portion that actually moves.
            float start = SevenDodgeTravelProgress(sevenDodgeFrom);
            float end = SevenDodgeTravelProgress(sevenDodgeTo);
            if (end > start)
            {
                float progress = SevenDodgeTravelProgress(SevenDodgeRenderAge(interpolation));
                interpolation = Mathf.InverseLerp(start, end, progress);
            }
        }
        return Mathf.Lerp(previousX, x, interpolation);
    }

    void LoadSevenHeroAnimations()
    {
        heroAnim.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>(SevenHeroResources + "CombatHero");
        if (heroAnim.runtimeAnimatorController == null)
            throw new System.InvalidOperationException("Missing CombatHero animation controller.");

        sevenHeroNormalMaterial = hero.sharedMaterial;
        var hitFlash = Resources.Load<Shader>(SevenHeroResources + "HitFlash");
        if (hitFlash != null) sevenHeroHitFlashMaterial = new Material(hitFlash);

        sevenHeroDodgeTrail = new GameObject("陳朗／閃避殘影").AddComponent<SpriteRenderer>();
        sevenHeroDodgeTrail.transform.SetParent(hero.transform, false);
        sevenHeroDodgeTrail.sortingLayerID = hero.sortingLayerID;
        sevenHeroDodgeTrail.sortingOrder = hero.sortingOrder - 1;
        sevenHeroDodgeTrail.sharedMaterial = hero.sharedMaterial;
        LoadPixelFxAtlas(SevenHeroResources + "dodge-trail", SevenHeroPixelsPerUnit,
            out sevenHeroRollTrails, out sevenHeroRollTrailDurations);
        LoadPixelFxAtlas(SevenHeroResources + "slide-trail", SevenHeroPixelsPerUnit,
            out sevenHeroSlideTrails, out sevenHeroSlideTrailDurations);

        sevenHeroDodgeLaunch = new GameObject("陳朗／閃避起步煙塵").AddComponent<SpriteRenderer>();
        sevenHeroDodgeLaunch.transform.SetParent(transform, false);
        sevenHeroDodgeLaunch.transform.localScale = Vector3.one * SevenStandingHeroScale;
        sevenHeroDodgeLaunch.sortingLayerID = hero.sortingLayerID;
        sevenHeroDodgeLaunch.sortingOrder = sevenHeroDodgeTrail.sortingOrder;
        sevenHeroDodgeLaunch.sharedMaterial = hero.sharedMaterial;
        LoadPixelFxAtlas(SevenHeroResources + "dodge-launch", SevenHeroPixelsPerUnit,
            out sevenHeroLaunchFrames, out sevenHeroLaunchDurations);
        ResetSevenHeroPose();
    }

    void BeginSevenHeroDodgeLaunch()
    {
        sevenHeroLaunchAt = clock;
        sevenHeroDodgeLaunch.flipX = face < 0;
        sevenHeroDodgeLaunch.transform.position = new Vector3(x - face * .4f, y, hero.transform.position.z);
    }

    void ReleaseSevenDodgeLaunchSprites()
    {
        if (sevenHeroLaunchFrames == null) return;
        foreach (var sprite in sevenHeroLaunchFrames) Destroy(sprite);
    }

    void ResetSevenHeroPose()
    {
        hero.sharedMaterial = sevenHeroNormalMaterial;
        sevenHeroJumpAt = sevenHeroLandedAt = sevenHeroCrouchAt = sevenHeroCrouchReleaseAt = -1;
        sevenDodgeStepExtends = sevenDodgeStepSlide = false;
        sevenPipeSlideRecoveryAt = -1;
        sevenDodgeFrom = sevenDodgeTo = -1;
        sevenHeroDodgeTrail.sprite = null;
        sevenHeroLaunchAt = -1;
        sevenHeroDodgeLaunch.sprite = null;
        SampleHeroPose("Idle", 0);
    }

    void SampleHeroPose(string state, float phase)
    {
        animState = state;
        heroAnim.Play(state, 0, Mathf.Clamp(phase, 0, .9999f));
        heroAnim.Update(0);
    }

    void PresentSevenHero(float motionRate)
    {
        heroAnim.speed = paused || SevenOutskirtsControlLocked || SevenWhiteboxInputLocked ? 0 : motionRate;
        hero.flipX = face < 0;
        hero.transform.localScale = Vector3.one * SevenStandingHeroScale;
        bool cannonFlash = r07CannonHitFlash && sevenHitStop > 0;
        bool flash = sevenHeroHitFlashMaterial != null && (cannonFlash ||
            inv > 0 && (hp > 0 || sevenHitStop > 0) && Mathf.Cos((tuning.hitInvulnerability - inv) * 35f) > 0);
        Material material = flash ? sevenHeroHitFlashMaterial : sevenHeroNormalMaterial;
        if (hero.sharedMaterial != material) hero.sharedMaterial = material;
        hero.color = sevenParry >= 0 && !flash ? new Color(.73f, .95f, 1) : Color.white;
        sevenHeroDodgeTrail.sprite = null;

        // Sample the same interval used to interpolate the player's visible position.
        float interpolation = SevenRenderInterpolation;
        float dodgeAge = SevenDodgeRenderAge(interpolation);
        bool beforeLaunch = sevenHeroLaunchAt == clock && dodgeAge >= 0 &&
            dodgeAge < tuning.dodgeDuration * SevenDodgeBlueStart;
        sevenHeroDodgeLaunch.sprite = hp > 0 && sevenHeroLaunchAt >= 0 && !beforeLaunch
            ? PixelFxFrameAt(sevenHeroLaunchFrames, sevenHeroLaunchDurations, clock - sevenHeroLaunchAt) : null;
        float slideRecovery = SevenPipeSlideRecoveryPhase;
        if (SevenOutskirtsIntroPlaying)
        {
            string state = SevenOutskirtsWalkingIn ? "Run" : "Idle";
            float poseTime = SevenOutskirtsWalkingIn ? sevenOutskirtsIntroAge : sevenOutskirtsIntroAge - SevenOutskirtsWalkIn;
            SampleHeroPose(state, Mathf.Repeat(poseTime, 1));
        }
        else if (SevenBossEntrancePending || sevenBossIntroRemaining > 0)
            SampleHeroPose(SevenBossWalkingIn ? "Run" : "Idle",
                Mathf.Repeat(SevenBossEntrancePending ? 0 : SevenBossIntroAge, 1));
        else if (hp <= 0) SampleHeroPose("Death", sevenDeathAge / .8f);
        else if (r07WallRecovery != R07WallRecovery.None) SampleR07WallRecovery();
        else if (r07AxeAirborne) SampleR07AxeLaunch();
        else if (sevenHurtRemaining > 0) SampleHeroPose("Hurt", 1f - sevenHurtRemaining / SevenHurtDuration);
        else if (roll >= 0 || sevenDodgeFrom >= 0 && interpolation < 1f &&
                 (sevenDodgeStepExtends || dodgeAge < tuning.dodgeDuration))
        {
            float phase = Mathf.Clamp01(dodgeAge / tuning.dodgeDuration);
            if (sevenDodgeStepExtends && phase >= SevenDodgeBlueEnd) phase = SevenHeroSlideHoldPose;
            SampleSevenHeroDodge(sevenDodgeFrom >= 0 ? sevenDodgeStepSlide : sevenSlide, phase);
        }
        else if (sevenParry >= 0)
            SampleHeroPose("Block", SevenParryHoldsInput ? .58f : sevenParry / SevenParryDuration);
        else if (sevenCrescentAge >= 0)
        {
            int swing = sevenCrescentAge < .34f ? 1 : sevenCrescentAge < .60f ? 2 :
                sevenCrescentAge < .88f ? 1 : 3;
            float start = sevenCrescentAge < .34f ? 0 : sevenCrescentAge < .60f ? .34f :
                sevenCrescentAge < .88f ? .60f : .88f;
            SampleHeroPose("Attack" + swing, Mathf.Clamp01((sevenCrescentAge - start) / (swing == 3 ? .70f : .30f)));
        }
        else if (atk >= 0)
        {
            // Keep the new drawings synced to the original contact and airborne charge poses.
            heroAnim.speed = 0;
            float poseTime = sevenCleaveAirCharging ? SevenCurrentSlash.FrameStart(SevenCleaveSwingFrame) : atk;
            SampleHeroPose("Attack" + combo, SevenCurrentSlash.BodyTime(poseTime));
        }
        else if (!grounded)
        {
            int pose = vy < -1.25f ? 4 : Mathf.Abs(vy) <= 1.25f ? 3 :
                sevenHeroJumpAt >= 0 && clock - sevenHeroJumpAt < .04f ? 0 : vy > jumpSpeed * .48f ? 1 : 2;
            SampleHeroPose(vy < 0 ? "Fall" : "Jump", (pose + .5f) / 6f);
        }
        else if (slideRecovery >= 0) SampleSevenHeroDodge(true, slideRecovery);
        else if (!PresentSevenHeroCrouch())
        {
            if (sevenHeroLandedAt >= 0 && clock - sevenHeroLandedAt < .105f)
                SampleHeroPose("Land", 5.5f / 6f);
            else if (sevenDodgeFrom >= 0)
                SampleHeroPose("Idle", 0);
            else if (motionRate > 0)
                Play(Mathf.Abs(x - previousX) > .025f ? "Run" : "Idle");
        }
    }

    void SampleSevenHeroDodge(bool slide, float phase)
    {
        SampleHeroPose(slide ? "Slide" : "Roll", phase);
        sevenHeroDodgeTrail.flipX = hero.flipX;
        sevenHeroDodgeTrail.sprite = PixelFxFrameAt(
            slide ? sevenHeroSlideTrails : sevenHeroRollTrails,
            slide ? sevenHeroSlideTrailDurations : sevenHeroRollTrailDurations, phase * SevenHeroDodgeClipLength);
    }

    bool PresentSevenHeroCrouch()
    {
        if (sevenLow)
        {
            if (sevenHeroCrouchAt >= 0 && clock - sevenHeroCrouchAt < .085f && animState != "Slide")
                SampleHeroPose("Crouch", .125f);
            else
                Play(Mathf.Abs(x - previousX) > .025f ? "CrouchWalk" : "CrouchIdle");
            return true;
        }

        if (sevenHeroCrouchReleaseAt < 0 || clock - sevenHeroCrouchReleaseAt >= .11f) return false;
        SampleHeroPose("CrouchRise", .875f);
        return true;
    }
}
