using System.Linq;
using UnityEngine;

public partial class KnightLevel
{
    const int SevenSceneryOrder = -36;
    const int SevenSurfaceOrder = -28;
    const int SevenMechanismOrder = -14;
    const float SevenLiftCabinDeckRow = 100f;

    void BuildSevenStageArt(SevenRoom room, int stage)
    {
        var sprites = Resources.LoadAll<Sprite>($"StageArt/Stage{stage}");
        if (sprites.Length == 0) return;

        room.stageArt = new GameObject("關卡美術").transform;
        room.stageArt.SetParent(room.root.transform, false);
        room.stageSprites = sprites.ToDictionary(sprite => sprite.name);
        room.artStage = stage;
        FitSevenLamps(room, DrawSevenStagePixels(room, "background", 0, 0, -120), stage);
        DrawSevenStagePixels(room, "ground", 0, SevenMapCatalog.StageGroundPixel(stage), SevenSurfaceOrder);
        if (stage == 3) DrawSevenStagePixels(room, "terrain", 0, 0, SevenSurfaceOrder + 1);
    }

    float SevenArtLeft(SevenRoom room) => SevenMapCatalog.StageArtX(room.artStage, 0,
        room.artStage == 6 ? lift.transform.position.x : 0);

    SpriteRenderer DrawSevenStagePixels(SevenRoom room, string name, float pixelX, float pixelY,
        int order = SevenSceneryOrder)
    {
        if (room.stageSprites == null || !room.stageSprites.TryGetValue(name, out var sprite)) return null;
        float pixelsPerUnit = SevenMapCatalog.StageArtPixelsPerUnit(room.artStage);
        float left = SevenArtLeft(room) + pixelX / pixelsPerUnit;
        float top = room.startY + (SevenMapCatalog.StageGroundPixel(room.artStage) - pixelY) / pixelsPerUnit;
        return DrawSevenNaturalSprite(room, sprite, left, top, order);
    }

    static SpriteRenderer DrawSevenNaturalSprite(SevenRoom room, Sprite sprite, float left, float top, int order,
        float? customPixelsPerUnit = null)
    {
        var renderer = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(room.stageArt, false);
        float pixelsPerUnit = customPixelsPerUnit ?? SevenMapCatalog.StageArtPixelsPerUnit(room.artStage);
        float scale = sprite.pixelsPerUnit / pixelsPerUnit;
        Vector2 size = sprite.rect.size / pixelsPerUnit;
        renderer.transform.position = new Vector3(left + size.x * .5f, top - size.y * .5f, -1.45f);
        renderer.transform.localScale = new Vector3(scale, scale, 1);
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        // D1 has its own hinged panel material. Only light the non-interactive scenery.
        if (room.sceneryMaterial != null && !sprite.name.StartsWith("d1-"))
        {
            renderer.sharedMaterial = room.sceneryMaterial;
            // These two fixtures are painted into the doorway sprites. Keep the
            // separate access indicator legible even when the tube is off.
            if (sprite.name == "entrance" || sprite.name == "exit-recess")
            {
                var properties = new MaterialPropertyBlock();
                properties.SetVector("_DoorTube", sprite.name == "entrance"
                    ? new Vector4(76, 78, 26, 4) : new Vector4(129, 31, 35, 1));
                renderer.SetPropertyBlock(properties);
                room.lamps.Add(new SevenLamp(room, -1) { tube = renderer, properties = properties });
            }
        }
        return renderer;
    }

    static void HideSevenModuleMesh(Transform root)
    {
        foreach (var mesh in root.GetComponentsInChildren<MeshRenderer>(true)) mesh.enabled = false;
    }

    Sprite stageThreeTiledPlatform;

    bool DrawSevenAddedPlatform(SevenRoom room, float left, float right, float top)
    {
        if (room.artStage != 3 || room.stageArt == null || !room.stageSprites.TryGetValue("platform", out var source)) return false;
        if (stageThreeTiledPlatform == null)
            stageThreeTiledPlatform = Sprite.Create(source.texture, source.rect, new Vector2(.5f, .5f),
                source.pixelsPerUnit, 0, SpriteMeshType.FullRect, new Vector4(12, 0, 12, 0));
        var renderer = new GameObject("新增平台 / 原有美術").AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(room.stageArt, false);
        renderer.sprite = stageThreeTiledPlatform;
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.tileMode = SpriteTileMode.Continuous;
        float scale = source.pixelsPerUnit / SevenMapCatalog.StagePixelsPerUnit;
        renderer.size = new Vector2((right - left) / scale, source.rect.height / source.pixelsPerUnit);
        renderer.transform.position = new Vector3((left + right) * .5f, top - .22f, -1.45f);
        renderer.transform.localScale = new Vector3(scale, .44f * source.pixelsPerUnit / source.rect.height, 1);
        renderer.sortingOrder = SevenSurfaceOrder + 2;
        if (room.sceneryMaterial != null) renderer.sharedMaterial = room.sceneryMaterial;
        return true;
    }

    bool DrawSevenStageFloor(SevenRoom room, float left, float right, float top, bool main)
    {
        if (room.stageArt == null) return false;
        if (main && Mathf.Approximately(left, SevenArtLeft(room))) return true;
        if (room.artStage == 3 && Mathf.Approximately(top, SevenMapCatalog.StageThreeRaisedFloor) &&
            Mathf.Approximately(right, SevenArtLeft(room) + SevenMapCatalog.StageCanvasWidth / SevenMapCatalog.StagePixelsPerUnit))
            return true;
        return room.artStage == 6 && Mathf.Approximately(left, SevenArtLeft(room) + 734f / SevenMapCatalog.StagePixelsPerUnit) &&
            DrawSevenNaturalSprite(room, room.stageSprites["platform"], left, top, SevenSurfaceOrder) != null;
    }

    void DressSevenAuthoredPlatform(SevenRoom room, WhiteboxPlatform module)
    {
        if (room.artStage != 6 || module.name != "Lift upper exit") return;
        var surface = module.Surface;
        var renderer = DrawSevenNaturalSprite(room, room.stageSprites["upper-platform"],
            surface.left, surface.top, SevenSurfaceOrder);
        HideSevenModuleMesh(module.transform);
        renderer.transform.SetParent(module.transform, true);
    }

    void DrawSevenOfficeProp(SevenRoom room, string name, float pixelX, float pixelY)
    {
        if (!room.stageSprites.TryGetValue(name, out var sprite)) return;
        float propScale = SevenMapCatalog.OfficePropPixelsPerUnit;
        float center = SevenMapCatalog.StageArtX(5, pixelX + sprite.rect.width * .5f);
        float top = room.startY + (SevenMapCatalog.StageGroundPixel(5) - pixelY) / propScale;
        DrawSevenNaturalSprite(room, sprite, center - sprite.rect.width / propScale * .5f,
            top, SevenSceneryOrder, propScale);
    }

    // Pixel edges measured from the top left of a prop. Only landing reads these
    // surfaces, so the stacks never become walls or change projectile cover.
    static void AddSevenPropTop(SevenRoom room, SpriteRenderer art, int left, int right, int row)
    {
        if (art == null) return;
        float ppu = SevenMapCatalog.StageArtPixelsPerUnit(room.artStage);
        Vector2 origin = (Vector2)art.transform.position + Vector2.Scale(art.sprite.rect.size, new Vector2(-.5f, .5f)) / ppu;
        room.floors.Add(new Platform(origin.x + left / ppu, origin.x + right / ppu, origin.y - row / ppu));
    }

    void DressSevenStageProps(SevenRoom room)
    {
        switch (room.artStage)
        {
            case 2:
                var stackA = DrawSevenStagePixels(room, "crate-stack-a", 768, 416);
                AddSevenPropTop(room, stackA, 0, 171, 85);
                AddSevenPropTop(room, stackA, 171, 252, 126);
                AddSevenPropTop(room, stackA, 37, 147, 1);
                var stackB = DrawSevenStagePixels(room, "crate-stack-b", 1469, 452);
                AddSevenPropTop(room, stackB, 0, 238, 65);
                AddSevenPropTop(room, stackB, 136, 217, 1);
                break;
            case 4:
                var cargo = DrawSevenStagePixels(room, "cargo-and-crane", 0, 0);
                AddSevenPropTop(room, cargo, 145, 393, 482);
                AddSevenPropTop(room, cargo, 208, 329, 381);
                AddSevenPropTop(room, cargo, 879, 1197, 482);
                AddSevenPropTop(room, cargo, 977, 1097, 381);
                // The shelf itself is reachable from the ground, then the boxes on it.
                AddSevenPropTop(room, cargo, 1481, 1657, 483);
                AddSevenPropTop(room, cargo, 1492, 1640, 444);
                AddSevenPropTop(room, cargo, 1500, 1533, 420);
                AddSevenPropTop(room, cargo, 1536, 1593, 396);
                AddSevenPropTop(room, cargo, 1593, 1637, 414);
                break;
            case 5:
                DrawSevenOfficeProp(room, "cabinet", 548, 299);
                DrawSevenOfficeProp(room, "notice", 887, 264);
                DrawSevenOfficeProp(room, "desk", SevenMapCatalog.OfficeDeskLeftPixel, SevenMapCatalog.OfficeDeskTopPixel);
                break;
            case 6:
                DressSevenLiftShaft(room);
                break;
            case 7:
                DrawSevenStagePixels(room, "entrance", 0, 381);
                DrawSevenStagePixels(room, "rubble-left", 140, 532);
                DrawSevenStagePixels(room, "rubble-right", 1871, 532);
                var claw = DrawSevenStagePixels(room, "claw-left", 254, 78);
                if (claw != null)
                {
                    room.entranceChain = new GameObject("Chain anchor").transform;
                    room.entranceChain.SetParent(room.stageArt, false);
                    room.entranceChain.position = claw.transform.position + Vector3.up * claw.bounds.extents.y;
                    claw.transform.SetParent(room.entranceChain, true);
                }
                DrawSevenStagePixels(room, "claw-right", 1868, 78);
                break;
        }
    }

    void DressSevenLiftShaft(SevenRoom room)
    {
        DrawSevenStagePixels(room, "left-rail", 1611, 0);
        DrawSevenStagePixels(room, "right-rail", 1740, 0);
        DrawSevenStagePixels(room, "call-button", 1809, 476);
        // Keep the existing 4.4-unit route; the upper deck and recess move together at native scale.
        float artExitRow = SevenMapCatalog.StageGroundPixel(6) - (lift.top - lift.bottom) * SevenMapCatalog.StagePixelsPerUnit;
        DrawSevenStagePixels(room, "exit-recess", 1904, artExitRow - 167);

        Transform mechanism = lift.transform;
        // The tread is the top of the striped base, above the sprite's bottom edge.
        float cabinTop = SevenMapCatalog.StageGroundPixel(6) - SevenLiftCabinDeckRow +
            SevenHeroFeetRenderOffset * SevenMapCatalog.StagePixelsPerUnit;
        var cabin = DrawSevenStagePixels(room, "lift", 1611, cabinTop, SevenMechanismOrder);
        HideSevenModuleMesh(mechanism);
        cabin.transform.SetParent(mechanism, true);
        // Stack native-size steel sections behind the floor so they emerge with the car.
        var floorArt = room.stageSprites["ground"];
        const int panelHeight = 54;
        int panelWidth = Mathf.RoundToInt(cabin.sprite.rect.width);
        var panel = Sprite.Create(floorArt.texture,
            new Rect(floorArt.rect.x + 320, floorArt.rect.yMax - 64, panelWidth, panelHeight),
            Vector2.one * .5f, floorArt.pixelsPerUnit);
        panel.name = "Lift base panel";
        float ppu = SevenMapCatalog.StagePixelsPerUnit;
        float bodyTop = cabin.transform.position.y - (cabin.sprite.rect.height * .5f - 1) / ppu;
        float bodyLeft = cabin.transform.position.x - panelWidth * .5f / ppu;
        int panels = Mathf.CeilToInt((lift.top - lift.bottom) * ppu / panelHeight);
        for (int i = 0; i < panels; i++)
        {
            var section = DrawSevenNaturalSprite(room, panel, bodyLeft,
                bodyTop - i * panelHeight / ppu, SevenSurfaceOrder - 1);
            section.transform.SetParent(mechanism, true);
        }


        var wall = sevenLiftZone.transform.Find("Lift wall / must go over top");
        if (wall != null) HideSevenModuleMesh(wall);
        DrawSevenStagePixels(room, "left-support", 788, 516);
        DrawSevenStagePixels(room, "right-support", 1080, 516);
    }

    void DressSevenBossPlatforms(SevenRoom room)
    {
        int[] pixelsX = { 399, 590, 737, 902, 1116, 1264, 1462, 1658 };
        int[] pixelsY = { 368, 266, 425, 318, 226, 363, 286, 401 };
        var modules = sevenBossZone.GetComponentsInChildren<WhiteboxPlatform>(true)
            .Where(module => !module.shortcutOnly).OrderBy(module => module.Surface.left).ToArray();
        room.floors.Add(new Platform(SevenArtLeft(room),
            SevenArtLeft(room) + SevenMapCatalog.StageCanvasWidth / SevenMapCatalog.StagePixelsPerUnit, room.startY));
        int tier = 0;
        foreach (var module in modules)
        {
            HideSevenModuleMesh(module.transform);
            if (module.Surface.top <= room.startY + .05f) continue;
            // Translate the group down together so the two lowest ledges are reachable from the floor.
            var renderer = DrawSevenStagePixels(room, $"tier-{tier + 1}", pixelsX[tier], pixelsY[tier] + 96,
                SevenSurfaceOrder);
            Vector2 size = renderer.sprite.rect.size / SevenMapCatalog.StagePixelsPerUnit;
            Vector3 center = renderer.transform.position;
            Vector3 position = module.transform.position;
            module.transform.position = new Vector3(center.x, center.y + size.y * .5f, position.z);
            var scale = module.transform.localScale;
            scale.x *= size.x / (module.Surface.right - module.Surface.left);
            module.transform.localScale = scale;
            room.floors.Add(module.Surface);
            renderer.transform.SetParent(module.transform, true);
            tier++;
        }
    }

    bool DressSevenD1(SevenRoom room)
    {
        var door = room.doorPosition;
        float scale = SevenMapCatalog.StagePixelsPerUnit;
        float shiftX = (door.x - SevenMapCatalog.DoorX) * scale;
        float shiftY = (room.startY - door.y) * scale;
        var closed = DrawSevenStagePixels(room, "d1-closed", 344 + shiftX, 416 + shiftY, SevenMechanismOrder);
        if (closed == null) return false;
        room.doorVisual = closed.transform;
        room.doorOpenArt = DrawSevenStagePixels(room, "d1-open", 344 + shiftX, 416 + shiftY, SevenMechanismOrder - 1);
        DrawSevenStagePixels(room, "d1-sign", 419 + shiftX, 358 + shiftY);
        var hinges = Resources.Load<Shader>("StageArt/D1Hinges");
        if (hinges != null && hinges.isSupported && room.doorOpenArt != null)
        {
            sevenDoorHinges = new Material(hinges) { hideFlags = HideFlags.HideAndDontSave };
            sevenDoorHinges.SetTexture("_OpenTex", room.doorOpenArt.sprite.texture);
            closed.sharedMaterial = sevenDoorHinges;
        }
        return true;
    }

    Transform DressSevenD2(SevenRoom room)
    {
        if (room.stageSprites == null || !room.stageSprites.TryGetValue("d2-frame", out var frame)) return null;

        float pixelsPerUnit = SevenMapCatalog.RamDoorSourceHeight / SevenMapCatalog.RamDoorHeight;
        float left = room.portalX - frame.rect.width / (2f * pixelsPerUnit);
        float top = room.portalY + SevenMapCatalog.RamDoorHeight;
        DrawSevenNaturalSprite(room, frame, left, top, SevenMechanismOrder, pixelsPerUnit);
        DrawSevenNaturalSprite(room, room.stageSprites["d2-sign"], left + 31f / pixelsPerUnit,
            top + 57f / pixelsPerUnit, SevenSceneryOrder, pixelsPerUnit);
        return DrawSevenNaturalSprite(room, room.stageSprites["d2-panel"], left + 17f / pixelsPerUnit,
            top - 20f / pixelsPerUnit, SevenMechanismOrder + 1, pixelsPerUnit).transform;
    }

    bool DrawSevenStageCover(SevenRoom room, float x, float bottom, float width, float height)
    {
        if (room.artStage == 3 && Mathf.Approximately(height, 32f / SevenMapCatalog.StagePixelsPerUnit))
            return DrawSevenNaturalSprite(room, room.stageSprites["spike-base"], x - width * .5f,
                bottom + height, SevenSurfaceOrder + 2) != null;
        if (room.artStage is not (3 or 6) || !Mathf.Approximately(width, 117f / SevenMapCatalog.StagePixelsPerUnit) ||
            !Mathf.Approximately(height, 102f / SevenMapCatalog.StagePixelsPerUnit)) return false;
        var crate = Resources.Load<Sprite>("StageArt/Stage2/crate");
        if (crate == null) return false;
        DrawSevenNaturalSprite(room, crate, x - width * .5f, bottom + height, SevenSurfaceOrder);
        return true;
    }
}
