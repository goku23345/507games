using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class KnightLevel
{
    const float SevenHubSpawn = SevenMapCatalog.HubSpawn, SevenLowHeight = .85f;
    const int SevenReturnFirst = 2, SevenReturnLast = 5, SevenBossHealthMultiplier = 3;
    enum SevenPortalTravel { Forward, ReturnLeft, ReturnRight }
    int SevenBossMaxHealth => tuning.bossHP * SevenBossHealthMultiplier;
    const float SevenPortalHalfWidth = .64f, SevenPortalHeight = 2.61f;
    const float SevenPortalCameraPadding = .82f;
    static readonly Color SevenReady = new Color(.25f, .92f, .92f);
    static readonly Color SevenGold = new Color(1f, .77f, .23f);
    static readonly string[] SevenTitles =
    {
        "城郊入口／水管", "搬運區 1", "遠程遭遇區", "搬運區 2", "值班室", "地下通道", "R-07 戰場"
    };
    static readonly string[] SevenArrivals =
    {
        "穿過低頂管道", "檢查 D1 門禁", "跨過地刺，接近射手", "引怪撞開破損門 D2",
        "調查閃爍的全息投影", "清空下層，搭乘升降台", "找出 R-07 的收招空檔"
    };

    public static string SevenMapStageName(int stage) => SevenTitles[stage - 1];

    SevenMapLayout sevenMapLayout;

    sealed class SevenRoom
    {
        public readonly List<Platform> floors = new List<Platform>();
        public readonly List<Rect> cover = new List<Rect>();
        public readonly List<SevenEnemy> enemies = new List<SevenEnemy>();
        public readonly List<Rect> obstacles = new List<Rect>();
        public readonly List<Rect> solidFloors = new List<Rect>();
        public readonly List<Rect> tunnels = new List<Rect>();
        public readonly List<SevenMapStairs> stairs = new List<SevenMapStairs>();
        public readonly List<SevenMapLift> lifts = new List<SevenMapLift>();
        public readonly List<SevenMapSavePoint> savePoints = new List<SevenMapSavePoint>();
        public readonly List<SevenMapTrap> traps = new List<SevenMapTrap>();
        public readonly List<SevenMapGel> gels = new List<SevenMapGel>();
        public GameObject root;
        public Transform recorder;
        public float keyReach = 1.55f;
        public Transform doorVisual, doorLamp, exitGate, ramDoorPanel, arenaGate, entranceChain;
        public SpriteRenderer doorOpenArt;
        public Transform stageArt;
        public Material lampMaterial, sceneryMaterial, actorMaterial;
        public readonly List<SevenLamp> lamps = new List<SevenLamp>();
        public int lampStartCooldown;
        public Dictionary<string, Sprite> stageSprites;
        public int artStage;
        public Rect ramDoorBounds;
        public Transform outskirtsArt;
        public Rect? outskirtsLowPipe;
        public Rect? liftWall;
        public bool hasExit;
        public float startX, startY, lastX, entryX, portalX, portalY, fallBaseY, defaultEntryX;
        public Vector2 doorPosition;
    }

    sealed class SevenEnemy
    {
        public Foe foe;
        public float homeY, behaviorRange;
        public int customHealth;
        public SevenEnemyAppearance appearance;
        public string mapId;
        public bool ranged, shooting, rammer;
        public MobArt art;
        public SpriteRenderer sprite, attackTell, attackOutline;
        public bool moving;
        public int moveFacing, hitFacing, hitDirection;
        public float hitAt = float.NegativeInfinity, deathAt;
        public SevenHealthDisplay health;
    }

    readonly SevenRoom[] sevenRooms = new SevenRoom[7];
    SevenRoom SevenCurrent => sevenRooms[sevenStage - 1];
    GameObject sevenLiftZone, sevenBossZone;
    float sevenSaveX, sevenSaveY, sevenUpperY, sevenLiftExitX;
    SevenMapSavePoint sevenBossSave;
    bool sevenLowerReady, sevenBacktracking;
    bool SevenLeftPortalOpen => sevenStage > SevenReturnFirst && sevenStage <= SevenReturnLast;

    SevenRoom CreateSevenRoom(int number, float startX, float startY, float lastX, float portalX = 0, float portalY = 0,
        float? entryX = null)
    {
        var room = new SevenRoom
        {
            root = new GameObject($"{number:00} / {SevenTitles[number - 1]}"),
            startX = startX, startY = startY, lastX = lastX, portalX = portalX, portalY = portalY, fallBaseY = startY,
            hasExit = number != SevenReturnLast
        };
        room.root.transform.SetParent(transform, false);
        room.root.SetActive(false);
        sevenRooms[number - 1] = room;
        room.entryX = entryX ?? (number == 7 ? 118.5f : startX - 1.65f);
        room.defaultEntryX = room.entryX;
        return room;
    }

    Transform SevenBox(SevenRoom room, string label, float px, float py, float z, float width, float height, float depth, Color color)
    {
        var part = Box(label, new Vector3(px, py, z), new Vector3(width, height, depth), color);
        part.SetParent(room.root.transform, true);
        return part;
    }

    static void SevenColor(Transform part, Color color)
    {
        part.GetComponent<Renderer>().sharedMaterial.color = color;
    }

    void BuildSevenFloor(SevenRoom room, float left, float right, float top, bool main = false, bool addedPlatform = false)
    {
        room.floors.Add(new Platform(left, right, top));
        if (addedPlatform && DrawSevenAddedPlatform(room, left, right, top)) return;
        if (DrawSevenStageFloor(room, left, right, top, main)) return;
        float middle = (left + right) * .5f;
        SevenBox(room, main ? "地面" : "單向平台", middle, top - .22f, 0, right - left, .44f, 2.4f,
            main ? new Color(.25f, .31f, .39f) : new Color(.32f, .46f, .53f));
        SevenBox(room, "落腳邊緣", middle, top - .027f, -.02f, right - left, .054f, 2.45f,
            new Color(.57f, .74f, .76f));
    }

    void BuildSevenTunnel(SevenRoom room, Rect tunnel)
    {
        room.tunnels.Add(tunnel);
        SevenBox(room, "懸垂柱", tunnel.center.x, tunnel.center.y, 0, tunnel.width, tunnel.height, 2.6f,
            new Color(.36f, .47f, .56f));
        SevenBox(room, "柱底通行邊緣", tunnel.center.x, tunnel.yMin + .025f, -1.1f,
            tunnel.width, .05f, .42f, SevenGold);
    }

    void BuildSevenCover(SevenRoom room, float px, float py, float width, float height)
    {
        room.cover.Add(new Rect(px - width * .5f, py, width, height));
        if (DrawSevenStageCover(room, px, py, width, height)) return;
        SevenBox(room, "擋彈掩體", px, py + height * .5f, -.12f, width, height, 1.3f, new Color(.26f, .48f, .58f));
        SevenBox(room, "掩體上緣", px, py + height - .05f, -.13f, width + .06f, .1f, 1.36f, SevenReady);
    }

    void AddSevenEnemy(SevenRoom room, float px, float py, float patrol, bool ranged, WhiteboxEncounter source = null,
        bool rammer = false, int customHealth = 0, int customDamage = -1, Color? tint = null,
        SevenEnemyAppearance appearance = SevenEnemyAppearance.FirstVisit, string mapId = null)
    {
        R07View r07 = source == null ? null : new R07View(room.root.transform, room.actorMaterial);
        Transform root = r07 != null ? r07.Root : new GameObject().transform;
        var enemy = new SevenEnemy
        {
            homeY = py, ranged = ranged, rammer = rammer, customHealth = customHealth,
            behaviorRange = rammer && patrol > 0 ? patrol : 4.2f, appearance = appearance, mapId = mapId
        };
        if (r07 == null)
        {
            root.SetParent(room.root.transform, false);
            enemy.art = ranged || rammer ? (rangedArt ??= new MobArt(true)) : (meleeArt ??= new MobArt(false));
            enemy.sprite = new GameObject("動作").AddComponent<SpriteRenderer>();
            enemy.sprite.transform.SetParent(root, false);
            enemy.sprite.sortingLayerID = hero.sortingLayerID;
            enemy.sprite.sortingOrder = hero.sortingOrder - 1;
            enemy.sprite.sprite = enemy.art.idle[0];
            enemy.sprite.color = tint ?? Color.white;
            enemy.attackOutline = EnemyAttackTell.CreateOutline(enemy.sprite);
            enemy.attackTell = new GameObject("技能預警").AddComponent<SpriteRenderer>();
            enemy.attackTell.transform.SetParent(root, false);
            enemy.attackTell.sortingLayerID = enemy.sprite.sortingLayerID;
            enemy.attackTell.sortingOrder = enemy.sprite.sortingOrder + 2;
            enemy.attackTell.enabled = false;
        }
        root.name = source != null ? "R-07" : rammer ? "衝撞怪" : ranged ? "遠程怪" : "近戰怪";
        var foe = new Foe
        {
            x = px, home = px, y = py, left = px - patrol, right = px + patrol, exitGuard = source != null, mapDamage = customDamage,
            root = root, anim = root.GetComponentInChildren<Animator>(), r07 = r07,
            warning = SevenBox(room, "攻擊預兆", px, py, -2.1f, 1, .1f, .08f, SevenGold)
        };
        foe.hp = foe.maxHP = SevenEnemyMaxHealth(foe, customHealth);
        enemy.foe = foe;
        room.enemies.Add(enemy);
    }

    void AddSevenCoins(int stage, SevenRoom room, params CoinSpot[] spots)
    {
        foreach (var spot in spots) AddWorldCoin(spot, room.root.transform, stage);
    }

    void BuildSevenSurfaceRooms()
    {
        LoadRecorderArt();
        sevenMapLayout = Resources.Load<SevenMapLayout>(SevenMapLayout.ResourcePath);
        for (int stage = 1; stage < SevenMapCatalog.StageCount; stage++)
        {
            SevenMapStage layout = SevenMapCatalog.Create(stage);
            var room = CreateEditedSevenRoom(stage, layout);
            if (layout.Door is Vector2 door)
                room.doorPosition = ResolveSevenPosition(stage, SevenMapCatalog.DoorItem(door)).position;
            if (stage == 1) BuildSevenOutskirtsBackdrop(room);
            else BuildSevenStageArt(room, stage);
            BuildSevenMapItems(stage, room, layout);
            if (layout.Door.HasValue) BuildSevenUndergroundDoor(room);
            if (stage > 1) BuildSevenWhiteboxSet(stage, room);
            if (stage > 1) DressSevenStageProps(room);
        }
    }

    SevenMapLayout.Placement ResolveSevenPosition(int stage, SevenMapItem basis) =>
        SevenMapLayout.Resolve(sevenMapLayout?.Placements, stage, basis);

    SevenRoom CreateEditedSevenRoom(int stage, SevenMapStage layout)
    {
        var entry = SevenMapCatalog.EntryItem(stage, layout);
        Vector2 entrance = ResolveSevenPosition(stage, entry).position;
        Vector2 spawn = layout.Spawn + (entrance - entry.Position);
        Vector2 exit = layout.HasExit ? ResolveSevenPosition(stage, SevenMapCatalog.ExitItem(layout)).position : layout.Exit;
        float right = stage >= 2 && exit == layout.Exit && entrance == entry.Position ? layout.RightLimit :
            Mathf.Max(layout.RightLimit, exit.x + 1.6f, spawn.x + 1.6f);
        var room = CreateSevenRoom(stage, spawn.x, spawn.y, right, exit.x, exit.y, entrance.x);
        room.fallBaseY = layout.Spawn.y;
        room.defaultEntryX = entry.Position.x;
        return room;
    }

    void BuildSevenMapItems(int stage, SevenRoom room, SevenMapStage layout)
    {
        foreach (var item in layout.Items)
        {
            if (SevenMapCatalog.CanDelete(item.Kind) && SevenMapLayout.IsRemoved(sevenMapLayout?.Placements, stage, item.Id))
            {
                if (item.Module != null) item.Module.gameObject.SetActive(false);
                if (item.Kind == SevenMapKind.Coin) OmitSevenCoin();
                if (item.Id == SevenMapCatalog.AuthoredLiftId)
                {
                    lift.gameObject.SetActive(false);
                    var wall = sevenLiftZone.transform.Cast<Transform>().FirstOrDefault(child => child.name == "Lift wall / must go over top");
                    if (wall != null) wall.gameObject.SetActive(false);
                }
                continue;
            }
            BuildSevenMapItem(stage, room, item, ResolveSevenPosition(stage, item), false);
        }
        if (sevenMapLayout == null) return;
        foreach (var entry in sevenMapLayout.Additions)
        {
            if (entry.stage != stage || !SevenMapCatalog.ValidAddition(entry)) continue;
            var item = SevenMapCatalog.CreateAddition(entry);
            BuildSevenMapItem(stage, room, item, ResolveSevenPosition(stage, item), true, entry.appearance);
        }
    }

    void BuildSevenMapItem(int stage, SevenRoom room, SevenMapItem item, SevenMapLayout.Placement place, bool added,
        SevenEnemyAppearance appearance = SevenEnemyAppearance.FirstVisit)
    {
        var position = place.position;
        SevenMapLayout.Instance instance = default;
        bool customized = sevenMapLayout != null && sevenMapLayout.TryInstance(stage, item.Id, out instance);
        Color? tint = customized ? instance.tint : (Color?)null;
        bool showOutskirtsModule = added || position != item.Position || place.size != item.Size;
        switch (item.Kind)
        {
            case SevenMapKind.Floor:
                if (item.Module != null)
                {
                    var root = item.Module.transform;
                    root.position = new Vector3(position.x, position.y, root.position.z);
                    float currentWidth = item.Module.Surface.right - item.Module.Surface.left;
                    if (!Mathf.Approximately(place.size.x, currentWidth))
                    {
                        var scale = root.localScale;
                        scale.x *= place.size.x / currentWidth;
                        root.localScale = scale;
                    }
                    room.floors.Add(item.Module.Surface);
                    DressSevenAuthoredPlatform(room, item.Module);
                }
                else
                {
                    float half = place.size.x * .5f;
                    if (room.outskirtsArt != null)
                        BuildSevenOutskirtsFloor(room, item, position.x - half, position.x + half, position.y, showOutskirtsModule);
                    else
                        BuildSevenFloor(room, position.x - half, position.x + half, position.y, item.Variant, added && stage == 3);
                    if (stage == 3 && item.Id == "firing-platform")
                        room.solidFloors.Add(new Rect(position.x - half, room.startY,
                            2f * half, position.y - room.startY));
                    if (stage == 6 && item.Id == "ambush-ledge")
                    {
                        // Keep the passage to the potion open. Only the deck itself is solid.
                        float depth = room.stageSprites["platform"].rect.height / SevenMapCatalog.StagePixelsPerUnit;
                        room.solidFloors.Add(new Rect(position.x - half, position.y - depth, place.size.x, depth));
                    }
                }
                break;
            case SevenMapKind.Cover:
                BuildSevenCover(room, position.x, position.y, place.size.x, place.size.y);
                room.floors.Add(new Platform(position.x - place.size.x * .5f, position.x + place.size.x * .5f,
                    position.y + place.size.y));
                break;
            case SevenMapKind.Enemy:
                bool rammer = item.Id == SevenMapCatalog.RammerId;
                AddSevenEnemy(room, position.x, position.y, customized ? instance.patrol : item.Patrol,
                    customized && !rammer ? instance.ranged : item.Variant, rammer: rammer,
                    customHealth: customized ? instance.health : 0, customDamage: customized ? instance.damage : -1,
                    tint: tint, appearance: appearance, mapId: added ? stage + "/" + item.Id : null);
                break;
            case SevenMapKind.Coin:
                AddWorldCoin(new CoinSpot(position.x, position.y, item.Variant), room.root.transform, stage, added ? item.Id : null, customized ? instance.coinHeal : 0, tint);
                break;
            case SevenMapKind.Obstacle:
            case SevenMapKind.Wall:
                if (room.outskirtsArt != null) BuildSevenOutskirtsBlock(room, item, position, place.size, showOutskirtsModule);
                else BuildSevenSolid(room, position, place.size, item.Kind == SevenMapKind.Wall);
                break;
            case SevenMapKind.Spikes:
                BuildSevenMapTrap(room, position, place.size);
                break;
            case SevenMapKind.Gel:
                BuildSevenMapGel(room, item.Id, position, customized ? instance.gelCount : 1, tint);
                break;
            case SevenMapKind.Tunnel:
                var tunnel = new Rect(position.x - place.size.x * .5f, position.y, place.size.x, place.size.y);
                if (room.outskirtsArt != null) BuildSevenOutskirtsPipe(room, item, tunnel, showOutskirtsModule);
                else BuildSevenTunnel(room, tunnel);
                break;
            case SevenMapKind.Stairs:
                BuildSevenStairs(room, position, place.size, item.Variant);
                break;
            case SevenMapKind.Checkpoint:
                BuildSevenMapSavePoint(room, item, position);
                break;
            case SevenMapKind.Key:
                // Keep the original map anchor and hit radius for existing layouts.
                room.keyReach = customized ? Mathf.Max(.1f, instance.keyReach) : 1.55f;
                float deskY = position.y - SevenMapCatalog.KeyFrameSize.y * .5f;
                var device = new GameObject("受損實驗紀錄匣").AddComponent<SpriteRenderer>();
                device.transform.SetParent(room.root.transform, false);
                device.sprite = recorderSprite;
                device.transform.position = new Vector3(position.x, deskY + RecorderWidth * .15f, -1.45f);
                device.transform.localScale = Vector3.one * (RecorderWidth / device.sprite.bounds.size.x);
                device.sortingOrder = 4;
                device.color = tint ?? Color.white;
                room.recorder = device.transform;
                room.lastX = Mathf.Max(room.lastX, position.x);
                break;
            case SevenMapKind.Lift:
                if (added) BuildSevenMapLift(room, position, place.size);
                else
                {
                    lift.bottom = position.y;
                    lift.top = position.y + place.size.y;
                    var root = lift.transform;
                    root.position = new Vector3(position.x, position.y, root.position.z);
                    var scale = root.localScale;
                    scale.x *= place.size.x / Mathf.Abs(root.lossyScale.x);
                    root.localScale = scale;
                }
                break;
        }
    }

    bool PrepareSevenUnderground()
    {
        if (sevenLowerReady) return true;
        var scene = SceneManager.GetSceneByName("LowerPassage");
        if (!scene.isLoaded) return false;
        var roots = scene.GetRootGameObjects();
        foreach (var root in roots)
        {
            foreach (var module in root.GetComponentsInChildren<WhiteboxLift>(true))
                lift = module;
        }

        var bossSpawn = roots.SelectMany(root => root.GetComponentsInChildren<WhiteboxEncounter>(true)).FirstOrDefault(item => item.exitGuard);
        var exit = roots.SelectMany(root => root.GetComponentsInChildren<WhiteboxMarker>(true)).FirstOrDefault(item => item.role == WhiteboxMarker.Role.ReturnExit);
        if (lift == null || bossSpawn == null || exit == null)
            throw new System.InvalidOperationException("LowerPassage requires the authored lift, Boss spawn and return marker.");

        sevenLiftZone = lift.transform.parent.gameObject;
        sevenBossZone = bossSpawn.transform.parent.gameObject;
        sevenLiftExitX = SevenMapCatalog.StageArtX(6, SevenMapCatalog.LiftUpperDeckLeft, lift.transform.position.x) + 1f;
        foreach (Transform child in sevenLiftZone.transform)
        {
            if (child.TryGetComponent<WhiteboxPlatform>(out var platform))
            {
                child.gameObject.SetActive(SevenMapCatalog.IncludeLiftPlatform(platform, lift));
            }
            if (child.GetComponent<WhiteboxEncounter>() != null || child.GetComponent<WhiteboxMarker>() != null)
                child.gameObject.SetActive(false);
        }

        SevenMapStage layout = SevenMapCatalog.Create(6, lift);
        sevenUpperY = layout.Exit.y;
        var room = CreateEditedSevenRoom(6, layout);
        BuildSevenStageArt(room, 6);
        BuildSevenMapItems(6, room, layout);
        if (lift.gameObject.activeSelf) room.liftWall = layout.LiftWall;

        BuildSevenWhiteboxSet(6, room);
        DressSevenStageProps(room);
        var returnPoint = exit.transform.position;
        room = CreateSevenRoom(7, 119.1f, -18, SevenMapCatalog.StageArtX(7, SevenMapCatalog.StageCanvasWidth),
            SevenMapCatalog.StageArtX(7, 2088), returnPoint.y);
        BuildSevenStageArt(room, 7);
        AddSevenCoins(7, room, new CoinSpot(152, -14.95f, true));
        foreach (var marker in sevenBossZone.GetComponentsInChildren<WhiteboxMarker>(true))
            marker.gameObject.SetActive(false);
        var spawn = bossSpawn.transform.position;
        AddSevenEnemy(room, spawn.x, spawn.y, bossSpawn.patrolHalfWidth, false, bossSpawn);
        bossSpawn.gameObject.SetActive(false);
        BuildSevenWhiteboxSet(7, room);
        DressSevenStageProps(room);
        if (room.stageArt != null) DressSevenBossPlatforms(room);
        else
            foreach (var module in sevenBossZone.GetComponentsInChildren<WhiteboxPlatform>(true))
                if (!module.shortcutOnly) room.floors.Add(module.Surface);
        lowerPlatforms = room.floors.ToArray();

        foreach (var root in roots)
            foreach (Transform zone in root.transform)
                zone.gameObject.SetActive(false);
        sevenLowerReady = true;
        return true;
    }

    void ShowSevenRoom()
    {
        foreach (var room in sevenRooms)
            if (room != null) room.root.SetActive(room == SevenCurrent);
        if (!sevenLowerReady) return;
        sevenLiftZone.SetActive(sevenStage == 6);
        sevenBossZone.SetActive(sevenStage == 7);
    }
}
