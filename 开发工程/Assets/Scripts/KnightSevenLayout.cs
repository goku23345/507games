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
        "維修走廊", "垮塌通道", "近戰訓練場", "遠程訓練場", "鑰匙室", "地下交會區", "三層 Boss 場"
    };
    static readonly string[] SevenArrivals =
    {
        "穿過低頂管道", "地下門與移動練習", "觀察第一隻近戰怪", "利用掩體接近射手",
        "取走地下門鑰匙", "搭乘升降台，清理前方敵人", "找出 Boss 的收招空檔"
    };

    public static string SevenMapStageName(int stage) => SevenTitles[stage - 1];

    SevenMapLayout sevenMapLayout;
    int sevenMapCoinTotal = SevenCoinTotal;

    sealed class SevenRoom
    {
        public readonly List<Platform> floors = new List<Platform>();
        public readonly List<Rect> cover = new List<Rect>();
        public readonly List<SevenEnemy> enemies = new List<SevenEnemy>();
        public readonly List<Rect> obstacles = new List<Rect>();
        public readonly List<Rect> tunnels = new List<Rect>();
        public readonly List<SevenMapStairs> stairs = new List<SevenMapStairs>();
        public readonly List<SevenMapLift> lifts = new List<SevenMapLift>();
        public readonly List<SevenMapSavePoint> savePoints = new List<SevenMapSavePoint>();
        public readonly List<SevenMapTrap> traps = new List<SevenMapTrap>();
        public readonly List<SevenMapGel> gels = new List<SevenMapGel>();
        public GameObject root;
        public Transform key;
        public SpriteRenderer doorVisual;
        public bool hasExit;
        public float startX, startY, lastX, entryX, portalX, portalY, fallBaseY, defaultEntryX;
        public Vector2 doorPosition;
    }

    sealed class SevenEnemy
    {
        public Foe foe;
        public float homeY;
        public bool ranged, shooting;
        public SevenHealthDisplay health;
    }

    readonly SevenRoom[] sevenRooms = new SevenRoom[7];
    SevenRoom SevenCurrent => sevenRooms[sevenStage - 1];
    GameObject sevenLiftZone, sevenBossZone;
    float sevenSaveX, sevenSaveY, sevenUpperY, sevenLiftExitX;
    SevenMapSavePoint sevenBossSave;
    bool sevenLowerReady, sevenBacktracking;
    bool SevenLeftPortalOpen => sevenBacktracking && sevenStage > SevenReturnFirst;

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

    void BuildSevenFloor(SevenRoom room, float left, float right, float top, bool main = false)
    {
        room.floors.Add(new Platform(left, right, top));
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
        SevenBox(room, "擋彈掩體", px, py + height * .5f, -.12f, width, height, 1.3f, new Color(.26f, .48f, .58f));
        SevenBox(room, "掩體上緣", px, py + height - .05f, -.13f, width + .06f, .1f, 1.36f, SevenReady);
    }

    void AddSevenEnemy(SevenRoom room, float px, float py, float patrol, bool ranged, WhiteboxEncounter source = null)
    {
        var prefab = source != null && source.enemyPrefab != null ? source.enemyPrefab : Resources.Load<GameObject>("Enemy");
        var root = Instantiate(prefab, room.root.transform).transform;
        root.name = source != null ? "Boss" : ranged ? "遠程怪" : "近戰怪";
        var foe = new Foe
        {
            x = px, home = px, y = py, left = px - patrol, right = px + patrol, exitGuard = source != null,
            root = root, anim = root.GetComponentInChildren<Animator>(),
            warning = SevenBox(room, "攻擊預兆", px, py, -2.1f, 1, .1f, .08f, SevenGold)
        };
        foe.hp = foe.maxHP = foe.exitGuard ? SevenBossMaxHealth : tuning.enemyHP;
        room.enemies.Add(new SevenEnemy { foe = foe, homeY = py, ranged = ranged });
        if (ranged)
        {
            var marker = SevenBox(room, "遠程怪識別", px, py, -2.1f, .48f, .18f, .16f, SevenPurple);
            marker.SetParent(root, false);
            marker.localPosition = new Vector3(0, 2.37f, 0);
        }
    }

    void AddSevenCoins(int stage, SevenRoom room, params CoinSpot[] spots)
    {
        foreach (var spot in spots) AddWorldCoin(spot, room.root.transform, stage);
    }

    void BuildSevenSurfaceRooms()
    {
        sevenMapLayout = Resources.Load<SevenMapLayout>(SevenMapLayout.ResourcePath);
        if (sevenMapLayout != null)
            sevenMapCoinTotal = SevenCoinTotal + sevenMapLayout.Additions.Count(entry =>
                entry.type == SevenMapPrefab.Coin && SevenMapCatalog.ValidAddition(entry));
        for (int stage = 1; stage < SevenMapCatalog.StageCount; stage++)
        {
            SevenMapStage layout = SevenMapCatalog.Create(stage);
            var room = CreateEditedSevenRoom(stage, layout);
            if (layout.Door is Vector2 door)
            {
                SevenBox(room, "短衝練習起點", 18.2f, .028f, -1.35f, .18f, .06f, 1.1f, SevenReady);
                SevenBox(room, "短衝練習終點", 22.3f, .028f, -1.35f, .18f, .06f, 1.1f, SevenReady);
                room.doorPosition = ResolveSevenPosition(stage, SevenMapCatalog.DoorItem(door)).position;
            }
            BuildSevenMapItems(stage, room, layout);
            if (layout.Door.HasValue) BuildSevenUndergroundDoor(room);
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
        float right = Mathf.Max(layout.RightLimit, exit.x + 1.6f, spawn.x + 1.6f);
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
            BuildSevenMapItem(stage, room, item, ResolveSevenPosition(stage, item), true);
        }
    }

    void BuildSevenMapItem(int stage, SevenRoom room, SevenMapItem item, SevenMapLayout.Placement place, bool added)
    {
        var position = place.position;
        switch (item.Kind)
        {
            case SevenMapKind.Floor:
                if (item.Module != null)
                {
                    var root = item.Module.transform;
                    if (position != item.Position)
                        root.position = new Vector3(position.x, position.y, root.position.z);
                    if (!Mathf.Approximately(place.size.x, item.Size.x))
                    {
                        var scale = root.localScale;
                        scale.x *= place.size.x / item.Size.x;
                        root.localScale = scale;
                    }
                    room.floors.Add(item.Module.Surface);
                }
                else
                {
                    float half = place.size.x * .5f;
                    BuildSevenFloor(room, position.x - half, position.x + half, position.y, item.Variant);
                }
                break;
            case SevenMapKind.Cover:
                BuildSevenCover(room, position.x, position.y, place.size.x, place.size.y);
                break;
            case SevenMapKind.Enemy:
                AddSevenEnemy(room, position.x, position.y, item.Patrol, item.Variant);
                break;
            case SevenMapKind.Coin:
                AddWorldCoin(new CoinSpot(position.x, position.y, item.Variant), room.root.transform, stage, added ? item.Id : null);
                break;
            case SevenMapKind.Obstacle:
            case SevenMapKind.Wall:
                BuildSevenSolid(room, position, place.size, item.Kind == SevenMapKind.Wall);
                break;
            case SevenMapKind.Spikes:
                BuildSevenMapTrap(room, position, place.size);
                break;
            case SevenMapKind.Gel:
                BuildSevenMapGel(room, item.Id, position);
                break;
            case SevenMapKind.Tunnel:
                BuildSevenTunnel(room, new Rect(position.x - place.size.x * .5f, position.y, place.size.x, place.size.y));
                break;
            case SevenMapKind.Stairs:
                BuildSevenStairs(room, position, place.size, item.Variant);
                break;
            case SevenMapKind.Checkpoint:
                BuildSevenMapSavePoint(room, item, position);
                break;
            case SevenMapKind.Key:
                room.key = SevenBox(room, item.Label, position.x, position.y, -1.7f, item.Size.x, item.Size.y, .24f, SevenGold);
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
                    scale.x *= place.size.x / item.Size.x;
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
        sevenLiftExitX = lift.transform.position.x + 3.2f;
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
        BuildSevenMapItems(6, room, layout);

        var returnPoint = exit.transform.position;
        room = CreateSevenRoom(7, 119.1f, -18, 157.5f, returnPoint.x, returnPoint.y);
        foreach (var module in sevenBossZone.GetComponentsInChildren<WhiteboxPlatform>(true))
            if (!module.shortcutOnly) room.floors.Add(module.Surface);
        lowerPlatforms = room.floors.ToArray();
        AddSevenCoins(7, room, new CoinSpot(152, -14.95f, true));
        foreach (var marker in sevenBossZone.GetComponentsInChildren<WhiteboxMarker>(true))
            marker.gameObject.SetActive(false);
        var spawn = bossSpawn.transform.position;
        AddSevenEnemy(room, spawn.x, spawn.y, bossSpawn.patrolHalfWidth, false, bossSpawn);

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
