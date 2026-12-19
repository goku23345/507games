using UnityEngine;

internal sealed partial class R07View
{
    enum RiftLook { Portal, Arc, Smoke, Burst, Streak, Shadow }

    sealed class RiftLayer
    {
        internal SpriteRenderer renderer;
        internal MaterialPropertyBlock properties;
    }

    static Sprite riftQuad;
    static Material riftDissolveMaterial, riftEnergyMaterial;
    static readonly int RiftCutoff = Shader.PropertyToID("_RiftCutoff");
    static readonly int RiftCharge = Shader.PropertyToID("_RiftCharge");
    static readonly int RiftPhase = Shader.PropertyToID("_RiftTime");
    static readonly int RiftMode = Shader.PropertyToID("_RiftMode");
    static readonly int RiftEcho = Shader.PropertyToID("_RiftEcho");
    static readonly int RiftRegion = Shader.PropertyToID("_RiftRegion");
    static readonly int BodyFlash = Shader.PropertyToID("_BodyFlash");
    static readonly int PhaseGlow = Shader.PropertyToID("_PhaseGlow");
    static readonly int PhaseFrame = Shader.PropertyToID("_PhaseFrame");
    static readonly Color RiftGhostColor = new Color(.93f, .61f, 1f);

    RiftLayer riftDeparture, riftArrival, riftTrail, riftTrailWake, riftResidue, riftLandingDust;
    RiftLayer riftOuterArc, riftInnerArc, riftCharge, riftArrivalSmoke, riftArrivalFlash;
    RiftLayer introShadow;
    RiftLayer[] riftLayers;
    SpriteRenderer[] riftEchoes;
    Material riftOriginalMaterial;
    MaterialPropertyBlock riftBodyProperties;
    bool riftBodyShaded;

    void LoadRiftView()
    {
        if (riftLayers != null) return;
        if (riftQuad == null)
        {
            Texture2D white = Texture2D.whiteTexture;
            riftQuad = Sprite.Create(white, new Rect(0, 0, white.width, white.height),
                Vector2.one * .5f, white.width * .5f, 0, SpriteMeshType.FullRect);
            riftDissolveMaterial = new Material(Resources.Load<Shader>(Resource + "RiftDissolve"));
            riftEnergyMaterial = new Material(Resources.Load<Shader>(Resource + "RiftEnergy"));
        }

        riftDeparture = CreateRiftLayer("R-07 departure rift", 11, RiftLook.Portal);
        riftArrival = CreateRiftLayer("R-07 arrival rift", 11, RiftLook.Portal);
        riftTrail = CreateRiftLayer("R-07 rift crossing", 12, RiftLook.Streak);
        riftTrailWake = CreateRiftLayer("R-07 rift crossing wake", 6, RiftLook.Smoke);
        riftResidue = CreateRiftLayer("R-07 rift fragments", 10, RiftLook.Smoke);
        riftLandingDust = CreateRiftLayer("R-07 rift landing dust", 9, RiftLook.Smoke);
        riftOuterArc = CreateRiftLayer("R-07 rift outer arc", 12, RiftLook.Arc);
        riftInnerArc = CreateRiftLayer("R-07 rift inner arc", 7, RiftLook.Arc);
        riftCharge = CreateRiftLayer("R-07 rift charge flash", 13, RiftLook.Burst);
        riftArrivalSmoke = CreateRiftLayer("R-07 rift arrival smoke", 7, RiftLook.Smoke);
        riftArrivalFlash = CreateRiftLayer("R-07 rift arrival flash", 13, RiftLook.Burst);
        introShadow = CreateRiftLayer("R-07 drop shadow", 3, RiftLook.Shadow);
        riftLayers = new[] { introShadow, riftDeparture, riftArrival, riftTrail, riftTrailWake, riftResidue, riftLandingDust,
            riftOuterArc, riftInnerArc, riftCharge, riftArrivalSmoke, riftArrivalFlash };

        riftEchoes = new[] { AddLayer("R-07 rift near echo", 9), AddLayer("R-07 rift far echo", 6) };
        foreach (var echo in riftEchoes) echo.sharedMaterial = riftDissolveMaterial;
        riftBodyProperties = new MaterialPropertyBlock();
        if (actorLight != null)
        {
            // Keep the room lighting on the body during the phase change, not on portal echoes.
            riftBodyProperties.SetVectorArray("_Lamps", actorLight.GetVectorArray("_Lamps"));
            riftBodyProperties.SetVector("_Room", actorLight.GetVector("_Room"));
            riftBodyProperties.SetFloat("_ArenaFill", actorLight.GetFloat("_ArenaFill"));
        }
        var echoProperties = new MaterialPropertyBlock();
        echoProperties.SetFloat(RiftEcho, 1);
        foreach (var echo in riftEchoes) echo.SetPropertyBlock(echoProperties);
    }

    RiftLayer CreateRiftLayer(string name, int order, RiftLook look)
    {
        var renderer = AddLayer(name, order);
        renderer.sprite = riftQuad;
        renderer.sharedMaterial = riftEnergyMaterial;
        renderer.enabled = false;
        var properties = new MaterialPropertyBlock();
        properties.SetFloat(RiftMode, (float)look);
        return new RiftLayer { renderer = renderer, properties = properties };
    }

    void ClearRift()
    {
        if (riftLayers == null) return;
        foreach (var layer in riftLayers) layer.renderer.enabled = false;
        foreach (var echo in riftEchoes) echo.sprite = null;
        if (!riftBodyShaded) return;
        layers[0].sharedMaterial = riftOriginalMaterial;
        layers[0].SetPropertyBlock(null);
        riftBodyShaded = false;
    }

    internal const float EntranceReveal = 2.60f, EntranceLand = 3.50f;

    internal void ShowEntrance(float age, int facing)
    {
        Show("entrance", age - EntranceReveal, facing);
        LoadRiftView();
        Vector2 ground = Root.position;
        float opening = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.14f, 2.70f, age));
        float portal = opening * (1 - Mathf.InverseLerp(3.18f, 3.58f, age));
        Vector2 seam = ground + new Vector2(-.26f * facing, 4.8f);
        DrawRiftLayer(riftArrival, seam, new Vector2(1.85f, .10f + .72f * opening),
            9f * facing, portal, age);
        DrawRiftLayer(riftArrivalSmoke, seam + Vector2.down * .46f, new Vector2(1.65f, .98f),
            0, portal * .7f, age);

        float fall = Mathf.InverseLerp(3.08f, EntranceLand, age);
        var body = layers[0];
        if (age < EntranceReveal) body.sprite = null;
        else if (age >= 5.54f) Set(body, Get("idle").sprites[0, Get("idle").Index(age - 5.54f)], facing, Vector2.zero);
        else
        {
            body.transform.localPosition = Vector3.up * (2.52f * (1 - fall * fall));
            float cutoff = 1 - Mathf.InverseLerp(EntranceReveal, EntranceReveal + .22f, age);
            if (cutoff > 0) ShadeRiftBody(cutoff, .30f);
        }

        float shade = Mathf.InverseLerp(1.64f, 2.5f, age);
        DrawRiftLayer(introShadow, ground + Vector2.up * .035f,
            new Vector2(.18f + shade * .56f + fall * .38f, .10f + .08f * fall), 0,
            shade * (1 - Mathf.InverseLerp(4.9f, 5.54f, age)), age);
        float dust = Mathf.InverseLerp(EntranceLand, 4.39f, age);
        if (age >= EntranceLand)
        {
            Vector2 spread = Vector2.right * (.18f + 1.39f * Mathf.Sqrt(dust));
            Vector2 lift = ground + Vector2.up * (.08f + .20f * dust);
            Vector2 scale = new Vector2(.62f + .72f * dust, .30f + .25f * dust);
            DrawRiftLayer(riftLandingDust, lift + spread, scale, 6, 1 - dust, age);
            DrawRiftLayer(riftResidue, lift - spread, scale, -6, 1 - dust, age + .47f);
        }
    }

    internal void ShowRift(float age, int facing, Vector2 origin, Vector2 destination)
    {
        Show("idle", 0, facing);
        if (age < 0) return;
        LoadRiftView();
        const float vanish = KnightLevel.R07RiftVanish, appear = KnightLevel.R07RiftAppear;
        const float land = KnightLevel.R07RiftLand;

        UpdateRiftBody(age, facing);
        Vector2 from = origin + new Vector2(facing * .63f, 2.80f);
        Vector2 to = destination + new Vector2(-facing * .12f, 2.78f);
        Vector2 path = to - from;
        float pathAngle = Mathf.Atan2(path.y, path.x) * Mathf.Rad2Deg;

        float opening = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.05f, .39f, age));
        float departure = opening * (1 - Mathf.InverseLerp(vanish, .81f, age));
        DrawRiftLayer(riftDeparture, from, new Vector2(1.96f, 1.60f) * (.23f + .77f * departure),
            18f + age * 93f, departure, age);

        float coil = Mathf.InverseLerp(.065f, .24f, age) * (1 - Mathf.InverseLerp(.42f, .65f, age));
        Vector2 chest = origin + Vector2.up * 1.40f;
        DrawRiftLayer(riftOuterArc, chest, new Vector2(2.02f, 2.04f), -29f * facing + age * 160f,
            coil * .98f, age * 1.15f);
        DrawRiftLayer(riftInnerArc, chest + Vector2.up * .13f, new Vector2(1.54f, 1.76f),
            42f * facing - age * 146f, coil * .72f, age + .41f);
        float gather = Mathf.InverseLerp(.045f, .19f, age) * (1 - Mathf.InverseLerp(.27f, .43f, age));
        DrawRiftLayer(riftCharge, origin + new Vector2(facing * .32f, 2.16f + .55f * opening),
            Vector2.one * (.48f + gather * .63f), age * 115f, gather, age);

        float residue = Mathf.InverseLerp(.25f, vanish, age);
        DrawRiftLayer(riftResidue, origin + new Vector2(facing * .18f * residue, 1.09f + .65f * residue),
            new Vector2(1.07f + residue * .59f, 1.58f + residue * .35f), -13f * facing,
            residue * (1 - Mathf.InverseLerp(.78f, 1.13f, age)), age);

        float crossing = Mathf.InverseLerp(vanish, appear, age);
        float trace = Mathf.Sin(crossing * Mathf.PI);
        Vector2 crossingCenter = Vector2.Lerp(from, to, crossing) + Vector2.up * (.34f * trace);
        DrawRiftLayer(riftTrail, crossingCenter, new Vector2(1.30f + .95f * trace, .57f),
            pathAngle, trace, age);
        DrawRiftLayer(riftTrailWake, Vector2.Lerp(from, to, Mathf.Max(0, crossing - .17f)),
            new Vector2(1.85f + .55f * trace, .56f + .14f * trace), pathAngle, trace * .81f, age + .21f);

        float arrival = Mathf.InverseLerp(.67f, appear + .035f, age) * (1 - Mathf.InverseLerp(.91f, 1.17f, age));
        DrawRiftLayer(riftArrival, to, new Vector2(1.89f, 1.60f) * (.36f + .64f * arrival),
            -22f - age * 122f, arrival, age + .21f);
        DrawRiftLayer(riftArrivalSmoke, to + Vector2.down * (.46f + .47f * Mathf.InverseLerp(appear, 1.27f, age)),
            new Vector2(1.95f, 2.01f), 14f * facing,
            Mathf.InverseLerp(.71f, .84f, age) * (1 - Mathf.InverseLerp(1.00f, 1.35f, age)), age + .52f);

        float flash = Mathf.InverseLerp(appear - .068f, appear + .012f, age) *
            (1 - Mathf.InverseLerp(appear + .012f, appear + .22f, age));
        DrawRiftLayer(riftArrivalFlash, to + Vector2.down * (.30f * flash),
            new Vector2(1.38f + flash * .78f, .91f + flash * .59f), pathAngle - 17f * facing, flash, age);
        DrawRiftEchoes(age, facing);

        float dust = Mathf.InverseLerp(land, KnightLevel.R07RiftPoseEnd, age);
        DrawRiftLayer(riftLandingDust, destination + Vector2.up * (.11f + .26f * dust),
            new Vector2(.94f + dust * 1.66f, .28f + dust * .22f), 0,
            age >= land ? (1 - dust) * .91f : 0, age);
    }

    void UpdateRiftBody(float age, int facing)
    {
        const float vanish = KnightLevel.R07RiftVanish, appear = KnightLevel.R07RiftAppear;
        const float land = KnightLevel.R07RiftLand;
        if (age < vanish)
        {
            int armFrame = age < .09f ? 1 : age < .20f ? 2 : 3;
            Set(layers[0], Get("triglav").sprites[0, armFrame], facing, Vector2.zero);
            float cut = Mathf.InverseLerp(.27f, vanish, age);
            ShadeRiftBody(cut, Mathf.Lerp(.32f, 1f, cut));
        }
        else if (age < appear) layers[0].sprite = null;
        else if (age < land)
        {
            Set(layers[0], Get("sweep").sprites[0, 2], facing, Vector2.zero);
            float assembling = Mathf.InverseLerp(appear, appear + .17f, age);
            if (assembling < 1) ShadeRiftBody(1 - assembling, 1 - assembling * .72f);
        }
        else if (age < 1.28f)
            Set(layers[0], Get("ultimate").sprites[0, 3], facing, Vector2.zero);
        else if (age < 1.43f)
            Set(layers[0], Get("triglav").sprites[0, 13], facing, Vector2.zero);
    }

    void DrawRiftEchoes(float age, int facing)
    {
        const float appear = KnightLevel.R07RiftAppear;
        if (age < appear || age >= 1.12f) return;
        float progress = Mathf.InverseLerp(appear, 1.12f, age);
        float envelope = Mathf.InverseLerp(appear, appear + .05f, age) * (1 - progress);
        var pose = Get("sweep").sprites[0, 2];
        for (int i = 0; i < riftEchoes.Length; i++)
        {
            float lag = (i + 1) * (.43f + .21f * progress);
            var echo = riftEchoes[i];
            Set(echo, pose, facing, new Vector2(-lag * .67f, lag * .78f));
            echo.transform.localScale = new Vector3(1.03f + .04f * i, 1.05f, 1);
            echo.color = new Color(RiftGhostColor.r, RiftGhostColor.g, RiftGhostColor.b,
                envelope * (.62f - i * .19f));
        }
    }

    void ShadeRiftBody(float cutoff, float charge)
    {
        var actor = layers[0];
        riftOriginalMaterial = actor.sharedMaterial;
        actor.sharedMaterial = riftDissolveMaterial;
        if (actorLight != null) riftBodyProperties.SetVector("_Loss", actorLight.GetVector("_Loss"));
        riftBodyProperties.SetFloat(BodyFlash, 0);
        riftBodyProperties.SetFloat(PhaseGlow, 0);
        riftBodyProperties.SetFloat(RiftCutoff, cutoff);
        riftBodyProperties.SetFloat(RiftCharge, charge);
        Rect frame = actor.sprite.rect;
        float textureHeight = actor.sprite.texture.height;
        riftBodyProperties.SetVector(RiftRegion, new Vector4(frame.y / textureHeight, textureHeight / frame.height, 0, 0));
        actor.SetPropertyBlock(riftBodyProperties);
        riftBodyShaded = true;
    }

    internal void ShowHit(bool flash, float offset)
    {
        var actor = layers[0];
        if (actor.sprite == null) return;
        actor.transform.localPosition += Vector3.right * offset;
        if (!flash) return;
        LoadRiftView();
        if (!riftBodyShaded) ShadeRiftBody(0, 0);
        riftBodyProperties.SetFloat(BodyFlash, 1);
        actor.SetPropertyBlock(riftBodyProperties);
    }

    internal void ShowPhaseTwoGlow()
    {
        var actor = layers[0];
        if (actor.sprite == null) return;
        LoadRiftView();
        if (!riftBodyShaded) ShadeRiftBody(0, 0);

        // Limit halo taps to the current animation cell, including substituted wind and rift poses.
        Rect frame = actor.sprite.rect;
        var texture = actor.sprite.texture;
        riftBodyProperties.SetVector(PhaseFrame, new Vector4(
            (frame.xMin + .5f) / texture.width, (frame.yMin + .5f) / texture.height,
            (frame.xMax - .5f) / texture.width, (frame.yMax - .5f) / texture.height));
        riftBodyProperties.SetFloat(PhaseGlow, 1);
        actor.SetPropertyBlock(riftBodyProperties);
    }

    void DrawRiftLayer(RiftLayer layer, Vector2 world, Vector2 scale, float angle, float alpha, float time)
    {
        layer.renderer.enabled = alpha > .008f;
        if (!layer.renderer.enabled) return;
        layer.renderer.transform.SetPositionAndRotation(new Vector3(world.x, world.y, Root.position.z),
            Quaternion.Euler(0, 0, angle));
        layer.renderer.transform.localScale = new Vector3(scale.x, scale.y, 1);
        layer.renderer.color = new Color(1, 1, 1, alpha);
        layer.properties.SetFloat(RiftPhase, time);
        layer.renderer.SetPropertyBlock(layer.properties);
    }
}
