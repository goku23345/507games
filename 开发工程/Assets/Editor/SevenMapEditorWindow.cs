using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class SevenMapEditorWindow : EditorWindow
{
    const string AssetPath = "Assets/Resources/SevenMapLayout.asset";
    const float SidebarWidth = 248, Margin = 10, SnapStep = .25f;
    static readonly Color Selection = new Color(.58f, .93f, 1);
    static readonly Color[] ObjectColors =
    {
        new Color(.33f, .55f, .68f), new Color(.23f, .74f, .66f),
        new Color(.96f, .41f, .43f), new Color(1, .77f, .24f),
        new Color(.72f, .47f, .27f), new Color(1, .38f, .30f),
        new Color(.22f, .94f, .58f), new Color(.46f, .88f, 1),
        new Color(.80f, .53f, .37f), new Color(.58f, .67f, .76f),
        new Color(.31f, .84f, .89f), new Color(.50f, .75f, .62f), new Color(1f, .86f, .39f),
        new Color(1f, .71f, .32f)
    };
    static readonly string[] PaletteLabels =
    {
        "地板", "掩體", "障礙方塊", "地刺", "近戰敵人", "遠程敵人", "金幣", "恢復凝膠",
        "直牆", "低頂", "升降台", "樓梯 ↗", "樓梯 ↖", "存檔點"
    };
    static readonly string[] StageNames = Enumerable.Range(1, SevenMapCatalog.StageCount)
        .Select(stage => $"{stage:00}  {KnightLevel.SevenMapStageName(stage)}").ToArray();

    [SerializeField] int stage = 1;
    [SerializeField] bool snap = true, loadedDraft;
    [SerializeField] string selection;
    [SerializeField] List<SevenMapLayout.Placement> draft = new List<SevenMapLayout.Placement>();
    [SerializeField] List<SevenMapLayout.Addition> draftAdditions = new List<SevenMapLayout.Addition>();

    readonly List<SevenMapItem> items = new List<SevenMapItem>();
    readonly List<SevenMapItem> removedItems = new List<SevenMapItem>();
    int placementTool = -1;
    SevenMapLayout asset;
    SevenMapStage room;
    string loadError;
    Vector2 viewCenter, fitSize, listScroll, dragPointer;
    Vector2 dragPosition;
    float zoom;
    bool draggingObject, dragRecorded;

    [MenuItem("白模工作台/地圖編輯器")]
    public static void Open()
    {
        var window = GetWindow<SevenMapEditorWindow>("地圖編輯器");
        window.minSize = new Vector2(730, 500);
        window.Show();
    }

    void OnEnable()
    {
        asset = AssetDatabase.LoadAssetAtPath<SevenMapLayout>(AssetPath);
        if (!loadedDraft)
        {
            ReadSavedLayout();
            loadedDraft = true;
        }
        if (!EditorApplication.isPlayingOrWillChangePlaymode) LoadStage();
        saveChangesMessage = "地圖有未儲存的修改。要儲存嗎？";
        RefreshDraftState();
        Undo.undoRedoPerformed += RefreshDraftState;
        EditorApplication.playModeStateChanged += PlayModeChanged;
    }

    void OnDisable()
    {
        Undo.undoRedoPerformed -= RefreshDraftState;
        EditorApplication.playModeStateChanged -= PlayModeChanged;
    }

    void PlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.EraseInt(SevenMapLayout.PreviewStageKey);
            LoadStage();
        }
        Repaint();
    }

    void LoadStage()
    {
        room = null;
        loadError = "";
        if (stage < SevenMapCatalog.StageCount) room = SevenMapCatalog.Create(stage);
        else
        {
            Scene scene = default;
            try
            {
                scene = EditorSceneManager.OpenPreviewScene(SevenMapCatalog.LowerScenePath);
                var lift = scene.GetRootGameObjects()
                    .Select(root => root.GetComponentInChildren<WhiteboxLift>(true)).FirstOrDefault(item => item != null);
                room = SevenMapCatalog.Create(stage, lift);
                if (room == null) loadError = "地下場景缺少升降台，無法載入第六關。";
            }
            catch (Exception error)
            {
                loadError = "無法載入地下場景。 " + error.Message;
            }
            finally
            {
                if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            }
        }
        RebuildItems();
        if (room != null) FrameRoom();
    }

    bool HasChanges => asset == null ? draft.Count != 0 || draftAdditions.Count != 0 :
        !draft.SequenceEqual(asset.Placements) || !draftAdditions.SequenceEqual(asset.Additions);

    void RefreshDraftState()
    {
        RebuildItems();
        hasUnsavedChanges = HasChanges;
        Repaint();
    }

    void RebuildItems()
    {
        items.Clear();
        removedItems.Clear();
        if (room == null) return;
        foreach (var item in room.Items)
        {
            var list = SevenMapCatalog.CanDelete(item.Kind) && SevenMapLayout.IsRemoved(draft, stage, item.Id)
                ? removedItems : items;
            list.Add(item);
        }
        foreach (var entry in draftAdditions)
            if (entry.stage == stage && SevenMapCatalog.ValidAddition(entry))
                items.Add(SevenMapCatalog.CreateAddition(entry));
        items.Add(SevenMapCatalog.EntryItem(stage, room));
        if (room.HasExit) items.Add(SevenMapCatalog.ExitItem(room));
        if (room.Door is Vector2 door) items.Add(SevenMapCatalog.DoorItem(door));
    }

    void ReadSavedLayout()
    {
        draft = asset == null ? new List<SevenMapLayout.Placement>() : new List<SevenMapLayout.Placement>(asset.Placements);
        draftAdditions = asset == null ? new List<SevenMapLayout.Addition>() : new List<SevenMapLayout.Addition>(asset.Additions);
    }

    public override void SaveChanges()
    {
        SaveLayout();
        base.SaveChanges();
    }

    public override void DiscardChanges()
    {
        ReadSavedLayout();
        RefreshDraftState();
        base.DiscardChanges();
    }

    void OnGUI()
    {
        bool playing = EditorApplication.isPlayingOrWillChangePlaymode;
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        using (new EditorGUI.DisabledScope(playing))
        {
            int next = EditorGUILayout.Popup(stage - 1, StageNames, EditorStyles.toolbarPopup, GUILayout.Width(182)) + 1;
            if (next != stage)
            {
                stage = next;
                selection = null;
                placementTool = -1;
                listScroll = Vector2.zero;
                LoadStage();
            }
            snap = GUILayout.Toggle(snap, "0.25 m 格線", EditorStyles.toolbarButton, GUILayout.Width(85));
            if (GUILayout.Button("重設視圖", EditorStyles.toolbarButton, GUILayout.Width(76)) && room != null) FrameRoom();
            GUILayout.FlexibleSpace();
            GUILayout.Label(HasChanges ? "有未儲存的修改" : "已儲存", EditorStyles.miniLabel);
            using (new EditorGUI.DisabledScope(room == null || EditorApplication.isCompiling))
            {
                if (GUILayout.Button("儲存", EditorStyles.toolbarButton, GUILayout.Width(58))) SaveLayout();
                if (GUILayout.Button("儲存並試跑本關", EditorStyles.toolbarButton, GUILayout.Width(128))) PlayStage();
            }
        }

        if (playing)
        {
            EditorGUILayout.HelpBox("正在試跑。停止 Play 後可繼續編輯地圖。", MessageType.Info);
            return;
        }
        if (room == null)
        {
            EditorGUILayout.HelpBox(loadError, MessageType.Error);
            return;
        }
        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.S &&
            (Event.current.command || Event.current.control))
        {
            SaveLayout();
            Event.current.Use();
        }
        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape && placementTool >= 0)
        {
            placementTool = -1;
            Event.current.Use();
        }

        const float top = 32;
        var viewport = new Rect(Margin, top, position.width - SidebarWidth - Margin * 3, position.height - top - Margin);
        DrawCanvas(viewport);
        DrawSidebar(new Rect(viewport.xMax + Margin, top, SidebarWidth, viewport.height));
    }

    void DrawSidebar(Rect rect)
    {
        GUILayout.BeginArea(rect);
        GUILayout.Label("新增物件", EditorStyles.boldLabel);
        int nextTool = GUILayout.SelectionGrid(placementTool, PaletteLabels, 2, EditorStyles.miniButton);
        if (nextTool != placementTool)
        {
            placementTool = nextTool;
            Repaint();
        }
        if (placementTool >= 0)
            GUILayout.Label("在地圖上點一下放置 · Esc 取消", EditorStyles.miniLabel);
        else
            GUILayout.Label("選一個物件，再點地圖放置", EditorStyles.miniLabel);
        EditorGUILayout.Space(6);
        GUILayout.Label("關卡物件", EditorStyles.boldLabel);
        using (var scroll = new EditorGUILayout.ScrollViewScope(listScroll, GUILayout.Height(Mathf.Min(245, rect.height * .28f))))
        {
            listScroll = scroll.scrollPosition;
            for (int i = 0; i < items.Count; i++)
            {
                SevenMapItem item = items[i];
                using (new EditorGUILayout.HorizontalScope())
                {
                    Rect dot = GUILayoutUtility.GetRect(9, 14, GUILayout.Width(9));
                    if (Event.current.type == EventType.Repaint)
                        EditorGUI.DrawRect(new Rect(dot.x, dot.y + 4, 8, 8), ItemColor(item));
                    if (GUILayout.Toggle(item.Id == selection, ItemName(i), "Button") && selection != item.Id)
                    {
                        selection = item.Id;
                        placementTool = -1;
                    }
                }
            }
        }
        if (removedItems.Count > 0 && GUILayout.Button($"復原已刪除的物件（{removedItems.Count}）"))
        {
            var menu = new GenericMenu();
            foreach (var removed in removedItems)
                menu.AddItem(new GUIContent(removed.Label.Replace('/', '／') + $" ({removed.Id.Replace('/', '／')})"),
                    false, () => RestoreItem(removed));
            menu.ShowAsContext();
        }
        int selected = items.FindIndex(item => item.Id == selection);
        if (selected >= 0)
        {
            SevenMapItem item = items[selected];
            var current = Resolve(item);
            EditorGUILayout.Space(7);
            GUILayout.Label(ItemName(selected), EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            string positionLabel = item.Kind == SevenMapKind.Tunnel ? "底面位置（米）" : "位置（米）";
            Vector2 point = EditorGUILayout.Vector2Field(positionLabel, current.position);
            Vector2 size = current.size;
            if (item.Kind == SevenMapKind.Floor) size.x = EditorGUILayout.FloatField("長度（米）", size.x);
            if (SevenMapCatalog.ResizableWidthAndHeight(item.Kind))
                size = EditorGUILayout.Vector2Field(item.Kind == SevenMapKind.Lift ? "寬 × 行程（米）" : "寬 × 高（米）", size);
            if (EditorGUI.EndChangeCheck() && IsFinite(point) && IsFinite(size))
            {
                Undo.RegisterCompleteObjectUndo(this, "調整地圖物件");
                Edit(item, point, size);
            }
            int added = draftAdditions.FindIndex(entry => entry.stage == stage && entry.id == item.Id);
            if (added >= 0 && item.Kind == SevenMapKind.Enemy)
            {
                var entry = draftAdditions[added];
                int appearance = EditorGUILayout.Popup("出場時機", (int)entry.appearance, new[] { "首次到訪", "取得 ID 卡後回程" });
                if (appearance != (int)entry.appearance)
                {
                    Undo.RegisterCompleteObjectUndo(this, "調整敵人出場時機");
                    entry.appearance = (SevenEnemyAppearance)appearance;
                    draftAdditions[added] = entry;
                }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (added < 0 && GUILayout.Button("還原位置"))
                {
                    Undo.RegisterCompleteObjectUndo(this, "還原地圖物件");
                    Edit(item, item.Position, item.Size);
                }
                if (SevenMapCatalog.CanDelete(item.Kind) && GUILayout.Button("刪除所選物件"))
                    DeleteItem(item);
            }
        }
        GUILayout.FlexibleSpace();
        EditorGUILayout.HelpBox("拖動物件調位置。滾輪縮放，中鍵或 Alt＋拖動平移。地板 Y 代表落腳面，敵人 Y 代表腳底。", MessageType.None);
        GUILayout.EndArea();
    }

    string ItemName(int index) => $"{index + 1:00}  {items[index].Label}";

    static bool IsFinite(Vector2 v) => float.IsFinite(v.x) && float.IsFinite(v.y);

    SevenMapLayout.Placement Resolve(SevenMapItem item) => SevenMapLayout.Resolve(draft, stage, item);

    void DeleteItem(SevenMapItem item)
    {
        if (!SevenMapCatalog.CanDelete(item.Kind)) return;
        Undo.RegisterCompleteObjectUndo(this, "刪除地圖物件");
        int added = draftAdditions.FindIndex(entry => entry.stage == stage && entry.id == item.Id);
        if (added >= 0) draftAdditions.RemoveAt(added);
        else
        {
            var placement = Resolve(item);
            placement.removed = true;
            int index = draft.FindIndex(entry => entry.stage == stage && entry.id == item.Id);
            if (index >= 0) draft[index] = placement;
            else draft.Add(placement);
        }
        selection = null;
        RefreshDraftState();
    }

    void RestoreItem(SevenMapItem item)
    {
        Undo.RegisterCompleteObjectUndo(this, "復原已刪除的地圖物件");
        var placement = Resolve(item);
        selection = item.Id;
        Edit(item, placement.position, placement.size);
    }

    void Edit(SevenMapItem item, Vector2 point, Vector2 size)
    {
        size = Vector2.Max(Vector2.one * .1f, size);
        int addition = draftAdditions.FindIndex(entry => entry.stage == stage && entry.id == item.Id);
        if (addition >= 0)
        {
            var entry = draftAdditions[addition];
            entry.position = point;
            entry.size = size;
            draftAdditions[addition] = entry;
            RefreshDraftState();
            return;
        }
        int index = draft.FindIndex(entry => entry.stage == stage && entry.id == item.Id);
        if (point == item.Position && size == item.Size)
        {
            if (index >= 0) draft.RemoveAt(index);
        }
        else
        {
            var entry = new SevenMapLayout.Placement(stage, item.Id, point, size);
            if (index >= 0) draft[index] = entry;
            else draft.Add(entry);
        }
        RefreshDraftState();
    }

    void FrameRoom()
    {
        Vector2 min = room.Spawn + new Vector2(-3.5f, -1.1f);
        Vector2 max = new Vector2(room.RightLimit + 1, room.Spawn.y + 5);
        foreach (SevenMapItem item in items)
        {
            Rect bounds = WorldBox(item, Resolve(item));
            min = Vector2.Min(min, bounds.min);
            max = Vector2.Max(max, bounds.max);
        }
        viewCenter = (min + max) * .5f;
        fitSize = max - min + new Vector2(2, 1.5f);
        zoom = 1;
        Repaint();
    }

    void DrawCanvas(Rect viewport)
    {
        using var group = new GUI.GroupScope(viewport);
        Rect canvas = new Rect(0, 0, viewport.width, viewport.height);
        float fit = Mathf.Min(canvas.width / fitSize.x, canvas.height / fitSize.y);
        float scale = fit * zoom;
        if (Event.current.type == EventType.Repaint)
        {
            EditorGUI.DrawRect(canvas, new Color(.066f, .087f, .119f));
            DrawGrid(canvas, scale);
            DrawGuides(canvas, scale);
            foreach (SevenMapItem item in items) DrawItem(canvas, scale, item);
        }
        HandleCanvas(canvas, scale, fit);
    }

    Vector2 CanvasPoint(Vector2 point, Rect canvas, float scale) =>
        canvas.center + new Vector2(point.x - viewCenter.x, viewCenter.y - point.y) * scale;

    Vector2 WorldPoint(Vector2 point, Rect canvas, float scale)
    {
        Vector2 delta = (point - canvas.center) / scale;
        return viewCenter + new Vector2(delta.x, -delta.y);
    }

    Rect CanvasBox(Rect world, Rect canvas, float scale) =>
        new Rect(CanvasPoint(new Vector2(world.xMin, world.yMax), canvas, scale), world.size * scale);

    static Rect WorldBox(SevenMapItem item, SevenMapLayout.Placement placement)
    {
        Vector2 size = placement.size;
        float bottom = item.Kind == SevenMapKind.Floor ? -size.y :
            item.Kind is SevenMapKind.Coin or SevenMapKind.Gel or SevenMapKind.Key ? -size.y * .5f : 0;
        return new Rect(placement.position + new Vector2(-size.x * .5f, bottom), size);
    }

    void DrawGrid(Rect canvas, float scale)
    {
        Vector2 bottomLeft = WorldPoint(new Vector2(0, canvas.height), canvas, scale);
        Vector2 topRight = WorldPoint(new Vector2(canvas.width, 0), canvas, scale);
        float step = scale >= 26 ? 1 : scale >= 12 ? 2 : scale >= 5 ? 5 : 10;
        Color tint = new Color(.19f, .26f, .34f, .58f);
        for (float x = Mathf.Ceil(bottomLeft.x / step) * step; x < topRight.x; x += step)
        {
            float px = CanvasPoint(new Vector2(x, 0), canvas, scale).x;
            EditorGUI.DrawRect(new Rect(px, 0, 1, canvas.height), tint);
            if (Mathf.Abs(x % (step * 2)) < .001f)
                GUI.Label(new Rect(px + 3, canvas.height - 20, 55, 18), $"{x:0} m", EditorStyles.miniLabel);
        }
        for (float y = Mathf.Ceil(bottomLeft.y / step) * step; y < topRight.y; y += step)
        {
            float py = CanvasPoint(new Vector2(0, y), canvas, scale).y;
            EditorGUI.DrawRect(new Rect(0, py, canvas.width, 1), tint);
        }
    }

    void DrawGuides(Rect canvas, float scale)
    {
        if (room.LiftWall is Rect wall && !SevenMapLayout.IsRemoved(draft, stage, SevenMapCatalog.AuthoredLiftId))
            EditorGUI.DrawRect(CanvasBox(wall, canvas, scale), new Color(.70f, .35f, .25f, .37f));
        var entry = SevenMapCatalog.EntryItem(stage, room);
        GuidePoint(room.Spawn + Resolve(entry).position - entry.Position, "進場位置", canvas, scale, Color.white);
    }

    void GuidePoint(Vector2 world, string label, Rect canvas, float scale, Color tint)
    {
        Vector2 point = CanvasPoint(world, canvas, scale);
        EditorGUI.DrawRect(new Rect(point.x - 2, point.y - 19, 4, 19), tint);
        GUI.Label(new Rect(point.x + 5, point.y - 23, 85, 18), label, EditorStyles.miniLabel);
    }

    static Color ItemColor(SevenMapItem item) =>
        item.Kind == SevenMapKind.Enemy && item.Variant ? new Color(.72f, .55f, .95f) : ObjectColors[(int)item.Kind];

    void DrawItem(Rect canvas, float scale, SevenMapItem item)
    {
        var placement = Resolve(item);
        Rect world = WorldBox(item, placement);
        Rect box = CanvasBox(world, canvas, scale);
        Color tint = ItemColor(item);
        bool selected = item.Id == selection;
        if (item.Kind is SevenMapKind.Coin or SevenMapKind.Gel)
        {
            var sprite = item.Kind == SevenMapKind.Coin ? PickupArt.Coin(0) : PickupArt.Potion(0);
            Vector2 size = sprite.rect.size * (scale / sprite.pixelsPerUnit);
            Vector2 center = box.center;
            if (item.Kind == SevenMapKind.Gel)
            {
                center.y -= PickupArt.PotionDisplayLift * scale;
                Sprite halo = PickupArt.PotionHalo;
                Vector2 haloSize = halo.rect.size * (scale / halo.pixelsPerUnit);
                PickupArt.DrawIcon(new Rect(center - haloSize * .5f, haloSize), halo);
            }
            PickupArt.DrawIcon(new Rect(center - size * .5f, size), sprite);
        }
        else if (item.Kind == SevenMapKind.Stairs)
        {
            int count = SevenMapCatalog.StairCount(world.height);
            for (int i = 0; i < count; i++)
            {
                Rect tread = CanvasBox(SevenMapCatalog.StairTread(world, item.Variant, i, count), canvas, scale);
                EditorGUI.DrawRect(tread, new Color(tint.r, tint.g, tint.b, .36f));
                EditorGUI.DrawRect(new Rect(tread.x, tread.y, tread.width, 1), tint);
            }
        }
        else if (item.Kind == SevenMapKind.Lift)
        {
            EditorGUI.DrawRect(box, new Color(tint.r, tint.g, tint.b, .12f));
            Outline(box, tint);
            EditorGUI.DrawRect(new Rect(box.x, box.yMax - 3, box.width, 3), tint);
            EditorGUI.DrawRect(new Rect(box.center.x, box.y + 3, 1, Mathf.Max(0, box.height - 6)), tint);
        }
        else
        {
            EditorGUI.DrawRect(box, new Color(tint.r, tint.g, tint.b, .36f));
            Outline(box, tint);
        }
        if (selected) Outline(HitBox(box), Selection);
        if (selected || item.Kind is SevenMapKind.Enemy or SevenMapKind.Portal or SevenMapKind.Lift or
            SevenMapKind.Tunnel or SevenMapKind.Checkpoint or SevenMapKind.Key)
            GUI.Label(new Rect(box.x - 4, box.y - 18, 174, 18), item.Label, EditorStyles.whiteMiniLabel);
    }

    static void Outline(Rect box, Color tint)
    {
        EditorGUI.DrawRect(new Rect(box.x, box.y, box.width, 1), tint);
        EditorGUI.DrawRect(new Rect(box.x, box.yMax - 1, box.width, 1), tint);
        EditorGUI.DrawRect(new Rect(box.x, box.y, 1, box.height), tint);
        EditorGUI.DrawRect(new Rect(box.xMax - 1, box.y, 1, box.height), tint);
    }

    static Rect HitBox(Rect box)
    {
        Vector2 size = Vector2.Max(box.size + Vector2.one * 4, Vector2.one * 16);
        return new Rect(box.center - size * .5f, size);
    }

    void HandleCanvas(Rect canvas, float scale, float fit)
    {
        Event e = Event.current;
        int control = GUIUtility.GetControlID(FocusType.Passive);
        switch (e.GetTypeForControl(control))
        {
            case EventType.ScrollWheel when canvas.Contains(e.mousePosition):
                Vector2 anchor = WorldPoint(e.mousePosition, canvas, scale);
                zoom = Mathf.Clamp(zoom * Mathf.Pow(1.13f, -e.delta.y), .45f, 5);
                viewCenter += anchor - WorldPoint(e.mousePosition, canvas, fit * zoom);
                break;
            case EventType.MouseDown when canvas.Contains(e.mousePosition) && (e.button == 0 || e.button == 2):
                GUI.FocusControl(null);
                if (placementTool >= 0 && e.button == 0 && !e.alt)
                {
                    AddItem((SevenMapPrefab)placementTool, WorldPoint(e.mousePosition, canvas, scale));
                    placementTool = -1;
                    break;
                }
                draggingObject = e.button == 0 && !e.alt;
                dragRecorded = false;
                if (draggingObject)
                {
                    int index = items.FindLastIndex(item =>
                        HitBox(CanvasBox(WorldBox(item, Resolve(item)), canvas, scale)).Contains(e.mousePosition));
                    selection = index < 0 ? null : items[index].Id;
                    if (index >= 0) dragPosition = Resolve(items[index]).position;
                }
                dragPointer = WorldPoint(e.mousePosition, canvas, scale);
                GUIUtility.hotControl = control;
                break;
            case EventType.MouseDrag when GUIUtility.hotControl == control:
                if (!draggingObject)
                {
                    viewCenter += new Vector2(-e.delta.x, e.delta.y) / scale;
                    break;
                }
                int selected = items.FindIndex(item => item.Id == selection);
                if (selected >= 0)
                {
                    SevenMapItem item = items[selected];
                    Vector2 delta = WorldPoint(e.mousePosition, canvas, scale) - dragPointer;
                    if (snap)
                        delta = new Vector2(Mathf.Round(delta.x / SnapStep), Mathf.Round(delta.y / SnapStep)) * SnapStep;
                    Vector2 point = dragPosition + delta;
                    var original = Resolve(item);
                    if (point != original.position)
                    {
                        if (!dragRecorded)
                        {
                            Undo.RegisterCompleteObjectUndo(this, "拖動地圖物件");
                            dragRecorded = true;
                        }
                        Edit(item, point, original.size);
                    }
                }
                break;
            case EventType.MouseUp when GUIUtility.hotControl == control:
                GUIUtility.hotControl = 0;
                break;
            default:
                return;
        }
        e.Use();
        Repaint();
    }

    void AddItem(SevenMapPrefab type, Vector2 point)
    {
        if (snap) point = new Vector2(Mathf.Round(point.x / SnapStep), Mathf.Round(point.y / SnapStep)) * SnapStep;
        Undo.RegisterCompleteObjectUndo(this, "新增地圖物件");
        var entry = new SevenMapLayout.Addition { stage = stage, id = Guid.NewGuid().ToString("N"), type = type, position = point };
        entry.size = SevenMapCatalog.CreateAddition(entry).Size;
        draftAdditions.Add(entry);
        selection = entry.id;
        RefreshDraftState();
    }

    void SaveLayout()
    {
        if (asset == null)
        {
            asset = CreateInstance<SevenMapLayout>();
            AssetDatabase.CreateAsset(asset, AssetPath);
        }
        asset.SavePlacements(draft);
        asset.SaveAdditions(draftAdditions);
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssetIfDirty(asset);
        RefreshDraftState();
    }

    void PlayStage()
    {
        SaveLayout();
        if (SceneManager.GetActiveScene().path != SevenMapCatalog.MainScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(SevenMapCatalog.MainScenePath, OpenSceneMode.Single);
        }
        SessionState.SetInt(SevenMapLayout.PreviewStageKey, stage);
        EditorApplication.EnterPlaymode();
    }
}
