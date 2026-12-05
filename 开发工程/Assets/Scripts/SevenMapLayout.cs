using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class SevenMapLayout : ScriptableObject
{
    public const string ResourcePath = "SevenMapLayout";
    public const string PreviewStageKey = "SevenMapLayout.PreviewStage";

    [Serializable]
    public struct Placement
    {
        public int stage;
        public string id;
        public Vector2 position, size;
        public bool removed;

        public Placement(int stage, string id, Vector2 position, Vector2 size)
        {
            this.stage = stage;
            this.id = id;
            this.position = position;
            this.size = size;
            removed = false;
        }
    }

    [Serializable]
    public struct Addition
    {
        public int stage;
        public string id;
        public SevenMapPrefab type;
        public SevenEnemyAppearance appearance;
        public Vector2 position, size;
    }

    [Serializable]
    public struct Instance
    {
        public int stage;
        public string id;
        public int health, damage, coinHeal, gelCount;
        public float patrol, keyReach;
        public bool ranged;
        public Color tint;
    }

    [SerializeField] List<Instance> instances = new List<Instance>();
    public bool TryInstance(int stage, string id, out Instance result)
    {
        if (instances != null)
            foreach (var instance in instances)
                if (instance.stage == stage && instance.id == id)
                {
                    result = instance;
                    return true;
                }
        result = default;
        return false;
    }

    [SerializeField] List<Placement> placements = new List<Placement>();
    [SerializeField] List<Addition> additions = new List<Addition>();
    public IReadOnlyList<Placement> Placements => placements;
    public IReadOnlyList<Addition> Additions => additions ?? (IReadOnlyList<Addition>)Array.Empty<Addition>();

    public void SavePlacements(IEnumerable<Placement> values) => placements = new List<Placement>(values);
    public void SaveAdditions(IEnumerable<Addition> values) => additions = new List<Addition>(values);

    public static bool IsRemoved(IReadOnlyList<Placement> values, int stage, string id)
    {
        if (values == null) return false;
        foreach (var value in values)
            if (value.stage == stage && value.id == id)
                return value.removed;
        return false;
    }

    public static Placement Resolve(IReadOnlyList<Placement> values, int stage, SevenMapItem basis)
    {
        if (values != null)
            foreach (var value in values)
                if (value.stage == stage && value.id == basis.Id && Valid(value.position) && Valid(value.size))
                {
                    Vector2 size = basis.Size;
                    if (basis.Kind == SevenMapKind.Floor) size.x = Mathf.Max(.1f, value.size.x);
                    if (SevenMapCatalog.ResizableWidthAndHeight(basis.Kind))
                        size = Vector2.Max(Vector2.one * .1f, value.size);
                    return new Placement(stage, basis.Id, value.position, size);
                }
        return new Placement(stage, basis.Id, basis.Position, basis.Size);
    }

    static bool Valid(Vector2 value) => float.IsFinite(value.x) && float.IsFinite(value.y);
}
