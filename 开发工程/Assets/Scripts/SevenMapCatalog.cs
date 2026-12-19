using System.Collections.Generic;
using UnityEngine;

public enum SevenEnemyAppearance { FirstVisit, KeyReturn }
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
    public const float SpikePitch = .575f;
    public static int SpikeCount(float width) => Mathf.Clamp(Mathf.RoundToInt(width / SpikePitch), 1, 64);
    public static float SpikeWidth(int count) => Mathf.Clamp(count, 1, 64) * SpikePitch;

    public const int StageCount = 6;
    public const string MainScenePath = "Assets/Scenes/DodgeStudy.unity";
    public const string LowerScenePath = "Assets/Scenes/LowerPassage.unity";
    public const float HubSpawn = 2.5f, DoorX = 4.3f, TunnelClearance = 1.08f, TunnelHeight = 14f;
    public const float OfficeDeskLeftPixel = 1240f, OfficeDeskTopPixel = 247f;
    // The desk image is 608 px wide. Its work surface starts at row 225 below the wall shelf.
    const float OfficeDeskCenterPixel = OfficeDeskLeftPixel + 304f;
    public const float KeyWorldPixelsPerUnit = 32f;
    public static readonly Vector2 KeyFrameSize = new Vector2(72f, 60f) / KeyWorldPixelsPerUnit;
    static float OfficeTabletopY => (StageGroundPixel(5) - OfficeDeskTopPixel - 225f) / OfficePropPixelsPerUnit;

    public static SevenMapStage Create(int stage, WhiteboxLift lift = null)
    {
        SevenMapStage room;
        switch (stage)
        {
            case 1:
                return CreateOutskirts();
            case 2:
                room = new SevenMapStage(HubSpawn, 0, StageArtX(2, StageCanvasWidth), StageArtX(2, 2088))
                {
                    Door = new Vector2(DoorX, 0)
                };
                Floor(room, "loading-floor", StageArtX(2, 0), StageArtX(2, StageCanvasWidth), 0, true);
                Enemy(room, "loading-melee", 20, 0, 7);
                Coins(room, new Vector2(7, .85f), new Vector2(10, .85f), new Vector2(14, .85f),
                    new Vector2(19, .85f), new Vector2(26, .85f), new Vector2(30, .85f));
                return room;
            case 3:
                room = new SevenMapStage(StageArtX(3, 142), 0, StageArtX(3, StageCanvasWidth),
                    StageArtX(3, 2104), StageThreeRaisedFloor);
                Floor(room, "ground", StageArtX(3, 0), StageArtX(3, StageCanvasWidth), 0, true);
                Floor(room, "firing-platform", StageArtX(3, 1705), StageArtX(3, StageCanvasWidth), StageThreeRaisedFloor);
                room.Items.Add(new SevenMapItem(SevenMapKind.Stairs, "exit-stairs", "出口階梯",
                    new Vector2(StageArtX(3, 1672), 0), new Vector2(66 / StagePixelsPerUnit, StageThreeRaisedFloor)));
                SpikeStep(room, "first", 577);
                SpikeStep(room, "second", 1186);
                Cover(room, "cover-low", StageArtX(3, 1480), 0, 117 / StagePixelsPerUnit, 102 / StagePixelsPerUnit);
                Enemy(room, "range-guard", StageArtX(3, 1932), StageThreeRaisedFloor, 1.9f, true);
                Coins(room, new Vector2(StageArtX(3, 890), .85f),
                    new Vector2(StageArtX(3, 1895), StageThreeRaisedFloor + .85f));
                return room;
            case 4:
                room = new SevenMapStage(StageArtX(4, 142), 0, StageArtX(4, StageCanvasWidth), RamDoorX);
                Floor(room, "ground", StageArtX(4, 0), StageArtX(4, StageCanvasWidth), 0, true);
                Enemy(room, RammerId, 12f, 0, 0);
                Coin(room, 1, 18.5f, .85f);
                return room;
            case 5:
                room = new SevenMapStage(StageArtX(5, 180.5f) + 1.65f, 0, StageArtX(5, StageCanvasWidth));
                Floor(room, "ground", StageArtX(5, 0), StageArtX(5, StageCanvasWidth), 0, true);
                Coin(room, 1, StageArtX(5, 465), .85f);
                room.Items.Add(new SevenMapItem(SevenMapKind.Key, "underground-key", "受損實驗紀錄匣",
                    new Vector2(StageArtX(5, OfficeDeskCenterPixel) + (252f - 304f) / OfficePropPixelsPerUnit,
                        OfficeTabletopY + .05f + KeyFrameSize.y * .5f), KeyFrameSize));
                return room;
            case 6 when lift != null:
                return CreateUnderground(lift);
            default:
                return null;
        }
    }

    public const float OutskirtsLeft = -38f, OutskirtsRight = 38f;
    public const int OutskirtsPipeStepPixel = 16210;
    public const int OutskirtsPipeEndPixel = 17230;
    public const string OutskirtsLowPipeId = "low-ceiling";
    const float OutskirtsSourceWidth = 18506f;
    const float OutskirtsGroundPixel = 2649f;
    const float OutskirtsUnitsPerPixel = (OutskirtsRight - OutskirtsLeft) / OutskirtsSourceWidth;
    public static float OutskirtsX(float pixel) => OutskirtsLeft + pixel * OutskirtsUnitsPerPixel;
    public static float OutskirtsY(float pixel) => 9f + (OutskirtsGroundPixel - pixel) * OutskirtsUnitsPerPixel;
    public static float OutskirtsArtBottom => OutskirtsY(3018);
    public const float OutskirtsFoundationDepth = 6f;
    public static float OutskirtsFoundationBottom => OutskirtsArtBottom - OutskirtsFoundationDepth;

    static SevenMapStage CreateOutskirts()
    {
        // Pixel coordinates on the exported foreground keep walkable surfaces on the painted edges.
        var room = new SevenMapStage(-34, 9, OutskirtsRight, OutskirtsX(18040), OutskirtsY(2712));
        OutskirtsFloor(room, "ground", 0, 2010, 2649);
        OutskirtsFloor(room, "drain", 2010, 3540, 2853);
        OutskirtsBlock(room, "drain-bank", "排水槽出口", 3540, 4650, 2380, 2853);
        OutskirtsBlock(room, "jump-ledge-low", "低跳台", 4650, 5750, 1922, 2853);
        OutskirtsBlock(room, "jump-ledge-high", "高跳台", 5750, 6870, 1485, 2853);
        OutskirtsFloor(room, "approach", 6870, 9230, 2817);
        OutskirtsBlock(room, "outpost-roof", "前哨屋頂", 9230, 11350, 2680, 2817);
        OutskirtsBlock(room, "gap-platform", "缺口跳台", 11780, 13025, 2297, 3018);
        OutskirtsFloor(room, "under-pipe", 13540, OutskirtsPipeStepPixel, 2623);
        OutskirtsFloor(room, "works-yard", OutskirtsPipeStepPixel, 18506, 2712);
        float pipeLeft = OutskirtsX(14785);
        float pipeRight = OutskirtsX(OutskirtsPipeStepPixel);
        room.Items.Add(new SevenMapItem(SevenMapKind.Tunnel, OutskirtsLowPipeId, "維修水管",
            new Vector2((pipeLeft + pipeRight) * .5f, OutskirtsY(2370)),
            new Vector2(pipeRight - pipeLeft, TunnelHeight)));
        float pipeEnd = OutskirtsX(OutskirtsPipeEndPixel);
        room.Items.Add(new SevenMapItem(SevenMapKind.Tunnel, "rear-ceiling", "維修水管後段",
            new Vector2((pipeRight + pipeEnd) * .5f, OutskirtsY(2260)),
            new Vector2(pipeEnd - pipeRight, TunnelHeight)));
        Coins(room, new Vector2(-32, 10.05f), new Vector2(-26, OutskirtsY(2853) + .8f),
            new Vector2(OutskirtsX(6200), OutskirtsY(1485) + 1f),
            new Vector2(OutskirtsX(15400), OutskirtsY(2623) + .7f));
        return room;
    }

    static void OutskirtsFloor(SevenMapStage room, string id, float left, float right, float top) =>
        Floor(room, id, OutskirtsX(left), OutskirtsX(right), OutskirtsY(top), true);

    static void OutskirtsBlock(SevenMapStage room, string id, string label, float left, float right, float top, float bottom) =>
        room.Items.Add(new SevenMapItem(SevenMapKind.Obstacle, id, label,
            new Vector2(OutskirtsX((left + right) * .5f), OutskirtsY(bottom)),
            new Vector2((right - left) * OutskirtsUnitsPerPixel, (bottom - top) * OutskirtsUnitsPerPixel)));

    public const string RammerId = "door-rammer";
    public const float RamDoorX = 28.8f, RamBaitX = 23f;

    public const float StagePixelsPerUnit = 48f, StageCanvasWidth = 2172f;
    // Match the clear opening of the adjoining gate (133 px), excluding its tall upper housing.
    public const float RamDoorSourceHeight = 251f;
    public const float RamDoorHeight = (133f / StagePixelsPerUnit) * (RamDoorSourceHeight / 230f);
    public const float OfficePropPixelsPerUnit = 160f;
    const float OfficePixelsPerUnit = 64f;
    public const float StageThreeRaisedFloor = 43f / StagePixelsPerUnit;
    public const float LiftCanvasCenter = 1698.5f, LiftUpperDeckLeft = 1820f;
    public static float StageArtPixelsPerUnit(int stage) => stage == 5 ? OfficePixelsPerUnit : StagePixelsPerUnit;
    public static float StageArtX(int stage, float pixel, float liftX = 0) => stage switch
    {
        2 => DoorX + (pixel - 476f) / StagePixelsPerUnit,
        4 => RamDoorX + (pixel - 2026.5f) / StagePixelsPerUnit,
        5 => -3f + pixel / OfficePixelsPerUnit,
        6 => liftX + (pixel - LiftCanvasCenter) / StagePixelsPerUnit,
        7 => 118.5f + (pixel - 70.5f) / StagePixelsPerUnit,
        _ => -3f + pixel / StagePixelsPerUnit
    };

    public static float StageGroundPixel(int stage) => stage switch
    {
        3 => 638, 4 => 605, 5 => 592, 6 => 603, 7 => 617, _ => 620
    };

    static void SpikeStep(SevenMapStage room, string id, float pixel)
    {
        float x = StageArtX(3, pixel);
        const float width = 138f / StagePixelsPerUnit, step = 32f / StagePixelsPerUnit;
        room.Items.Add(new SevenMapItem(SevenMapKind.Obstacle, id + "-step", "跳躍踏台",
            new Vector2(x, 0), new Vector2(width, step)));
        room.Items.Add(new SevenMapItem(SevenMapKind.Spikes, id + "-spikes", "伸縮地刺",
            new Vector2(x, step), new Vector2(width, 27f / StagePixelsPerUnit)));
    }

    static SevenMapStage CreateUnderground(WhiteboxLift lift)
    {
        float X(float pixel) => StageArtX(6, pixel, lift.transform.position.x);
        float bottom = lift.bottom;
        const float platformHeight = 122f / StagePixelsPerUnit;
        var room = new SevenMapStage(X(144), bottom, X(StageCanvasWidth), X(2072), lift.top)
        {
            LiftWall = new Rect(X(LiftUpperDeckLeft), bottom, .6f, lift.top - bottom)
        };
        room.Items.Add(new SevenMapItem(SevenMapKind.Lift, AuthoredLiftId, "原有升降台",
            new Vector2(lift.transform.position.x, bottom),
            new Vector2(175f / StagePixelsPerUnit, lift.top - bottom)));
        room.Items.Add(new SevenMapItem(SevenMapKind.Checkpoint, AuthoredSaveId, "Boss 門前存檔點",
            new Vector2(X(1942), lift.top), CheckpointSize));

        var upperDeck = lift.transform.parent.Find("Lift upper exit").GetComponent<WhiteboxPlatform>();
        Floor(room, "scene/Lift upper exit", X(LiftUpperDeckLeft), X(StageCanvasWidth), lift.top, false, upperDeck);
        Floor(room, "supply-corridor", X(0), X(StageCanvasWidth), bottom, true);
        Floor(room, "ambush-ledge", X(734), X(1230), bottom + platformHeight);
        room.Items.Add(new SevenMapItem(SevenMapKind.Stairs, "ambush-stairs", "高台樓梯",
            new Vector2(X(674.5f), bottom), new Vector2(155 / StagePixelsPerUnit, platformHeight)));
        Cover(room, "ambush-cover", X(484), bottom, 117 / StagePixelsPerUnit, 102 / StagePixelsPerUnit);
        Enemy(room, "entrance-melee", X(410), bottom, 3.25f);
        Enemy(room, "ledge-ranged", X(970), bottom + platformHeight, 1.8f, true);
        Enemy(room, "shaft-melee", X(1420), bottom, 3.25f);
        room.Items.Add(new SevenMapItem(SevenMapKind.Gel, "underground-supply", "高台下補給",
            new Vector2(X(842.5f), bottom + .65f), Vector2.one * .52f));
        Coin(room, 1, lift.transform.position.x, bottom + 1.1f, true);
        Coin(room, 2, X(1890), lift.top + .85f, true);
        return room;
    }

    public static bool IncludeLiftPlatform(WhiteboxPlatform platform, WhiteboxLift lift) =>
        !platform.shortcutOnly && (platform.transform == lift.transform || platform.name == "Lift upper exit");

    public const string EntryId = "entry", ExitId = "exit", DoorId = "underground-door", AuthoredLiftId = "authored-lift";
    public const string AuthoredSaveId = "boss-save";
    const float CheckpointScale = 2.25f;
    public const float CheckpointHeight = 1.45f * CheckpointScale;
    static readonly Vector2 CheckpointSize = new Vector2(.85f * CheckpointScale, CheckpointHeight);

    public static SevenMapItem EntryItem(int stage, SevenMapStage room) =>
        Portal(EntryId, "入口傳送門", new Vector2(stage == 2 ? StageArtX(2, 70.5f) : room.Spawn.x - 1.65f, room.Spawn.y));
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
            SevenMapPrefab.Spikes => (SevenMapKind.Spikes, "伸縮地刺", new Vector2(SpikeWidth(3), .65f)),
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
