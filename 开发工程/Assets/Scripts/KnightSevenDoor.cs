using UnityEngine;

public partial class KnightLevel
{
    const float SevenStandingHeroScale = 1.5f;
    const float SevenUndergroundDoorHeight = 3.05f, SevenUndergroundDoorHalfWidth = 1.05f;
    const float SevenDoorOpeningSeconds = .8f;
    float sevenDoorOpeningRemaining;
    Material sevenDoorHinges;
    static readonly int DoorSwingId = Shader.PropertyToID("_Opening");

    bool SevenUndergroundDoorOpening => sevenDoorOpeningRemaining > 0;
    bool SevenUndergroundDoorReady => sevenDoorOpen && !SevenUndergroundDoorOpening;

    void BuildSevenUndergroundDoor(SevenRoom room)
    {
        var door = room.doorPosition;
        if (!DressSevenD1(room))
        {
            BuildSevenGateFrame(room, "D1 地下室", door.x, door.y, SevenGold);
            room.doorVisual = SevenBox(room, "D1 門板", door.x, door.y + 1.32f, .4f,
                1.72f, 2.64f, .25f, new Color(.43f, .32f, .18f));
        }
        float lampHeight = room.doorOpenArt == null ? 2.83f : 3.63f;
        room.doorLamp = SevenBox(room, "D1 鎖燈", door.x, door.y + lampHeight, -1.61f,
            .45f, .14f, .18f, SevenGold);
    }

    void ResetSevenUndergroundDoor(SevenRoom room)
    {
        sevenDoorOpeningRemaining = 0;
        TickSevenUndergroundDoor(room, 0);
    }

    void PlaySevenUndergroundDoorOpening()
    {
        sevenDoorOpeningRemaining = SevenDoorOpeningSeconds;
    }

    void TickSevenUndergroundDoor(SevenRoom room, float dt)
    {
        if (room.doorVisual == null) return;
        sevenDoorOpeningRemaining = Mathf.Max(0, sevenDoorOpeningRemaining - dt);
        float opening = sevenDoorOpen ? 1 - sevenDoorOpeningRemaining / SevenDoorOpeningSeconds : 0;
        if (room.doorOpenArt != null)
        {
            room.doorOpenArt.enabled = opening > 0;
            if (sevenDoorHinges != null) sevenDoorHinges.SetFloat(DoorSwingId, opening);
            else room.doorVisual.GetComponent<SpriteRenderer>().color = new Color(1, 1, 1, 1 - opening);
        }
        else room.doorVisual.position = new Vector3(room.doorPosition.x, room.doorPosition.y + 1.32f + 2.65f * opening, .4f);
        room.doorVisual.gameObject.SetActive(opening < 1);
        SevenColor(room.doorLamp, sevenDoorOpen ? SevenReady : SevenGold);
    }
}
