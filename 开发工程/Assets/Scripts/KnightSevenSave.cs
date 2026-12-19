using System;
using System.IO;
using UnityEngine;

public partial class KnightLevel
{
    const int SevenAutomaticSlot = 0, SevenSlotCount = 4, SevenMaximumGel = 3;
    const int SevenArchive = 1, SevenFootage = 2, SevenSample = 4;
    enum SevenCheckpoint { Entrance = 1, TutorialLanding, Underground, BossDoor, Complete }

    [Serializable]
    sealed class SevenSnapshot
    {
        public int version = 2, health, gel, evidence, lessons, coinMask, mapStage;
        public SevenCheckpoint checkpoint;
        public SevenDifficulty difficulty;
        // Retain v2 save field names. "key" is the staff ID and keyReturn is the walk back to D1.
        public bool key, door, keyReturn;
        public int clearedRooms, whiteboxSeen;
        public string[] mapPickups, returnDefeated;
        public string mapPoint;
        public long savedAt;
    }

    SevenSnapshot sevenCheckpoint;
    int sevenGel = 1, sevenEvidence, sevenLessons;
    bool sevenDirty;
    string sevenTestSaveFolder;
    string SevenSaveFolder => sevenIsolatedData ? sevenTestSaveFolder :
        Path.Combine(Application.persistentDataPath, "NeonDistrict");
    string SevenSlotPath(int slot) => Path.Combine(SevenSaveFolder, "slot-" + slot + ".json");

    SevenSnapshot ReadSevenSlot(int slot, out bool unreadable)
    {
        unreadable = false;
        try
        {
            string path = SevenSlotPath(slot);
            if (File.Exists(path))
            {
                var snapshot = JsonUtility.FromJson<SevenSnapshot>(File.ReadAllText(path));
                if (ValidSevenSnapshot(snapshot)) return snapshot;
                unreadable = true;
            }
            else if (slot == SevenAutomaticSlot && !sevenIsolatedData)
            {
                int old = PlayerPrefs.GetInt(SevenSaveKey, 0);
                if (old == 1 || old == 2)
                {
                    var legacy = MakeSevenSnapshot(old == 1 ? SevenCheckpoint.BossDoor : SevenCheckpoint.Complete, 1, true);
                    legacy.difficulty = SevenDifficulty.Hard;
                    legacy.evidence = old == 2 ? SevenArchive | SevenFootage | SevenSample : SevenArchive;
                    legacy.savedAt = 1;
                    return legacy;
                }
            }
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
        {
            unreadable = true;
        }
        return null;
    }

    bool ValidSevenSnapshot(SevenSnapshot snapshot) => snapshot != null && snapshot.version == 2 &&
        (snapshot.difficulty is SevenDifficulty.Hard or SevenDifficulty.Easy or SevenDifficulty.Nightmare) &&
        snapshot.checkpoint >= SevenCheckpoint.Entrance && snapshot.checkpoint <= SevenCheckpoint.Complete &&
        snapshot.health > 0 && snapshot.health <= tuning.playerHP && snapshot.gel >= 0 && snapshot.gel <= SevenMaximumGel &&
        snapshot.coinMask >= 0 && snapshot.coinMask < (1 << SevenCoinTotal) &&
        snapshot.savedAt > 0 && snapshot.savedAt <= DateTime.MaxValue.Ticks &&
        (snapshot.checkpoint < SevenCheckpoint.Underground || snapshot.key && snapshot.door);

    bool WriteSevenSlot(int slot, SevenSnapshot snapshot)
    {
        string file = SevenSlotPath(slot);
        string pending = file + ".tmp";
        try
        {
            Directory.CreateDirectory(SevenSaveFolder);
            File.WriteAllText(pending, JsonUtility.ToJson(snapshot));
            if (File.Exists(file)) File.Replace(pending, file, null);
            else File.Move(pending, file);
            Debug.Log($"SEVEN_SAVE slot={slot} checkpoint={snapshot.checkpoint}");
            return true;
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            Debug.LogWarning($"SEVEN_SAVE_FAILED slot={slot} {error.GetType().Name}");
            return false;
        }
    }

    SevenSnapshot MakeSevenSnapshot(SevenCheckpoint checkpoint, int gel, bool unlock = false) =>
        new SevenSnapshot
        {
            checkpoint = checkpoint, difficulty = sevenDifficulty, gel = gel, health = tuning.playerHP,
            key = unlock || sevenHasIdCard, door = unlock || sevenDoorOpen,
            keyReturn = sevenHasIdCard && !sevenDoorOpen && checkpoint < SevenCheckpoint.Underground,
            clearedRooms = sevenClearedRooms, whiteboxSeen = sevenWhiteboxSeen,
            evidence = sevenEvidence, lessons = sevenLessons, coinMask = sevenCoinMask,
            mapPickups = new System.Collections.Generic.List<string>(sevenMapPickups).ToArray(),
            returnDefeated = new System.Collections.Generic.List<string>(sevenReturnDefeated).ToArray(),
            savedAt = DateTime.UtcNow.Ticks
        };

    bool SaveSevenCheckpoint(SevenCheckpoint checkpoint, int gel)
    {
        if (sevenCheckpoint != null && checkpoint < sevenCheckpoint.checkpoint) return true;
        return WriteSevenAutomaticCheckpoint(MakeSevenSnapshot(checkpoint, gel));
    }

    bool SaveSevenPlacedCheckpoint(SevenMapSavePoint point)
    {
        SevenCheckpoint checkpoint = sevenCheckpoint.checkpoint;
        if (sevenStage == 6)
        {
            bool atUpperExit = point.position.x >= sevenLiftExitX + .35f && point.position.y >= sevenUpperY - .05f;
            checkpoint = sevenSaved || sevenBossSave == null && atUpperExit && SevenClear()
                ? SevenCheckpoint.BossDoor : SevenCheckpoint.Underground;
        }
        var next = MakeSevenSnapshot(checkpoint, SevenMaximumGel);
        next.mapStage = sevenStage;
        next.mapPoint = point.id;
        if (!WriteSevenAutomaticCheckpoint(next)) return false;
        sevenSaved = checkpoint >= SevenCheckpoint.BossDoor;
        sevenRoomRespawn = CaptureRoomRetry(point.position, sevenRoomEntry.travel);
        return true;
    }

    bool WriteSevenAutomaticCheckpoint(SevenSnapshot next)
    {
        if (!WriteSevenSlot(SevenAutomaticSlot, next)) return false;
        sevenGel = next.gel;
        sevenCheckpoint = next;
        sevenDirty = false;
        return true;
    }

    SevenSnapshot MostRecentSevenSave()
    {
        SevenSnapshot best = null;
        for (int slot = 0; slot < SevenSlotCount; slot++)
        {
            var candidate = ReadSevenSlot(slot, out _);
            if (candidate != null && (best == null || candidate.savedAt > best.savedAt)) best = candidate;
        }
        return best;
    }

    bool CanSaveSevenManually()
    {
        if (sevenCheckpoint == null || !grounded || sevenCutTime > 0 || sevenHitStop > 0 ||
            atk >= 0 || roll >= 0 || sevenParry >= 0 || sevenShots.Count > 0 || hp <= 0) return false;
        switch (sevenStage)
        {
            case 1: return !SevenOutskirtsControlLocked && !SevenUnderTunnel(SevenCurrent);
            case 2: return x < 5f || x > 29.3f;
            case 3:
            case 4: return SevenClear();
            case 5: return true;
            case 6: return x < sevenLiftExitX - 5.2f || SevenClear();
            default: return sevenComplete;
        }
    }

    bool SaveSevenManually(int slot)
    {
        if (slot <= SevenAutomaticSlot || slot >= SevenSlotCount || !CanSaveSevenManually()) return false;
        var snapshot = MakeSevenSnapshot(sevenCheckpoint.checkpoint, SevenMaximumGel);
        snapshot.health = sevenCheckpoint.health;
        snapshot.mapStage = sevenCheckpoint.mapStage;
        snapshot.mapPoint = sevenCheckpoint.mapPoint;
        if (!WriteSevenSlot(slot, snapshot)) return false;
        sevenGel = SevenMaximumGel;
        sevenRoomRespawn.inventory.gel = SevenMaximumGel;
        sevenCheckpoint = snapshot;
        sevenDirty = false;
        return true;
    }

    string SevenSnapshotLabel(SevenSnapshot snapshot)
    {
        if (snapshot.mapStage >= 1 && snapshot.mapStage <= SevenMapCatalog.StageCount && !string.IsNullOrEmpty(snapshot.mapPoint))
            return $"{snapshot.mapStage:00} {SevenMapStageName(snapshot.mapStage)} · 存檔點";
        if (snapshot.keyReturn) return "05 值班室 · 步行返程";
        switch (snapshot.checkpoint)
        {
            case SevenCheckpoint.Entrance: return "01 城郊入口";
            case SevenCheckpoint.TutorialLanding: return "02 搬運區入口";
            case SevenCheckpoint.Underground: return "06 地下安全區";
            case SevenCheckpoint.BossDoor: return "06 Boss 門前";
            default: return "Demo 已完成";
        }
    }

    void LoadSevenSnapshot(SevenSnapshot snapshot, bool showResult)
    {
        if (showResult && SevenGlitchesIntoPlay)
        {
            BeginSevenScreenGlitch(() => LoadSevenSnapshot(snapshot, true));
            return;
        }
        sevenCheckpoint = snapshot;
        sevenDifficulty = snapshot.difficulty;
        sevenGel = snapshot.gel;
        sevenEvidence = snapshot.evidence;
        sevenLessons = snapshot.lessons;
        RestoreSevenMapPickups(snapshot.mapPickups);
        RestoreSevenCoins(snapshot.coinMask);
        sevenClearedRooms = snapshot.clearedRooms;
        RestoreSevenReturnDefeated(snapshot.returnDefeated);
        if (snapshot.key) sevenClearedRooms |= (1 << 2) | (1 << 3) | (1 << 4);
        sevenWhiteboxSeen = snapshot.whiteboxSeen;
        sevenHasIdCard = snapshot.key;
        sevenDoorOpen = snapshot.door;
        sevenComplete = snapshot.checkpoint == SevenCheckpoint.Complete;
        SevenMapSavePoint point = null;
        if (!sevenComplete && snapshot.mapStage >= 1 && snapshot.mapStage <= SevenMapCatalog.StageCount &&
            !string.IsNullOrEmpty(snapshot.mapPoint))
            point = sevenRooms[snapshot.mapStage - 1]?.savePoints.Find(candidate => candidate.id == snapshot.mapPoint);
        sevenSaved = snapshot.checkpoint >= SevenCheckpoint.BossDoor && (sevenComplete || sevenBossSave != null || point != null);
        sevenCompletionWriteFailed = false;
        sevenDirty = false;
        started = true;
        sevenCutTime = 0;
        hp = snapshot.health;
        int room = snapshot.checkpoint == SevenCheckpoint.Entrance ? 1 :
            snapshot.checkpoint == SevenCheckpoint.TutorialLanding || sevenComplete ? 2 : 6;
        bool resumeKeyReturn = snapshot.keyReturn && snapshot.key && !snapshot.door &&
            snapshot.checkpoint < SevenCheckpoint.Underground;
        OpenSevenRoom(point != null ? snapshot.mapStage : resumeKeyReturn ? SevenReturnLast : room,
            resumeKeyReturn ? SevenPortalTravel.ReturnRight : SevenPortalTravel.Forward);
        if (point != null) PlaceSevenPlayer(point.position.x, point.position.y);
        else if (resumeKeyReturn) PlaceSevenKeyReturn();
        sevenRoomRespawn = CaptureRoomRetry(new Vector2(x, y), sevenRoomEntry.travel);
        if (sevenStage == 6 && sevenSaved)
        {
            sevenRoomEntry.spawn = new Vector2(SevenCurrent.startX, SevenCurrent.startY);
            sevenRoomEntry.saved = false;
            sevenRoomEntry.inventory.clearedRooms &= ~(1 << sevenStage);
        }
        SetSevenScreen(sevenComplete && showResult ? SevenScreen.Results : SevenScreen.Play);
        if (!sevenComplete) sevenDirectionCueTime = SevenDirectionCueDuration;
    }

    void PlaceSevenKeyReturn()
    {
        PlaceSevenPlayer(SevenCurrent.recorder.position.x, SevenArchiveGroundY());
    }

    void UseSevenGel()
    {
        if (R07ControlLocked || R07PhaseLocked) return;
        if (sevenGel <= 0) { SevenMessage("凝膠已用盡。"); return; }
        if (hp >= tuning.playerHP) { SevenMessage("生命已滿。"); return; }
        sevenGel--;
        int heal = Mathf.Min(tuning.playerHP - hp, 35);
        hp += heal;
        PlaySevenHealEffects();
        sevenDirty = true;
        SevenSound(SevenTone.Heal);
        SevenMessage($"已使用恢復凝膠 · 生命＋{heal}", SevenNotice.Recovery);
    }
}
