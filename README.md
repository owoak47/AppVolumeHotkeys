# AppVolumeHotkeys（快捷聲源混音器）

一款極輕量、免虛擬音效卡、純本機運行的 Windows 應用程式分組音量管理與全域快捷鍵工具，採用 **Apple Human Interface Guidelines (HIG)** 風格設計。

## 特色功能

- **零虛擬音效卡**：直接透過 Windows Core Audio API（WASAPI）控制各應用程式音量，不改變系統預設裝置、不產生多餘虛擬音效卡。
- **三組固定快捷鍵，永遠同時生效**：無須切換視窗或焦點，遊戲中隨時獨立調整三組音量。
- **零延遲背景音訊寫入**：使用獨立 MTA 背景執行緒處理音量寫入，拖曳滑桿 0ms 阻塞。
- **Apple HIG 現代介面**：支援 Windows 11 原生深色／淺色標題列、淺色／深色主題切換、圓角卡片、自繪蘋果滑桿、60fps 滑動膠囊分類切換（Segmented Control）與 macOS 風格細圓角自繪捲軸。
- **三合一防爆音保護**：
  - **全域安全上限鎖定**（可一鍵切換 `40% / 60% / 80% / 無上限`，滑桿附紅色上限刻度線）
  - **解除靜音／切換軌道 180ms 平滑漸入（Soft Fade-In）**，避免突發爆音或數位 pop 聲
  - **WASAPI 即時峰值自動壓限器（Auto Peak Limiter）**：每 35ms 偵測突發尖叫／隊友爆麥峰值，瞬間自動壓低並在 1.1 秒後平滑恢復
- **不搶焦點浮動 OSD**：全螢幕遊戲時按下快捷鍵只顯示半透明圓角音量條，絕不切出遊戲。
- **內附 Apple HIG UI Showcase**：`showcase/index.html` 為零外部依賴的完整蘋果風格互動展示頁（含淺色／深色切換與優化前後效能對比）。

## 預設快捷鍵

| 分類 | 調高 (+5%) | 調低 (-5%) | 一鍵靜音 | 預設自動歸類 |
| :--- | :---: | :---: | :---: | :--- |
| **全域音量** | `Ctrl + Num+` | `Ctrl + Num-` | `Ctrl + Num0` | Windows 系統預設主輸出裝置 |
| **遊戲** | `Ctrl + Num4` | `Ctrl + Num1` | `Ctrl + Num7` | 所有其他遊戲與發聲程式 |
| **媒體** | `Ctrl + Num5` | `Ctrl + Num2` | `Ctrl + Num8` | Chrome / Edge / Firefox / Brave / Spotify / PotPlayer / VLC 等 |
| **聊天** | `Ctrl + Num6` | `Ctrl + Num3` | `Ctrl + Num9` | Discord / LINE / TeamSpeak / Teams / Zoom 等 |

## 建置方式

使用 Windows 內建的 .NET Framework 4.x `csc.exe` 即可一鍵編譯，無需安裝 Visual Studio 或任何第三方套件：

```powershell
.\build.ps1
```

編譯完成後直接執行 `AppVolumeHotkeys.exe`（加上 `--show` 參數可在啟動時立即開啟主視窗）。
