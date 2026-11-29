using UnityEngine;

public partial class KnightLevel
{
    (string key, string second, bool chord) SevenTutorialPrompt()
    {
        switch (sevenStage)
        {
            case 1:
                if (x < 4.65f) return ("A", "D", false);
                if (x < 11.95f && grounded && SevenCurrent.tunnels.Count > 0) return ("S", null, false);
                break;
            case 2:
                if (!grounded) break;
                if (sevenBacktracking)
                {
                    if (x > 25.2f && x < 30f && !sevenLow && SevenCurrent.tunnels.Count > 0) return ("S", null, false);
                    if (x > 13.1f && x < 16.8f) return ("Space", null, false);
                    break;
                }
                if (sevenHasKey) break;
                if (x >= 4.65f && x < 10.3f) return ("Space", null, false);
                if (x >= 14.6f && x < 22.4f && roll < 0 && sevenDodgeCooldown <= 0)
                    return ("Shift", null, false);
                if (x >= 22.4f && x < 29.05f && !sevenSlide && SevenCurrent.tunnels.Count > 0)
                    return ("S", "Shift", true);
                break;
            case 3:
            case 4:
                if (SevenTutorialParryTarget() != null) return ("K", null, false);
                if (roll >= 0 || sevenParry >= 0) break;
                if (SevenProjectileApproaching()) return ("Shift", null, false);
                foreach (var enemy in SevenCurrent.enemies)
                {
                    var foe = enemy.foe;
                    if (foe.hp > 0 && !enemy.shooting && foe.state == 1 && foe.t >= tuning.enemyWindup - .49f &&
                        EnemyOverlaps(foe))
                        return ("Shift", null, false);
                }
                break;
        }
        return default;
    }

    bool SevenProjectileApproaching()
    {
        var body = PlayerBody();
        foreach (var shot in sevenShots)
        {
            float distance = (body.center.x - shot.x) * Mathf.Sign(shot.vx);
            if (distance < 0 || distance > 2.9f ||
                shot.y + SevenShotRadius <= body.yMin || shot.y - SevenShotRadius >= body.yMax)
                continue;

            var path = new Rect(Mathf.Min(shot.x, body.center.x), shot.y - SevenShotRadius,
                distance, 2 * SevenShotRadius);
            bool covered = false;
            foreach (var cover in SevenCurrent.cover)
            {
                if (!cover.Overlaps(path)) continue;
                covered = true;
                break;
            }
            if (!covered) return true;
        }
        return false;
    }

    void DrawSevenTutorialPrompt()
    {
        if (Event.current.type != EventType.Repaint) return;
        var (key, second, chord) = SevenTutorialPrompt();
        if (key == null) return;
        Color accent = key == "K" ? NeonAmber : NeonCyan;
        key = SevenGameKey(key);
        if (second != null) second = SevenGameKey(second);
        if (key == second) second = null;

        var anchor = cam.WorldToViewportPoint(hero.transform.position + Vector3.up * (sevenLow ? 1.51f : 2.25f));
        if (anchor.z <= 0) return;
        float width = SevenKeycapWidth(key) + (second == null ? 0 : SevenKeycapWidth(second) + (chord ? 21 : 7));
        float left = Mathf.Clamp(anchor.x * 1280 - width * .5f, 16, 1264 - width);
        float top = Mathf.Clamp((1 - anchor.y) * 720 - 36, 86, 588);
        DrawSevenTutorialKeys(left, top, key, second, chord, accent);
    }

    void DrawSevenTutorialKeys(float left, float top, string key, string second, bool chord, Color accent)
    {
        float keyWidth = SevenKeycapWidth(key);
        float secondWidth = second == null ? 0 : SevenKeycapWidth(second);
        float gap = second == null ? 0 : chord ? 21 : 7;
        using var layout = NeonMoveGroup("hud.tutorial", "角色頭頂按鍵", new Rect(left, top, keyWidth + secondWidth + gap, 36));
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            font = sevenPixelFont ?? font,
            fontSize = 21,
            fontStyle = FontStyle.Bold
        };
        style.normal.textColor = Color.white;
        DrawSevenKeycap(new Rect(left, top, keyWidth, 36), key, accent, style);
        if (second == null) return;
        if (chord) NeonPaintLabel(new Rect(left + keyWidth, top, gap, 36), "+", style);
        DrawSevenKeycap(new Rect(left + keyWidth + gap, top, secondWidth, 36), second, accent, style);
    }

    static float SevenKeycapWidth(string key) => key.Length == 1 ? 38 : 78;

    void DrawSevenKeycap(Rect box, string key, Color accent, GUIStyle style)
    {
        NeonFill(new Rect(box.x + 1, box.y + 3, box.width, box.height), new Color(0, 0, 0, .65f));
        NeonFill(box, accent);
        NeonFill(new Rect(box.x + 2, box.y + 2, box.width - 4, box.height - 4), new Color(.085f, .12f, .16f));
        NeonPaintLabel(box, key, style);
    }
}
