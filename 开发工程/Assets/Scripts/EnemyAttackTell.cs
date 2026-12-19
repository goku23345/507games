using UnityEngine;

// The fight clock selects the frame. Pauses, hit stop and cancelled windups need no separate FX timer.
internal static class EnemyAttackTell
{
    static Sprite[] frames;
    internal static readonly Color Magenta = new Color32(255, 23, 173, 255);
    static Material signal, outline;
    static Material Signal => signal != null ? signal :
        (signal = new Material(Resources.Load<Shader>("SevenEnemies/AttackSignal")));
    static readonly int FrameBounds = Shader.PropertyToID("_Frame");
    static readonly MaterialPropertyBlock bounds = new MaterialPropertyBlock();

    internal static void Tint(SpriteRenderer renderer, Color color)
    {
        renderer.sharedMaterial = Signal;
        renderer.color = color;
    }

    internal static SpriteRenderer CreateOutline(SpriteRenderer body)
    {
        if (outline == null)
        {
            outline = new Material(Signal);
            outline.SetFloat("_Outline", 3);
        }
        var edge = new GameObject("不可彈反描邊").AddComponent<SpriteRenderer>();
        edge.transform.SetParent(body.transform, false);
        edge.sortingLayerID = body.sortingLayerID;
        edge.sortingOrder = body.sortingOrder - 1;
        edge.sharedMaterial = outline;
        edge.color = Magenta;
        edge.enabled = false;
        return edge;
    }

    internal static void Outline(SpriteRenderer edge, SpriteRenderer body, bool visible)
    {
        edge.enabled = visible && body.enabled && body.sprite != null;
        if (!edge.enabled) return;
        edge.flipX = body.flipX;
        if (edge.sprite == body.sprite) return;
        edge.sprite = body.sprite;
        // Restrict neighbouring alpha samples to this animation frame.
        var r = edge.sprite.rect;
        var t = edge.sprite.texture;
        bounds.SetVector(FrameBounds, new Vector4(r.xMin / t.width, r.yMin / t.height, r.xMax / t.width, r.yMax / t.height));
        edge.SetPropertyBlock(bounds);
    }

    internal static void Show(SpriteRenderer renderer, float remaining, float duration, Vector2 offset, float scale, Color color)
    {
        renderer.enabled = remaining > 0 && remaining <= duration;
        if (!renderer.enabled) return;
        Tint(renderer, color);
        if (frames == null)
        {
            var atlas = Resources.Load<Texture2D>("SevenEnemies/VioletTell");
            frames = new Sprite[16];
            for (int i = 0; i < frames.Length; i++)
            {
                var rect = new Rect(i % 4 * 128, (3 - i / 4) * 80, 128, 80);
                frames[i] = Sprite.Create(atlas, rect, Vector2.one * .5f, 32, 0, SpriteMeshType.FullRect);
            }
        }
        int frame = Mathf.Clamp((int)((1 - remaining / duration) * frames.Length), 0, frames.Length - 1);
        renderer.sprite = frames[frame];
        renderer.transform.localPosition = offset;
        renderer.transform.localScale = Vector3.one * (scale * 1.5f);
    }
}
