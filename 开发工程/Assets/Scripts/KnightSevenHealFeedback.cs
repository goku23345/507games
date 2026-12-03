using System.Collections.Generic;
using UnityEngine;

public partial class KnightLevel
{
    sealed class SevenHealEffect
    {
        public Transform root;
        public SpriteRenderer area, personal;
        public float age;
    }

    readonly List<SevenHealEffect> sevenHealEffects = new();
    Sprite[] sevenHealAreaSprites, sevenHealPersonalSprites;
    float[] sevenHealAreaDurations, sevenHealPersonalDurations;

    void LoadSevenHealEffects()
    {
        LoadPixelFxAtlas("HealFx/heal-aoe", 64, out sevenHealAreaSprites, out sevenHealAreaDurations);
        LoadPixelFxAtlas("HealFx/asset_94604329fe814e5eb961d61c0e170fd9_r3", 32,
            out sevenHealPersonalSprites, out sevenHealPersonalDurations);
    }

    void PlaySevenHealEffects()
    {
        var root = new GameObject("Heal feedback").transform;
        root.SetParent(transform, false);
        root.position = new Vector3(x, y, hero.transform.position.z);
        var area = CreateSevenHealLayer(root, "Healing ring", hero.sortingOrder - 1, sevenHealAreaSprites);
        var personal = CreateSevenHealLayer(root, "Medkit circuit", hero.sortingOrder + 1, sevenHealPersonalSprites);
        personal.transform.localScale = SevenStandingHeroScale * Vector3.one;
        sevenHealEffects.Add(new SevenHealEffect { root = root, area = area, personal = personal });
    }

    SpriteRenderer CreateSevenHealLayer(Transform root, string layerName, int order, Sprite[] frames)
    {
        var renderer = new GameObject(layerName).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(root, false);
        renderer.sortingLayerID = hero.sortingLayerID;
        renderer.sortingOrder = order;
        renderer.sprite = frames.Length > 0 ? frames[0] : null;
        renderer.enabled = renderer.sprite != null;
        return renderer;
    }

    void TickSevenHealEffects(float dt)
    {
        for (int i = sevenHealEffects.Count - 1; i >= 0; i--)
        {
            var effect = sevenHealEffects[i];
            effect.age += dt;
            effect.area.sprite = PixelFxFrameAt(sevenHealAreaSprites, sevenHealAreaDurations, effect.age);
            effect.personal.sprite = PixelFxFrameAt(sevenHealPersonalSprites, sevenHealPersonalDurations, effect.age);
            effect.area.enabled = effect.area.sprite != null;
            effect.personal.enabled = effect.personal.sprite != null;
            if (effect.area.enabled || effect.personal.enabled) continue;
            effect.root.gameObject.SetActive(false);
            Destroy(effect.root.gameObject);
            sevenHealEffects.RemoveAt(i);
        }
    }

    void PresentSevenHealEffects(float px, float py)
    {
        if (hp <= 0)
        {
            ClearSevenHealEffects();
            return;
        }

        foreach (var effect in sevenHealEffects)
            effect.root.position = new Vector3(px, py, hero.transform.position.z);
    }

    void ClearSevenHealEffects()
    {
        foreach (var effect in sevenHealEffects)
        {
            effect.root.gameObject.SetActive(false);
            Destroy(effect.root.gameObject);
        }
        sevenHealEffects.Clear();
    }

    void ReleaseSevenHealSprites()
    {
        if (sevenHealAreaSprites != null)
            foreach (var sprite in sevenHealAreaSprites) Destroy(sprite);
        if (sevenHealPersonalSprites != null)
            foreach (var sprite in sevenHealPersonalSprites) Destroy(sprite);
    }
}
