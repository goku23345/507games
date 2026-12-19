# Under the Mask

**[直接用瀏覽器遊玩](https://0zj-1.github.io/under-the-mask-play/?v=3.13.1)** · **[下載 Windows x64 版](https://github.com/goku23345/507games/releases/download/v3.13.1/UnderTheMask-v3.13.1-Windows-x64.zip)**

v3.13.1 ｜ ATB-507 小組作品

在未來香港的廢棄廠房裡，跟隨陳朗調查受損的實驗紀錄匣，找出通往 R-07 戰場的路。

- **網頁版** 支援鍵盤與觸控。首次載入需要下載遊戲資源，請等待載入條完成。
- **Windows 版** 將 ZIP 完整解壓至同一個資料夾，雙擊 `DodgeStudy.exe`。請保留旁邊的資料夾及 DLL，遊玩時無須安裝 Unity。
- **閃爍提示** 室內燈光及戰鬥特效含閃爍。

[版本說明與 SHA-256](https://github.com/goku23345/507games/releases/tag/v3.13.1) · [Unity 原工程](开发工程/) · [Mac 協作說明](开发工程/说明文档/Mac协作说明.md)

## 開發與編譯

Unity 工程版本為 `6000.6.9f1`。開啟 `开发工程`，載入 `Assets/Scenes/DodgeStudy.unity`。建置時保留地下關卡 `LowerPassage.unity`。

| 平台 | 建置方法 | 本版編譯環境 |
|---|---|---|
| WebGL | `BuildStudy.BuildWeb` | Unity 6000.6.9f1，Web Build Support |
| Windows x64 | `BuildStudy.BuildWindowsRelease` | Unity 6000.6.5f1，Windows Mono 模組，在獨立副本建置 |
| macOS 開發測試 | `BuildStudy.BuildExisting` | Unity 6000.6.9f1 |
