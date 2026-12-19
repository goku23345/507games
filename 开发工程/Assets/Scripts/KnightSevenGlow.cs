using UnityEngine;
using UnityEngine.Rendering;

public partial class KnightLevel
{
    const string ActorGlowName = "Actor neon";
    const CameraEvent ActorGlowEvent = CameraEvent.AfterForwardAlpha;
    static readonly int GlowMask = Shader.PropertyToID("_ActorMask");
    static readonly int GlowInner = Shader.PropertyToID("_ActorInner");
    static readonly int GlowWide = Shader.PropertyToID("_ActorWide");
    static readonly int GlowSoft = Shader.PropertyToID("_ActorSoft");
    static readonly int GlowTemp = Shader.PropertyToID("_ActorTemp");
    static readonly int GlowStep = Shader.PropertyToID("_ActorBlurStep");

    CommandBuffer actorGlow;
    Material glowMaterial;

    void PresentSevenGlow(SevenRoom room)
    {
        if (room.actorMaterial == null)
        {
            ReleaseSevenGlow();
            return;
        }
        if (actorGlow == null)
        {
            var shader = Resources.Load<Shader>("StageArt/ActorGlow");
            if (!shader || !shader.isSupported) return;
            glowMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            actorGlow = new CommandBuffer { name = ActorGlowName };
            cam.AddCommandBuffer(ActorGlowEvent, actorGlow);
        }

        actorGlow.Clear();
        // Capture the animated bodies only. Room lights, warnings and UI never
        // feed the blur. Match the mask resolution to the sprites' world scale.
        int height = Mathf.Clamp(Mathf.RoundToInt(cam.orthographicSize * 112), 360, 900);
        int width = Mathf.Max(5, Mathf.RoundToInt(height * cam.aspect));
        actorGlow.GetTemporaryRT(GlowMask, width, height, 0, FilterMode.Bilinear);
        actorGlow.SetRenderTarget(GlowMask);
        actorGlow.ClearRenderTarget(false, true, Color.clear);
        foreach (var actor in room.enemies)
        {
            if (actor.foe.r07 != null)
            {
                DrawGlowSource(actor.foe.r07.AxeRenderer);
                DrawGlowSource(actor.foe.r07.BodyRenderer);
            }
            else DrawGlowSource(actor.sprite);
        }
        DrawGlowSource(hero);
        BlurSevenGlow(GlowMask, GlowInner, width / 2, height / 2);
        BlurSevenGlow(GlowInner, GlowWide, width / 5, height / 5);
        BlurSevenGlow(GlowWide, GlowSoft, Mathf.Max(1, width / 10), height / 10);
        actorGlow.Blit(GlowInner, BuiltinRenderTextureType.CameraTarget, glowMaterial, 2);
        actorGlow.ReleaseTemporaryRT(GlowMask);
        actorGlow.ReleaseTemporaryRT(GlowSoft);
        actorGlow.ReleaseTemporaryRT(GlowInner);
        actorGlow.ReleaseTemporaryRT(GlowWide);
    }

    void DrawGlowSource(SpriteRenderer source)
    {
        if (source == null || !source.enabled || source.sprite == null || !source.gameObject.activeInHierarchy ||
            source.sharedMaterial == sevenHeroHitFlashMaterial) return;
        actorGlow.DrawRenderer(source, glowMaterial, 0, 0);
    }

    void BlurSevenGlow(int source, int output, int width, int height)
    {
        actorGlow.GetTemporaryRT(GlowTemp, width, height, 0, FilterMode.Bilinear);
        actorGlow.GetTemporaryRT(output, width, height, 0, FilterMode.Bilinear);
        actorGlow.SetGlobalVector(GlowStep, new Vector4(1f / width, 0, 0, 0));
        actorGlow.Blit(source, GlowTemp, glowMaterial, 1);
        actorGlow.SetGlobalVector(GlowStep, new Vector4(0, 1f / height, 0, 0));
        actorGlow.Blit(GlowTemp, output, glowMaterial, 1);
        actorGlow.ReleaseTemporaryRT(GlowTemp);
    }

    void ReleaseSevenGlow()
    {
        if (actorGlow == null) return;
        if (cam != null) cam.RemoveCommandBuffer(ActorGlowEvent, actorGlow);
        actorGlow.Release();
        actorGlow = null;
        Destroy(glowMaterial);
        glowMaterial = null;
    }
}
