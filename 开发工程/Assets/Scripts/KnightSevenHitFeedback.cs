using System.Collections.Generic;
using UnityEngine;

public partial class KnightLevel
{
    sealed class SevenEnemyHitEffect
    {
        public SpriteRenderer renderer;
        public bool strong;
        public float age;
    }

    readonly List<SevenEnemyHitEffect> sevenEnemyHitEffects = new(4);
    Sprite[] sevenEnemyHitSprites, sevenStrongHitSprites;
    float[] sevenEnemyHitDurations, sevenStrongHitDurations;

    void LoadSevenEnemyHitEffects()
    {
        LoadPixelFxAtlas("EnemyHitFx/parry-e6303521", 46, out sevenEnemyHitSprites, out sevenEnemyHitDurations);
        LoadPixelFxAtlas("EnemyHitFx/crit-hit-86294eef", 42, out sevenStrongHitSprites, out sevenStrongHitDurations);
    }

    void PlaySevenEnemyHit(Vector2 contact, int direction, bool strong)
    {
        Sprite[] frames = strong ? sevenStrongHitSprites : sevenEnemyHitSprites;
        if (frames.Length == 0) return;
        Sprite first = frames[0];
        // Align the opening spark's center, which sits above the source atlas pivot, to the actual contact point.
        Vector2 sparkCenter = strong ? new Vector2(86, first.rect.height - 80) : new Vector2(100, first.rect.height - 65);
        Vector2 offset = (sparkCenter - first.pivot) / first.pixelsPerUnit;
        var renderer = new GameObject("Enemy hit effect").AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(SevenCurrent.root.transform, false);
        renderer.transform.position = new Vector3(contact.x - offset.x * direction, contact.y - offset.y, -2.4f);
        renderer.sortingLayerID = hero.sortingLayerID;
        renderer.sortingOrder = 24;
        renderer.flipX = direction < 0;
        renderer.sprite = first;
        sevenEnemyHitEffects.Add(new SevenEnemyHitEffect { renderer = renderer, strong = strong });
    }

    void TickSevenEnemyHitEffects(float dt)
    {
        for (int i = sevenEnemyHitEffects.Count - 1; i >= 0; i--)
        {
            var hit = sevenEnemyHitEffects[i];
            hit.age += dt * (hit.strong ? 1.8f : 2f);
            hit.renderer.sprite = hit.strong
                ? PixelFxFrameAt(sevenStrongHitSprites, sevenStrongHitDurations, hit.age)
                : PixelFxFrameAt(sevenEnemyHitSprites, sevenEnemyHitDurations, hit.age);
            if (hit.renderer.sprite != null) continue;
            Destroy(hit.renderer.gameObject);
            sevenEnemyHitEffects.RemoveAt(i);
        }
    }

    void ClearSevenEnemyHitEffects()
    {
        foreach (var hit in sevenEnemyHitEffects)
        {
            hit.renderer.gameObject.SetActive(false);
            Destroy(hit.renderer.gameObject);
        }
        sevenEnemyHitEffects.Clear();
    }

    void ReleaseSevenEnemyHitSprites()
    {
        if (sevenEnemyHitSprites != null)
            foreach (Sprite sprite in sevenEnemyHitSprites) Destroy(sprite);
        if (sevenStrongHitSprites != null)
            foreach (Sprite sprite in sevenStrongHitSprites) Destroy(sprite);
    }
}
