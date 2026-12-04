using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public sealed class NeonUiLayoutWindow : EditorWindow
{
    const string AssetPath = "Assets/Resources/NeonUI/Layout.asset";
    const double TitleRepaintInterval = 1.0 / 60;
    const float ToolbarHeight = 22, SidebarWidth = 250, Margin = 12, HandleSize = 11;
    static readonly string[] PageNames =
    {
        "遊玩 HUD", "主選單", "暫停", "設定", "操作教學", "角色背包", "道具詳情", "證據列表",
        "證據閱讀", "手動存檔", "讀取存檔", "確認視窗", "完成畫面", "死亡重試", "轉場", "啟動標題畫面"
    };
    static readonly string[] HudVariants = { "Boss 與通知", "近戰與彈反", "遠程與閃避", "小怪生命條" };
    static readonly string[] TitleVariants = { "完整畫面", "重播開場動畫" };
    static readonly string[] DeathVariants = { "等待按鍵", "重新開始" };
    static readonly Color SelectionColor = new Color(.3f, .94f, 1, 1);

    [SerializeField] NeonUiPage page = NeonUiPage.Main;
    [SerializeField] int hudVariant, deathVariant, titleVariant;
    double titlePreviewStarted, nextTitleRepaint;
    [SerializeField] string selectedId;
    [SerializeField] bool showBounds = true;

    readonly List<NeonUiBox> boxes = new List<NeonUiBox>();
    NeonUiLayout profile;
    KnightLevel renderer;
    Vector2 listScroll, dragStart;
    NeonUiBox dragBox;
    int dragUndoGroup = -1;
    bool resizing;

    [MenuItem("白模工作台/霓虹 UI 版面編輯器")]
    public static void Open()
    {
        var window = GetWindow<NeonUiLayoutWindow>("霓虹 UI");
        window.minSize = new Vector2(710, 430);
        window.Show();
    }

    void OnEnable()
    {
        profile = AssetDatabase.LoadAssetAtPath<NeonUiLayout>(AssetPath);
        titlePreviewStarted = EditorApplication.timeSinceStartup;
        var host = new GameObject("Neon UI layout preview") { hideFlags = HideFlags.HideAndDontSave };
        host.SetActive(false);
        renderer = host.AddComponent<KnightLevel>();
        Undo.undoRedoPerformed += OnUndoRedo;
    }

    void OnDisable()
    {
        Undo.undoRedoPerformed -= OnUndoRedo;
        SaveLayout();
        if (renderer != null)
        {
            renderer.ReleaseSevenTitlePreview();
            DestroyImmediate(renderer.gameObject);
        }
    }

    void OnInspectorUpdate()
    {
        if (page == NeonUiPage.Death) Repaint();
    }

    void Update()
    {
        if (page is not (NeonUiPage.Title or NeonUiPage.Main or NeonUiPage.Load or NeonUiPage.Settings or NeonUiPage.Confirm))
            return;
        double now = EditorApplication.timeSinceStartup;
        if (now < nextTitleRepaint) return;
        if (now - nextTitleRepaint >= TitleRepaintInterval) nextTitleRepaint = now;
        nextTitleRepaint += TitleRepaintInterval;
        Repaint();
    }

    void OnGUI()
    {
        if (profile == null)
        {
            EditorGUILayout.HelpBox("找不到 NeonUI 的 Layout.asset。", MessageType.Error);
            return;
        }

        DrawToolbar();
        var workspace = new Rect(Margin, ToolbarHeight + Margin, position.width - SidebarWidth - Margin * 3,
            position.height - ToolbarHeight - Margin * 2);
        float scale = Mathf.Min(workspace.width / NeonUiLayout.CanvasWidth, workspace.height / NeonUiLayout.CanvasHeight);
        if (scale <= 0) return;
        var size = new Vector2(NeonUiLayout.CanvasWidth, NeonUiLayout.CanvasHeight) * scale;
        var viewport = new Rect(workspace.center - size / 2, size);
        var sidebar = new Rect(workspace.xMax + Margin, workspace.y, SidebarWidth, workspace.height);

        if (Event.current.type == EventType.Repaint)
        {
            EditorGUI.DrawRect(workspace, new Color(.09f, .10f, .12f));
            DrawPreview(viewport, scale);
        }

        int dragControl = GUIUtility.GetControlID(FocusType.Passive);
        HandlePreviewInput(dragControl, viewport, scale);
        DrawSidebar(sidebar);
    }

    void DrawToolbar()
    {
        var toolbar = new Rect(0, 0, position.width, ToolbarHeight);
        GUI.Box(toolbar, GUIContent.none, EditorStyles.toolbar);
        int next = EditorGUI.Popup(new Rect(5, 2, 156, 18), (int)page, PageNames, EditorStyles.toolbarPopup);
        if (next != (int)page)
        {
            page = (NeonUiPage)next;
            if (page == NeonUiPage.Title) titlePreviewStarted = EditorApplication.timeSinceStartup;
            selectedId = null;
            boxes.Clear();
            listScroll = Vector2.zero;
            Repaint();
        }

        if (page == NeonUiPage.Hud)
            DrawVariantPopup(ref hudVariant, HudVariants);
        else if (page == NeonUiPage.Death)
            DrawVariantPopup(ref deathVariant, DeathVariants);
        else if (page == NeonUiPage.Title && DrawVariantPopup(ref titleVariant, TitleVariants))
            titlePreviewStarted = EditorApplication.timeSinceStartup;

        showBounds = GUI.Toggle(new Rect(position.width - 172, 1, 80, 20), showBounds, "顯示輪廓", EditorStyles.toolbarButton);
        if (GUI.Button(new Rect(position.width - 91, 1, 90, 20), "儲存版面", EditorStyles.toolbarButton))
        {
            GUI.FocusControl(null);
            SaveLayout();
        }
    }

    bool DrawVariantPopup(ref int variant, string[] names)
    {
        int next = EditorGUI.Popup(new Rect(165, 2, 126, 18), variant, names, EditorStyles.toolbarPopup);
        if (next == variant) return false;
        variant = next;
        boxes.Clear();
        Repaint();
        return true;
    }

    void DrawPreview(Rect viewport, float scale)
    {
        boxes.Clear();
        using var clip = new GUI.GroupScope(viewport);
        double clock = EditorApplication.timeSinceStartup;
        float titleTime = page == NeonUiPage.Title && titleVariant == 1
            ? (float)((clock - titlePreviewStarted) % (KnightLevel.SevenTitleIntroDuration + 1.7))
            : (float)clock + KnightLevel.SevenTitleIntroDuration;
        renderer.DrawNeonLayoutPreview(profile, page, page == NeonUiPage.Death ? deathVariant : hudVariant, scale, boxes, titleTime);
        foreach (NeonUiBox box in boxes)
        {
            Rect rect = ToPreview(box.canvas, scale);
            bool selected = box.id == selectedId;
            if (showBounds || selected)
                DrawOutline(rect, selected ? SelectionColor : new Color(.40f, .77f, .85f, .25f), selected ? 2 : 1);
        }
        if (TryGetSelection(out NeonUiBox current))
            EditorGUI.DrawRect(ResizeHandle(ToPreview(current.canvas, scale)), SelectionColor);
    }

    void HandlePreviewInput(int control, Rect viewport, float scale)
    {
        Event e = Event.current;
        Vector2 local = e.mousePosition - viewport.position;
        bool inViewport = viewport.Contains(e.mousePosition);
        bool selected = TryGetSelection(out NeonUiBox current);
        Rect corner = selected ? ResizeHandle(ToPreview(current.canvas, scale)) : default;
        bool onHandle = selected && inViewport && corner.Contains(local);
        if (selected)
        {
            Rect visibleCorner = new Rect(corner.position + viewport.position, corner.size);
            EditorGUIUtility.AddCursorRect(visibleCorner, MouseCursor.ResizeUpLeft);
        }

        if (e.type == EventType.MouseDown && e.button == 0 && inViewport)
        {
            GUI.FocusControl(null);
            if (!onHandle)
            {
                selected = TryHit(local, scale, out current);
                selectedId = selected ? current.id : null;
            }
            if (selected)
            {
                dragStart = e.mousePosition;
                dragBox = current;
                resizing = onHandle;
                GUIUtility.hotControl = control;
            }
            e.Use();
            Repaint();
        }
        else if (GUIUtility.hotControl == control && e.type == EventType.MouseDrag)
        {
            if (dragUndoGroup == -1)
            {
                Undo.IncrementCurrentGroup();
                dragUndoGroup = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName(resizing ? "調整 UI 尺寸" : "移動 UI");
            }

            Vector2 delta = (e.mousePosition - dragStart) / scale;
            delta = new Vector2(Mathf.Round(delta.x / dragBox.parentScale.x), Mathf.Round(delta.y / dragBox.parentScale.y));
            Rect updated = dragBox.adjusted;
            if (resizing && dragBox.id == NeonUiLayout.MainPortraitId)
            {
                Vector2 basis = dragBox.original.size;
                float factor = Vector2.Dot(updated.size + delta, basis) / basis.sqrMagnitude;
                updated.size = basis * Mathf.Max(.01f, factor);
            }
            else if (resizing) updated.size += delta;
            else updated.position += delta;
            UpdateBox(dragBox, updated, resizing ? "調整 UI 尺寸" : "移動 UI");
            e.Use();
        }
        else if (GUIUtility.hotControl == control && e.rawType == EventType.MouseUp)
        {
            GUIUtility.hotControl = 0;
            if (dragUndoGroup != -1)
            {
                Undo.CollapseUndoOperations(dragUndoGroup);
                dragUndoGroup = -1;
                SaveLayout();
            }
            e.Use();
            Repaint();
        }
    }

    void DrawSidebar(Rect area)
    {
        GUI.BeginGroup(area, EditorStyles.helpBox);
        float width = area.width;
        GUI.Label(new Rect(9, 7, width - 18, 20), "介面元件", EditorStyles.boldLabel);
        GUI.Label(new Rect(9, 26, width - 18, 19), "拖曳移動，拖右下角調整尺寸。", EditorStyles.miniLabel);
        const float rowHeight = 23;
        var listArea = new Rect(6, 48, width - 12, Mathf.Max(50, area.height - 162));
        var content = new Rect(0, 0, listArea.width - 17, rowHeight * boxes.Count);
        listScroll = GUI.BeginScrollView(listArea, listScroll, content);
        for (int i = 0; i < boxes.Count; i++)
        {
            NeonUiBox box = boxes[i];
            var row = new Rect(0, i * rowHeight, content.width, rowHeight);
            if (box.id == selectedId && Event.current.type == EventType.Repaint)
                EditorGUI.DrawRect(row, new Color(.19f, .54f, .66f, .36f));

            row.xMin += 4 + 13 * Depth(box);
            string label = profile.HasPlacement(box.id) ? box.label + "  •" : box.label;
            if (GUI.Button(row, label, EditorStyles.label))
            {
                selectedId = box.id;
                GUI.FocusControl(null);
                Repaint();
            }
        }
        GUI.EndScrollView();

        float top = listArea.yMax + 6;
        if (TryGetSelection(out NeonUiBox current))
        {
            GUI.Label(new Rect(9, top, width - 18, 19), current.label, EditorStyles.boldLabel);
            GUI.Label(new Rect(9, top + 18, width - 18, 15), "座標以原版面為基準，子元件跟隨上層。", EditorStyles.miniLabel);
            Rect updated = current.adjusted;
            using (var change = new EditorGUI.ChangeCheckScope())
            {
                updated.x = NumberField(9, top + 37, "X", updated.x);
                updated.y = NumberField(width / 2 + 4, top + 37, "Y", updated.y);
                if (current.id == NeonUiLayout.MainPortraitId)
                {
                    GUI.Label(new Rect(9, top + 59, 95, 18), "等比例大小 (%)");
                    float percent = 100 * current.adjusted.height / current.original.height;
                    float value = EditorGUI.DelayedFloatField(new Rect(110, top + 59, 89, 18), percent);
                    if (value != percent) updated.size = current.original.size * (Mathf.Max(1, value) / 100);
                }
                else
                {
                    updated.width = NumberField(9, top + 59, "寬", updated.width);
                    updated.height = NumberField(width / 2 + 4, top + 59, "高", updated.height);
                }
                if (change.changed)
                {
                    UpdateBox(current, updated, "調整 UI 版面");
                    SaveLayout();
                }
            }
            using (new EditorGUI.DisabledScope(!profile.HasPlacement(current.id)))
            {
                if (GUI.Button(new Rect(9, top + 82, width - 18, 20), "還原所選元件"))
                {
                    UpdateBox(current, current.original, "還原 UI 版面");
                    SaveLayout();
                }
            }
        }
        else GUI.Label(new Rect(9, top, width - 18, 19), "選取一個元件以查看位置及尺寸。", EditorStyles.miniLabel);
        GUI.EndGroup();
    }

    static float NumberField(float x, float y, string label, float value)
    {
        GUI.Label(new Rect(x, y, 17, 18), label);
        return EditorGUI.DelayedFloatField(new Rect(x + 20, y, 89, 18), value);
    }

    void UpdateBox(NeonUiBox box, Rect bounds, string undoName)
    {
        if (!float.IsFinite(bounds.x) || !float.IsFinite(bounds.y) ||
            !float.IsFinite(bounds.width) || !float.IsFinite(bounds.height)) return;
        Undo.RecordObject(profile, undoName);
        profile.SetBounds(box.id, box.original, bounds);
        EditorUtility.SetDirty(profile);
        Repaint();
    }

    void OnUndoRedo()
    {
        SaveLayout();
        Repaint();
    }

    void SaveLayout()
    {
        if (profile != null) AssetDatabase.SaveAssetIfDirty(profile);
    }

    int Depth(NeonUiBox box)
    {
        int depth = 0;
        while (box.parentId != null && TryGetBox(box.parentId, out box)) depth++;
        return depth;
    }

    bool TryGetSelection(out NeonUiBox box) => TryGetBox(selectedId, out box);

    bool TryGetBox(string id, out NeonUiBox box)
    {
        foreach (NeonUiBox candidate in boxes)
        {
            if (candidate.id != id) continue;
            box = candidate;
            return true;
        }
        box = default;
        return false;
    }

    bool TryHit(Vector2 point, float scale, out NeonUiBox box)
    {
        for (int i = boxes.Count - 1; i >= 0; i--)
        {
            if (!ToPreview(boxes[i].canvas, scale).Contains(point)) continue;
            box = boxes[i];
            return true;
        }
        box = default;
        return false;
    }

    static Rect ToPreview(Rect canvas, float scale) => new Rect(canvas.position * scale, canvas.size * scale);
    static Rect ResizeHandle(Rect rect) => new Rect(rect.max - Vector2.one * (HandleSize / 2), Vector2.one * HandleSize);

    static void DrawOutline(Rect rect, Color color, float thickness)
    {
        EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
        EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
        EditorGUI.DrawRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
        EditorGUI.DrawRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
    }
}

[CustomEditor(typeof(NeonUiLayout))]
sealed class NeonUiLayoutInspector : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("在版面編輯器預覽並調整遊戲各頁的元件位置及尺寸。", MessageType.Info);
        if (GUILayout.Button("開啟霓虹 UI 版面編輯器")) NeonUiLayoutWindow.Open();
    }
}
