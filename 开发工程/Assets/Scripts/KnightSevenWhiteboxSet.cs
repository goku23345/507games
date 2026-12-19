using UnityEngine;

public partial class KnightLevel
{
    static readonly Color SevenFrameColor = new Color(.33f, .42f, .49f);
    static readonly Color SevenCrateColor = new Color(.30f, .33f, .38f);

    Transform BuildSevenGateFrame(SevenRoom room, string label, float x, float y, Color light)
    {
        if (room.stageArt != null)
        {
            if (room.artStage == 5)
            {
                var sprite = room.stageSprites["d2-broken"];
                float scale = sprite.rect.height / SevenMapCatalog.RamDoorHeight;
                DrawSevenNaturalSprite(room, sprite, x - sprite.rect.width / scale * .5f,
                    y + sprite.rect.height / scale, SevenMechanismOrder, scale);
            }
            else if (room.artStage != 6 && !(room.artStage == 3 && label == "前進門"))
            {
                var entrance = Resources.Load<Sprite>("StageArt/Stage7/entrance");
                if (entrance != null)
                {
                    float scale = SevenMapCatalog.StagePixelsPerUnit;
                    DrawSevenNaturalSprite(room, entrance, x - entrance.rect.width / scale * .5f,
                        y + entrance.rect.height / scale, SevenMechanismOrder);
                }
            }
            return SevenBox(room, label + " 指示燈", x, y + (room.artStage == 5 ? SevenMapCatalog.RamDoorHeight + .12f : 2.77f), -1.6f, .62f, .075f, .07f, light);
        }
        const float width = 1.88f;
        foreach (int side in new[] { -1, 1 })
            SevenBox(room, label, x + side * width * .5f, y + 1.4f, .55f, .24f, 2.8f, .62f, SevenFrameColor);
        SevenBox(room, label, x, y + 2.84f, .55f, width + .24f, .32f, .62f, SevenFrameColor);
        return SevenBox(room, label + " 指示燈", x, y + 2.84f, .18f, 1.5f, .10f, .12f, light);
    }

    void BuildSevenWhiteboxSet(int stage, SevenRoom room)
    {
        if (stage >= 3 && stage <= 5)
            BuildSevenGateFrame(room, "折返門", room.entryX, room.startY, SevenGold);
        if (room.hasExit && stage != 4)
            room.exitGate = BuildSevenGateFrame(room, "前進門", room.portalX, room.portalY, SevenReady);

        if (room.stageArt == null && (stage == 2 || stage == 4))
        {
            foreach (float x in new[] { 8f, 16f, 25f })
            {
                SevenBox(room, "貨箱", x, .75f, 1.95f, 2.2f, 1.5f, 1.3f, SevenCrateColor);
                SevenBox(room, "貨箱", x + .35f, 1.94f, 2.03f, 1.25f, .88f, 1.2f, SevenCrateColor);
            }
            SevenBox(room, "搬運橫樑", 16, 4.25f, 2.7f, 25, .28f, .8f, SevenFrameColor);
            foreach (int x in new[] { 3, 29 })
                SevenBox(room, "搬運立柱", x, 2.12f, 2.7f, .38f, 4.25f, .72f, SevenFrameColor);
        }

        if (stage == 4)
        {
            float x = room.portalX;
            const float width = .5f, height = SevenMapCatalog.RamDoorHeight;
            room.ramDoorBounds = new Rect(x - width * .5f, room.portalY, width, height);
            room.ramDoorPanel = DressSevenD2(room);
            if (room.ramDoorPanel == null)
            {
                room.ramDoorPanel = SevenBox(room, "D2 破損門板", x, height * .5f, -.14f, width, height, 1.2f, SevenFrameColor);
                SevenBox(room, "D2 裂縫", x, 1.8f, -.76f, .09f, 1.3f, .035f, Color.black)
                    .SetParent(room.ramDoorPanel, true);
                var crack = SevenBox(room, "D2 撞痕", x, 1.71f, -.8f, .67f, .11f, .04f, SevenGold);
                crack.Rotate(0, 0, 31);
                crack.SetParent(room.ramDoorPanel, true);
            }
            float bait = x - (SevenMapCatalog.RamDoorX - SevenMapCatalog.RamBaitX);
            SevenBox(room, "D2 引撞區", (bait + x) * .5f, .024f, -.34f,
                x - bait, .048f, 1.08f, new Color(.54f, .33f, .12f));
        }
        if (stage == 5 && room.stageArt == null)
        {
            float desk = room.recorder.position.x;
            SevenBox(room, "值班桌", desk, 1.03f, 1.05f, 2.35f, .18f, 1.15f, SevenFrameColor);
            foreach (int side in new[] { -1, 1 })
                SevenBox(room, "桌腳", desk + .95f * side, .48f, 1.12f, .17f, .96f, .88f, SevenFrameColor);
            SevenBox(room, "紀錄匣底座", desk - .5f, 1.16f, .94f, .51f, .08f, .53f, Color.white);
        }
        if (stage == 6)
            SevenBox(room, "補給箱", room.startX + 2, .34f + room.startY, 1.1f, 1.12f, .68f, .86f, SevenCrateColor);
        if (stage == 7)
        {
            room.arenaGate = SevenBox(room, "戰場封鎖門", SevenBossBarrierX - .43f, room.startY + 2.7f, .15f,
                .24f, 5.4f, 2.6f, SevenFrameColor);
            room.arenaGate.gameObject.SetActive(false);
        }
    }
}
