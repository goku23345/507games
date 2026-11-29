using System.Collections.Generic;
using UnityEngine;

public enum SevenMapKind { Floor, Cover, Enemy, Coin, Obstacle, Spikes, Gel, Portal, Wall, Tunnel, Lift, Stairs, Checkpoint, Key }
public enum SevenMapPrefab { Floor, Cover, Obstacle, Spikes, Melee, Ranged, Coin, Gel, Wall, Tunnel, Lift, StairsRight, StairsLeft, Checkpoint }

public readonly struct SevenMapItem
{
    public readonly string Id, Label;
    public readonly SevenMapKind Kind;
    public readonly Vector2 Position, Size;
    public readonly bool Variant;
    public readonly float Patrol;
    public readonly WhiteboxPlatform Module;

    public SevenMapItem(SevenMapKind kind, string id, string label, Vector2 position, Vector2 size,
        bool variant = false, float patrol = 0, WhiteboxPlatform module = null)
    {
        Kind = kind;
        Id = id;
        Label = label;
        Position = position;
        Size = size;
        Variant = variant;
        Patrol = patrol;
        Module = module;
    }
}

public sealed class SevenMapStage
{
    public readonly List<SevenMapItem> Items = new List<SevenMapItem>();
    public Vector2 Spawn, Exit;
    public Vector2? Door;
    public Rect? LiftWall;
    public float RightLimit;
    public bool HasExit;

    public SevenMapStage(float x, float y, float right, float? exitX = null, float exitY = 0)
    {
        Spawn = new Vector2(x, y);
        RightLimit = right;
        HasExit = exitX.HasValue;
        Exit = new Vector2(exitX ?? 0, exitY);
    }
}

public static class SevenMapCatalog
{
    public const int StageCount = 6;
    public const string MainScenePath = "Assets/Scenes/DodgeStudy.unity";
    public const string LowerScenePath = "Assets/Scenes/LowerPassage.unity";
    public const float HubSpawn = 2.5f, DoorX = 4.3f, KeyPickupOffset = 1.25f, TunnelClearance = 1.08f, TunnelHeight = 14f;

    public static SevenMapStage Create(int stage, WhiteboxLift lift = null)
    {
        SevenMapStage room;
        switch (stage)
        {
            case 1:
                room = new SevenMapStage(0, 0, 17, 15.4f);
                AddTunnel(room, 6.4f, 11.6f);
                Floor(room, "ground", -3, 18, 0, true);
                Coins(room, new Vector2(2, .85f), new Vector2(4, .85f), new Vector2(8.9f, .54f), new Vector2(13.2f, .85f));
                return room;
            case 2:
                room = new SevenMapStage(HubSpawn, 0, 34, 32)
                {
                    Door = new Vector2(DoorX, 0)
                };
                AddTunnel(room, 25.5f, 28.5f);
                Floor(room, "ground-left", -2, 10, 0, true);
                Floor(room, "ground-right", 13, 35, 0, true);
                Floor(room, "step-low", 5.3f, 7.2f, .7f);
                Floor(room, "step-high", 7.6f, 9.8f, 1.25f);
                Coin(room, 1, 6.2f, 1.55f, true);
                Coin(room, 2, 8.7f, 2.1f, true);
                Coin(room, 3, 11.5f, 3.25f, true);
                Coin(room, 4, 15.5f, .85f);
                Coin(room, 5, 24.15f, .85f);
                Coin(room, 6, 27, .54f);
                return room;
            case 3:
                room = new SevenMapStage(0, 0, 20, 18.3f);
                Floor(room, "ground", -3, 21, 0, true);
                Enemy(room, "melee", 11.2f, 0, 5.2f);
                Coins(room, new Vector2(4.8f, .85f), new Vector2(16.5f, .85f));
                return room;
            case 4:
                room = new SevenMapStage(0, 0, 24, 22.3f);
                Floor(room, "ground", -3, 25, 0, true);
                Cover(room, "cover-front", 6, 0, 1, 1.35f);
                Cover(room, "cover-back", 11.5f, 0, .95f, 1.35f);
                Enemy(room, "ranged", 17, 0, 3, true);
                Coin(room, 1, 10.2f, .85f);
                return room;
            case 5:
                room = new SevenMapStage(0, 0, 16);
                Floor(room, "ground", -3, 17, 0, true);
                Floor(room, "key-platform", 7, 9, .48f);
                Coin(room, 1, 6.1f, .85f);
                room.Items.Add(new SevenMapItem(SevenMapKind.Key, "underground-key", "地下門鑰匙",
                    new Vector2(8f, KeyPickupOffset), Vector2.one * .49f));
                return room;
            case 6 when lift != null:
                return CreateUnderground(lift);
            default:
                return null;
        }
    }

    static SevenMapStage CreateUnderground(WhiteboxLift lift)
    {
        var root = lift.transform.parent;
        float liftX = lift.transform.position.x, exitX = liftX + 3.2f, end = exitX + 28.4f;
        var room = new SevenMapStage(liftX - 5.7f, lift.bottom, end, end - 1.5f, lift.top)
        {
            LiftWall = new Rect(liftX + 2.2f, lift.bottom, .6f, lift.top - lift.bottom)
        };
        var surfaceAtBottom = lift.GetComponent<WhiteboxPlatform>().Surface;
        float liftWidth = surfaceAtBottom.right - surfaceAtBottom.left;
        room.Items.Add(new SevenMapItem(SevenMapKind.Lift, AuthoredLiftId, "原有升降台", new Vector2(liftX, lift.bottom),
            new Vector2(liftWidth, lift.top - lift.bottom)));
        room.Items.Add(new SevenMapItem(SevenMapKind.Checkpoint, AuthoredSaveId, "Boss 門前存檔點",
            new Vector2(end - 3.8f, lift.top), CheckpointSize));

        float landingEnd = float.NegativeInfinity;
        foreach (var module in root.GetComponentsInChildren<WhiteboxPlatform>(true))
        {
            if (module.transform == lift.transform) continue;
            if (module.transform.parent == root ? !IncludeLiftPlatform(module, lift) : !module.gameObject.activeSelf)
                continue;
            var surface = module.Surface;
            string path = module.name;
            for (var parent = module.transform.parent; parent != root; parent = parent.parent)
                path = parent.name + "/" + path;
            Floor(room, "scene/" + path, surface.left, surface.right, surface.top, false, module);
            if (Mathf.Abs(surface.top - lift.top) < .1f)
                landingEnd = Mathf.Max(landingEnd, surface.right);
        }
        if (float.IsNegativeInfinity(landingEnd)) landingEnd = exitX;
        Floor(room, "upper-ground", landingEnd, end + .5f, lift.top, true);
        float ledge = exitX + 16;
        Floor(room, "ranged-ledge", ledge - 1.4f, ledge + 3, lift.top + 1.1f);
        Cover(room, "upper-cover", exitX + 9, lift.top, .8f, 1.38f);
        Enemy(room, "melee", exitX + 6, lift.top, 3.8f);
        Enemy(room, "ranged", ledge, lift.top + 1.1f, 1.2f, true);
        Coin(room, 1, liftX, lift.bottom + 1.1f, true);
        Coin(room, 2, ledge + 2, lift.top + 1.95f, true);
        return room;
    }

    public static bool IncludeLiftPlatform(WhiteboxPlatform platform, WhiteboxLift lift) =>
        !platform.shortcutOnly &&
        (platform.transform == lift.transform || platform.Surface.right >= lift.transform.position.x - 1.5f);

    public const string EntryId = "entry", ExitId = "exit", DoorId = "underground-door", AuthoredLiftId = "authored-lift";
    public const string AuthoredSaveId = "boss-save";
    const float CheckpointScale = 2.25f;
    public const float CheckpointHeight = 1.45f * CheckpointScale;
    static readonly Vector2 CheckpointSize = new Vector2(.85f * CheckpointScale, CheckpointHeight);

    public static SevenMapItem EntryItem(int stage, SevenMapStage room) =>
        Portal(EntryId, "入口傳送門", new Vector2(stage == 2 ? -1.25f : room.Spawn.x - 1.65f, room.Spawn.y));
    public static SevenMapItem ExitItem(SevenMapStage room) => Portal(ExitId, "出口傳送門", room.Exit);
    public static SevenMapItem DoorItem(Vector2 position) => Portal(DoorId, "地下門", position);

    static SevenMapItem Portal(string id, string label, Vector2 position) =>
        new SevenMapItem(SevenMapKind.Portal, id, label, position, new Vector2(1.5f, 2.7f));

    public static SevenMapItem CreateAddition(SevenMapLayout.Addition addition)
    {
        var type = addition.type;
        var (kind, label, size) = type switch
        {
            SevenMapPrefab.Floor => (SevenMapKind.Floor, "地板", new Vector2(4, .44f)),
            SevenMapPrefab.Cover => (SevenMapKind.Cover, "擋彈掩體", new Vector2(1, 1.35f)),
            SevenMapPrefab.Obstacle => (SevenMapKind.Obstacle, "實體障礙", new Vector2(1.25f, 1.15f)),
            SevenMapPrefab.Spikes => (SevenMapKind.Spikes, "伸縮地刺", new Vector2(1.5f, .65f)),
            SevenMapPrefab.Melee => (SevenMapKind.Enemy, "近戰敵人", new Vector2(.8f, 2.1f)),
            SevenMapPrefab.Ranged => (SevenMapKind.Enemy, "遠程敵人", new Vector2(.8f, 2.1f)),
            SevenMapPrefab.Coin => (SevenMapKind.Coin, "金幣", Vector2.one * .36f),
            SevenMapPrefab.Wall => (SevenMapKind.Wall, "直牆", new Vector2(.65f, 3f)),
            SevenMapPrefab.Tunnel => (SevenMapKind.Tunnel, "低頂", new Vector2(3f, .9f)),
            SevenMapPrefab.Lift => (SevenMapKind.Lift, "升降台", new Vector2(2.5f, 3f)),
            SevenMapPrefab.StairsRight => (SevenMapKind.Stairs, "樓梯 ↗", new Vector2(4f, 1.6f)),
            SevenMapPrefab.StairsLeft => (SevenMapKind.Stairs, "樓梯 ↖", new Vector2(4f, 1.6f)),
            SevenMapPrefab.Checkpoint => (SevenMapKind.Checkpoint, "存檔點", CheckpointSize),
            _ => (SevenMapKind.Gel, "恢復凝膠", Vector2.one * .52f)
        };
        if (addition.size.x >= .1f && float.IsFinite(addition.size.x))
        {
            if (kind == SevenMapKind.Floor) size.x = addition.size.x;
            if (ResizableWidthAndHeight(kind) &&
                addition.size.y >= .1f && float.IsFinite(addition.size.y))
                size = addition.size;
        }
        return new SevenMapItem(kind, addition.id, label, addition.position, size,
            type is SevenMapPrefab.Floor or SevenMapPrefab.Ranged or SevenMapPrefab.StairsLeft,
            type == SevenMapPrefab.Ranged ? 3 : 2.5f);
    }

    public static bool ResizableWidthAndHeight(SevenMapKind kind) =>
        kind is SevenMapKind.Cover or SevenMapKind.Obstacle or SevenMapKind.Spikes or
            SevenMapKind.Wall or SevenMapKind.Tunnel or SevenMapKind.Lift or SevenMapKind.Stairs;

    public static bool CanDelete(SevenMapKind kind) => kind is not (SevenMapKind.Portal or SevenMapKind.Key);

    public static int StairCount(float height) => Mathf.Clamp(Mathf.CeilToInt(height / .2f), 2, 48);

    // The tread at index zero is always at the left edge of the staircase.
    public static Rect StairTread(Rect bounds, bool risesLeft, int index, int count) =>
        new Rect(bounds.xMin + bounds.width * index / count, bounds.yMin, bounds.width / count,
            bounds.height * (risesLeft ? count - index : index + 1) / count);

    public static bool ValidAddition(SevenMapLayout.Addition entry) =>
        entry.stage >= 1 && entry.stage <= StageCount && !string.IsNullOrEmpty(entry.id) &&
        System.Enum.IsDefined(typeof(SevenMapPrefab), entry.type) &&
        float.IsFinite(entry.position.x) && float.IsFinite(entry.position.y);

    static void AddTunnel(SevenMapStage room, float left, float right) =>
        room.Items.Add(new SevenMapItem(SevenMapKind.Tunnel, "low-ceiling", "低頂",
            new Vector2((left + right) * .5f, TunnelClearance), new Vector2(right - left, TunnelHeight)));

    static void Floor(SevenMapStage room, string id, float left, float right, float top, bool ground = false,
        WhiteboxPlatform module = null) =>
        room.Items.Add(new SevenMapItem(SevenMapKind.Floor, id, module != null ? module.name : ground ? "地板" : "平台",
            new Vector2((left + right) * .5f, top), new Vector2(right - left, .44f), ground, module: module));

    static void Cover(SevenMapStage room, string id, float x, float y, float width, float height) =>
        room.Items.Add(new SevenMapItem(SevenMapKind.Cover, id, "掩體", new Vector2(x, y), new Vector2(width, height)));

    static void Enemy(SevenMapStage room, string id, float x, float y, float patrol, bool ranged = false) =>
        room.Items.Add(new SevenMapItem(SevenMapKind.Enemy, id, ranged ? "遠程敵人" : "近戰敵人",
            new Vector2(x, y), new Vector2(.8f, 2.1f), ranged, patrol));

    static void Coin(SevenMapStage room, int index, float x, float y, bool bonus = false) =>
        room.Items.Add(new SevenMapItem(SevenMapKind.Coin, "coin-" + index, $"金幣 {index:00}",
            new Vector2(x, y), Vector2.one * .36f, bonus));

    static void Coins(SevenMapStage room, params Vector2[] coins)
    {
        for (int i = 0; i < coins.Length; i++)
            Coin(room, i + 1, coins[i].x, coins[i].y);
    }
}
