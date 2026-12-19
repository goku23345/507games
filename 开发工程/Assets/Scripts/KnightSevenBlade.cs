using System.Collections.Generic;
using UnityEngine;

public partial class KnightLevel
{
    // Hilt and tip in source pixels from each animation cell's top left.
    // These follow the artwork only, independently of attack hitboxes.
    static readonly Dictionary<string, Vector4> BladePoses = new()
    {
        ["idle-01"] = new(83, 103, 133, 89),
        ["idle-02"] = new(83, 103, 133, 89),
        ["idle-03"] = new(83, 103, 133, 89),
        ["idle-04"] = new(83, 103, 133, 89),
        ["idle-05"] = new(83, 103, 133, 89),
        ["idle-06"] = new(83, 103, 133, 89),
        ["run-01"] = new(93, 107, 139, 94),
        ["run-02"] = new(87, 107, 134, 94),
        ["run-03"] = new(87, 107, 133, 94),
        ["run-04"] = new(89, 105, 134, 93),
        ["run-05"] = new(87, 108, 134, 95),
        ["run-06"] = new(87, 108, 133, 95),
        ["run-07"] = new(87, 108, 131, 95),
        ["run-08"] = new(91, 106, 138, 93),
        ["jump-01"] = new(87, 111, 137, 98),
        ["jump-02"] = new(91, 99, 141, 87),
        ["jump-03"] = new(90, 103, 140, 91),
        ["jump-04"] = new(87, 113, 136, 100),
        ["jump-05"] = new(88, 99, 138, 86),
        ["jump-06"] = new(87, 106, 136, 95),
        ["block-01"] = new(93, 98, 128, 74),
        ["block-02"] = new(91, 87, 120, 56),
        ["block-03"] = new(92, 87, 120, 56),
        ["block-04"] = new(86, 104, 132, 90),
        ["crouch-01"] = new(87, 105, 140, 99),
        ["crouch-02"] = new(88, 114, 144, 108),
        ["crouch-03"] = new(87, 117, 143, 108),
        ["crouch-04"] = new(87, 109, 142, 101),
        ["crouch-idle-01"] = new(87, 112, 133, 98),
        ["crouch-idle-02"] = new(87, 112, 133, 98),
        ["crouch-walk-01"] = new(88, 114, 133, 109),
        ["crouch-walk-02"] = new(88, 115, 133, 111),
        ["crouch-walk-03"] = new(88, 114, 133, 109),
        ["crouch-walk-04"] = new(88, 114, 134, 109),
        ["crouch-walk-05"] = new(88, 116, 133, 111),
        ["crouch-walk-06"] = new(88, 114, 131, 110),
        ["hurt-01"] = new(88, 108, 133, 112),
        ["hurt-02"] = new(81, 109, 130, 113),
        ["hurt-03"] = new(99, 111, 146, 105),
        ["hurt-04"] = new(85, 107, 137, 97),
        ["death-01"] = new(85, 107, 134, 94),
        ["death-02"] = new(90, 109, 133, 107),
        ["death-03"] = new(89, 112, 131, 123),
        ["death-04"] = new(85, 127, 128, 135),
        ["attack-1-01"] = new(55, 80, 21, 99),
        ["attack-1-02"] = new(88, 53, 41, 62),
        ["attack-1-03"] = new(55, 107, 19, 125),
        ["attack-1-04"] = new(53, 107, 20, 128),
        ["attack-1-05"] = new(54, 105, 21, 122),
        ["attack-1-06"] = new(84, 100, 50, 100),
        ["attack-2-01"] = new(95, 78, 41, 93),
        ["attack-2-02"] = new(53, 72, 21, 61),
        ["attack-2-03"] = new(45, 74, 5, 62),
        ["attack-2-04"] = new(46, 66, 11, 55),
        ["attack-2-05"] = new(41, 82, 5, 82),
        ["attack-2-06"] = new(47, 104, 20, 119),
        ["attack-3-01"] = new(57, 82, 26, 103),
        ["attack-3-02"] = new(85, 52, 43, 55),
        ["attack-3-03"] = new(110, 119, 137, 134),
        ["attack-3-04"] = new(110, 124, 139, 133),
        ["attack-3-05"] = new(110, 121, 137, 133),
        ["attack-3-06"] = new(98, 116, 129, 132),
        ["attack-3-07"] = new(83, 111, 108, 131),
        ["attack-3-08"] = new(55, 111, 29, 127),
        ["dodge-01"] = new(83, 103, 132, 89),
        ["dodge-02"] = new(65, 107, 27, 122),
        ["dodge-03"] = new(57, 109, 17, 117),
        ["dodge-04"] = new(57, 112, 16, 117),
        ["dodge-05"] = new(57, 106, 20, 111),
        ["dodge-06"] = new(64, 111, 27, 130),
        ["dodge-07"] = new(81, 112, 138, 96),
        ["dodge-08"] = new(84, 103, 132, 89),
        ["slide-01"] = new(88, 114, 144, 108),
        ["slide-02"] = new(86, 117, 135, 110),
        ["slide-03"] = new(86, 119, 136, 111),
        ["slide-04"] = new(86, 119, 134, 112),
        ["slide-05"] = new(86, 119, 135, 111),
        ["slide-06"] = new(86, 120, 137, 112),
        ["slide-07"] = new(88, 120, 138, 111),
        ["slide-08"] = new(88, 114, 144, 108),
    };
    static readonly int IsHeroId = Shader.PropertyToID("_IsHero");
    static readonly int OverheadHairId = Shader.PropertyToID("_OverheadHair");
    static readonly int BladeLineId = Shader.PropertyToID("_BladeLine");
    static readonly int BladeBounceId = Shader.PropertyToID("_BladeBounce");
    readonly Vector4[] bladeBounce = new Vector4[3];
    MaterialPropertyBlock bladeProperties;
    Sprite bladeFrame;
    Vector4 bladeLine;

    void PresentSevenBlade(SevenRoom room)
    {
        Sprite frame = room.actorMaterial != null && hero.sharedMaterial != sevenHeroHitFlashMaterial ? hero.sprite : null;
        if (frame != bladeFrame)
        {
            bladeFrame = frame;
            bladeLine = Vector4.zero;
            if (frame != null)
            {
                Rect r = frame.rect;
                string poseName = frame.name;
                if (BladePoses.TryGetValue(poseName, out var pose))
                    bladeLine = new Vector4(r.xMin + pose.x, r.yMax - pose.y, r.xMin + pose.z, r.yMax - pose.w);
                // Rows 60 and below include cyan hair on both overhead frames.
                bool overhead = poseName == "attack-1-02" || poseName == "attack-3-02";
                bladeProperties ??= new MaterialPropertyBlock();
                bladeProperties.SetFloat(IsHeroId, 1);
                bladeProperties.SetVector(OverheadHairId, overhead ? new Vector4(r.xMin + 63, r.yMax - 60, 0, 0) : Vector4.zero);
                bladeProperties.SetVector(BladeLineId, bladeLine);
                hero.SetPropertyBlock(bladeProperties);
            }
            else hero.SetPropertyBlock(null);
        }
        if (room.sceneryMaterial == null) return;
        if (bladeLine == Vector4.zero)
        {
            System.Array.Clear(bladeBounce, 0, bladeBounce.Length);
        }
        else
        {
            Vector2 origin = frame.rect.min + frame.pivot;
            Vector2 scale = new Vector2(hero.flipX ? -1 : 1, 1) / frame.pixelsPerUnit;
            Vector2 start = hero.transform.TransformPoint(((Vector2)bladeLine - origin) * scale);
            Vector2 tip = hero.transform.TransformPoint((new Vector2(bladeLine.z, bladeLine.w) - origin) * scale);
            // Each part of a tilted blade can be over a different step, or over open air.
            for (int i = 0; i < bladeBounce.Length; i++)
                bladeBounce[i] = BladeReflection(room, Vector2.Lerp(start, tip, .18f + .36f * i));
        }
        room.sceneryMaterial.SetVectorArray(BladeBounceId, bladeBounce);
    }

    Vector4 BladeReflection(SevenRoom room, Vector2 point)
    {
        float surface = float.NegativeInfinity;
        void Consider(Platform floor)
        {
            if (point.x >= floor.left && point.x <= floor.right && floor.top <= point.y + .10f)
                surface = Mathf.Max(surface, floor.top);
        }
        foreach (var floor in room.floors) Consider(floor);
        foreach (var platform in room.lifts) Consider(platform.Surface);
        if (room.artStage == 6 && lift.gameObject.activeSelf)
            Consider(lift.GetComponent<WhiteboxPlatform>().Surface);
        foreach (var stair in room.stairs)
            if (point.x >= stair.bounds.xMin && point.x <= stair.bounds.xMax)
                Consider(new Platform(stair.bounds.xMin, stair.bounds.xMax, stair.TopAt(point.x)));

        float gap = Mathf.Max(0, point.y - surface);
        if (gap >= 1.16f) return Vector4.zero;
        float power = 1 - Mathf.SmoothStep(0, 1, gap / 1.16f);
        float width = .46f + .24f * gap;
        return new Vector4(point.x, surface, power, 1 / (width * width));
    }
}
