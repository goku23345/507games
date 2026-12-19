using UnityEngine;

public partial class KnightLevel
{
    // The card is still in the recorder until the player acknowledges Chen's last line.
    const float RecorderWidth = 1.35f;
    Sprite recorderSprite;
    Texture2D recorderProjection, recorderChen, staffCard;
    float recorderSwitchAt, recorderEjectAt = float.NegativeInfinity;
    bool recorderSpeakerChanged;
    static readonly Rect RecorderBack = new Rect(690, 626, 110, 46);
    static readonly Rect RecorderNext = new Rect(802, 626, 165, 46);

    // Keep the evidence reader and on-screen playback on the same four dated recordings.
    readonly struct RecorderLine
    {
        public readonly int part;
        public readonly string first, second;
        public readonly bool chimes;
        public RecorderLine(int part, string first, string second = null, bool chimes = false)
        {
            this.part = part;
            this.first = first;
            this.second = second;
            this.chimes = chimes;
        }
    }

    static class Recording
    {
        internal static readonly string[] Dates = { "03.07  09:00", "03.22  14:30", "04.19  06:40", "05.04  23:26" };
        internal static readonly string[] Names = { "首次接入", "延遲反應", "緊急停機", "轉運補記" };
        internal static readonly RecorderLine[] Lines =
        {
            new RecorderLine(0, "咦，這是……紀錄匣？", "都摔成這樣了，還能播嗎？"),
            new RecorderLine(1, "三月七日，上午九時。記錄員，蘇岑。", "明▒能源，源質回收試驗。編號 R-07。"),
            new RecorderLine(1, "首次接入機械右臂。握拳，開始抽取。", "五秒後鬆手，讀數立即歸零。"),
            new RecorderLine(1, "受試者要求下次由他自己按緊急停機掣。", "申請已提交。"),
            new RecorderLine(2, "三月二十二日，第▌░次試驗。", "今天第一次出現延遲。"),
            new RecorderLine(2, "他鬆開右手，源質還在流入。三秒後才停。", "換了感應器，結果一樣。"),
            new RecorderLine(2, "停機掣的申請被駁回了。", "我把這三秒的數據附上，再交一次。"),
            new RecorderLine(3, "四月十九日，六時░╳分。樣本已經抽空了。", "回收量還在升……儲存槽的源質在倒流。"),
            new RecorderLine(3, "我叫他鬆手。他把右手舉到玻璃前面。", "五根手指，早就全張開了。"),
            new RecorderLine(3, "六時四十二分，切斷外接電源。", "觀▒期間未檢出能源輸出。試驗中止。"),
            new RecorderLine(4, "五月四日，城郊舊處理站。", "補錄 R-07 的交接情░╳"),
            new RecorderLine(4, "轉運單上蓋着「報廢」。可我聽得很清楚。", "對講機那頭說……休眠艙準備好了。"),
            new RecorderLine(4, "二十三時▒╳分，B 區轉運台響了兩聲。", "地燈從中間往外亮，運輸箱就消失了。", chimes: true),
            new RecorderLine(4, "R-07 已送離本站。接收單位是……", "▌░╳……九號收容……▒╳▌"),
            new RecorderLine(0, "……連停下來，都得先寫申請？")
        };
    }
    static RecorderLine[] RecorderLines => Recording.Lines;

    static string[] BuildRecorderEvidence()
    {
        var pages = new string[Recording.Dates.Length];
        for (int i = 0; i < pages.Length; i++)
        {
            pages[i] = Recording.Dates[i] + "　" + Recording.Names[i];
            foreach (var line in Recording.Lines)
                if (line.part == i + 1) pages[i] += "\n" + line.first + "\n" + line.second;
        }
        return pages;
    }

    void LoadRecorderArt()
    {
        recorderSprite = Resources.Load<Sprite>("Recorder/Recorder");
        recorderChen = Resources.Load<Texture2D>("Recorder/Chen");
        recorderProjection = Resources.Load<Texture2D>("Recorder/Projection");
        staffCard = Resources.Load<Texture2D>("Recorder/StaffID");
    }

    void FinishRecorder()
    {
        if (sevenHasIdCard) return;
        sevenHasIdCard = true;
        sevenEvidence |= SevenArchive;
        sevenDirty = sevenBacktracking = true;
        ResetSevenActors(SevenCurrent, (sevenClearedRooms & (1 << sevenStage)) != 0);
        sevenDirectionCueTime = SevenDirectionCueDuration;
        sevenRoomRespawn = CaptureRoomRetry(new Vector2(x, y), SevenPortalTravel.ReturnRight);
        recorderEjectAt = clock;
        SevenSound(SevenTone.Pickup);
        SevenMessage("已取得蘇岑的員工 ID 卡。");
        Debug.Log("SEVEN_ID_CARD_RECEIVED");
    }

    void DismissRecorderOrDoor()
    {
        sevenBriefing = SevenBriefing.None;
        ClearSevenBufferedActions();
    }

    void SetRecorderLine(int next)
    {
        recorderSpeakerChanged = next != sevenArchivePage &&
            (RecorderLines[next].part == 0) != (RecorderLines[sevenArchivePage].part == 0);
        sevenArchivePage = next;
        recorderSwitchAt = Time.unscaledTime;
        if (RecorderLines[next].chimes) StartCoroutine(RecorderChimes());
    }

    System.Collections.IEnumerator RecorderChimes()
    {
        SevenSound(SevenTone.WorldCue);
        yield return new WaitForSecondsRealtime(.24f);
        if (sevenBriefing == SevenBriefing.Archive) SevenSound(SevenTone.WorldCue);
    }

    void RewindRecorder() => SetRecorderLine(Mathf.Max(0, sevenArchivePage - 1));

    bool HandleRecorderNavigation()
    {
        if (TouchActive(TouchAction.Rewind) || Input.GetKeyDown(KeyCode.R) ||
            Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(SevenPadCrouch))
        {
            RewindRecorder();
            return true;
        }
        if (!Input.GetMouseButtonDown(0) || TouchActive(TouchAction.Use)) return false;
        Vector3 pointer = Input.mousePosition;
        var pos = new Vector2(pointer.x * 1280 / Screen.width, 720 - pointer.y * 720 / Screen.height);
        if (sevenArchivePage > 0 && RecorderBack.Contains(pos)) RewindRecorder();
        else if (RecorderNext.Contains(pos)) AdvanceSevenBriefing();
        else return false;
        return true;
    }

    // 4 x 4 pixel-art sheet. The last six frames have a broken signal.
    void DrawRecorderSignal(Rect area, float t, bool damaged, float strength)
    {
        int frameIndex = Mathf.FloorToInt(t * 9) % (damaged ? 6 : 10) + (damaged ? 10 : 0);
        var uv = new Rect((frameIndex % 4) * .25f, (3 - frameIndex / 4) * .25f, .25f, .25f);
        GUI.color = new Color(1, 1, 1, strength);
        GUI.DrawTextureWithTexCoords(NeonPaintRect(area), recorderProjection, uv);
        GUI.color = Color.white;
        NeonFill(new Rect(area.x + area.width * .13f, area.yMax, area.width * .74f, 2), NeonOpacity(NeonCyan, strength));
    }

    void DrawRecorderBeacon(Vector3 origin)
    {
        var p = cam.WorldToViewportPoint(origin);
        if (p.z <= 0 || p.x < -.1f || p.x > 1.1f) return;
        float unit = 360f / cam.orthographicSize;
        float cx = p.x * 1280, top = (1 - p.y) * 720 - RecorderWidth * .15f * unit;
        float height = 2.63f * unit;
        float t = clock;
        float bob = unit * (.35f + .08f * Mathf.Sin(t * 2.45f));
        var face = new Rect(cx - height * .415f, top - height - bob, height * .83f, height);
        bool drop = t % 2.87f < .15f || t % 4.39f < .095f;
        float power = (sevenHasIdCard ? .45f : 1f) * (drop ? .36f : .9f + .10f * Mathf.Sin(t * 7f));
        for (int i = 0; i < 9; i++)
        {
            float half = unit * (.34f + .065f * i);
            NeonFill(new Rect(cx - half, top - (i + 1) * bob / 9, 2 * half, bob / 9 + 1),
                new Color(.09f, .74f, 1, (.35f - .028f * i) * power));
        }
        bool damaged = drop || t % 1.87f < .29f;
        DrawRecorderSignal(face, t, damaged, power);
        if (!sevenHasIdCard)
        {
            DrawRecorderSignal(face, t, damaged, power * .62f);
            bool onLeft = face.xMax > 1210;
            float bx = onLeft ? face.xMin - 53 : face.xMax - 5, by = face.y + 4;
            NeonCutRect(new Rect(bx, by, 58, 32), NeonCyan, 6);
            NeonCutRect(new Rect(bx + 2, by + 2, 54, 28), NeonPanel, 5);
            for (int j = 0; j < 4; j++)
                NeonFill(new Rect(bx + (onLeft ? 39 + 3 * j : 10 - j), by + 32 + j * 2, 9 - 2 * j, 2), NeonCyan);
            for (int i = 0; i < 3; i++)
                NeonFill(new Rect(bx + 14 + i * 12, by + 13, 6, 6),
                    Mathf.FloorToInt(t * 3) % 3 == i ? Color.white : NeonCyan);
        }
        float since = clock - recorderEjectAt;
        if (sevenHasIdCard && since >= 0 && since < 1.6f)
        {
            float lift = Mathf.SmoothStep(0, 1, since / .36f);
            var card = new Rect(cx - 33, top - 78 - lift * 52, 66, 43);
            NeonTexture(card, staffCard, NeonOpacity(Color.white, Mathf.Clamp01((1.6f - since) * 3)));
        }
        else if (sevenRecorderPromptPower > 0)
            DrawSevenWorldPrompt(origin + Vector3.up * 3.35f, sevenRecorderPromptPower,
                sevenHasIdCard ? "重播紀錄" : "播放紀錄", SevenGameKey("F"));
    }

    void DrawSevenArchive(string key)
    {
        var line = RecorderLines[sevenArchivePage];
        bool chen = line.part == 0;
        bool last = sevenArchivePage == RecorderLines.Length - 1;
        float t = Time.unscaledTime;
        float transition = recorderSpeakerChanged ? Mathf.SmoothStep(0, 1, (t - recorderSwitchAt) / .33f) : 1;
        float focus = chen ? transition : 1 - transition;
        SevenShade(.57f);
        NeonCutRect(new Rect(42, 474, 1196, 216), new Color32(100, 151, 202, 230), 15);
        NeonCutRect(new Rect(44, 476, 1192, 212), new Color32(10, 14, 37, 248), 14);
        Color accent = chen ? new Color32(255, 159, 219, 255) : new Color32(124, 228, 255, 255);
        float size = Mathf.Lerp(261, 308, focus);
        GUI.color = Color.Lerp(new Color(.41f, .40f, .48f), Color.white, focus);
        var heroBox = new Rect(28 + 8 * focus, 685 - 1.07f * size, size, 1.07f * size);
        GUI.DrawTextureWithTexCoords(NeonPaintRect(heroBox), recorderChen, new Rect(.299f, .649f, .41f, .293f));
        GUI.color = Color.white;
        float height = 352 - 76 * focus;
        DrawRecorderSignal(new Rect(945 + 49 * focus, 665 - height, height * .83f, height), t,
            chen || sevenArchivePage == RecorderLines.Length - 2 || t % 3.1f < line.part * .075f, 1f - .67f * focus);
        NeonFill(new Rect(350, 502, 4, 21), accent);
        NeonLabel(new Rect(366, 488, 110, 48), chen ? "陳朗" : "蘇岑", 26, accent);
        if (!chen)
        {
            NeonLabel(new Rect(437, 494, 172, 38), "實驗記錄員", 15, NeonMuted);
            NeonLabel(new Rect(634, 493, 296, 40), Recording.Dates[line.part - 1] + "   " +
                Recording.Names[line.part - 1], 16, NeonInk, TextAnchor.MiddleRight);
            for (int i = 1; i <= 4; i++)
                NeonFill(new Rect(350 + (i - 1) * 27, 647, 23, 4), i == line.part ? NeonCyan : NeonEdge);
            NeonLabel(new Rect(475, 631, 136, 36), $"0{line.part} / 04", 16, NeonMuted);
        }
        NeonLabel(new Rect(350, 538, 587, 39), line.first, 23, NeonInk);
        NeonLabel(new Rect(350, 578, 587, 39), line.second, 23, NeonInk);
        if (!chen)
        {
            float offset = Mathf.Floor(t * 3) % 7 * 54;
            NeonFill(new Rect(354 + offset, 553 + (sevenArchivePage % 2) * 40, 82, 1), NeonOpacity(NeonCyan, .62f));
        }
        if (sevenArchivePage > 0)
            NeonLabel(RecorderBack, sevenControllerCues ? "LB  倒帶" : "◀◀ 倒帶", 16, NeonMuted, TextAnchor.MiddleCenter);
        string next = last ? (sevenHasIdCard ? "結束重播" : "結束播放") : chen ? "播放紀錄" :
            RecorderLines[sevenArchivePage + 1].part != line.part ? "繼續" : "下一句";
        NeonLabel(RecorderNext, $"{key}   {next}  ▶", 19, accent, TextAnchor.MiddleCenter);
    }
}
