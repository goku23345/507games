using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class NeonUiLayout : ScriptableObject
{
    public const int CanvasWidth = 1280, CanvasHeight = 720;
    public const string MainPortraitId = "screen.Main.character";
    public const string ResourcePath = "NeonUI/Layout";

    [Serializable]
    sealed class Placement
    {
        public string id;
        public Vector2 offset;
        public Vector2 scale = Vector2.one;
    }

    [SerializeField] List<Placement> placements = new List<Placement>();

    public Rect Resolve(string id, Rect original)
    {
        var placement = Find(id);
        return placement == null ? original : new Rect(original.position + placement.offset,
            Vector2.Scale(original.size, placement.scale));
    }

    public void SetBounds(string id, Rect original, Rect adjusted)
    {
        if (string.IsNullOrEmpty(id) || original.width <= 0 || original.height <= 0)
            return;
        var existing = Find(id);
        Vector2 offset = adjusted.position - original.position;
        var scale = new Vector2(Mathf.Max(1, adjusted.width) / original.width,
            Mathf.Max(1, adjusted.height) / original.height);
        if (offset.sqrMagnitude < .000001f && (scale - Vector2.one).sqrMagnitude < .000001f)
        {
            if (existing != null) placements.Remove(existing);
            return;
        }
        if (existing == null)
        {
            existing = new Placement { id = id };
            placements.Add(existing);
        }
        existing.offset = offset;
        existing.scale = scale;
    }

    public bool HasPlacement(string id) => Find(id) != null;

    Placement Find(string id)
    {
        foreach (Placement placement in placements)
            if (placement.id == id) return placement;
        return null;
    }

    public static Matrix4x4 Transform(Rect reference, Rect destination)
    {
        var scale = new Vector3(destination.width / reference.width, destination.height / reference.height, 1);
        var source = new Vector3(reference.x, reference.y);
        return Matrix4x4.TRS(new Vector3(destination.x, destination.y) - Vector3.Scale(source, scale),
            Quaternion.identity, scale);
    }
}

public enum NeonUiPage
{
    Hud, Main, Pause, Settings, Controls, Inventory, Item, Evidence, Read, Save, Load, Confirm, Results, Death, Transition, Title
}

public readonly struct NeonUiBox
{
    public readonly string id, label, parentId;
    public readonly Rect original, adjusted, canvas;
    public readonly Vector2 parentScale;

    public NeonUiBox(string id, string label, string parentId, Rect original, Rect adjusted, Matrix4x4 parent)
    {
        this.id = id;
        this.label = label;
        this.parentId = parentId;
        this.original = original;
        this.adjusted = adjusted;
        var topLeft = parent.MultiplyPoint3x4(adjusted.min);
        var bottomRight = parent.MultiplyPoint3x4(adjusted.max);
        canvas = new Rect(topLeft, bottomRight - topLeft);
        parentScale = new Vector2(parent.m00, parent.m11);
    }
}
