using System;
using System.Collections.Generic;
using UnityEngine;

public partial class KnightLevel
{
    NeonUiLayout neonUiLayout;
    Matrix4x4 neonLayoutMatrix = Matrix4x4.identity;
    string neonLayoutParent;
    List<NeonUiBox> neonPreviewBoxes;
    bool neonLayoutPreview;
    bool neonPreviewInitialized;
    float neonPaintScale = 1;

    Rect NeonPlace(string id, string label, Rect original)
    {
        Rect resolved = neonUiLayout == null ? original : neonUiLayout.Resolve(id, original);
        if (neonPreviewBoxes != null)
            neonPreviewBoxes.Add(new NeonUiBox(id, label, neonLayoutParent, original, resolved, neonLayoutMatrix));
        return resolved;
    }

    NeonLayoutScope NeonMoveGroup(string id, string label, Rect baseline)
    {
        Rect destination = NeonPlace(id, label, baseline);
        return new NeonLayoutScope(this, id, NeonUiLayout.Transform(baseline, destination));
    }

    readonly struct NeonLayoutScope : IDisposable
    {
        readonly KnightLevel owner;
        readonly Matrix4x4 collection;
        readonly string parent;

        public NeonLayoutScope(KnightLevel owner, string id, Matrix4x4 placement)
        {
            this.owner = owner;
            collection = owner.neonLayoutMatrix;
            parent = owner.neonLayoutParent;
            owner.neonLayoutMatrix = collection * placement;
            owner.neonLayoutParent = id;
        }

        public void Dispose()
        {
            if (owner == null) return;
            owner.neonLayoutMatrix = collection;
            owner.neonLayoutParent = parent;
        }
    }

    Rect NeonPaintRect(Rect rect)
    {
        if (neonPaintScale == 1 && neonLayoutMatrix == Matrix4x4.identity) return rect;
        var topLeft = neonLayoutMatrix.MultiplyPoint3x4(rect.min);
        var bottomRight = neonLayoutMatrix.MultiplyPoint3x4(rect.max);
        return new Rect(topLeft * neonPaintScale, (bottomRight - topLeft) * neonPaintScale);
    }

    void NeonPaintLabel(Rect rect, string value, GUIStyle style, bool useNormalState = false)
    {
        if (useNormalState && Event.current.type != EventType.Repaint) return;
        int originalSize = style.fontSize;
        float textScale = neonPaintScale * neonLayoutMatrix.m11;
        if (textScale != 1)
            style.fontSize = Mathf.Clamp(Mathf.RoundToInt(originalSize * textScale), 1, 512);
        Rect paint = NeonPaintRect(rect);
        if (useNormalState) style.Draw(paint, value, false, false, false, false);
        else GUI.Label(paint, value, style);
        style.fontSize = originalSize;
    }

#if UNITY_EDITOR
    public void DrawNeonLayoutPreview(NeonUiLayout layout, NeonUiPage page, int variant, float scale, List<NeonUiBox> boxes, float titleTime)
    {
        if (!neonPreviewInitialized)
        {
            tuning = Resources.Load<CombatTuning>("CombatTuning");
            if (tuning == null) tuning = ScriptableObject.CreateInstance<CombatTuning>();
            font = CreateWhiteboxFont();
            sevenPixelFont = Resources.Load<Font>("NeonUI/FusionPixel");
            sevenNumberFont = Resources.Load<Font>("NeonUI/VT323");
            LoadSevenExampleSkin();

            for (int i = 0; i < sevenRooms.Length; i++) sevenRooms[i] = new SevenRoom();
            sevenRooms[6].enemies.Add(new SevenEnemy
            {
                foe = new Foe { state = 1, bossMove = 0, hp = SevenBossMaxHealth * 5 / 8, maxHP = SevenBossMaxHealth, exitGuard = true }
            });
            var previewBoss = sevenRooms[6].enemies[0];
            previewBoss.health.Reset(previewBoss.foe.maxHP * 3 / 4);
            previewBoss.health.Observe(previewBoss.foe.hp);
            var previewEnemy = new SevenEnemy { foe = new Foe { hp = tuning.enemyHP / 2, maxHP = tuning.enemyHP } };
            previewEnemy.health.Reset(tuning.enemyHP * 3 / 4);
            previewEnemy.health.Observe(previewEnemy.foe.hp);
            sevenRooms[2].enemies.Add(previewEnemy);
            sevenRooms[3].enemies.Add(new SevenEnemy
            {
                shooting = true, foe = new Foe { state = 1 }
            });
            sevenSlotRows[0] = MakeSevenSnapshot(SevenCheckpoint.BossDoor, 2, true);
            sevenSlotRows[1] = MakeSevenSnapshot(SevenCheckpoint.TutorialLanding, 1);
            neonPreviewInitialized = true;
        }

        neonLayoutPreview = true;
        neonPaintScale = scale;
        neonPreviewBoxes = boxes;
        neonUiLayout = layout;
        neonLayoutMatrix = Matrix4x4.identity;
        neonLayoutParent = null;
        sevenStage = page != NeonUiPage.Hud ? 2 : variant switch
        {
            1 or 3 => 3,
            2 => 4,
            _ => 7
        };
        hp = 70;
        sevenGel = 2;
        sevenHasIdCard = true;
        sevenSaved = true;
        sevenEvidence = SevenArchive | SevenFootage | SevenSample;
        sevenItem = 0;
        sevenReadPage = 0;
        sevenUiFocus = 0;
        sevenUiSubmit = -1;
        sevenPanelStatus = "";
        sevenConfirmTitle = "覆寫手動存檔？";
        sevenConfirmBody = "06 Boss 門前 · 手動槽 01";
        sevenConfirmButton = "覆寫";
        sevenMessageTime = page == NeonUiPage.Hud && variant == 1 ? 0 : 2.5f;
        sevenNotice = page != NeonUiPage.Hud ? SevenNotice.Saved : variant switch
        {
            2 => SevenNotice.Evade,
            _ => SevenNotice.Saved
        };
        message = "進度已寫入自動槽。";
        bossEngaged = sevenStage == 7;
        sevenPlayerHealth.Reset(tuning.playerHP);
        sevenPlayerHealth.Observe(hp);
        sevenCompletionWriteFailed = page == NeonUiPage.Results;
        NeonFill(new Rect(0, 0, NeonUiLayout.CanvasWidth, NeonUiLayout.CanvasHeight), NeonBackground);
        NeonGrid();

        try
        {
            switch (page)
            {
                case NeonUiPage.Hud:
                    DrawSevenHud();
                    if (variant == 3)
                        DrawSevenEnemyHealth(new Rect(583, 294, 114, 12), SevenCurrent.enemies[0]);
                    else if (variant != 0)
                        DrawSevenTutorialKeys(620, 294, variant == 1 ? "K" : "Shift", null, false,
                            variant == 1 ? NeonAmber : NeonCyan);
                    break;
                case NeonUiPage.Title:
                    DrawSevenTitle(titleTime);
                    break;
                case NeonUiPage.Death:
                    sevenDeathAge = SevenDeathReady + (float)(Time.realtimeSinceStartupAsDouble % 51);
                    sevenRestartRemaining = variant == 1 ? SevenRestartDelay : 0;
                    DrawSevenDeath();
                    break;
                case NeonUiPage.Transition:
                    DrawSevenTransitionPanel();
                    break;
                default:
                    sevenScreen = (SevenScreen)Enum.Parse(typeof(SevenScreen), page.ToString());
                    DrawSevenMenu(titleTime);
                    break;
            }
        }
        finally
        {
            neonPreviewBoxes = null;
            neonPaintScale = 1;
            neonLayoutPreview = false;
        }
    }
#endif
}
