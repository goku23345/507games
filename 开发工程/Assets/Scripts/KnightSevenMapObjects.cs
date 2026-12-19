using System.Collections.Generic;
using UnityEngine;

public partial class KnightLevel
{
    sealed class SevenMapTrap
    {
        public WhiteboxSpikes module;
        public Transform strip;
        public readonly List<Transform> teeth = new List<Transform>();
        public float time;
        public int hitCycle = -1;
    }

    sealed class SevenMapGel
    {
        public string key;
        public Rect hitbox;
        public SpriteRenderer visual, halo;
        public int count;
    }

    sealed class SevenMapStairs
    {
        public Rect bounds;
        public bool risesLeft;
        public int count;

        public float TopAt(float x)
        {
            int tread = Mathf.Clamp(Mathf.FloorToInt((x - bounds.xMin) / bounds.width * count), 0, count - 1);
            return SevenMapCatalog.StairTread(bounds, risesLeft, tread, count).yMax;
        }
    }

    sealed class SevenMapLift
    {
        public Rect travel;
        public Transform deck;
        public float time;

        public Platform Surface => new Platform(travel.xMin, travel.xMax, deck.position.y + .15f);
    }

    sealed class SevenMapSavePoint
    {
        public string id;
        public Vector2 position;
        public SpriteRenderer visual;
        public int frame;
        public float frameTime, promptPower;
        public bool playingSave;
        public Transform lamp;
    }

    const int SevenSaveLoopFrames = 4;
    // The cabinet spans 96 pixels above its floor pivot.
    const float SevenSavePixelsPerUnit = 96f / SevenMapCatalog.CheckpointHeight;
    Sprite[] sevenSaveLoopSprites, sevenSaveInteractionSprites;
    float[] sevenSaveLoopDurations, sevenSaveInteractionDurations;
    float sevenRecorderPromptPower, sevenDoorPromptPower;

    readonly HashSet<string> sevenMapPickups = new HashSet<string>(System.StringComparer.Ordinal);
    const string MapCoinPrefix = "coin/";

    void BuildSevenMapSavePoint(SevenRoom room, SevenMapItem item, Vector2 point)
    {
        var checkpoint = new SevenMapSavePoint { id = item.Id, position = point };
        if (room != sevenRooms[0] && item.Id != SevenMapCatalog.AuthoredSaveId)
        {
            SevenBox(room, "存檔終端", point.x, point.y + .7f, -.12f, .85f, 1.4f, .7f, SevenFrameColor);
            checkpoint.lamp = SevenBox(room, "存檔指示燈", point.x, point.y + 1.09f, -.51f,
                .53f, .28f, .13f, SevenGold);
        }
        else if (sevenSaveLoopSprites == null)
        {
            LoadPixelFxAtlas("SavePoint/savepoint-spritesheet", SevenSavePixelsPerUnit,
                out sevenSaveLoopSprites, out sevenSaveLoopDurations);
            LoadPixelFxAtlas("SavePoint/savepoint-interaction-spritesheet", SevenSavePixelsPerUnit,
                out sevenSaveInteractionSprites, out sevenSaveInteractionDurations);
        }
        if (checkpoint.lamp == null && sevenSaveLoopSprites.Length == SevenSaveLoopFrames * 2 && sevenSaveInteractionSprites.Length == 12)
        {
            var visual = new GameObject(item.Label).AddComponent<SpriteRenderer>();
            visual.transform.SetParent(room.root.transform, false);
            visual.transform.position = new Vector3(point.x, point.y, -1.35f);
            visual.sprite = sevenSaveLoopSprites[0];
            checkpoint.visual = visual;
        }
        room.savePoints.Add(checkpoint);
        if (item.Id == SevenMapCatalog.AuthoredSaveId)
        {
            sevenBossSave = checkpoint;
            sevenSaveX = point.x;
            sevenSaveY = point.y;
        }
    }

    SevenMapSavePoint NearbySevenMapSavePoint()
    {
        SevenMapSavePoint closest = null;
        float distance = float.PositiveInfinity;
        foreach (var point in SevenCurrent.savePoints)
        {
            if (!NearSeven(point.position.x, point.position.y, .85f) || point == sevenBossSave && (!SevenClear() || !liftCrossed && !sevenSaved)) continue;
            float dx = Mathf.Abs(x - point.position.x);
            if (dx >= distance) continue;
            closest = point;
            distance = dx;
        }
        return closest;
    }

    bool SevenMapPointSaved(SevenMapSavePoint point) =>
        point == sevenBossSave ? sevenSaved : sevenCheckpoint?.mapStage == sevenStage && sevenCheckpoint.mapPoint == point.id;

    static float StepSevenWorldPromptPower(float power, bool showing, float dt) =>
        Mathf.MoveTowards(power, showing ? 1 : 0, dt / (showing ? .20f : .16f));

    void TickSevenWorldPrompts(float dt)
    {
        bool interactive = sevenCutTime == 0;
        sevenRecorderPromptPower = StepSevenWorldPromptPower(sevenRecorderPromptPower, interactive && AtSevenArchiveDesk(), dt);
        sevenDoorPromptPower = StepSevenWorldPromptPower(sevenDoorPromptPower, interactive && AtD1Control(), dt);
        var nearby = interactive && SevenCurrent.savePoints.Count > 0 ? NearbySevenMapSavePoint() : null;
        foreach (var point in SevenCurrent.savePoints)
            point.promptPower = StepSevenWorldPromptPower(point.promptPower, point == nearby, dt);
    }

    void ResetSevenMapSavePoints(SevenRoom room)
    {
        foreach (var point in room.savePoints)
        {
            point.playingSave = false;
            point.frame = 0;
            point.frameTime = 0;
            point.promptPower = 0;
            TickSevenMapSavePoint(point, 0);
        }
    }

    void PlaySevenMapSave(SevenMapSavePoint point)
    {
        if (point.lamp != null) SevenColor(point.lamp, SevenReady);
        if (point.visual == null || point.playingSave) return;
        point.playingSave = true;
        point.frame = 0;
        point.frameTime = 0;
        point.visual.sprite = sevenSaveInteractionSprites[0];
    }

    void TickSevenMapSavePoint(SevenMapSavePoint point, float dt)
    {
        if (point.lamp != null)
        {
            SevenColor(point.lamp, SevenMapPointSaved(point) ? SevenReady : SevenGold);
            return;
        }
        if (point.visual == null) return;
        point.frameTime += dt;
        while (true)
        {
            var sprites = point.playingSave ? sevenSaveInteractionSprites : sevenSaveLoopSprites;
            var durations = point.playingSave ? sevenSaveInteractionDurations : sevenSaveLoopDurations;
            int start = !point.playingSave && SevenMapPointSaved(point) ? SevenSaveLoopFrames : 0;
            int index = start + point.frame;
            if (point.frameTime < durations[index])
            {
                if (point.visual.sprite != sprites[index]) point.visual.sprite = sprites[index];
                return;
            }
            point.frameTime -= durations[index];
            if (++point.frame == (point.playingSave ? sprites.Length : SevenSaveLoopFrames))
            {
                point.playingSave = false;
                point.frame = 0;
            }
        }
    }

    void BuildSevenSolid(SevenRoom room, Vector2 point, Vector2 size, bool wall)
    {
        if (wall)
        {
            var block = new Rect(point.x - size.x * .5f, point.y, size.x, size.y);
            room.cover.Add(block);
            SevenBox(room, "直牆", block.center.x, block.center.y, 0, block.width, block.height, 2.4f,
                new Color(.53f, .38f, .31f));
        }
        else BuildSevenCover(room, point.x, point.y, size.x, size.y);
        Rect solid = room.cover[room.cover.Count - 1];
        room.obstacles.Add(solid);
        room.floors.Add(new Platform(solid.xMin, solid.xMax, solid.yMax));
    }

    void BuildSevenStairs(SevenRoom room, Vector2 point, Vector2 size, bool risesLeft)
    {
        var bounds = new Rect(point.x - size.x * .5f, point.y, size.x, size.y);
        int count = SevenMapCatalog.StairCount(bounds.height);
        room.stairs.Add(new SevenMapStairs { bounds = bounds, risesLeft = risesLeft, count = count });
        SpriteRenderer art = null;
        bool painted = room.artStage == 3 && Mathf.Approximately(bounds.xMin, SevenArtLeft(room) + 1639f / SevenMapCatalog.StagePixelsPerUnit);
        if (room.artStage == 6 && Mathf.Approximately(bounds.xMin, SevenArtLeft(room) + 597f / SevenMapCatalog.StagePixelsPerUnit))
            art = DrawSevenNaturalSprite(room, room.stageSprites["stairs"], bounds.xMin, bounds.yMax, SevenSurfaceOrder);
        if (art != null) art.flipX = risesLeft;
        for (int i = 0; i < count; i++)
        {
            Rect tread = SevenMapCatalog.StairTread(bounds, risesLeft, i, count);
            room.cover.Add(tread);
            if (painted || art != null) continue;
            SevenBox(room, "樓梯踏級", tread.center.x, tread.center.y, 0, tread.width, tread.height, 2.4f,
                new Color(.31f, .48f, .46f));
            SevenBox(room, "樓梯踏級邊緣", tread.center.x, tread.yMax - .025f, -.02f, tread.width, .05f, 2.43f, SevenReady);
        }
    }

    void FollowSevenStairs(SevenRoom room)
    {
        const float maxStep = .3f;
        foreach (var stairs in room.stairs)
        {
            Rect bounds = stairs.bounds;
            float highSide = stairs.risesLeft ? bounds.xMin : bounds.xMax;
            float direction = stairs.risesLeft ? -1 : 1;
            // The narrow basement recess needs room for the forward-pointing idle blade.
            // Keep this visual clearance out of the combat hitbox and the walkable treads.
            float clearance = room.artStage == 6 ? Mathf.Max(tuning.playerHalfWidth, 58f / SevenMapCatalog.StagePixelsPerUnit)
                : tuning.playerHalfWidth;
            float edge = highSide + clearance * direction;
            if ((previousX - highSide) * direction >= 0 && (x - edge) * direction < 0 &&
                y < bounds.yMax - maxStep && PlayerBody().yMax > bounds.yMin)
                x = edge;

            if (x < bounds.xMin || x > bounds.xMax || PlayerBody().yMax <= bounds.yMin) continue;
            float top = stairs.TopAt(x);
            // A jump can hit a higher riser just before landing. Wait at the last clear
            // position until the feet clear it or normal grounded step-following resumes.
            if (!grounded)
            {
                if (y < top - .031f) x = previousX;
                continue;
            }
            bool onTread = previousX >= bounds.xMin && previousX <= bounds.xMax &&
                Mathf.Abs(y - stairs.TopAt(previousX)) < .04f;
            bool enteringLowSide = (stairs.risesLeft ? previousX > bounds.xMax : previousX < bounds.xMin) &&
                Mathf.Abs(y - bounds.yMin) < .04f;
            if (onTread || enteringLowSide || top >= y && top - y <= maxStep)
                y = top;
            else if (y < top) x = previousX;
        }
    }

    void BuildSevenMapLift(SevenRoom room, Vector2 point, Vector2 size)
    {
        var travel = new Rect(point.x - size.x * .5f, point.y, size.x, size.y);
        var deck = SevenBox(room, "升降台", point.x, point.y - .15f, -.04f, size.x, .3f, 2.35f, SevenReady);
        SevenBox(room, "升降台導軌", point.x, travel.center.y, 1.05f, .12f, size.y, .12f, new Color(.34f, .47f, .53f));
        room.lifts.Add(new SevenMapLift { travel = travel, deck = deck });
    }

    void SetSevenMapLiftHeight(SevenMapLift platform, float height)
    {
        Vector3 position = platform.deck.position;
        position.y = height - .15f;
        platform.deck.position = position;
    }

    void TickSevenMapLifts(SevenRoom room, float dt)
    {
        bool carried = false;
        foreach (var platform in room.lifts)
        {
            Platform surface = platform.Surface;
            platform.time += dt;
            float next = LiftHeightAt(platform.travel.yMin, platform.travel.yMax, 1.6f, 1.2f, platform.time);
            if (!carried && grounded && Mathf.Abs(y - surface.top) < .001f &&
                x >= surface.left - .15f && x <= surface.right + .15f)
            {
                y += next - surface.top;
                carried = true;
            }
            SetSevenMapLiftHeight(platform, next);
        }
    }

    void BuildSevenMapTrap(SevenRoom room, Vector2 point, Vector2 size)
    {
        var root = new GameObject("伸縮地刺").transform;
        root.SetParent(room.root.transform, false);
        root.position = new Vector3(point.x, point.y, 0);
        var module = root.gameObject.AddComponent<WhiteboxSpikes>();
        size.x = SevenMapCatalog.SpikeWidth(SevenMapCatalog.SpikeCount(size.x));
        module.height = size.y;
        var trap = new SevenMapTrap { module = module };
        trap.strip = BuildSpikeVisuals(module, Mathf.Clamp(Mathf.RoundToInt(size.x / .33f), 2, 36), trap.teeth);
        var teethSprite = Resources.Load<Sprite>("StageArt/Stage3/spike-teeth");
        if (teethSprite != null)
        {
            var edge = new GameObject("伸縮刺列").transform;
            edge.SetParent(root, false);
            var art = new GameObject("地刺原圖").AddComponent<SpriteRenderer>();
            art.transform.SetParent(edge, false);
            art.sprite = teethSprite;
            art.drawMode = SpriteDrawMode.Tiled;
            float scale = teethSprite.pixelsPerUnit / SevenMapCatalog.StagePixelsPerUnit;
            art.size = new Vector2(size.x / scale, teethSprite.rect.height / teethSprite.pixelsPerUnit);
            art.transform.localPosition = new Vector3(0, size.y * .5f, -1.45f);
            art.transform.localScale = new Vector3(scale, size.y * teethSprite.pixelsPerUnit / teethSprite.rect.height, 1);
            art.sortingOrder = SevenMechanismOrder;
            foreach (var tooth in trap.teeth) HideSevenModuleMesh(tooth);
            trap.teeth.Add(edge);
        }
        room.traps.Add(trap);
    }

    void BuildSevenMapGel(SevenRoom room, string id, Vector2 point, int count = 1, Color? tint = null)
    {
        var visual = new GameObject("恢復凝膠拾取").AddComponent<SpriteRenderer>();
        visual.transform.SetParent(room.root.transform, false);
        visual.transform.position = new Vector3(point.x, point.y + PickupArt.PotionDisplayLift, -1.75f);
        visual.sortingOrder = 2;
        visual.sprite = PickupArt.Potion(clock);
        visual.color = tint ?? Color.white;
        var halo = new GameObject("藥瓶霓虹光圈").AddComponent<SpriteRenderer>();
        halo.transform.SetParent(visual.transform, false);
        halo.sprite = PickupArt.PotionHalo;
        halo.sortingOrder = visual.sortingOrder - 1;
        var gel = new SevenMapGel
        {
            key = "gel/" + id, visual = visual, halo = halo, count = Mathf.Max(1, count),
            hitbox = new Rect(point - new Vector2(.26f, .26f), Vector2.one * .52f)
        };
        gel.visual.gameObject.SetActive(!sevenMapPickups.Contains(gel.key));
        room.gels.Add(gel);
    }

    void ResetSevenMapTraps(SevenRoom room)
    {
        foreach (var trap in room.traps)
        {
            trap.time = 0;
            trap.hitCycle = -1;
        }
    }

    void TickSevenMapTraps(float dt)
    {
        foreach (var trap in SevenCurrent.traps)
        {
            trap.time += dt;
            int cycle = Mathf.FloorToInt(trap.time / SpikeDuration(trap.module));
            if (inv > 0 || cycle == trap.hitCycle || SpikePhaseAt(trap.module, trap.time) != 2 ||
                !SpikeBounds(trap.module).Overlaps(PlayerBody()) || EvadeContact()) continue;
            trap.hitCycle = cycle;
            ApplyPlayerDamage(trap.module.damage);
            SevenMessage("地刺命中。看黃燈預警，等縮回或跳過。", SevenNotice.Warning);
            break;
        }
    }

    void CollectSevenMapGels()
    {
        if (sevenGel >= SevenMaximumGel) return;
        Rect body = PlayerBody();
        foreach (var gel in SevenCurrent.gels)
        {
            if (!gel.visual.gameObject.activeSelf || !gel.hitbox.Overlaps(body) || !sevenMapPickups.Add(gel.key)) continue;
            gel.visual.gameObject.SetActive(false);
            int collected = Mathf.Min(gel.count, SevenMaximumGel - sevenGel);
            sevenGel += collected;
            sevenDirty = true;
            SevenSound(SevenTone.Pickup);
            SevenMessage($"已取得恢復凝膠 ×{collected}。", SevenNotice.Recovery);
            if (sevenGel >= SevenMaximumGel) return;
        }
    }

    void RestoreSevenMapPickups(IEnumerable<string> keys)
    {
        sevenMapPickups.Clear();
        if (keys != null)
            foreach (string key in keys)
                if (!string.IsNullOrEmpty(key)) sevenMapPickups.Add(key);
        foreach (var room in sevenRooms)
            if (room != null)
                foreach (var gel in room.gels)
                    gel.visual.gameObject.SetActive(!sevenMapPickups.Contains(gel.key));
    }

    void BlockSevenMapObstacles(SevenRoom room)
    {
        BlockSevenMapSides(room.obstacles);
        BlockSevenMapSides(room.solidFloors, allowSmallStep: true);
    }

    void BlockSevenMapSides(List<Rect> blocks, bool allowSmallStep = false)
    {
        Rect body = PlayerBody();
        float edgeRecovery = sevenStage == 1 ? tuning.playerHalfWidth : 0;
        foreach (Rect block in blocks)
        {
            if (body.yMin >= block.yMax || body.yMax <= block.yMin) continue;
            float left = block.xMin - tuning.playerHalfWidth, right = block.xMax + tuning.playerHalfWidth;
            bool enteringLeft = previousX <= left + edgeRecovery && x > previousX && x > left;
            bool enteringRight = previousX >= right - edgeRecovery && x < previousX && x < right;
            if (!enteringLeft && !enteringRight) continue;
            if (allowSmallStep && grounded && block.yMax - y <= .4f)
            {
                // Keep the small height change under the maintenance pipe walkable in both directions.
                if (x >= block.xMin - SevenFloorSupportMargin && x <= block.xMax + SevenFloorSupportMargin)
                {
                    y = block.yMax;
                    body = PlayerBody();
                }
                continue;
            }
            x = enteringLeft ? left : right;
        }
    }

    void BlockSevenMapObstacleCeilings(SevenRoom room, float oldY)
    {
        Rect body = PlayerBody();
        float ceiling = float.PositiveInfinity;
        float previousHead = body.yMax - (y - oldY);
        ceiling = FindSevenMapCeiling(room.obstacles, body, previousHead, ceiling);
        ceiling = FindSevenMapCeiling(room.solidFloors, body, previousHead, ceiling);
        ceiling = FindSevenMapCeiling(room.tunnels, body, previousHead, ceiling);
        if (float.IsFinite(ceiling))
        {
            y -= body.yMax - ceiling;
            vy = 0;
        }
    }

    static float FindSevenMapCeiling(List<Rect> blocks, Rect body, float previousHead, float ceiling)
    {
        foreach (Rect block in blocks)
            if (body.xMax > block.xMin && body.xMin < block.xMax &&
                body.yMax > block.yMin && previousHead <= block.yMin)
                ceiling = Mathf.Min(ceiling, block.yMin);
        return ceiling;
    }
}
