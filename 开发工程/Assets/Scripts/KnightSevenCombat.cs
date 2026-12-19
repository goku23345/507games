using System.Collections.Generic;
using UnityEngine;

public partial class KnightLevel
{
    static readonly Color SevenPurple = new Color(.74f, .37f, 1f);
    const float SevenShotRadius = .14f, SevenShotSpeed = 8.5f, SevenShotOffset = 1.05f;
    const float SevenRangedSwitch = 2.65f;
    const float SevenTutorialParryLead = .28f;
    const double SevenComboPressWindow = .5;
    const float SevenSlashTimeScale = 1.25f, SevenSlashEffectScale = 2f;
    const float SevenDownwardSlashPivotHeight = 1f;
    const int SevenCleaveStarFrame = 1, SevenCleaveSwingFrame = 7, SevenCleaveGroundImpactFrame = 11;

    sealed class SevenSlashTiming
    {
        readonly string resource;
        readonly string[] alternateColors;
        readonly List<Sprite[]> colors = new List<Sprite[]>();
        readonly int firstHitFrame, firstRecoveryFrame;
        readonly RectInt[][] hitBoxes;
        readonly float pixelsPerUnit, bodyContactPose;
        public readonly float Lead, Speed, Duration, EffectScale, HeightOffset;
        public float HitStart { get; private set; }
        public float HitEnd { get; private set; }
        public Sprite[] Sprites { get; private set; }
        public IReadOnlyList<RectInt[]> HitFrames => hitBoxes;
        float[] frameTimes;

        public SevenSlashTiming(string resource, int firstHitFrame, RectInt[][] hitBoxes,
            float lead, float speed, float duration, float pixelsPerUnit, float bodyContactPose,
            float effectScale = SevenSlashEffectScale, float heightOffset = 0f, params string[] alternateColors)
        {
            this.resource = "AttackFx/" + resource;
            this.alternateColors = alternateColors;
            this.firstHitFrame = firstHitFrame;
            this.hitBoxes = hitBoxes;
            firstRecoveryFrame = firstHitFrame + hitBoxes.Length;
            this.pixelsPerUnit = pixelsPerUnit;
            this.bodyContactPose = bodyContactPose;
            Lead = lead * SevenSlashTimeScale;
            Speed = speed / SevenSlashTimeScale;
            Duration = duration * SevenSlashTimeScale;
            EffectScale = effectScale;
            HeightOffset = heightOffset;
            HitStart = FrameStart(firstHitFrame);
            HitEnd = FrameStart(firstRecoveryFrame);
        }

        public void Load()
        {
            if (!LoadPixelFxAtlas(resource, pixelsPerUnit, out var sprites, out var durations) ||
                durations.Length < firstRecoveryFrame) return;
            Sprites = sprites;
            colors.Add(sprites);
            foreach (string variant in alternateColors)
                if (LoadPixelFxAtlas(resource, pixelsPerUnit, out var alternate, out _, "AttackFx/" + variant))
                    colors.Add(alternate);
            frameTimes = new float[durations.Length + 1];
            for (int i = 0; i < durations.Length; i++) frameTimes[i + 1] = frameTimes[i] + durations[i];
            HitStart = FrameStart(firstHitFrame);
            HitEnd = FrameStart(firstRecoveryFrame);
        }

        public Sprite[] PickColor() => colors[Random.Range(0, colors.Count)];

        public float FrameStart(int frame) => Lead + (frameTimes == null ? frame * .033f : frameTimes[frame]) / Speed;

        public RectInt[] HitBoxes(float age)
        {
            int frame = firstHitFrame;
            while (frame < firstRecoveryFrame - 1 && age >= FrameStart(frame + 1)) frame++;
            return hitBoxes[frame - firstHitFrame];
        }

        public float BodyTime(float age)
        {
            if (age < HitStart) return bodyContactPose * age / HitStart;
            return Mathf.Lerp(bodyContactPose, 1f, Mathf.InverseLerp(HitStart, Duration, age));
        }
    }

    // Blade and impact bounds for consecutive active frames, measured from each atlas cell's top-left.
    // Diffuse glows, sparks and smoke are excluded.
    static readonly RectInt[][] SevenSwordFrameBoxes =
    {
        new[] { new RectInt(33, 41, 20, 9), new RectInt(48, 38, 26, 9), new RectInt(69, 40, 17, 13),
            new RectInt(77, 48, 14, 17), new RectInt(79, 60, 11, 14) },
        new[] { new RectInt(34, 41, 19, 9), new RectInt(48, 37, 26, 10), new RectInt(69, 39, 17, 14),
            new RectInt(77, 47, 14, 19), new RectInt(76, 62, 12, 18) },
        new[] { new RectInt(34, 41, 19, 9), new RectInt(48, 37, 26, 10), new RectInt(69, 39, 17, 15),
            new RectInt(77, 47, 14, 20), new RectInt(75, 63, 13, 18) },
        new[] { new RectInt(34, 41, 19, 9), new RectInt(48, 38, 26, 9), new RectInt(69, 40, 17, 14),
            new RectInt(77, 47, 14, 20), new RectInt(74, 63, 13, 17) },
        new[] { new RectInt(42, 40, 11, 8), new RectInt(48, 38, 26, 9), new RectInt(69, 40, 17, 14),
            new RectInt(77, 48, 14, 20), new RectInt(75, 64, 12, 15) }
    };

    static readonly RectInt[][] SevenSweepFrameBoxes =
    {
        new[] { new RectInt(57, 59, 22, 8), new RectInt(76, 62, 40, 7), new RectInt(112, 61, 29, 8) },
        new[] { new RectInt(58, 60, 24, 8), new RectInt(78, 63, 43, 7), new RectInt(117, 60, 25, 8),
            new RectInt(137, 57, 15, 9) },
        new[] { new RectInt(57, 60, 27, 9), new RectInt(81, 63, 41, 8), new RectInt(119, 59, 25, 10),
            new RectInt(140, 55, 17, 11), new RectInt(146, 49, 10, 9) },
        new[] { new RectInt(57, 60, 28, 10), new RectInt(82, 63, 42, 8), new RectInt(120, 59, 25, 10),
            new RectInt(139, 54, 20, 12), new RectInt(145, 48, 12, 10) },
        new[] { new RectInt(57, 61, 29, 9), new RectInt(82, 63, 42, 8), new RectInt(120, 59, 25, 10),
            new RectInt(139, 55, 20, 11), new RectInt(146, 49, 12, 11) },
        new[] { new RectInt(59, 61, 28, 9), new RectInt(83, 63, 42, 8), new RectInt(121, 59, 24, 10),
            new RectInt(140, 56, 20, 11), new RectInt(147, 51, 12, 10) }
    };

    static readonly RectInt[][] SevenCleaveFrameBoxes =
    {
        new[] { new RectInt(60, 39, 19, 11), new RectInt(73, 44, 18, 11), new RectInt(84, 49, 16, 11) },
        new[] { new RectInt(65, 39, 19, 12), new RectInt(80, 45, 18, 14), new RectInt(91, 54, 15, 20),
            new RectInt(94, 69, 14, 22) },
        new[] { new RectInt(63, 39, 20, 12), new RectInt(80, 45, 19, 12), new RectInt(91, 54, 16, 23),
            new RectInt(86, 73, 26, 23), new RectInt(77, 91, 44, 12) },
        new[] { new RectInt(78, 43, 19, 13), new RectInt(92, 52, 16, 25), new RectInt(88, 74, 23, 21),
            new RectInt(72, 92, 55, 12) },
        new[] { new RectInt(90, 47, 15, 18), new RectInt(93, 61, 17, 22), new RectInt(83, 75, 33, 21),
            new RectInt(69, 91, 60, 13) }
    };

    // The hit window starts at the first marked frame and ends after the last marked frame.
    readonly SevenSlashTiming[] sevenSlashTimings =
    {
        new SevenSlashTiming("sword-slash", 1, SevenSwordFrameBoxes, .055f, 1.65f, .26f, 36f, 2f / 6f,
            alternateColors: new[] { "sword-slash-02e94d64", "sword-slash-09b86131", "sword-slash-aa631d8e" }),
        new SevenSlashTiming("spear-sweep-422ce90b", 1, SevenSweepFrameBoxes, .045f, 1.8f, .28f, 44f, 1f / 6f,
            effectScale: SevenSlashEffectScale * 1.2f, heightOffset: .45f,
            alternateColors: new[] { "spear-sweep-1168aea5", "spear-sweep" }),
        new SevenSlashTiming("heavy-cleave-f7fd6afa", 9, SevenCleaveFrameBoxes, 0, 1.1f, .58f, 44f, 2f / 8f,
            effectScale: SevenSlashEffectScale * 1.5f,
            alternateColors: new[] { "heavy-cleave-86294eef", "heavy-cleave-c98761e0" })
    };

    readonly struct SevenSlashPlacement
    {
        public readonly Vector2 position;
        public readonly int direction;
        public readonly float posture;
        public readonly bool downward;

        public SevenSlashPlacement(float x, float y, int direction, bool low, bool downward = false)
            : this(new Vector2(x, y), direction, low ? .55f : 1f, downward)
        {
        }

        SevenSlashPlacement(Vector2 position, int direction, float posture, bool downward)
        {
            this.position = position;
            this.direction = direction;
            this.posture = posture;
            this.downward = downward;
        }

        public SevenSlashPlacement At(float x, float y) => new SevenSlashPlacement(new Vector2(x, y), direction, posture, downward);
    }

    [System.Flags]
    enum SevenSlashContact { None = 0, Wall = 1, Enemy = 2 }

    sealed class SevenSlashEffect
    {
        public SevenSlashTiming timing;
        public Sprite[] sprites;
        public SpriteRenderer renderer;
        public float age;
        public int frame, strike;
        public SevenSlashPlacement placement;
        public bool onGround, plantedImpact;
        public SevenSlashContact soundContact;
        public HashSet<Foe> continuingHits;
        public Transform pixelRoot;
        public List<SevenSlashPixel> pixels;
        public bool IsContinuing => continuingHits != null && age < timing.Duration;
        public bool IsContinuingActive => IsContinuing && age >= timing.HitStart && age < timing.HitEnd;
    }

    struct SevenSlashPixel
    {
        public SpriteRenderer renderer;
        public Vector2 origin, velocity;
        public Color color;
        public float born, duration;
        public int glitchPhase;
    }

    static readonly Color[] SevenSlashPixelPalette =
    {
        new Color32(53, 243, 255, 255), new Color32(255, 55, 187, 255),
        new Color32(176, 97, 255, 255), new Color32(229, 250, 255, 255)
    };
    const float SevenSlashPixelDrag = 23f, SevenSlashPixelFadeStart = .025f;
    readonly System.Random sevenSlashPixelRandom = new System.Random();
    Sprite sevenSlashPixelSprite;

    readonly List<SevenSlashEffect> sevenSlashEffects = new List<SevenSlashEffect>(4);
    SevenSlashEffect sevenTrackingSlash;
    SevenSlashContact sevenSlashContact;
    readonly Queue<double> sevenSlashInputs = new Queue<double>(2);
    double sevenLastSlashPress = double.NegativeInfinity;
    bool sevenCleaveAirCharging;
    SevenSlashTiming SevenCurrentSlash => sevenSlashTimings[combo - 1];
    bool SevenSlashHasHitbox => atk >= 0 && atk >= SevenCurrentSlash.HitStart && atk < SevenCurrentSlash.HitEnd;

    void StartSevenSlashEffect()
    {
        sevenTrackingSlash = null;
        var timing = SevenCurrentSlash;
        if (timing.Sprites == null) return;
        var placement = AimSevenAirSlash(timing, combo, SevenSlashAt(x, y));
        var fx = new GameObject($"攻擊特效 {combo}").AddComponent<SpriteRenderer>();
        fx.transform.SetParent(SevenCurrent.root.transform, false);
        fx.sortingOrder = 20;
        fx.enabled = false;
        sevenTrackingSlash = new SevenSlashEffect
        {
            timing = timing, sprites = timing.PickColor(), renderer = fx, strike = combo, placement = placement, onGround = grounded
        };
        sevenSlashEffects.Add(sevenTrackingSlash);
        PresentSevenSlashEffect(x, y);
    }

    void TickSevenSlashEffects(float dt)
    {
        if (sevenTrackingSlash != null && !sevenTrackingSlash.plantedImpact &&
            sevenTrackingSlash.age < sevenTrackingSlash.timing.HitEnd)
        {
            var slash = sevenTrackingSlash;
            var placement = SevenSlashAt(x, y);
            slash.placement = slash.age < slash.timing.HitStart ? AimSevenAirSlash(slash.timing, slash.strike, placement) : placement;
            slash.onGround = grounded;
        }
        for (int i = sevenSlashEffects.Count - 1; i >= 0; i--)
        {
            var effect = sevenSlashEffects[i];
            float previousAge = effect.age;
            if (effect.IsContinuing && !effect.plantedImpact)
            {
                effect.placement = effect.placement.At(x, y);
                effect.onGround = grounded;
            }
            effect.age = effect == sevenTrackingSlash && atk >= 0 ? atk : effect.age + dt;
            if (effect.IsContinuingActive)
                TrackSevenSlashWall(ref effect.soundContact, effect.timing.HitBoxes(effect.age), effect.timing, effect.placement);
            bool groundImpact = CrossedSevenCleaveImpact(effect.strike, effect.onGround, effect.timing, previousAge, effect.age);
            if (groundImpact)
            {
                effect.plantedImpact = true;
                PlaceSevenSlashEffect(effect, effect.placement);
                if (effect.continuingHits != null) sevenCleaveShakeRemaining = SevenCleaveShakeDuration;
            }
            var frames = effect.sprites;
            if (effect.age < previousAge) effect.frame = 0;
            while (effect.frame < frames.Length && effect.age >= effect.timing.FrameStart(effect.frame + 1)) effect.frame++;
            if (effect.frame == frames.Length)
            {
                if (effect == sevenTrackingSlash) sevenTrackingSlash = null;
                RetireSevenSlashEffect(effect);
                sevenSlashEffects.RemoveAt(i);
            }
            else if (effect.age >= effect.timing.Lead)
            {
                effect.renderer.sprite = frames[effect.frame];
                effect.renderer.enabled = true;
                TickSevenSlashPixels(effect, previousAge, groundImpact);
            }
        }
    }

    void TickSevenSlashPixels(SevenSlashEffect effect, float previousAge, bool groundImpact)
    {
        var timing = effect.timing;
        if (previousAge < timing.HitStart && effect.age >= timing.HitStart)
            EmitSevenSlashPixels(effect, timing.HitStart, effect.strike == 1 ? 21 : 24);

        float followup = Mathf.Lerp(timing.HitStart, timing.HitEnd, .42f);
        if (effect.strike < 3 && previousAge < followup && effect.age >= followup)
            EmitSevenSlashPixels(effect, followup, 10);
        if (groundImpact)
            EmitSevenSlashPixels(effect, timing.FrameStart(SevenCleaveGroundImpactFrame), 19, groundImpact: true);

        if (effect.pixels == null) return;
        float pixelsPerUnit = effect.sprites[0].pixelsPerUnit;
        foreach (var pixel in effect.pixels)
        {
            float age = Mathf.Max(0, effect.age - pixel.born);
            pixel.renderer.enabled = age < pixel.duration;
            if (!pixel.renderer.enabled) continue;
            float travel = (1f - Mathf.Exp(-SevenSlashPixelDrag * age)) / SevenSlashPixelDrag;
            Vector2 offset = pixel.origin + pixel.velocity * travel;

            // Step the motion in sprite pixels and give some fragments a brief scanline jump.
            bool glitch = (Mathf.FloorToInt(age * 70f) + pixel.glitchPhase) % 8 == 0;
            offset.x = Mathf.Round(offset.x) + (glitch ? 3f : 0f);
            offset.y = Mathf.Round(offset.y);
            pixel.renderer.transform.localPosition = offset / pixelsPerUnit;
            float fade = 1f - Mathf.InverseLerp(SevenSlashPixelFadeStart, pixel.duration, age);
            pixel.renderer.color = NeonOpacity(pixel.color, fade * fade * (glitch ? .45f : 1f));
        }
    }

    void EmitSevenSlashPixels(SevenSlashEffect effect, float age, int count, bool groundImpact = false)
    {
        if (effect.pixelRoot == null)
        {
            effect.pixelRoot = new GameObject("故障像素").transform;
            effect.pixelRoot.SetParent(effect.renderer.transform, false);
            effect.pixelRoot.localScale = new Vector3(effect.placement.direction, 1f, 1f);
            effect.pixels = new List<SevenSlashPixel>(43);
        }

        if (sevenSlashPixelSprite == null)
            sevenSlashPixelSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1f);

        var frame = effect.sprites[0];
        var strips = effect.timing.HitBoxes(age);
        var random = sevenSlashPixelRandom;
        for (int i = 0; i < count; i++)
        {
            var strip = groundImpact ? strips[strips.Length - 1] : strips[i % strips.Length];
            bool upper = groundImpact || random.Next(2) == 0;
            bool streak = random.Next(3) == 0;
            int size = random.Next(2, 4);
            int width = streak ? random.Next(5, 12) : size;
            int height = streak ? random.Next(1, 3) : size;
            var sprite = new GameObject("Pixel").AddComponent<SpriteRenderer>();
            sprite.transform.SetParent(effect.pixelRoot, false);
            sprite.transform.localScale = new Vector3(width / frame.pixelsPerUnit, height / frame.pixelsPerUnit, 1f);
            sprite.sprite = sevenSlashPixelSprite;
            sprite.sortingLayerID = effect.renderer.sortingLayerID;
            sprite.sortingOrder = effect.renderer.sortingOrder + 1;
            int spread = random.Next(2, 8);
            float sourceY = upper ? strip.yMin - spread : strip.yMax + spread;
            effect.pixels.Add(new SevenSlashPixel
            {
                renderer = sprite,
                origin = new Vector2(random.Next(strip.xMin, strip.xMax) - frame.pivot.x,
                    frame.rect.height - frame.pivot.y - sourceY),
                velocity = new Vector2(random.Next(170, 465) * (random.Next(groundImpact ? 2 : 3) == 0 ? -1 : 1),
                    random.Next(135, 355) * (upper ? 1 : -1)),
                color = SevenSlashPixelPalette[random.Next(SevenSlashPixelPalette.Length)],
                born = age, duration = random.Next(120, 206) * .001f,
                glitchPhase = random.Next(8)
            });
        }
    }

    void PresentSevenSlashEffect(float px, float py)
    {
        if (sevenTrackingSlash != null && !sevenTrackingSlash.plantedImpact && atk >= 0 && atk < sevenTrackingSlash.timing.HitEnd)
            PlaceSevenSlashEffect(sevenTrackingSlash, SevenSlashAt(px, py));
        foreach (var effect in sevenSlashEffects)
            if (effect.IsContinuing && !effect.plantedImpact)
                PlaceSevenSlashEffect(effect, effect.placement.At(px, py));
    }

    SevenSlashPlacement SevenSlashAt(float px, float py)
    {
        if (sevenTrackingSlash != null && sevenTrackingSlash.plantedImpact)
            return sevenTrackingSlash.placement;
        if (sevenTrackingSlash != null && sevenTrackingSlash.placement.downward)
            return sevenTrackingSlash.placement.At(px, py);
        return new SevenSlashPlacement(px, py, face, sevenLow);
    }

    SevenSlashPlacement AimSevenAirSlash(SevenSlashTiming timing, int strike, SevenSlashPlacement placement)
    {
        if (strike >= 3 || grounded || placement.downward) return placement;
        var downward = new SevenSlashPlacement(x, y, placement.direction, false, downward: true);
        foreach (var enemy in SevenCurrent.enemies)
        {
            var foe = enemy.foe;
            if (foe.hp <= 0 || foe.y >= y) continue;
            Rect body = EnemyBody(foe);
            foreach (var boxes in timing.HitFrames)
                if (SlashOverlaps(body, boxes, timing, downward, out _)) return downward;
        }
        return placement;
    }

    static void PlaceSevenSlashEffect(SevenSlashEffect effect, SevenSlashPlacement placement)
    {
        var fx = effect.renderer;
        fx.transform.position = SevenSlashOrigin(effect.timing, placement);
        fx.transform.localScale = SevenSlashScale(effect.timing);
        fx.transform.localRotation = Quaternion.Euler(0f, 0f, placement.downward ? -90f * placement.direction : 0f);
        fx.flipX = placement.direction < 0;
        if (effect.pixelRoot != null) effect.pixelRoot.localScale = new Vector3(placement.direction, 1f, 1f);
    }

    static Vector3 SevenSlashOrigin(SevenSlashTiming timing, SevenSlashPlacement placement)
    {
        float height = timing.HeightOffset * placement.posture;
        Vector2 pivot = placement.position;
        if (placement.downward)
        {
            // Rotate the horizontal stroke around the character's torso.
            pivot.x += (height - SevenDownwardSlashPivotHeight) * placement.direction;
            pivot.y += SevenDownwardSlashPivotHeight;
        }
        else pivot.y += height;
        return new Vector3(pivot.x, pivot.y, -2.15f);
    }

    static Vector3 SevenSlashScale(SevenSlashTiming timing) =>
        new Vector3(timing.EffectScale, timing.EffectScale, 1f);

    RectInt[] ActiveSevenSlashBoxes() =>
        SevenSlashHasHitbox && SevenCurrentSlash.Sprites != null
            ? SevenCurrentSlash.HitBoxes(atk)
            : null;

    Rect SevenSlashWorldBox(RectInt pixels) => SlashWorldBox(pixels, SevenCurrentSlash, SevenSlashAt(x, y));

    static Rect SlashWorldBox(RectInt pixels, SevenSlashTiming timing, SevenSlashPlacement placement)
    {
        Sprite frame = timing.Sprites[0];
        Vector3 origin = SevenSlashOrigin(timing, placement);
        Vector3 scale = SevenSlashScale(timing) / frame.pixelsPerUnit;
        float localLeft = (pixels.xMin - frame.pivot.x) * scale.x;
        float localRight = (pixels.xMax - frame.pivot.x) * scale.x;
        float bottom = (frame.rect.height - frame.pivot.y - pixels.yMax) * scale.y;
        if (placement.downward)
        {
            float top = bottom + pixels.height * scale.y;
            return new Rect(origin.x + (placement.direction > 0 ? bottom : -top), origin.y - localRight,
                pixels.height * scale.y, pixels.width * scale.x);
        }
        return new Rect(origin.x + (placement.direction > 0 ? localLeft : -localRight), origin.y + bottom,
            pixels.width * scale.x, pixels.height * scale.y);
    }

    bool SevenSlashOverlaps(Foe enemy, RectInt[] hitBoxes, out Vector2 contact)
    {
        Rect body = EnemyBody(enemy);
        var placement = SevenSlashAt(x, y);
        if (hitBoxes != null)
            return SevenStrikeOverlaps(body, hitBoxes, SevenCurrentSlash, placement, out contact);
        Rect strike = PlayerBody().Overlaps(body) ? PlayerBody() : PlayerAttack();
        contact = SlashContactPoint(body, strike);
        return PlayerOverlaps(enemy);
    }

    bool SevenStrikeOverlaps(Rect body, RectInt[] boxes, SevenSlashTiming timing, SevenSlashPlacement placement,
        out Vector2 contact)
    {
        Rect close = SevenCloseStrike(placement);
        if (close.Overlaps(body))
        {
            contact = SlashContactPoint(body, close);
            return true;
        }
        // A few sweep frames extend behind the pivot. Only actual body overlap hits behind.
        contact = default;
        if (!placement.downward && (body.center.x - placement.position.x) * placement.direction < 0) return false;
        return SlashOverlaps(body, boxes, timing, placement, out contact);
    }

    // Fill the gap between the torso and the first visible blade pixels, only on active frames.
    Rect SevenCloseStrike(SevenSlashPlacement placement)
    {
        var body = PlayerBodyAt(placement.position.x, placement.position.y, placement.posture < 1f);
        const float reach = 1.35f;
        if (placement.downward) body.yMin -= .45f;
        else if (placement.direction > 0) body.xMax = placement.position.x + reach;
        else body.xMin = placement.position.x - reach;
        return body;
    }

    static bool SlashOverlaps(Rect body, RectInt[] hitBoxes, SevenSlashTiming timing, SevenSlashPlacement placement,
        out Vector2 contact)
    {
        foreach (RectInt box in hitBoxes)
        {
            Rect strike = SlashWorldBox(box, timing, placement);
            if (!strike.Overlaps(body)) continue;
            contact = SlashContactPoint(body, strike);
            return true;
        }
        contact = default;
        return false;
    }

    static Vector2 SlashContactPoint(Rect body, Rect strike) => new Vector2(
        (Mathf.Max(body.xMin, strike.xMin) + Mathf.Min(body.xMax, strike.xMax)) * .5f,
        (Mathf.Max(body.yMin, strike.yMin) + Mathf.Min(body.yMax, strike.yMax)) * .5f);

    void TrackSevenSlashWall(ref SevenSlashContact contact, RectInt[] boxes, SevenSlashTiming timing,
        SevenSlashPlacement placement)
    {
        if ((contact & SevenSlashContact.Wall) != 0) return;
        bool touched = false;
        if (boxes == null)
            touched = SevenSlashTouchesSolid(PlayerAttack());
        else
            foreach (RectInt box in boxes)
            {
                if (!SevenSlashTouchesSolid(SlashWorldBox(box, timing, placement))) continue;
                touched = true;
                break;
            }
        if (!touched) return;
        contact |= SevenSlashContact.Wall;
        SevenSound(SevenTone.SlashWall);
    }

    bool SevenSlashTouchesSolid(Rect strike)
    {
        var room = SevenCurrent;
        foreach (Rect block in room.cover)
            if (strike.Overlaps(block)) return true;
        foreach (Rect floor in room.solidFloors)
            if (strike.Overlaps(floor)) return true;
        foreach (Rect tunnel in room.tunnels)
            if (strike.Overlaps(tunnel)) return true;
        return room.liftWall is Rect wall && strike.Overlaps(wall);
    }

    static bool CrossedSevenCleaveImpact(int strike, bool onGround, SevenSlashTiming timing, float previous, float next)
    {
        if (strike != 3 || !onGround) return false;
        float impact = timing.FrameStart(SevenCleaveGroundImpactFrame);
        return previous < impact && next >= impact;
    }

    void AdvanceSevenSlash(float dt)
    {
        if (atk < 0) return;
        var timing = SevenCurrentSlash;
        float previous = atk;
        atk += dt;
        if (combo == 3 && previous < timing.HitStart)
            AdvanceSevenCleaveWindup(timing);
        if (CrossedSevenCleaveImpact(combo, grounded, timing, previous, atk))
            sevenCleaveShakeRemaining = SevenCleaveShakeDuration;
        if (previous < timing.HitStart && atk >= timing.HitStart)
            SevenSound(SevenTone.SlashSwing);
        if (atk >= timing.Duration) atk = -1;
    }

    void AdvanceSevenCleaveWindup(SevenSlashTiming timing)
    {
        float swingStart = timing.FrameStart(SevenCleaveSwingFrame);
        if (!grounded && !SevenCleaveNearLanding(timing.HitStart - swingStart + SevenStep))
        {
            float starStart = timing.FrameStart(SevenCleaveStarFrame);
            atk = starStart + Mathf.Repeat(Mathf.Max(0, atk - starStart), swingStart - starStart);
            sevenCleaveAirCharging = true;
            return;
        }
        if (sevenCleaveAirCharging)
        {
            atk = swingStart;
            sevenCleaveAirCharging = false;
        }
        if (!grounded) atk = Mathf.Min(atk, timing.HitStart - .0001f);
    }

    bool SevenCleaveNearLanding(float lead)
    {
        if (vy >= 0) return false;
        float bottom = y + vy * lead - .5f * gravity * lead * lead;
        var room = SevenCurrent;
        foreach (var floor in room.floors)
            if (SevenLandingSurfaceWithin(floor, bottom)) return true;
        foreach (var stairs in room.stairs)
            if (x >= stairs.bounds.xMin && x <= stairs.bounds.xMax &&
                SevenLandingSurfaceWithin(new Platform(stairs.bounds.xMin, stairs.bounds.xMax, stairs.TopAt(x)), bottom))
                return true;
        foreach (var platform in room.lifts)
            if (SevenLandingSurfaceWithin(platform.Surface, bottom)) return true;
        return sevenStage == 6 && lift.gameObject.activeSelf &&
            SevenLandingSurfaceWithin(lift.GetComponent<WhiteboxPlatform>().Surface, bottom);
    }

    bool SevenLandingSurfaceWithin(Platform floor, float bottom) =>
        SevenAboveFloor(floor) && floor.top >= bottom && floor.top <= y + .031f;

    void ClearSevenSlashEffects()
    {
        foreach (var effect in sevenSlashEffects)
            RetireSevenSlashEffect(effect);
        sevenSlashEffects.Clear();
        sevenTrackingSlash = null;
        sevenSlashContact = SevenSlashContact.None;
    }

    void RetireSevenSlashEffect(SevenSlashEffect effect)
    {
        var root = effect.renderer.gameObject;
        root.SetActive(false);
        Destroy(root);
    }

    void QueueSevenSlash(double time)
    {
        if (sevenCrescentAge >= 0 || sevenCrescentQueued) return;
        if (SevenParryHoldsInput && !R07ControlLocked && hp > 0)
        {
            sevenSlashInputs.Clear();
            sevenCrescentQueued = true;
            return;
        }
        // Allow both follow-up presses to arrive before the first slash has finished.
        if (!R07ControlLocked && sevenSlashInputs.Count < 2) sevenSlashInputs.Enqueue(time);
    }

    bool TryStartSevenSlash(int requestedFace)
    {
        if (sevenCrescentQueued)
        {
            StartSevenCrescent();
            return true;
        }
        if (sevenSlashInputs.Count == 0) return false;
        double press = sevenSlashInputs.Peek();
        int next = combo > 0 && combo < sevenSlashTimings.Length && press - sevenLastSlashPress <= SevenComboPressWindow
            ? combo + 1 : 1;
        if (atk >= 0 && (next == 1 || atk < SevenCurrentSlash.HitEnd)) return false;
        foreach (var effect in sevenSlashEffects)
            if (effect.IsContinuingActive) return false;

        sevenLastSlashPress = sevenSlashInputs.Dequeue();
        CancelSevenDodge();
        face = requestedFace;
        atk = 0;
        combo = next;
        sevenCleaveAirCharging = combo == 3 && !grounded;
        swingHits.Clear();
        sevenSlashContact = SevenSlashContact.None;
        StartSevenSlashEffect();
        return true;
    }

    void CancelSevenSlash(bool keepFreshInput = false, bool keepCombo = false)
    {
        StopSevenCrescent();
        bool preserveCombo = keepCombo && (atk < 0 || atk >= SevenCurrentSlash.HitStart);
        if (!preserveCombo && (!keepFreshInput || atk >= 0)) sevenSlashInputs.Clear();
        if (sevenTrackingSlash != null && atk >= 0)
        {
            if (atk >= sevenTrackingSlash.timing.HitStart)
            {
                // Continue the released blade independently while preserving the swing's facing and hit history.
                sevenTrackingSlash.continuingHits = new HashSet<Foe>(swingHits);
                sevenTrackingSlash.soundContact = sevenSlashContact;
            }
            else
            {
                RetireSevenSlashEffect(sevenTrackingSlash);
                sevenSlashEffects.Remove(sevenTrackingSlash);
            }
        }
        sevenTrackingSlash = null;
        sevenCleaveAirCharging = false;
        atk = -1;
        if (preserveCombo) return;
        combo = 0;
        sevenLastSlashPress = double.NegativeInfinity;
    }

    void BeginSevenHurt(bool hitStop = true)
    {
        CancelSevenSlash();
        if (hp > 0)
        {
            sevenHurtRemaining = SevenHurtDuration;
            Play("Hurt");
        }
        if (hitStop) BeginSevenImpact();
        else
        {
            sevenDirty = true;
            SevenSound(SevenTone.Hit);
        }
    }

    sealed class SevenShot
    {
        public Transform visual;
        public LineRenderer trail;
        public Vector2 position, direction;
        public float remaining;
        public int damage;
    }

    readonly List<SevenShot> sevenShots = new List<SevenShot>();
    readonly Stack<SevenShot> sevenShotPool = new Stack<SevenShot>();

    bool IsSevenCombatTutorial => sevenStage == 2 || sevenStage == 3;

    Foe SevenTutorialParryTarget()
    {
        if (!IsSevenCombatTutorial) return null;
        foreach (var enemy in SevenCurrent.enemies)
        {
            var e = enemy.foe;
            if (e.hp <= 0 || enemy.shooting || !EnemyOverlaps(e)) continue;
            bool windingUp = e.state == 1 && e.t >= tuning.enemyWindup - SevenTutorialParryLead;
            bool aboutToHit = e.state == 2 && !e.ramHit;
            if (windingUp || aboutToHit) return e;
        }
        return null;
    }

    bool TrySevenTutorialParry()
    {
        if (sevenHurtRemaining > 0) return false;
        var e = SevenTutorialParryTarget();
        if (e == null) return false;
        CancelSevenDodge();
        CancelSevenSlash();
        buffer = 0;
        face = e.x >= x ? 1 : -1;
        sevenParryCooldown = .54f;
        SevenParrySuccess();
        e.state = 3;
        e.t = 0;
        e.ramHit = true;
        if (sevenStage == 3) Debug.Log("SEVEN_RANGED_MELEE_PARRIED");
        return true;
    }

    bool TrySevenParry(Foe e)
    {
        if (sevenParry < .04f || sevenParry > .22f || (e.x - x) * face < -.08f) return false;
        SevenParrySuccess();
        return true;
    }

    void SevenParrySuccess()
    {
        sevenParry = .25f;
        sevenLessons |= 32;
        sevenDirty = true;
        PlaySevenParryFeedback();
        SevenSound(SevenTone.Parry);
        Debug.Log("SEVEN_PARRY");
    }

    void TickSevenCombat(float dt)
    {
        bool slashActive = SevenSlashHasHitbox;
        RectInt[] hitBoxes = ActiveSevenSlashBoxes();
        if (slashActive)
            TrackSevenSlashWall(ref sevenSlashContact, hitBoxes, SevenCurrentSlash, SevenSlashAt(x, y));
        SevenEnemy activeUnderground = sevenStage == 6 ? SevenCurrent.enemies.Find(enemy => enemy.foe.hp > 0) : null;
        foreach (var enemy in SevenCurrent.enemies)
        {
            var e = enemy.foe;
            if (e.hp <= 0)
            {
                if (e.exitGuard) TickBoss(e, dt);
                continue;
            }
            if (e.exitGuard && !bossEngaged) continue;
            TickSevenContinuingSlashHits(enemy);
            if (e.hp > 0 && !BossIsIntangible(e) && slashActive &&
                SevenSlashOverlaps(e, hitBoxes, out Vector2 contact) && swingHits.Add(e))
                ApplySevenSlashDamage(enemy, combo, contact, SevenSlashAt(x, y).direction, ref sevenSlashContact);
            enemy.moving = false;
            if (e.hp == 0 || sevenStage == 6 && enemy != activeUnderground) continue;
            if (e.exitGuard) TickBoss(e, dt);
            else if (!sevenCrescentHeld.Contains(e))
            {
                float from = e.x;
                if (enemy.rammer) TickSevenRammer(enemy, dt);
                else TickSevenEnemy(enemy, dt);
                enemy.moving = e.x != from;
                if (enemy.moving) enemy.moveFacing = e.x > from ? 1 : -1;
            }
            if (hp <= 0 || sevenParryFeedbackAge == 0 || SevenWhiteboxInputLocked) return;
        }
        TickSevenShots(dt);
    }

    void TickSevenContinuingSlashHits(SevenEnemy enemy)
    {
        var e = enemy.foe;
        if (e.hp <= 0 || BossIsIntangible(e)) return;
        Rect body = EnemyBody(e);
        foreach (var effect in sevenSlashEffects)
        {
            if (!effect.IsContinuingActive || effect.continuingHits.Contains(e) ||
                !SevenStrikeOverlaps(body, effect.timing.HitBoxes(effect.age), effect.timing, effect.placement, out Vector2 contact)) continue;
            effect.continuingHits.Add(e);
            ApplySevenSlashDamage(enemy, effect.strike, contact, effect.placement.direction, ref effect.soundContact);
            if (e.hp == 0) break;
        }
    }

    void ApplySevenSlashDamage(SevenEnemy enemy, int strike, Vector2 contact, int direction, ref SevenSlashContact soundContact, float damageScale = 1f)
    {
        var e = enemy.foe;
        int amount = Mathf.RoundToInt((strike == 3 ? tuning.thirdAttackDamage : tuning.attackDamage) * damageScale);
        bool counter = e.state == 3;
        if (counter) amount = Mathf.RoundToInt(amount * tuning.counterMultiplier);
        int before = e.hp;
        ApplyFoeHealthDamage(e, amount, direction);
        if (e.hp < before)
        {
            if (!e.exitGuard)
            {
                enemy.hitAt = clock;
                enemy.hitDirection = direction;
                enemy.hitFacing = e.face;
            }
            enemy.health.Observe(e.hp);
            PlaySevenEnemyHit(contact, direction, strike == 3 || counter);
            if ((soundContact & SevenSlashContact.Enemy) == 0)
            {
                soundContact |= SevenSlashContact.Enemy;
                SevenSound(SevenTone.SlashEnemy);
            }
            if (hp > 0) BeginSevenImpact(playerHurt: false);
        }
        if (e.hp != 0 || before == 0) return;
        if (enemy.appearance == SevenEnemyAppearance.KeyReturn && !string.IsNullOrEmpty(enemy.mapId))
        {
            sevenReturnDefeated.Add(enemy.mapId);
            sevenDirty = true;
        }
        if (e.exitGuard) BeginR07Defeat(e);
        else
        {
            e.state = 4;
            enemy.deathAt = clock + MobRecoilTime;
        }
        if (e.exitGuard)
        {
            sevenBossDefeatAge = 0;
            SevenMessage("Boss 已擊敗。向右進入傳送門。");
            Debug.Log("SEVEN_BOSS_DEFEATED");
        }
        else if (enemy.rammer) SevenMessage("門仍然堵住。到 D2 旁按 " + SevenGameKey("F") + " 重試引撞。");
        else if (SevenClear())
        {
            bool returning = sevenHasIdCard && !sevenDoorOpen && sevenStage >= SevenReturnFirst && sevenStage <= SevenReturnLast;
            SevenMessage(returning ? (sevenStage == 2 ? "已清場。到 D1 刷卡。" : "已清場。往左返回 D1。") : "已清場。向右前進。");
        }
    }

    static Vector2 SevenThrowOrigin(Foe foe) =>
        new Vector2(foe.x + foe.face * SevenShotOffset, foe.y + SevenShotHeight);

    Vector2 SevenThrowDirection(Foe foe)
    {
        Vector2 origin = SevenThrowOrigin(foe);
        Vector2 target = PlayerBody().center;
        if (target.y <= origin.y) return Vector2.right * foe.face;
        return (target - origin).normalized;
    }

    // Sweep the projectile's square hitbox along the ray, including steep throws.
    static float SevenShotContact(Ray ray, Rect rect)
    {
        var bounds = new Bounds(rect.center, new Vector3(rect.width + 2 * SevenShotRadius,
            rect.height + 2 * SevenShotRadius, 1));
        if (bounds.Contains(ray.origin)) return 0;
        return bounds.IntersectRay(ray, out float distance) ? distance : float.PositiveInfinity;
    }

    bool SevenShotReachesPlayer(Vector2 origin, Vector2 direction, float range, out bool blocked)
    {
        var ray = new Ray(origin, direction);
        float contact = SevenShotContact(ray, PlayerBody());
        foreach (var cover in SevenCurrent.cover)
        {
            if (SevenShotContact(ray, cover) > Mathf.Min(range, contact)) continue;
            blocked = true;
            return false;
        }
        blocked = false;
        return contact <= range;
    }

    bool CanAimSevenShot(Foe foe)
    {
        if ((x - foe.x) * foe.face < 0 || !SevenShotReachesPlayer(SevenThrowOrigin(foe),
            SevenThrowDirection(foe), SevenShotSpeed * SevenShotLifetime, out _)) return false;
        Vector3 view = cam.WorldToViewportPoint(new Vector3(foe.x, foe.y + SevenShotHeight, -1.6f));
        if (view.z <= 0 || view.x < .04f || view.x > .96f || view.y < .04f || view.y > .96f) return false;

        float margin = tuning.playerHalfWidth;
        foreach (var stair in SevenCurrent.stairs)
        {
            Rect bounds = stair.bounds;
            if (x >= bounds.xMin - margin && x <= bounds.xMax + margin &&
                y <= bounds.yMax + tuning.playerBodyHeight && y >= bounds.yMin - .1f) return false;
        }
        foreach (var trap in SevenCurrent.traps)
        {
            Rect ledge = SpikeBounds(trap.module);
            if (x >= ledge.xMin - margin && x <= ledge.xMax + margin &&
                y <= ledge.yMax + tuning.playerBodyHeight && y + tuning.playerBodyHeight >= ledge.yMin)
                return false;
        }
        return true;
    }

    static void CancelSevenShotWindup(SevenEnemy enemy)
    {
        enemy.shooting = false;
        enemy.foe.state = 0;
        enemy.foe.t = 0;
    }

    float SevenEnemyRecovery(SevenEnemy enemy) => tuning.enemyRecovery * (enemy.ranged ? 1f : .7f);

    bool TryApproachSevenPlayer(SevenEnemy enemy, float dt)
    {
        var e = enemy.foe;
        float speed = tuning.enemyChase * (enemy.ranged ? 1f : 1.5f);
        float next = Mathf.MoveTowards(e.x, x, speed * dt);
        // Only melee pursuers can leave their patrol. Both need walkable ground.
        if (next == e.x || enemy.ranged && (next < e.left || next > e.right)) return false;
        var room = SevenCurrent;
        foreach (var floor in room.floors)
        {
            if (Mathf.Abs(floor.top - e.y) > .1f || next < floor.left || next > floor.right) continue;
            var body = EnemyBody(e);
            body.x += next - e.x;
            foreach (var block in room.obstacles)
                if (body.Overlaps(block)) return false;
            // The basement heavies have broad shoulders and a much narrower damage box.
            if (room.artStage == 6 && !enemy.ranged)
            {
                float halfWidth = Mathf.Max(tuning.enemyHalfWidth, 42f / SevenMapCatalog.StagePixelsPerUnit);
                body.xMin = next - halfWidth;
                body.xMax = next + halfWidth;
            }
            foreach (var block in room.solidFloors)
                if (body.Overlaps(block)) return false;
            // Pursuers follow flat floors. The continuous floor beneath a flight isn't a path through it.
            foreach (var stairs in room.stairs)
                if (body.Overlaps(stairs.bounds)) return false;
            e.x = next;
            return true;
        }
        return false;
    }

    void TickSevenEnemy(SevenEnemy enemy, float dt)
    {
        var e = enemy.foe;
        e.t += dt;
        switch (e.state)
        {
            case 0:
                float distance = Mathf.Abs(e.x - x);
                if (distance > 14f) return;
                e.face = x >= e.x ? 1 : -1;
                enemy.shooting = false;
                if (!EnemyOverlaps(e))
                {
                    bool closeIn = distance <= SevenRangedSwitch && PlayerBody().yMin < EnemyAttack(e).yMax;
                    if ((!enemy.ranged || closeIn) && TryApproachSevenPlayer(enemy, dt)) return;
                    if (!enemy.ranged || !CanAimSevenShot(e)) return;
                    enemy.shooting = true;
                }
                e.state = 1;
                e.t = 0;
                if (sevenStage == 3 && enemy.shooting) SevenMessage("品紅描邊代表不可彈反。找掩體或按 " + SevenGameKey("Shift") + " 閃避。", SevenNotice.Warning);
                break;
            case 1:
                if (enemy.shooting && !CanAimSevenShot(e))
                {
                    CancelSevenShotWindup(enemy);
                    return;
                }
                if (e.t < SevenEnemyWindup(enemy)) return;
                e.state = 2;
                e.t = 0;
                e.ramHit = false;
                if (enemy.shooting) FireSevenShot(e);
                break;
            case 2:
                if (!enemy.shooting && !e.ramHit && EnemyOverlaps(e))
                {
                    e.ramHit = true;
                    if (TrySevenParry(e))
                    {
                        e.state = 3;
                        e.t = 0;
                        return;
                    }
                    int before = hp;
                    Damage(e);
                    if (hp < before) SevenMessage("近戰命中。白光亮起時，可用 " + SevenGameKey("K") + " 招架。", SevenNotice.Warning);
                    if (enemy.ranged) Debug.Log("SEVEN_RANGED_MELEE");
                }
                if (e.t >= tuning.enemyActive)
                {
                    e.state = 3;
                    e.t = 0;
                }
                break;
            case 3:
                if (e.t >= SevenEnemyRecovery(enemy))
                {
                    e.state = 0;
                    e.t = 0;
                }
                break;
        }
    }

    float SevenEnemyWindup(SevenEnemy enemy) =>
        enemy.rammer ? RamWindup : enemy.shooting ? .88f : tuning.enemyWindup;

    const float SevenShotHeight = 1.16f, SevenShotLifetime = 2.4f;

    SevenShot CreateSevenShot()
    {
        var body = new GameObject("遠程投擲物").AddComponent<SpriteRenderer>();
        body.sprite = rangedArt.projectile;
        body.sortingLayerID = hero.sortingLayerID;
        body.sortingOrder = hero.sortingOrder + 2;
        EnemyAttackTell.Outline(EnemyAttackTell.CreateOutline(body), body, true);

        var trail = new GameObject("投擲物拖尾").AddComponent<LineRenderer>();
        trail.transform.SetParent(body.transform, false);
        trail.sharedMaterial = body.sharedMaterial;
        trail.sortingLayerID = body.sortingLayerID;
        trail.sortingOrder = body.sortingOrder - 2;
        trail.useWorldSpace = true;
        trail.positionCount = 2;
        trail.startWidth = .135f;
        trail.endWidth = .015f;
        trail.startColor = EnemyAttackTell.Magenta;
        trail.endColor = EnemyAttackTell.Magenta * new Color(1, 1, 1, 0);
        return new SevenShot { visual = body.transform, trail = trail };
    }

    void FireSevenShot(Foe e)
    {
        var shot = sevenShotPool.Count > 0 ? sevenShotPool.Pop() : CreateSevenShot();
        var visual = shot.visual;
        shot.trail.enabled = false;
        Vector2 origin = SevenThrowOrigin(e);
        Vector2 direction = SevenThrowDirection(e);
        visual.position = new Vector3(origin.x, origin.y, -1.85f);
        visual.localScale = new Vector3(-e.face, 1, 1);
        visual.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y * e.face, direction.x * e.face) * Mathf.Rad2Deg);
        visual.gameObject.SetActive(true);
        shot.position = origin;
        shot.direction = direction;
        shot.remaining = SevenShotLifetime;
        shot.damage = e.mapDamage >= 0 ? e.mapDamage : tuning.enemyDamage;
        sevenShots.Add(shot);
        Debug.Log("SEVEN_RANGED_SHOT");
    }

    void TickSevenShots(float dt)
    {
        for (int i = sevenShots.Count - 1; i >= 0; i--)
        {
            var shot = sevenShots[i];
            float travel = SevenShotSpeed * Mathf.Min(dt, shot.remaining);
            bool hit = SevenShotReachesPlayer(shot.position, shot.direction, travel, out bool blocked);
            if (blocked) Debug.Log("SEVEN_COVER_BLOCK");
            if (hit && inv <= 0 && !DodgeInvulnerable())
            {
                ApplyPlayerDamage(shot.damage, fromEnemy: true);
                SevenMessage("被彈體命中。遠程彈體不能彈反。", SevenNotice.Warning);
                Debug.Log("SEVEN_PROJECTILE_HIT");
            }
            else if (hit && DodgeInvulnerable())
            {
                SevenMessage("閃避成功 · 免傷", SevenNotice.Evade);
                Debug.Log("SEVEN_PROJECTILE_DODGED");
            }

            if (blocked || hit || (shot.remaining -= dt) <= 0)
            {
                RecycleSevenShot(shot);
                sevenShots.RemoveAt(i);
                if (SevenWhiteboxInputLocked) return;
            }
            else
            {
                shot.position += shot.direction * travel;
                Vector3 head = new Vector3(shot.position.x, shot.position.y, -1.85f);
                shot.visual.position = head;
                // Use simulation time so the tail freezes with hit stop and never extends past the hand.
                float length = SevenShotSpeed * Mathf.Min(.115f, SevenShotLifetime - shot.remaining);
                shot.trail.SetPosition(0, head);
                shot.trail.SetPosition(1, head - (Vector3)shot.direction * length);
                shot.trail.enabled = true;
            }
        }
    }

    void RecycleSevenShot(SevenShot shot)
    {
        shot.visual.gameObject.SetActive(false);
        sevenShotPool.Push(shot);
    }

    void ClearSevenShots()
    {
        foreach (var shot in sevenShots) RecycleSevenShot(shot);
        sevenShots.Clear();
    }
}
