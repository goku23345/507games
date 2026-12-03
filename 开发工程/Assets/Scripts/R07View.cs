using System;
using System.Collections.Generic;
using UnityEngine;

// All motion and rendering use the same authored millisecond timeline.
internal sealed partial class R07View
{
    internal const float PixelsPerUnit = 48f;
    const string Resource = "BossR07/";
    const int WindBurstStartFrame = 17, WindBurstSplitX = 116;
    const float WindEffectStart = .33f;
    const int CannonJoinX = 120, CannonBeamTipX = 420;

    [Serializable] class Library { public Clip[] clips; }
    [Serializable] internal class MotionKey { public int ms; public float x; }

    [Serializable]
    internal class Frame
    {
        public int x, y, w, h, ms, move;
        public float bladeX, bladeY;
        internal int start;
    }

    [Serializable]
    internal class Clip
    {
        public string id;
        public bool loop;
        public int pivotX, pivotY;
        public string[] atlases;
        public Frame[] frames;
        public MotionKey[] motion;
        internal Sprite[,] sprites;
        internal int length;
        internal int Count => frames.Length;
        internal float Seconds => length / 1000f;

        internal int Index(float time)
        {
            float ms = Mathf.Max(time, 0) * 1000f;
            if (loop) ms %= length;
            for (int i = 1; i < Count; i++)
                if (ms + .001f < frames[i].start) return i - 1;
            return Count - 1;
        }

        internal float Motion(float time)
        {
            if (motion != null && motion.Length > 0)
            {
                float ms = time * 1000;
                for (int key = 1; key < motion.Length; key++)
                    if (ms <= motion[key].ms)
                        return Mathf.Lerp(motion[key - 1].x, motion[key].x,
                            Mathf.InverseLerp(motion[key - 1].ms, motion[key].ms, ms));
                return motion[motion.Length - 1].x;
            }
            int i = Index(time);
            var a = frames[i];
            var b = frames[Mathf.Min(i + 1, Count - 1)];
            float f = Mathf.Clamp01((time * 1000f - a.start) / a.ms);
            return Mathf.Lerp(a.move, b.move, f);
        }

        internal Vector2 Blade(float time)
        {
            var frame = frames[Index(time)];
            return new Vector2(frame.bladeX, frame.bladeY);
        }
    }

    static Dictionary<string, Clip> clips;
    static Sprite[] windBurstTrail, windBurstCrystals;
    static Sprite[] cannonMuzzles, cannonShafts;
    readonly SpriteRenderer[] layers = new SpriteRenderer[4];
    readonly SpriteRenderer accent, effect, windCrystals, warning;
    readonly SpriteRenderer[] eruptions = new SpriteRenderer[3];
    readonly SpriteRenderer[] groundWarnings = new SpriteRenderer[3];
    readonly SpriteRenderer shot, shotParticles, cannonBeam, cannonMuzzle, furrow, rocks;
    readonly SpriteRenderer cannonChargeReticle, cannonChargeLane;
    readonly List<WorldEffect> impacts = new List<WorldEffect>();
    sealed class WorldEffect
    {
        public SpriteRenderer renderer;
        public Clip clip;
        public float age;
    }
    static Sprite warningRing, groundWarningSprite, cannonReticleSprite, cannonLaneSprite;
    internal Transform Root { get; }

    internal R07View(Transform parent)
    {
        Load();
        Root = new GameObject("R-07 / pixel sprites").transform;
        Root.SetParent(parent, false);
        layers[0] = AddLayer("R-07 body", 8);
        layers[1] = AddLayer("R-07 trail", 4);
        layers[2] = AddLayer("R-07 axe", 6);
        layers[3] = AddLayer("R-07 flame arc", 5);
        accent = AddLayer("R-07 charge", 9);
        effect = AddLayer("R-07 wind FX", 12);
        windCrystals = AddLayer("R-07 wind crystals", 13);
        for (int i = 0; i < eruptions.Length; i++)
        {
            eruptions[i] = AddLayer(i == 0 ? "R-07 attack FX" : "R-07 extra spike " + i, 7);
            groundWarnings[i] = AddLayer("R-07 ground danger " + i, 13);
            groundWarnings[i].sprite = GroundWarningSprite();
        }
        warning = AddLayer("R-07 skill warning", 11);
        warning.sprite = WarningRing();
        warning.enabled = false;
        shot = AddLayer("R-07 shockwave", 15);
        shotParticles = AddLayer("R-07 shockwave particles", 16);
        cannonBeam = AddLayer("R-07 cannon beam", 14);
        cannonMuzzle = AddLayer("R-07 cannon muzzle", 15);
        cannonChargeLane = AddLayer("R-07 cannon warning lane", 6);
        cannonChargeLane.sprite = CannonWarningSprite(false);
        cannonChargeReticle = AddLayer("R-07 cannon charge reticle", 17);
        cannonChargeReticle.sprite = CannonWarningSprite(true);
        furrow = AddLayer("R-07 recoil furrow", 6);
        rocks = AddLayer("R-07 recoil rocks", 12);
        Show("idle", 0, -1);
    }

    SpriteRenderer AddLayer(string name, int order)
    {
        var layer = new GameObject(name).AddComponent<SpriteRenderer>();
        layer.transform.SetParent(Root, false);
        layer.sortingOrder = order;
        return layer;
    }

    static void Load()
    {
        if (clips != null) return;
        var file = Resources.Load<TextAsset>(Resource + "Clips");
        var library = JsonUtility.FromJson<Library>(file.text);
        var loaded = new Dictionary<string, Clip>();
        foreach (var clip in library.clips)
        {
            clip.sprites = new Sprite[clip.atlases.Length, clip.Count];
            for (int i = 0; i < clip.Count; i++)
            {
                clip.frames[i].start = clip.length;
                clip.length += clip.frames[i].ms;
            }

            for (int layer = 0; layer < clip.atlases.Length; layer++)
            {
                var atlas = Resources.Load<Texture2D>(Resource + clip.atlases[layer]);
                if (atlas == null) throw new InvalidOperationException("R-07 atlas missing: " + clip.atlases[layer]);
                atlas.filterMode = FilterMode.Point;
                for (int i = 0; i < clip.Count; i++)
                {
                    var f = clip.frames[i];
                    var pivot = new Vector2((float)clip.pivotX / f.w, 1 - (float)clip.pivotY / f.h);
                    clip.sprites[layer, i] = Sprite.Create(atlas, new Rect(f.x, f.y, f.w, f.h),
                        pivot, PixelsPerUnit, 0, SpriteMeshType.FullRect);
                }
            }
            loaded.Add(clip.id, clip);
        }
        LoadWindBurst(loaded["wind-fx"]);
        LoadCannonSprites(loaded["violet-pulse-beam"]);
        clips = loaded;
    }

    static void LoadWindBurst(Clip wind)
    {
        // Frames 39 onward of the source combine a leftward trail with a rightward crystal burst.
        windBurstTrail = new Sprite[wind.Count - WindBurstStartFrame];
        windBurstCrystals = new Sprite[windBurstTrail.Length];
        var atlas = wind.sprites[0, 0].texture;
        for (int i = 0; i < windBurstTrail.Length; i++)
        {
            Frame frame = wind.frames[WindBurstStartFrame + i];
            float pivotY = 1 - (float)wind.pivotY / frame.h;
            int burstWidth = frame.w - WindBurstSplitX;
            windBurstTrail[i] = Sprite.Create(atlas, new Rect(frame.x, frame.y, WindBurstSplitX, frame.h),
                new Vector2(1, pivotY), PixelsPerUnit, 0, SpriteMeshType.FullRect);
            windBurstCrystals[i] = Sprite.Create(atlas, new Rect(frame.x + WindBurstSplitX, frame.y, burstWidth, frame.h),
                new Vector2((float)(wind.pivotX - WindBurstSplitX) / burstWidth, pivotY), PixelsPerUnit, 0, SpriteMeshType.FullRect);
        }
    }

    static void LoadCannonSprites(Clip beam)
    {
        cannonMuzzles = new Sprite[beam.Count];
        cannonShafts = new Sprite[beam.Count];
        var atlas = beam.sprites[0, 0].texture;
        for (int i = 0; i < beam.Count; i++)
        {
            Frame frame = beam.frames[i];
            float pivotY = 1 - (float)beam.pivotY / frame.h;
            cannonMuzzles[i] = Sprite.Create(atlas, new Rect(frame.x, frame.y, CannonJoinX, frame.h),
                new Vector2((float)beam.pivotX / CannonJoinX, pivotY), PixelsPerUnit, 0, SpriteMeshType.FullRect);
            cannonShafts[i] = Sprite.Create(atlas,
                new Rect(frame.x + CannonJoinX, frame.y, frame.w - CannonJoinX, frame.h),
                new Vector2(0, pivotY), PixelsPerUnit, 0, SpriteMeshType.FullRect);
        }
    }

    internal static Clip Get(string id)
    {
        Load();
        return clips[id];
    }

    static void Set(SpriteRenderer layer, Sprite sprite, int facing, Vector2 offset)
    {
        layer.sprite = sprite;
        layer.flipX = facing < 0;
        layer.transform.localPosition = new Vector3(offset.x * facing, offset.y, 0);
    }

    void ShowEffect(SpriteRenderer layer, string id, float time, int facing, Vector2 offset)
    {
        if (id == null || time < 0) { layer.sprite = null; return; }
        var clip = Get(id);
        Set(layer, clip.loop || time < clip.Seconds ? clip.sprites[0, clip.Index(time)] : null, facing, offset);
    }

    static Sprite WarningRing()
    {
        if (warningRing != null) return warningRing;
        const int size = 112;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = x - 55.5f, dy = y - 55.5f;
            float edge = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - 48);
            if (edge <= 1.1f) pixels[y * size + x] = new Color32(243, 169, 255, 255);
            else if (edge <= 3.1f) pixels[y * size + x] = new Color32(175, 55, 255, 240);
            else if (edge <= 5f) pixels[y * size + x] = new Color32(122, 35, 241, 83);
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        warningRing = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, PixelsPerUnit);
        return warningRing;
    }

    internal void ShowWarning(float progress)
    {
        warning.enabled = progress >= 0 && progress < 1;
        if (!warning.enabled) return;
        warning.transform.localPosition = new Vector3(0, 1.29f, 0);
        warning.transform.localScale = new Vector3(Mathf.Lerp(.74f, 1.10f, progress),
            Mathf.Lerp(1.03f, 1.38f, progress), 1);
        warning.color = new Color(1, 1, 1, Mathf.Sin(Mathf.PI * Mathf.Pow(progress, .62f)));
    }

    static Sprite CannonWarningSprite(bool reticle)
    {
        if (reticle && cannonReticleSprite != null) return cannonReticleSprite;
        if (!reticle && cannonLaneSprite != null) return cannonLaneSprite;
        int width = reticle ? 96 : 1, height = reticle ? 96 : 32;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[width * height];
        var gold = new Color32(255, 223, 122, 255);
        var glow = new Color32(255, 72, 74, 170);
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            if (reticle)
            {
                float dx = x - 47.5f, dy = y - 47.5f;
                float radius = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                float sector = Mathf.Abs(Mathf.Repeat(angle + 22.5f, 45f) - 22.5f);
                bool tick = sector < 4 && radius >= 33 && radius <= 45;
                bool rim = radius >= 39 && radius <= 42 && sector < 17;
                bool interior = radius >= 28 && radius <= 30 && sector > 9;
                pixels[y * width + x] = tick || rim ? gold : interior ? glow : default;
            }
            else
            {
                int edge = Mathf.Min(y, height - 1 - y);
                pixels[y] = edge == 0 ? gold : edge < 4 ? glow : new Color32(255, 28, 82, 52);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * .5f,
            PixelsPerUnit, 0, SpriteMeshType.FullRect);
        if (reticle) cannonReticleSprite = sprite;
        else cannonLaneSprite = sprite;
        return sprite;
    }

    internal void ShowCannonCharge(Rect lane, Vector2 muzzle, float progress)
    {
        float intensity = .74f + .26f * Mathf.Sin(progress * progress * 49f);
        cannonChargeLane.enabled = lane.width > 0;
        cannonChargeLane.transform.position = new Vector3(lane.center.x, lane.center.y, Root.position.z);
        cannonChargeLane.transform.localScale = new Vector3(lane.width * PixelsPerUnit, lane.height * PixelsPerUnit / 32f, 1);
        cannonChargeLane.color = new Color(1, 1, 1, Mathf.Lerp(.49f, .95f, progress) * intensity);
        cannonChargeReticle.enabled = true;
        cannonChargeReticle.transform.position = new Vector3(muzzle.x, muzzle.y, Root.position.z);
        cannonChargeReticle.transform.localRotation = Quaternion.Euler(0, 0, 135f * progress);
        cannonChargeReticle.transform.localScale = Vector3.one * Mathf.Lerp(1.7f, .68f, progress);
        cannonChargeReticle.color = new Color(1, 1, 1, intensity);
    }

    static Sprite GroundWarningSprite()
    {
        if (groundWarningSprite != null) return groundWarningSprite;
        const int width = 132, height = 16;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            bool rim = x < 3 || x >= width - 3 || y < 2 || y >= height - 3;
            bool arrow = y >= 10 && Mathf.Abs(x - width / 2) <= (y - 10) * 2;
            pixels[y * width + x] = rim || arrow ? new Color32(255, 75, 86, 255) :
                (x + y) % 16 < 6 ? new Color32(255, 35, 62, 202) : new Color32(103, 4, 23, 192);
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return groundWarningSprite = Sprite.Create(texture, new Rect(0, 0, width, height),
            new Vector2(.5f, 0), PixelsPerUnit);
    }

    internal void ShowGroundWarning(int column, bool visible, Vector2 offset, bool locked, float age)
    {
        var marker = groundWarnings[column];
        marker.enabled = visible;
        if (!visible) return;
        marker.transform.localPosition = new Vector3(offset.x, offset.y + .015f, 0);
        float brightness = locked ? .78f + .22f * Mathf.Cos(age * 28f) : 1f;
        marker.color = new Color(1, locked ? 1 : .84f, locked ? 1 : .84f, brightness);
    }

    internal void ShowEruption(int column, float age, int facing, Vector2 worldOffset)
    {
        var eruption = eruptions[column];
        ShowEffect(eruption, "eruption-fx", age, facing, Vector2.zero);
        eruption.transform.localPosition = worldOffset;
        eruption.transform.localScale = new Vector3(2, 2, 1);
    }

    internal void ShowWind(float age, int direction, bool withCrystals, float crystalX)
    {
        // The spin sheet's last held pose has the wrist pulled back. Use forward arm poses on release.
        if (Get("sweep").Index(age) == 8)
        {
            var arm = Get("palm");
            int frame = age < KnightLevel.R07SweepStart + .045f ? 3 :
                age < KnightLevel.R07SweepEnd ? 4 : age < .68f ? 5 : 6;
            Set(layers[0], arm.sprites[0, frame], direction, Vector2.zero);
        }
        // The two source layers have opposite directions. The crystals release ahead of the wrist.
        float windAge = age - WindEffectStart;
        Vector2 origin = KnightLevel.R07WindOrigin;
        effect.color = withCrystals ? Color.white : new Color(1, 1, 1,
            1 - Mathf.InverseLerp(KnightLevel.R07WindCrystalStart - .10f, KnightLevel.R07WindCrystalStart, age));
        float scale = KnightLevel.R07WindScale;
        effect.transform.localScale = windCrystals.transform.localScale = new Vector3(scale, scale, 1);
        var wind = Get("wind-fx");
        if (windAge < 0 || windAge >= wind.Seconds) return;
        int index = wind.Index(windAge);
        if (index < WindBurstStartFrame)
        {
            Set(effect, wind.sprites[0, index], -direction, new Vector2(-origin.x, origin.y));
            return;
        }
        if (!withCrystals) return;

        float croppedCenter = (wind.pivotX - WindBurstSplitX) * scale / PixelsPerUnit;
        int burstFrame = index - WindBurstStartFrame;
        Set(effect, windBurstTrail[burstFrame], -direction, new Vector2(-origin.x - croppedCenter, origin.y));
        Set(windCrystals, windBurstCrystals[burstFrame], direction,
            new Vector2(crystalX, KnightLevel.R07WindCrystalOrigin.y));
    }

    internal void ShowShockwave(float age, Vector2 position, Vector2 direction, int facing)
    {
        float angle = Mathf.Atan2(direction.y, direction.x * facing) * Mathf.Rad2Deg * facing;
        ShowAt(shot, "shock-projectile", age, position, facing, angle);
        ShowAt(shotParticles, "shock-cyber-projectile", age, position, facing, angle);
    }

    internal void ShowCannon(float beamAge, Vector2 muzzle, float beamWidth, Vector2 releaseFeet, float recoilAge, int facing)
    {
        var beam = Get("violet-pulse-beam");
        if (beamAge >= 0 && beamAge < beam.Seconds)
        {
            int frame = beam.Index(beamAge);
            float join = (CannonJoinX - beam.pivotX) / PixelsPerUnit;
            Set(cannonMuzzle, cannonMuzzles[frame], facing, Vector2.zero);
            cannonMuzzle.transform.position = new Vector3(muzzle.x, muzzle.y, Root.position.z);
            cannonMuzzle.transform.localScale = new Vector3(1, .86f, 1);
            if (beamWidth > join)
            {
                Set(cannonBeam, cannonShafts[frame], facing, Vector2.zero);
                cannonBeam.transform.position = new Vector3(muzzle.x + join * facing, muzzle.y, Root.position.z);
                cannonBeam.transform.localScale = new Vector3((beamWidth - join) * PixelsPerUnit /
                    (CannonBeamTipX - CannonJoinX), .86f, 1);
            }
        }
        ShowAt(furrow, "ultimate-furrow", recoilAge, releaseFeet, facing);
        ShowAt(rocks, "ultimate-rocks", recoilAge, releaseFeet, facing);
    }

    void ShowAt(SpriteRenderer layer, string id, float age, Vector2 world, int facing, float angle = 0)
    {
        ShowEffect(layer, id, age, facing, Vector2.zero);
        if (layer.sprite == null) return;
        layer.transform.position = new Vector3(world.x, world.y, Root.position.z);
        layer.transform.localRotation = Quaternion.Euler(0, 0, angle);
    }

    internal void AddImpact(string id, Vector2 position, int facing, int sortingOrder = 17, float angle = 0)
    {
        var impact = impacts.Find(item => item.clip == null);
        if (impact == null)
        {
            impact = new WorldEffect { renderer = AddLayer("R-07 surface or projectile FX", sortingOrder) };
            impact.renderer.transform.SetParent(Root.parent, false);
            impacts.Add(impact);
        }
        impact.clip = Get(id);
        impact.age = 0;
        impact.renderer.sortingOrder = sortingOrder;
        ShowAt(impact.renderer, id, 0, position, facing, angle);
    }

    internal void TickImpacts(float dt, bool clear = false)
    {
        foreach (var impact in impacts)
        {
            if (impact.clip == null) continue;
            impact.age += dt;
            if (!clear && impact.age < impact.clip.Seconds)
                impact.renderer.sprite = impact.clip.sprites[0, impact.clip.Index(impact.age)];
            else
            {
                impact.renderer.sprite = null;
                impact.clip = null;
            }
        }
    }

    internal void Show(string id, float time, int facing)
    {
        ClearRift();
        effect.sprite = windCrystals.sprite = null;
        cannonChargeReticle.enabled = cannonChargeLane.enabled = false;
        shot.sprite = shotParticles.sprite = cannonMuzzle.sprite = cannonBeam.sprite = furrow.sprite = rocks.sprite = null;
        for (int i = 0; i < eruptions.Length; i++)
        {
            eruptions[i].sprite = null;
            groundWarnings[i].enabled = false;
        }
        var clip = Get(id);
        int frame = clip.Index(time);
        layers[1].sortingOrder = id == "palm" ? 9 : 4;
        for (int i = 0; i < layers.Length; i++)
            Set(layers[i], i < clip.atlases.Length ? clip.sprites[i, frame] : null, facing, Vector2.zero);

        if (id == "shockwave") ShowEffect(accent, "shock-hand", time - .095f, facing, Vector2.zero);
        else ShowEffect(accent, id == "triglav" ? "channel-fx" : null, time, facing, Vector2.zero);
    }
}
