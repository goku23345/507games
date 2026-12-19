using UnityEngine;
using UnityEngine.Scripting;

[assembly: System.Reflection.AssemblyMetadata("UnderTheMask.BuildId", GameBuild.Id)]

[Preserve]
internal static class GameBuild
{
    internal const string Id = "39f4693e12a5455a85a8c04e51114d90";
    [Preserve] public static readonly string Identifier = Id;
}

public partial class KnightLevel
{
    static readonly int TubeOffId = Shader.PropertyToID("_TubeOff");
    static readonly int LampLossId = Shader.PropertyToID("_Loss");

    // Centre and half-extents in the original sprite, measured from its top left.
    // Attach to the wall itself so the light follows the camera and never darkens a combat cue.
    void FitSevenLamps(SevenRoom room, SpriteRenderer wall, int stage)
    {
        if (wall == null) return;
        var shader = Resources.Load<Shader>("StageArt/FailingLamps");
        if (shader == null || !shader.isSupported) return;
        var lamps = new Vector4[4];
        switch (stage)
        {
            case 2:
                lamps[0] = new Vector4(476, 217, 47, 5);
                lamps[1] = new Vector4(980, 217, 47, 5);
                lamps[2] = new Vector4(1488, 217, 47, 5);
                break;
            case 3:
                lamps[0] = new Vector4(480, 338, 30, 4);
                lamps[1] = new Vector4(1040, 338, 31, 4);
                lamps[2] = new Vector4(1614, 339, 31, 5);
                lamps[3] = new Vector4(2096, 425, 23, 5);
                break;
            case 4:
                lamps[0] = new Vector4(498, 193, 18, 6);
                lamps[1] = new Vector4(1203, 193, 18, 6);
                break;
            case 5:
                lamps[0] = new Vector4(1476, 183, 136, 9);
                break;
            case 6:
                lamps[0] = new Vector4(585, 131, 47, 5);
                lamps[1] = new Vector4(987, 131, 47, 5);
                break;
            case 7:
                lamps[0] = new Vector4(557, 145, 42, 5);
                lamps[1] = new Vector4(1087, 145, 38, 5);
                lamps[2] = new Vector4(1559, 145, 43, 5);
                break;
            default: return;
        }
        var material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        material.SetVectorArray("_Lamps", lamps);
        if (stage == 2)
        {
            // The loading bay has blank walls. Reuse the basement's physical light strip.
            material.SetTexture("_Strip", Resources.Load<Texture2D>("StageArt/Stage6/background"));
            material.EnableKeyword("MOUNT_STRIPS");
        }
        float arenaFill = stage == 7 ? 1 : 0;
        material.SetFloat("_ArenaFill", arenaFill);
        wall.sharedMaterial = room.lampMaterial = material;
        // Express the moving lift, props and floor in the same pixel space as the wall.
        var scenery = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        scenery.EnableKeyword("SCENERY");
        scenery.SetFloat("_ArenaFill", arenaFill);
        scenery.SetVectorArray("_Lamps", lamps);
        float ppu = SevenMapCatalog.StageArtPixelsPerUnit(stage);
        var coordinates = new Vector4(wall.transform.position.x - wall.sprite.rect.width / (2 * ppu),
            room.startY, ppu, SevenMapCatalog.StageGroundPixel(stage));
        scenery.SetVector("_Room", coordinates);
        room.sceneryMaterial = scenery;
        var actorShader = Resources.Load<Shader>("StageArt/ActorLight");
        if (actorShader != null && actorShader.isSupported)
        {
            var actors = new Material(actorShader) { hideFlags = HideFlags.HideAndDontSave };
            actors.SetVectorArray("_Lamps", lamps);
            actors.SetVector("_Room", coordinates);
            actors.SetFloat("_ArenaFill", arenaFill);
            room.actorMaterial = actors;
        }
        for (int i = 0; i < lamps.Length; i++)
            if (lamps[i].z > 0 && (BrokenSevenLamps(stage) & (1 << i)) == 0)
                room.lamps.Add(new SevenLamp(room, i));
        PresentSevenLamps(room);
    }

    // Bits run left to right in the same order as the fixtures above. Broken ballasts
    // stay dead on re-entry and on reload. Keep a working light over D1 and the desk.
    static int BrokenSevenLamps(int stage) => stage switch
    {
        2 => 0b110,
        3 => 0b0101,
        4 => 0b10,
        6 => 0b01,
        _ => 0
    };

    // A fault always plays all 25 letters at 10 Hz. Only its start time and
    // the steady power between faults vary. Inactive rooms keep their phase.
    const string SevenLampPattern = "mmamammmmammamamaaamammma";
    static readonly int LampStepsPerLetter = Mathf.RoundToInt(.1f / SevenStep);
    static readonly int LampPatternSteps = LampStepsPerLetter * SevenLampPattern.Length;

    sealed class SevenLamp
    {
        public readonly int slot; // Wall shader index, or -1 for an individual doorway.
        public SpriteRenderer tube;
        public MaterialPropertyBlock properties;
        public int step; // Negative while normally lit, then a position in the fault.
        public bool lit => step < 0 || SevenLampPattern[step / LampStepsPerLetter] == 'm';
        readonly System.Random timing;
        bool repeated;

        public SevenLamp(SevenRoom room, int slot)
        {
            this.slot = slot;
            // Local streams keep lighting independent of gameplay randomness.
            int order = room.lamps.Count;
            timing = new System.Random(room.artStage * 7919 + order * 137);
            step = -(order * 12 + timing.Next(1, 6)) * LampStepsPerLetter;
        }

        public void Tick(ref int startCooldown, bool arenaStrip)
        {
            if (++step == LampPatternSteps)
            {
                // Sometimes the ballast fails twice before recovering.
                repeated = !arenaStrip && !repeated && startCooldown == 0 && timing.Next(3) == 0;
                step = repeated ? 0 : -timing.Next(15 * LampStepsPerLetter, 45 * LampStepsPerLetter + 1);
            }
            if (step != 0) return;
            // Delay only a pending start. Never skip or stretch a playing letter.
            if (startCooldown > 0) step = -1;
            else startCooldown = 4 * LampStepsPerLetter;
        }
    }

    static void TickSevenLamps(SevenRoom room)
    {
        if (room.lampStartCooldown > 0) room.lampStartCooldown--;
        // Only one ceiling strip may play a fault at a time in the arena.
        // A waiting strip stays lit. Doorway tubes still run independently.
        bool busy = room.artStage == 7 && room.lamps.Exists(l => l.slot >= 0 && l.step >= 0);
        foreach (var lamp in room.lamps)
        {
            bool arenaStrip = room.artStage == 7 && lamp.slot >= 0;
            if (arenaStrip && busy && lamp.step == -1) continue;
            lamp.Tick(ref room.lampStartCooldown, arenaStrip);
            if (arenaStrip && lamp.step >= 0) busy = true;
        }
    }

    void PresentSevenLamps(SevenRoom room)
    {
        if (room.lampMaterial == null) return;
        // Unregistered fixtures are dead. Each active bay shares its power
        // with the wall, its floor, and any actors standing under it.
        Vector4 loss = Vector4.one;
        foreach (var lamp in room.lamps)
        {
            if (lamp.slot >= 0)
            {
                if (lamp.lit) loss[lamp.slot] = 0;
                continue;
            }
            float off = lamp.lit ? 0 : 1;
            if (lamp.properties.GetFloat(TubeOffId) == off) continue;
            lamp.properties.SetFloat(TubeOffId, off);
            lamp.tube.SetPropertyBlock(lamp.properties);
        }
        room.lampMaterial.SetVector(LampLossId, loss);
        room.sceneryMaterial.SetVector(LampLossId, loss);
        if (room.actorMaterial != null) room.actorMaterial.SetVector(LampLossId, loss);
        if (room.artStage == 2 && room.doorOpenArt != null && sevenDoorHinges != null)
        {
            // Match both door poses to the overhead strip. The lock and sign keep their own power.
            var shade = Color.Lerp(new Color(.88f, .85f, .94f), new Color(.57f, .59f, .68f), loss.x);
            room.doorOpenArt.color = shade;
            sevenDoorHinges.SetColor("_DoorLight", shade);
        }
    }

    // Room one keeps the original sprite material, as do rooms without a supported shader.
    Material SevenActorMaterial => SevenCurrent?.actorMaterial != null ? SevenCurrent.actorMaterial : sevenHeroNormalMaterial;
}
