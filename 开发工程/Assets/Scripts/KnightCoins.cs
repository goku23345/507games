using System;
using System.Collections.Generic;
using UnityEngine;

public partial class KnightLevel
{
    const int SevenCoinTotal = 17;
    const string CoinBurstResource = "CoinCollect/collect-burst-53df1a37";
    const float CoinBurstPixelsPerUnit = 64f;

    sealed class WorldCoin
    {
        public int id, stage;
        public string mapKey;
        public CoinSpot spot;
        public bool taken;
        public Transform shape;
    }

    [Serializable] sealed class PixelFxAtlas { public PixelFxFrame[] frames; public PixelFxMetadata meta; }
    [Serializable] sealed class PixelFxFrame { public PixelFxRect frame; public float duration; }
    [Serializable] sealed class PixelFxRect { public int x, y, w, h; }
    [Serializable] sealed class PixelFxMetadata { public PixelFxPivot pixelfx; public PixelFxRect size; }
    [Serializable] sealed class PixelFxPivot { public int[] pivot; }

    sealed class CoinBurst
    {
        public SpriteRenderer renderer;
        public float elapsed;
        public int frame;
    }

    readonly List<WorldCoin> coins = new List<WorldCoin>();
    readonly List<CoinBurst> coinBursts = new List<CoinBurst>();
    Material coinGold;
    Sprite[] coinBurstSprites;
    float[] coinBurstDurations;
    int coinsTaken, sevenCoinMask, sevenOmittedCoinMask, sevenBaseCoinCount, sevenAddedCoinCount;
    float coinFeedback;
    Vector3 coinFeedbackPosition;

    void AddWorldCoin(CoinSpot spot, Transform parent = null, int stage = 0, string mapId = null)
    {
        int id = mapId != null ? SevenCoinTotal + sevenAddedCoinCount++ : sevenActive ? sevenBaseCoinCount++ : coins.Count;
        var shape = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        shape.name = $"金幣 {id + 1:00}" + (spot.bonus ? " / 獎勵" : "");
        Destroy(shape.GetComponent<Collider>());
        shape.transform.SetParent(parent, false);
        shape.transform.localScale = new Vector3(.36f, .055f, .36f);
        if (coinGold == null)
        {
            coinGold = Mat(new Color(1, .72f, .08f));
            coinGold.EnableKeyword("_EMISSION");
            coinGold.SetColor("_EmissionColor", new Color(.5f, .27f, .015f));
        }
        shape.GetComponent<Renderer>().sharedMaterial = coinGold;
        var coin = new WorldCoin
        {
            id = id, stage = stage, spot = spot, shape = shape.transform,
            mapKey = mapId == null ? null : MapCoinPrefix + mapId
        };
        coin.taken = CoinWasCollected(coin);
        if (coin.taken && coin.mapKey != null) coinsTaken++;
        shape.SetActive(!coin.taken);
        coins.Add(coin);
        PresentCoin(coin);
    }

    void CollectCoins()
    {
        if (hp <= 0) return;
        float reach = sevenActive && sevenLow ? SevenLowHeight : 1.65f;
        foreach (var coin in coins)
        {
            if (coin.taken || sevenActive && coin.stage != sevenStage || Mathf.Abs(x - coin.spot.x) > .55f ||
                coin.spot.y < y + .15f || coin.spot.y > y + reach) continue;

            coin.taken = true;
            coin.shape.gameObject.SetActive(false);
            coinsTaken++;
            if (sevenActive)
            {
                SevenSound(SevenTone.Pickup);
                if (coin.mapKey == null) sevenCoinMask |= 1 << coin.id;
                else sevenMapPickups.Add(coin.mapKey);
                sevenDirty = true;
            }
            coinFeedback = .7f;
            coinFeedbackPosition = new Vector3(coin.spot.x, coin.spot.y, -2.1f);
            PlayCoinBurst(coin);
            Debug.Log($"COIN_COLLECTED id={coin.id} bonus={coin.spot.bonus} total={coinsTaken}");
        }
    }

    void PresentCoin(WorldCoin coin)
    {
        if (coin.taken) return;
        coin.shape.position = new Vector3(coin.spot.x, coin.spot.y + .045f * Mathf.Sin(clock * 3 + coin.id), -2.1f);
        coin.shape.rotation = Quaternion.Euler(90, 0, clock * 35 + coin.id * 17);
    }

    void PresentCoins()
    {
        foreach (var coin in coins)
            if (!sevenActive || coin.stage == sevenStage) PresentCoin(coin);
    }

    void RestoreSevenCoins(int mask)
    {
        sevenCoinMask = mask;
        coinsTaken = 0;
        for (int bits = mask & ~sevenOmittedCoinMask; bits != 0; bits &= bits - 1) coinsTaken++;
        foreach (var coin in coins)
        {
            coin.taken = CoinWasCollected(coin);
            if (coin.mapKey != null && coin.taken) coinsTaken++;
            coin.shape.gameObject.SetActive(!coin.taken);
        }
    }

    void OmitSevenCoin()
    {
        // Reserve the original save bit so later coins keep their identities.
        int bit = 1 << sevenBaseCoinCount++;
        sevenOmittedCoinMask |= bit;
        if ((sevenCoinMask & bit) != 0) coinsTaken--;
    }

    bool CoinWasCollected(WorldCoin coin) => coin.mapKey == null
        ? (sevenCoinMask & (1 << coin.id)) != 0
        : sevenMapPickups.Contains(coin.mapKey);

    bool LoadCoinBurstAtlas()
    {
        if (coinBurstSprites != null) return coinBurstSprites.Length > 0;
        return LoadPixelFxAtlas(CoinBurstResource, CoinBurstPixelsPerUnit, out coinBurstSprites, out coinBurstDurations);
    }

    static bool LoadPixelFxAtlas(string resource, float pixelsPerUnit, out Sprite[] sprites, out float[] durations,
        string textureResource = null)
    {
        textureResource ??= resource;
        var texture = Resources.Load<Texture2D>(textureResource);
        var data = Resources.Load<TextAsset>(resource);
        var atlas = data == null ? null : JsonUtility.FromJson<PixelFxAtlas>(data.text);
        var size = atlas?.meta?.size;
        if (texture == null || atlas?.frames == null || atlas.frames.Length == 0 || atlas.meta?.pixelfx?.pivot?.Length != 2 ||
            size != null && (texture.width != size.w || texture.height != size.h))
        {
            sprites = Array.Empty<Sprite>();
            durations = Array.Empty<float>();
            Debug.LogWarning($"Invalid pixel effect sprite sheet or frame metadata: {textureResource}");
            return false;
        }

        var frames = atlas.frames;
        var pivot = atlas.meta.pixelfx.pivot;
        sprites = new Sprite[frames.Length];
        durations = new float[frames.Length];
        for (int i = 0; i < frames.Length; i++)
        {
            var frame = frames[i].frame;
            var rect = new Rect(frame.x, texture.height - frame.y - frame.h, frame.w, frame.h);
            var anchor = new Vector2((float)pivot[0] / frame.w, 1f - (float)pivot[1] / frame.h);
            sprites[i] = Sprite.Create(texture, rect, anchor, pixelsPerUnit, 0, SpriteMeshType.FullRect);
            durations[i] = frames[i].duration * .001f;
        }
        return true;
    }

    static Sprite PixelFxFrameAt(Sprite[] sprites, float[] durations, float time)
    {
        for (int i = 0; i < sprites.Length; i++)
        {
            if (time < durations[i]) return sprites[i];
            time -= durations[i];
        }
        return null;
    }

    void PlayCoinBurst(WorldCoin coin)
    {
        if (!LoadCoinBurstAtlas()) return;
        var effect = new GameObject("Coin collect burst").AddComponent<SpriteRenderer>();
        effect.transform.SetParent(coin.shape.parent, false);
        // The sheet's pivot is at its base, below the center of the flash.
        effect.transform.position = new Vector3(coin.spot.x, coin.spot.y - .48f, -2.6f);
        effect.sortingOrder = 20;
        effect.sprite = coinBurstSprites[0];
        coinBursts.Add(new CoinBurst { renderer = effect });
    }

    void TickCoinBursts(float dt)
    {
        for (int i = coinBursts.Count - 1; i >= 0; i--)
        {
            var burst = coinBursts[i];
            burst.elapsed += dt;
            while (burst.frame < coinBurstSprites.Length && burst.elapsed >= coinBurstDurations[burst.frame])
                burst.elapsed -= coinBurstDurations[burst.frame++];
            if (burst.frame == coinBurstSprites.Length)
            {
                burst.renderer.gameObject.SetActive(false);
                Destroy(burst.renderer.gameObject);
                coinBursts.RemoveAt(i);
            }
            else burst.renderer.sprite = coinBurstSprites[burst.frame];
        }
    }

    void ClearCoinBursts()
    {
        foreach (var burst in coinBursts)
        {
            burst.renderer.gameObject.SetActive(false);
            Destroy(burst.renderer.gameObject);
        }
        coinBursts.Clear();
    }
}
