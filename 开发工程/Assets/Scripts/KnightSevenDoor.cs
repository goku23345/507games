using UnityEngine;

public partial class KnightLevel
{
    const float SevenStandingHeroScale = 1.5f;
    // The standing idle art occupies 40 pixels at 32 pixels per unit before scaling.
    const float SevenUndergroundDoorHeight = 40f / 32f * SevenStandingHeroScale * 3f;
    // The visible frame is 78 × 128 pixels inside the padded sprite cell.
    const float SevenDoorFramePixelHeight = 128f;
    const float SevenUndergroundDoorHalfWidth = SevenUndergroundDoorHeight * (78f / SevenDoorFramePixelHeight) * .5f;
    const int SevenDoorOpeningFirst = 4, SevenDoorOpenFirst = 16, SevenDoorFrameCount = 20;
    Sprite[] sevenDoorSprites;
    float[] sevenDoorDurations;
    int sevenDoorFrame;
    float sevenDoorFrameTime;
    bool sevenDoorNeedsKey;

    bool SevenUndergroundDoorOpening => sevenDoorFrame >= SevenDoorOpeningFirst && sevenDoorFrame < SevenDoorOpenFirst;
    bool SevenUndergroundDoorReady => sevenDoorOpen && !SevenUndergroundDoorOpening;

    void BuildSevenUndergroundDoor(SevenRoom room)
    {
        const string atlas = "UndergroundDoor/stage02-hidden-door-spritesheet";
        const float pixelsPerUnit = SevenDoorFramePixelHeight / SevenUndergroundDoorHeight;
        if (!LoadPixelFxAtlas(atlas, pixelsPerUnit, out sevenDoorSprites, out sevenDoorDurations) ||
            sevenDoorSprites.Length != SevenDoorFrameCount || System.Array.Exists(sevenDoorDurations, seconds => seconds <= 0))
            return;

        Vector2 placement = room.doorPosition;
        float floorY = float.NegativeInfinity;
        foreach (var floor in room.floors)
            if (placement.x >= floor.left && placement.x <= floor.right && floor.top <= placement.y)
                floorY = Mathf.Max(floorY, floor.top);
        // Close small gaps left by floor edits while retaining the authored interaction position.
        float baseY = placement.y - floorY <= .3f ? floorY : placement.y;
        room.doorVisual = new GameObject("地下暗門").AddComponent<SpriteRenderer>();
        room.doorVisual.transform.SetParent(room.root.transform, false);
        room.doorVisual.transform.position = new Vector3(placement.x, baseY, -1.35f);
        room.doorVisual.sprite = sevenDoorSprites[0];
    }

    void ResetSevenUndergroundDoor(SevenRoom room)
    {
        sevenDoorFrameTime = 0;
        sevenDoorNeedsKey = false;
        SetSevenUndergroundDoorFrame(room, sevenDoorOpen ? SevenDoorOpenFirst : 0);
    }

    void PlaySevenUndergroundDoorOpening()
    {
        sevenDoorFrameTime = 0;
        var room = SevenCurrent;
        SetSevenUndergroundDoorFrame(room, room.doorVisual != null ? SevenDoorOpeningFirst : SevenDoorOpenFirst);
    }

    void SetSevenUndergroundDoorFrame(SevenRoom room, int frame)
    {
        sevenDoorFrame = frame;
        if (room.doorVisual != null) room.doorVisual.sprite = sevenDoorSprites[frame];
    }

    void TickSevenUndergroundDoor(SevenRoom room, float dt)
    {
        if (room.doorVisual == null) return;
        sevenDoorFrameTime += dt;
        while (sevenDoorFrameTime + .000001f >= sevenDoorDurations[sevenDoorFrame])
        {
            sevenDoorFrameTime = Mathf.Max(0, sevenDoorFrameTime - sevenDoorDurations[sevenDoorFrame]);
            int next = sevenDoorFrame + 1;
            if (next == SevenDoorOpeningFirst) next = 0;
            else if (next == SevenDoorFrameCount) next = SevenDoorOpenFirst;
            SetSevenUndergroundDoorFrame(room, next);
        }
    }
}
