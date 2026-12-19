using System.Collections.Generic;
using UnityEngine;

public partial class KnightLevel
{
    readonly Dictionary<string, Sprite> lessonPoses = new Dictionary<string, Sprite>();

    void DrawLessonPose(Rect box, string sheet, string frame)
    {
        if (!lessonPoses.TryGetValue(frame, out var pose))
        {
            pose = System.Array.Find(Resources.LoadAll<Sprite>(SevenHeroResources + sheet), s => s.name == frame);
            lessonPoses.Add(frame, pose);
        }
        if (pose != null) PickupArt.DrawIcon(NeonPaintRect(box), pose);
    }

    void DrawLessonKey(float x, float y, string key)
    {
        string label = SevenGameKey(key);
        DrawSevenKeycap(new Rect(x, y, SevenKeycapWidth(label), 36), label, NeonCyan,
            NeonTextStyle(18, Color.white, TextAnchor.MiddleCenter));
    }

    void DrawPipeLessonOption(float x, float y, bool slide)
    {
        DrawLessonKey(x, y, "S");
        float next = x + SevenKeycapWidth(SevenGameKey("S")) + 8;
        if (slide)
        {
            NeonLabel(new Rect(next, y, 16, 36), "+", 18, NeonInk);
            next += 22;
            DrawLessonKey(next, y, "Shift");
            next += SevenKeycapWidth(SevenGameKey("Shift")) + 8;
        }
        NeonLabel(new Rect(next, y, 132, 36), slide ? "滑鏟" : "蹲行", 19, NeonInk);
        string move = sevenControllerCues ? "左搖桿移動" : "A / D 移動";
        string instruction = slide ? $"按住 {SevenGameKey("S")}，再按 {SevenGameKey("Shift")}" :
            $"按住 {SevenGameKey("S")}，再用 {move}";
        NeonLabel(new Rect(x, y + 36, 260, 24), instruction, 15, NeonMuted);

        float floor = y + 148;
        NeonFill(new Rect(x + 5, floor, 258, 3), NeonMuted);
        NeonFill(new Rect(x + 126, floor - 67, 127, 9), NeonMuted);
        NeonFill(new Rect(x + 134, floor - 70, 6, 16), NeonCyan);
        DrawLessonPose(new Rect(x + 8, floor - 109, 128, 128), "crouch-walk", "crouch-walk-02");
        NeonLabel(new Rect(x + 111, floor - 41, 29, 30), "→", 21, NeonCyan);
        if (slide) DrawLessonPose(new Rect(x + 134, floor - 109, 128, 128), "slide", "slide-04");
        else DrawLessonPose(new Rect(x + 134, floor - 109, 128, 128), "crouch-walk", "crouch-walk-05");
    }

    void DrawCombatLesson(string key)
    {
        var (title, body) = sevenCombatPage switch
        {
            0 => ("連擊與破綻", $"連按 {SevenGameKey("J")} 可打出三段連擊，第三段重劈傷害最高。\n按住 {SevenGameKey("S")} 可蹲姿出刀。空中自動向下斬，第三段蓄力至落地劈下。\n敵人攻擊落空或硬直期間命中，觸發 1.5 倍破綻反擊。"),
            1 => ("彈反與追擊", $"面向敵人，在近戰攻擊落下的瞬間（白光預警）按 {SevenGameKey("K")} 招架，\n可完全免傷、觸發時停並打斷敵人。時停期間立刻按 {SevenGameKey("J")}，可銜接月牙連斬反擊。"),
            _ => ("彈反判定與閃避", $"白光亮起時，面向敵人招架。品紅光與品紅描邊代表不可彈反。\n遇到品紅預警，按 {SevenGameKey("Shift")} 閃避（中段無敵）或跳躍。")
        };
        var panel = new Rect(210, 96, 860, 528);
        SevenShade(.75f);
        NeonFill(panel, NeonPanel);
        NeonStroke(panel, NeonCyan, 2);
        NeonFill(new Rect(210, 96, 164, 5), NeonCyan);
        NeonLabel(new Rect(250, 118, 350, 26), $"// COMBAT {sevenCombatPage + 1:00}", 18, NeonCyan);
        NeonLabel(new Rect(250, 150, 640, 42), "戰鬥教學：" + title, 29, NeonInk);
        NeonLabel(new Rect(884, 150, 146, 42), $"{sevenCombatPage + 1:00} / {CombatPageCount:00}",
            26, NeonAmber, TextAnchor.MiddleRight, numbers: true);
        NeonDotted(new Rect(250, 201, 780, 3), NeonEdge);
        NeonLabel(new Rect(250, 218, 780, 88), body, 21, NeonInk, TextAnchor.UpperLeft, wrap: true);
        switch (sevenCombatPage)
        {
            case 0: DrawComboLesson(); break;
            case 1: DrawParryLesson(); break;
            default: DrawDefenseChoice(); break;
        }
        NeonDotted(new Rect(250, 552, 780, 3), NeonEdge);
        string action = sevenCombatPage == CombatPageCount - 1 ? "開始戰鬥" : "下一頁";
        NeonLabel(new Rect(250, 569, 400, 34), $"{key}  {action}", 20, NeonAmber);
    }

    void DrawComboLesson()
    {
        for (int i = 0; i < 3; i++)
        {
            float center = 340 + 188 * i;
            DrawLessonKey(center - 19, 322, "J");
            if (i < 2) NeonLabel(new Rect(center + 75, 322, 38, 36), "→", 26, NeonCyan, TextAnchor.MiddleCenter);
        }
        DrawLessonPose(new Rect(241, 353, 200, 177), "attack-1", "attack-1-03");
        DrawLessonPose(new Rect(429, 353, 200, 177), "attack-2", "attack-2-03");
        DrawLessonPose(new Rect(617, 353, 200, 177), "attack-3", "attack-3-03");
        NeonLabel(new Rect(653, 504, 126, 30), "重劈", 19, NeonAmber, TextAnchor.MiddleCenter);
        NeonLabel(new Rect(830, 322, 200, 36), "硬直反擊 ×1.5", 20, NeonAmber, TextAnchor.MiddleCenter);
        PickupArt.DrawIcon(NeonPaintRect(new Rect(815, 370, 210, 140)), meleeArt.hurt[2]);
    }

    void DrawParryPair(float left)
    {
        DrawLessonPose(new Rect(left, 361, 164, 164), "block", "block-01");
        PickupArt.DrawIcon(NeonPaintRect(new Rect(left + 127, 375, 204, 128)), meleeArt.melee[7]);
        NeonFill(new Rect(left + 166, 503, 148, 5), Color.white);
    }

    void DrawParryLesson()
    {
        DrawLessonKey(276, 317, "K");
        NeonLabel(new Rect(332, 317, 260, 36), "白光招架 · 時停", 21, NeonCyan);
        DrawParryPair(254);
        PickupArt.DrawIcon(NeonPaintRect(new Rect(306, 374, 130, 130)), sevenParryShieldSprites[sevenParryShieldSprites.Length / 2]);
        NeonLabel(new Rect(608, 404, 64, 64), "→", 40, NeonCyan, TextAnchor.MiddleCenter);
        DrawLessonKey(724, 317, "J");
        NeonLabel(new Rect(780, 317, 230, 36), "月牙連斬", 21, NeonCyan);
        DrawLessonPose(new Rect(675, 348, 198, 180), "attack-3", "attack-3-03");
        PickupArt.DrawIcon(NeonPaintRect(new Rect(779, 363, 232, 180)), sevenCrescentSprites[sevenCrescentSprites.Length / 2]);
    }

    void DrawDefenseChoice()
    {
        NeonStroke(new Rect(250, 303, 378, 231), NeonCyan, 2);
        NeonStroke(new Rect(652, 303, 378, 231), EnemyAttackTell.Magenta, 2);
        // Pixel marks keep the check and cross visible without system symbol fonts.
        for (int i = 0; i < 7; i++)
        {
            NeonFill(new Rect(270 + i * 3, 339 - Mathf.Abs(i - 2) * 3, 4, 4), NeonCyan);
            NeonFill(new Rect(672 + i * 3, 322 + i * 3, 4, 4), EnemyAttackTell.Magenta);
            NeonFill(new Rect(672 + i * 3, 340 - i * 3, 4, 4), EnemyAttackTell.Magenta);
        }
        NeonLabel(new Rect(303, 315, 200, 36), "可彈反", 21, NeonCyan);
        NeonLabel(new Rect(705, 315, 200, 36), "不可彈反", 21, EnemyAttackTell.Magenta);
        DrawLessonKey(568, 315, "K");
        DrawLessonKey(1010 - SevenKeycapWidth(SevenGameKey("Shift")), 315, "Shift");
        NeonLabel(new Rect(266, 354, 350, 26), "白光 · 近戰揮擊／Boss 肩撞", 16, NeonInk);
        NeonLabel(new Rect(668, 354, 350, 26), "品紅 · 遠程射擊／撞門衝鋒／火斧／地刺", 16, NeonInk);
        DrawParryPair(266);
        DrawLessonPose(new Rect(663, 355, 178, 166), "dodge", "dodge-04");
        PickupArt.DrawIcon(NeonPaintRect(new Rect(881, 380, 120, 120)), rangedArt.shot[3]);
        NeonFill(new Rect(883, 503, 116, 5), EnemyAttackTell.Magenta);
        NeonFill(new Rect(816, 422, 54, 5), EnemyAttackTell.Magenta);
        NeonFill(new Rect(815, 416, 17, 17), EnemyAttackTell.Magenta);
        NeonFill(new Rect(820, 421, 7, 7), Color.white);
        NeonLabel(new Rect(669, 492, 205, 30), "閃避無敵 / 躲掩體", 16, NeonInk, TextAnchor.MiddleCenter);
    }

    void DrawSevenBriefingDiagram()
    {
        const float left = 388, floor = 446;
        if (sevenBriefing == SevenBriefing.Heal)
        {
            DrawLessonKey(left, 376, "Q");
            PickupArt.DrawIcon(NeonPaintRect(new Rect(465, 350, 96, 96)), PickupArt.Potion(0));
            NeonLabel(new Rect(571, 370, 32, 41), "→", 23, NeonCyan);
            NeonLabel(new Rect(624, 348, 210, 32), "恢復生命", 18, NeonInk);
            for (int i = 0; i < 6; i++)
                NeonFill(new Rect(625 + i * 24, 391, 20, 20), i < 3 ? NeonMuted : NeonGreen);
            return;
        }

        bool jump = sevenBriefing == SevenBriefing.Spikes;
        DrawLessonKey(left, 378, jump ? "Space" : "Shift");
        NeonFill(new Rect(492, floor, 378, 3), NeonMuted);
        if (jump)
        {
            DrawLessonPose(new Rect(491, floor - 87, 102, 102), "idle", "idle-01");
            for (int i = 0; i < 3; i++)
                for (int step = 0; step < 5; step++)
                    NeonFill(new Rect(634 + i * 17 + step, floor - (step + 1) * 3, 12 - step * 2, 3), NeonAmber);
            DrawLessonPose(new Rect(594, floor - 122, 117, 117), "jump", "jump-03");
            DrawLessonPose(new Rect(721, floor - 87, 102, 102), "idle", "idle-01");
        }
        else
        {
            var rammer = SevenCurrent.enemies.Find(e => e.rammer);
            if (rammer != null)
            {
                var walker = rammer.art.walk[0];
                // The source faces left. Mirror it towards D2.
                Rect region = walker.rect;
                var tex = walker.texture;
                GUI.DrawTextureWithTexCoords(NeonPaintRect(new Rect(480, floor - 116, 118, 118)), tex,
                    new Rect(region.xMax / tex.width, region.y / tex.height, -region.width / tex.width, region.height / tex.height));
            }
            NeonLabel(new Rect(590, 399, 40, 34), "→", 24, NeonAmber);
            DrawLessonPose(new Rect(628, floor - 124, 146, 146), "dodge", "dodge-04");
            NeonStroke(new Rect(804, floor - 71, 51, 71), NeonAmber, 3);
            NeonLabel(new Rect(804, floor - 60, 51, 42), "D2", 20, NeonAmber, TextAnchor.MiddleCenter);
        }
    }
}
