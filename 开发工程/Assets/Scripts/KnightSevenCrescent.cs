using System.Collections.Generic;
using UnityEngine;

public partial class KnightLevel
{
    const float CrescentShakeDuration = .32f;
    float sevenCrescentShakeRemaining;
    const float CrescentPPU = 44f;
    // Contact silhouettes in top-left atlas pixels, at frames 3, 10, 16 and 25.
    static readonly int[] CrescentContactFrames = { 2, 9, 15, 24 };
    static readonly RectInt[] CrescentBlades = {
        new RectInt(8, 37, 95, 61), new RectInt(37, 27, 81, 62),
        new RectInt(45, 29, 98, 68), new RectInt(38, 14, 90, 96)
    };

    Sprite[] sevenCrescentSprites;
    float[] sevenCrescentDurations;
    SpriteRenderer sevenCrescentRenderer;
    readonly HashSet<Foe> sevenCrescentHeld = new HashSet<Foe>();
    bool sevenCrescentQueued;
    float sevenCrescentAge = -1, sevenCrescentFrameAge;
    int sevenCrescentFrame, sevenCrescentContact;

    void StartSevenCrescent()
    {
        CancelSevenSlash();
        face = sevenParryImpactDirection;
        sevenCrescentAge = sevenCrescentFrameAge = 0;
        sevenCrescentFrame = sevenCrescentContact = 0;
        sevenCrescentRenderer = new GameObject("Perfect parry crescent combo").AddComponent<SpriteRenderer>();
        sevenCrescentRenderer.transform.SetParent(SevenCurrent.root.transform, false);
        sevenCrescentRenderer.transform.localScale = new Vector3(2f, 2f, 1f);
        sevenCrescentRenderer.sortingLayerID = hero.sortingLayerID;
        sevenCrescentRenderer.sortingOrder = 23;
        sevenCrescentRenderer.flipX = face < 0;
        sevenCrescentRenderer.sprite = sevenCrescentSprites[0];
    }

    void StopSevenCrescent()
    {
        sevenCrescentHeld.Clear();
        sevenCrescentQueued = false;
        sevenCrescentAge = -1;
        if (sevenCrescentRenderer == null) return;
        sevenCrescentRenderer.gameObject.SetActive(false);
        Destroy(sevenCrescentRenderer.gameObject);
        sevenCrescentRenderer = null;
    }

    void TickSevenCrescent(float dt)
    {
        if (sevenCrescentAge < 0) return;
        Vector3 origin = new Vector3(x + face * 1.18f, y + (sevenLow ? .63f : 1.04f), -2.4f);
        sevenCrescentRenderer.flipX = face < 0;
        sevenCrescentRenderer.transform.position = origin;
        sevenCrescentAge += dt;
        sevenCrescentFrameAge += dt;
        while (sevenCrescentFrameAge >= sevenCrescentDurations[sevenCrescentFrame])
        {
            sevenCrescentFrameAge -= sevenCrescentDurations[sevenCrescentFrame++];
            if (sevenCrescentFrame == sevenCrescentSprites.Length)
            {
                StopSevenCrescent();
                return;
            }
            if (sevenCrescentContact < CrescentContactFrames.Length &&
                sevenCrescentFrame == CrescentContactFrames[sevenCrescentContact])
                HitSevenCrescent(origin, sevenCrescentContact++);
        }
        sevenCrescentRenderer.sprite = sevenCrescentSprites[sevenCrescentFrame];
    }

    void HitSevenCrescent(Vector2 origin, int pulse)
    {
        bool finisher = pulse == CrescentContactFrames.Length - 1;
        if (finisher) sevenCrescentShakeRemaining = CrescentShakeDuration;
        RectInt pixels = CrescentBlades[pulse];
        Vector2 offset = new Vector2(face * (pixels.center.x - 80), 60 - pixels.center.y) / CrescentPPU;
        Vector2 size = (Vector2)pixels.size / CrescentPPU;
        Rect blade = new Rect(origin + offset - size * .5f, size);
        SevenSound(SevenTone.SlashSwing);
        var sound = SevenSlashContact.None;
        foreach (var enemy in SevenCurrent.enemies)
        {
            var foe = enemy.foe;
            if (foe.hp <= 0 || (foe.exitGuard && !bossEngaged) || BossIsIntangible(foe)) continue;
            Rect body = EnemyBody(foe);
            if (!blade.Overlaps(body)) continue;
            var contact = new Vector2(Mathf.Clamp(body.center.x, blade.xMin, blade.xMax),
                Mathf.Clamp(body.center.y, blade.yMin, blade.yMax));
            sevenCrescentHeld.Add(foe);
            ApplySevenSlashDamage(enemy, finisher ? 3 : 1, contact, face, ref sound, finisher ? .55f : .40f);
        }
    }
}
