# WeWallpaper for Gemini

**非官方工具。不是 Google 或 Wallpaper Engine 製作，也沒有得到他們的背書。**

在 Windows 11 上，讓動態桌布在 Gemini app 後面播放。[English](README.md)

WeWallpaper for Gemini 會把 Wallpaper Engine 的桌布（場景、影片或網頁）或你自己的圖片放在 Gemini 視窗正後方，並讓這個視窗變成半透明。它不會改動 Gemini 或 Wallpaper Engine 的任何檔案或程式碼。

![後面有桌布的示範視窗](docs/behind.png)

*用示範視窗代替 Gemini，不透明度 65%。*

![桌布庫和幾張圖片](docs/library.zh-TW.png)

![設定](docs/settings.zh-TW.png)

## 需要什麼

- 64 位元的 Windows 11 電腦，和 [Windows 版 Gemini app](https://gemini.google/desktop)
- 動態桌布需要 [Wallpaper Engine](https://www.wallpaperengine.io)。沒有的話，也可以用自己的 jpg 和 png 圖片。

## 安裝

1. 從 [Releases](https://github.com/GiaoShou66/we-wallpaper-gemini/releases/latest) 下載 `WeWallpaperGemini-Setup-<版本>.exe`。
2. 執行它。不需要系統管理員權限，會裝到 `%LOCALAPPDATA%\Programs\WeWallpaperGemini`。
3. 照著開啟的視窗完成三個步驟。

它可以和 [WeWallpaper for Claude](https://github.com/GiaoShou66/we-wallpaper) 一起使用。兩個 app 各有自己的設定、快速鍵和桌布。

### Windows 可能會警告你

安裝程式還沒有程式碼簽章，所以 Windows 不認識它，可能會顯示「Windows 已保護您的電腦」。繼續之前，請先確認這個檔案是 GitHub 用這裡的原始碼建置的。使用 [GitHub CLI](https://cli.github.com)：

```powershell
gh attestation verify .\WeWallpaperGemini-Setup-<版本>.exe --repo GiaoShou66/we-wallpaper-gemini
```

檢查通過後，按「其他資訊」和「仍要執行」就會開始安裝。檢查失敗就刪掉檔案。

智慧型應用程式控制可能會完全擋下這個 app。這時請等有簽章的版本，並讓智慧型應用程式控制和 Defender 保持開啟。

## Plugin

沒有 plugin，app 也能用。plugin 會在 Antigravity、Antigravity CLI（`agy`）和 Gemini CLI 加上 `/wallpaper` 指令。它需要 [Node.js](https://nodejs.org) 20 以上的版本。

Antigravity 和 `agy`：

```powershell
agy plugin install https://github.com/GiaoShou66/we-wallpaper-gemini/tree/main/plugin
```

Gemini CLI：

```powershell
gemini extensions install https://github.com/GiaoShou66/we-wallpaper-gemini
```

然後開一個新的 session，輸入 `/wallpaper next`，或直接說「換下一張 Gemini 桌布」。所有指令都寫在 [plugin 的 README](plugin/README.md#use)（英文）。

Google 還沒有開放其他人為 Gemini app 本身做 plugin。在 Gemini app 裡，請用快速鍵或系統匣圖示。

## 使用

- **桌布庫：** 點一張桌布，再按「套用」。「加入圖片…」可以加入自己的圖片。
- **設定：** 不透明度 40 到 100%、聲音、跟隨桌面、快速鍵、開機時自動啟動。
- **狀態：** 哪些程式在執行、最近的錯誤。畫面不對勁時，按這裡的「重設 Gemini 視窗」。
- **Ctrl+Alt+G** 開關桌布。
- 關掉視窗後，app 還在系統匣。在系統匣選單選「結束」才會停止，並讓 Gemini 回到 100%。

如果 Gemini 最大化時桌布不動了：在 Wallpaper Engine 開啟「設定 > 效能」，把「其他應用程式視窗最大化顯示時」改成「保持執行」。

## 更新

- **app：** 下載新的安裝程式並執行。它會關掉執行中的 app、換成新版再重新啟動，你的設定會保留。app 不會連上網路，「檢查更新」只會用瀏覽器開啟 Releases 頁面。
- **plugin：** 再執行一次 `agy plugin install` 指令。Gemini CLI 請用 `gemini extensions update we-wallpaper-gemini`

## 解除安裝

- **app：** Windows 設定 > 應用程式 > 已安裝的應用程式 > WeWallpaper for Gemini > 解除安裝。它會讓 Gemini 回到 100%、停止 app 並移除開機啟動項目，也會問你要不要一起刪除設定。
- **plugin：** `agy plugin uninstall we-wallpaper-gemini` 或 `gemini extensions uninstall we-wallpaper-gemini`

如果 app 被強制關閉後 Gemini 還是半透明，再啟動一次 app 就好，它啟動時會修復視窗。

## 限制

- Windows 會讓整個 Gemini 視窗變淡，所以文字也會變淡。調高不透明度會比較清楚，深色主題也有幫助：在 Gemini 打開 Settings > Theme，選 Dark。
- 用 Alt+Space 和 Alt+G 開啟的小聊天視窗沒有桌布。
- Wallpaper Engine 要在執行中，才能顯示它的桌布。不支援「應用程式」類型的桌布。
- 聲音關閉時，網頁桌布會在 Windows 的音量混音器裡被靜音。這時桌面上新開的網頁桌布也會一起靜音，直到 Gemini 後面那張關閉。
- 這個版本是為 Gemini app 1.29 做的。如果 Gemini 更新後出問題，請開 [issue](https://github.com/GiaoShou66/we-wallpaper-gemini/issues)。

## 它會動到什麼

- **Gemini：** 只用一般的 Windows 功能改視窗的不透明度。不注入程式碼、不改檔案、不開除錯連接埠，也不讀你的對話。
- **檔案：** 設定、狀態、紀錄和小預覽圖，都在 `%USERPROFILE%\.we-wallpaper-gemini`。
- **網路：** 完全不連線，也沒有遙測。
- **agent 看得到什麼：** 使用 plugin 時，桌布的名稱會成為對話的一部分，檔案路徑不會。

## 自己建置

請看[英文說明](README.md#build-it-yourself)。

## 致謝

這個 app 以 [WeWallpaper for Claude](https://github.com/GiaoShou66/we-wallpaper) 為基礎。下面的專案示範了怎麼把桌布放在 AI app 的視窗後面。它們都使用 MIT 授權，授權聲明可以在 app 的「關於 > 授權」看到：

- [ClaudeWEBg](https://github.com/GenjiM1n4moto/ClaudeWEBg)，(c) 2026 NQK923 和 ClaudeWEBg contributors
- [live-backdrop](https://github.com/marcossimo/live-backdrop)，(c) 2026 marcossimo 和 Live Backdrop contributors
- [Claude-Wallpaper](https://github.com/Youzi0821/Claude-Wallpaper)，(c) 2026 Youzi0821

## 授權

[MIT](LICENSE)
