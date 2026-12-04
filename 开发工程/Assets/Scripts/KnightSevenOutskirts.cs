using UnityEngine;

public partial class KnightLevel
{
    const float SevenOutskirtsWalkIn = 1.6f, SevenOutskirtsSpawnHold = 1.5f;
    const float SevenOutskirtsPan = 1.18f, SevenOutskirtsCross = 1.04f;
    const float SevenOutskirtsDoorHold = .8f, SevenOutskirtsReturn = 1.22f;
    const float SevenOutskirtsPanStart = SevenOutskirtsWalkIn + SevenOutskirtsSpawnHold;
    const float SevenOutskirtsShadowStart = SevenOutskirtsPanStart + SevenOutskirtsPan;
    const float SevenOutskirtsReturnStart = SevenOutskirtsShadowStart + SevenOutskirtsCross + SevenOutskirtsDoorHold;
    const float SevenOutskirtsIntroDuration = SevenOutskirtsReturnStart + SevenOutskirtsReturn;
    const int SevenOutskirtsPipeRead = 1 << 6;
    const float SevenOutskirtsPipeCueReach = 4f;
    const string SevenOutskirtsSprites = "StageOne/";

    Transform sevenOutskirtsSky, sevenOutskirtsStreet;
    Animator sevenOutskirtsShadow;
    float sevenOutskirtsIntroAge = -1;
    bool sevenOutskirtsLessonOpen;

    bool SevenOutskirtsIntroPlaying => sevenOutskirtsIntroAge >= 0;
    bool SevenOutskirtsWalkingIn => SevenOutskirtsIntroPlaying && sevenOutskirtsIntroAge < SevenOutskirtsWalkIn;
    bool SevenOutskirtsControlLocked => SevenOutskirtsIntroPlaying || sevenOutskirtsLessonOpen;

    void ResetSevenOutskirtsScene()
    {
        sevenOutskirtsIntroAge = -1;
        sevenOutskirtsLessonOpen = false;
        if (sevenOutskirtsShadow != null) sevenOutskirtsShadow.gameObject.SetActive(false);
    }

    void StartSevenOutskirtsScene()
    {
        ClearSevenInput();
        sevenOutskirtsIntroAge = 0;
    }

    void TickSevenOutskirtsScene(float dt)
    {
        sevenOutskirtsIntroAge += dt;
        float cross = (sevenOutskirtsIntroAge - SevenOutskirtsShadowStart) / SevenOutskirtsCross;
        bool crossing = cross >= 0 && cross < 1;
        var shadow = sevenOutskirtsShadow.gameObject;
        if (shadow.activeSelf != crossing) shadow.SetActive(crossing);
        if (crossing)
        {
            var room = SevenCurrent;
            float px = room.portalX + Mathf.Lerp(-6.25f, .12f, cross);
            shadow.transform.localPosition = new Vector3(px, room.portalY - .06f, -1.68f);
            sevenOutskirtsShadow.Play("Run", 0, cross * 1.75f);
            sevenOutskirtsShadow.Update(0);
        }
        if (sevenOutskirtsIntroAge < SevenOutskirtsIntroDuration) return;
        ResetSevenOutskirtsScene();
        ClearSevenInput();
        StartSevenStageIntro();
    }

    Vector2 SevenOutskirtsIntroCamera()
    {
        float approach = Mathf.Clamp01((sevenOutskirtsIntroAge - SevenOutskirtsPanStart) / SevenOutskirtsPan);
        float retreat = Mathf.Clamp01((sevenOutskirtsIntroAge - SevenOutskirtsReturnStart) / SevenOutskirtsReturn);
        float weight = Mathf.SmoothStep(0, 1, approach) - Mathf.SmoothStep(0, 1, retreat);
        float right = SevenCameraCenterRange(SevenCameraZoom, out var zoom).y;
        return Vector2.Lerp(sevenCameraCenter,
            new Vector2(right, SevenCurrent.portalY + Mathf.Min(SevenCameraHeight, zoom * .55f)), weight);
    }

    bool TryOpenSevenOutskirtsLesson()
    {
        if (sevenStage != 1 || sevenCutTime > 0 || hp <= 0 || !grounded ||
            (sevenLessons & SevenOutskirtsPipeRead) != 0 || SevenCurrent.outskirtsLowPipe is not Rect pipe)
            return false;

        if (x < pipe.xMin - SevenOutskirtsPipeCueReach || x >= pipe.xMax || y > pipe.yMin + 3f) return false;
        HoldSevenHeroPose();
        sevenOutskirtsLessonOpen = true;
        ClearSevenInput();
        return true;
    }

    void CloseSevenOutskirtsLesson()
    {
        sevenOutskirtsLessonOpen = false;
        sevenLessons |= SevenOutskirtsPipeRead;
        sevenDirty = true;
        ClearSevenInput();
    }

    void DrawSevenOutskirtsLesson()
    {
        using var display = new NeonLayoutScope(this, null, SevenFrontEndFit());
        var panel = new Rect(318, 88, 644, 225);
        NeonFill(new Rect(0, 0, NeonUiLayout.CanvasWidth, NeonUiLayout.CanvasHeight), new Color(.02f, .03f, .07f, .65f));
        using var layout = NeonMoveGroup("screen.OutskirtsPipe", "水管教學", panel);
        NeonPanelHeader(panel, "低管通行", "LOW PIPE");
        string low = SevenGameKey("S");
        NeonLabel(new Rect(355, panel.y + 95, 573, 36), $"按住 {low} 蹲下通過", 22, NeonInk);
        NeonLabel(new Rect(355, panel.y + 130, 573, 36), $"或按住 {low} 再按 {SevenGameKey("Shift")} 滑鏟通過。", 22, NeonInk);
        NeonLabel(new Rect(355, panel.y + 178, 571, 30), $"按 {SevenGameKey("F")} 關閉", 19, NeonCyan, TextAnchor.MiddleRight);
    }

    (string key, string second, bool chord) SevenOutskirtsTutorialPrompt()
    {
        if (sevenOutskirtsLessonOpen) return ("S", "Shift", true);
        var room = SevenCurrent;
        if (x < room.startX + 8f) return ("A", "D", false);
        if (room.obstacles.Count > 0 && x >= room.obstacles[0].xMin - 7.2f &&
            x < room.obstacles[room.obstacles.Count - 1].xMax + 1.5f && grounded)
            return ("Space", null, false);
        if (room.outskirtsLowPipe is Rect pipe && grounded && roll < 0 && y <= pipe.yMin + 3f &&
            x >= pipe.xMin - 10f && x < pipe.xMin)
        {
            if (x >= pipe.xMin - SevenOutskirtsPipeCueReach) return ("S", "Shift", true);
            if ((sevenLessons & 8) == 0) return ("Shift", null, false);
        }
        return default;
    }

    string SevenOutskirtsHint(string move, string jump, string dodge, string crouch)
    {
        if (SevenOutskirtsIntroPlaying) return "城郊維修區";
        var room = SevenCurrent;
        if (x < room.startX + 8f) return $"{move} 左右移動";
        if (room.obstacles.Count > 0 && x < room.obstacles[room.obstacles.Count - 1].xMax + 1.5f)
            return $"按 {jump} 跳上屋頂並越過缺口";
        if (room.outskirtsLowPipe is Rect pipe)
        {
            if (x < pipe.xMin - SevenOutskirtsPipeCueReach) return $"按 {dodge} 短衝，前往維修水管";
            if (x < pipe.xMax + .5f) return $"按住 {crouch} 蹲行，也可以接 {dodge} 滑鏟";
        }
        return "走進右側亮燈的維修入口";
    }

    void BuildSevenOutskirtsBackdrop(SevenRoom room)
    {
        var parent = room.root.transform;
        sevenOutskirtsSky = SevenOutskirtsLayer(parent, "遠景 / 山脊與電塔");
        sevenOutskirtsStreet = SevenOutskirtsLayer(parent, "中景 / 港式街區");
        room.outskirtsArt = SevenOutskirtsLayer(parent, "近景 / 維修區");

        BuildSevenOutskirtsArt(sevenOutskirtsSky, "far", -100, extraBottomPixels: 384);
        BuildSevenOutskirtsArt(sevenOutskirtsStreet, "middle", -80);
        var foundation = Resources.Load<Material>(SevenOutskirtsSprites + "MapArt/Foundation");
        BuildSevenOutskirtsArt(room.outskirtsArt, "foreground", -30, foundation: foundation);

        var actor = new GameObject("開場 / 黑影");
        actor.SetActive(false);
        actor.transform.SetParent(parent, false);
        actor.transform.localScale = Vector3.one * SevenStandingHeroScale;
        var sprite = actor.AddComponent<SpriteRenderer>();
        sprite.sprite = hero.sprite;
        sprite.color = new Color32(10, 8, 18, 255);
        sprite.sortingOrder = 9;
        sevenOutskirtsShadow = actor.AddComponent<Animator>();
        sevenOutskirtsShadow.runtimeAnimatorController = heroAnim.runtimeAnimatorController;
        sevenOutskirtsShadow.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        sevenOutskirtsShadow.speed = 0;
    }

    static Transform SevenOutskirtsLayer(Transform parent, string title)
    {
        var layer = new GameObject(title).transform;
        layer.SetParent(parent, false);
        return layer;
    }

    static void BuildSevenOutskirtsArt(Transform parent, string layer, int order, int extraBottomPixels = 0,
        Material foundation = null)
    {
        const int tiles = 3, tilePixels = 1542;
        float tileWidth = (SevenMapCatalog.OutskirtsRight - SevenMapCatalog.OutskirtsLeft) / tiles;
        float unitsPerPixel = tileWidth / tilePixels;
        float bottom = SevenMapCatalog.OutskirtsArtBottom - extraBottomPixels * unitsPerPixel;
        for (int tile = 0; tile < tiles; tile++)
        {
            var renderer = SevenOutskirtsRenderer(parent, $"MapArt/{layer}-{tile}",
                SevenMapCatalog.OutskirtsLeft + (tile + .5f) * tileWidth, bottom, order, Color.white);
            float height = renderer.sprite.rect.height * unitsPerPixel;
            renderer.transform.localPosition += Vector3.up * (height * .5f);
            Vector3 source = renderer.sprite.bounds.size;
            renderer.transform.localScale = new Vector3(tileWidth / source.x, height / source.y, 1);
            if (foundation == null) continue;

            float foundationHeight = SevenMapCatalog.OutskirtsFoundationDepth + 2 * unitsPerPixel;
            var extension = SevenOutskirtsLayer(parent, $"基座 / {tile}").gameObject.AddComponent<SpriteRenderer>();
            extension.sprite = renderer.sprite;
            extension.sharedMaterial = foundation;
            extension.sortingOrder = order - 1;
            extension.transform.localPosition = new Vector3(renderer.transform.localPosition.x,
                SevenMapCatalog.OutskirtsFoundationBottom + foundationHeight * .5f, renderer.transform.localPosition.z);
            extension.transform.localScale = new Vector3(tileWidth / source.x, foundationHeight / source.y, 1);
        }
    }

    void PresentSevenOutskirtsBackdrop(float cameraX, float cameraY, float halfViewWidth)
    {
        float minimum = cameraX + halfViewWidth - SevenMapCatalog.OutskirtsRight;
        float maximum = cameraX - halfViewWidth - SevenMapCatalog.OutskirtsLeft;
        float travel = Mathf.Max(0, maximum);
        float rise = cameraY - 11.25f;
        // The rendered camera supplies the same movement for gameplay and the opening pan.
        sevenOutskirtsSky.localPosition = new Vector3(Mathf.Clamp(travel * .77f, minimum, maximum), rise * .68f, 0);
        sevenOutskirtsStreet.localPosition = new Vector3(Mathf.Clamp(travel * .43f, minimum, maximum), rise * .31f, 0);
    }

    void BuildSevenOutskirtsFloor(SevenRoom room, SevenMapItem item, float left, float right, float top, bool showModule)
    {
        room.floors.Add(new Platform(left, right, top));
        float bottom = Mathf.Min(top - .44f, SevenMapCatalog.OutskirtsFoundationBottom);
        room.solidFloors.Add(Rect.MinMaxRect(left, bottom, right, top));
        if (!showModule) return;
        var part = SevenOutskirtsLayer(room.outskirtsArt, item.Label + " / " + item.Id);
        SevenOutskirtsTile(part, "retaining-wall", left, right, top - 1.75f, -34,
            new Color32(165, 177, 203, 255), 6);
        SevenOutskirtsTile(part, item.Id == "drain" ? "drain" : "pavement", left, right, top, -31, Color.white);
    }

    void BuildSevenOutskirtsBlock(SevenRoom room, SevenMapItem item, Vector2 position, Vector2 size, bool showModule)
    {
        var block = new Rect(position.x - size.x * .5f, position.y, size.x, size.y);
        var solid = block;
        if (!showModule) solid.yMin = Mathf.Min(solid.yMin, SevenMapCatalog.OutskirtsFoundationBottom);
        room.cover.Add(solid);
        room.obstacles.Add(solid);
        room.floors.Add(new Platform(block.xMin, block.xMax, block.yMax));
        if (!showModule) return;
        var part = SevenOutskirtsLayer(room.outskirtsArt, item.Label);
        string sprite = item.Id == "jump-ledge-high" ? "deck-braced" : "deck-short";
        SevenOutskirtsSprite(part, sprite, block.center.x, block.yMin, block.width, block.height, -27, Color.white);
    }

    void BuildSevenOutskirtsPipe(SevenRoom room, SevenMapItem item, Rect pipe, bool showModule)
    {
        room.tunnels.Add(pipe);
        if (item.Id == SevenMapCatalog.OutskirtsLowPipeId) room.outskirtsLowPipe = pipe;
        if (!showModule) return;
        var part = SevenOutskirtsLayer(room.outskirtsArt, "低管 / 維修水管");
        SevenOutskirtsSprite(part, "pipe-riser", pipe.xMin + .72f, pipe.yMin + .74f, 1.13f, 8.8f, -32, Color.white);
        SevenOutskirtsSprite(part, "pipe-riser", pipe.xMax - .92f, pipe.yMin + .74f, 1.13f, 6.9f, -32, Color.white);
        SevenOutskirtsSprite(part, "pipe", pipe.center.x, pipe.yMin, pipe.width, 1.46f, -25, Color.white);
        SevenOutskirtsSprite(part, "warm-glow", pipe.center.x + .6f, pipe.yMin - 1.1f, 9f, 2.4f, -29, Color.white);
    }

    static SpriteRenderer SevenOutskirtsRenderer(Transform parent, string asset, float x, float y, int order, Color tint)
    {
        var renderer = SevenOutskirtsLayer(parent, asset).gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = Resources.Load<Sprite>(SevenOutskirtsSprites + asset);
        renderer.transform.localPosition = new Vector3(x, y, 2);
        renderer.sortingOrder = order;
        renderer.color = tint;
        return renderer;
    }

    static void SevenOutskirtsSprite(Transform parent, string asset, float x, float bottom, float width, float height,
        int order, Color tint)
    {
        var renderer = SevenOutskirtsRenderer(parent, asset, x, bottom + height * .5f, order, tint);
        Vector3 source = renderer.sprite.bounds.size;
        renderer.transform.localScale = new Vector3(width / source.x, height / source.y, 1);
    }

    static void SevenOutskirtsTile(Transform parent, string asset, float left, float right, float top, int order,
        Color tint, float height = 0)
    {
        var renderer = SevenOutskirtsRenderer(parent, asset, (left + right) * .5f, top, order, tint);
        if (height == 0) height = renderer.sprite.bounds.size.y;
        renderer.transform.localPosition += Vector3.down * (height * .5f);
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.size = new Vector2(right - left, height);
    }
}
