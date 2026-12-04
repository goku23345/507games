using System;
using UnityEngine;

public static class PickupArt
{
    public const float PotionDisplayLift = .58f;
    static Sprite[] coinFrames, potionFrames;
    static Sprite potionHalo;
    public static Sprite PotionHalo => potionHalo != null ? potionHalo : (potionHalo = Resources.Load<Sprite>("HealFx/potion-halo"));

    static Sprite[] LoadFrames(string path)
    {
        var frames = Resources.LoadAll<Sprite>(path);
        Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
        return frames;
    }

    public static Sprite Coin(float clock, int offset = 0)
    {
        coinFrames ??= LoadFrames("CoinCollect/coin-spin");
        return coinFrames[(Mathf.FloorToInt(clock * 24) + offset) % coinFrames.Length];
    }

    public static Sprite Potion(float clock)
    {
        potionFrames ??= LoadFrames("HealFx/potion");
        return potionFrames[Mathf.FloorToInt(clock * 24) % potionFrames.Length];
    }

    public static void DrawIcon(Rect box, Sprite frame)
    {
        Rect rect = frame.rect;
        var texture = frame.texture;
        float scale = Mathf.Min(box.width / rect.width, box.height / rect.height);
        Vector2 size = rect.size * scale;
        GUI.DrawTextureWithTexCoords(new Rect(box.center - size * .5f, size), texture,
            new Rect(rect.x / texture.width, rect.y / texture.height, rect.width / texture.width, rect.height / texture.height));
    }
}
