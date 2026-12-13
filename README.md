# 瘸哥桌寵 · Crip Bro Pet

一杯咖啡、一個讚，還有招牌尷尬笑。瘸哥會沿著 Windows 主螢幕的工作區底部散步，走到邊緣就回頭。

![瘸哥往左和往右走的六個動作](docs/pet-preview.png)

**[下載 Windows 免安裝版](https://github.com/GwinL/crip-bro-pet/releases/latest/download/CripBroPet.exe)** · [版本與校驗碼](https://github.com/GwinL/crip-bro-pet/releases/latest) · [安裝指南](INSTALL.md)

下載後雙擊 `CripBroPet.exe`。右鍵點瘸哥可以暫停、繼續走路或關閉。透明視窗會保持在最上層。程式離線運作，不需要帳號、AI 或管理員權限。

## 請電腦上的 AI 助手協助

> 請依照 https://github.com/GwinL/crip-bro-pet/blob/main/INSTALL.md 下載最新正式版瘸哥桌寵，驗證 SHA-256 後建立桌面捷徑並啟動。

## 從原始碼建置

在裝有 .NET Framework 4.8 的 64 位元 Windows 上，先關閉此目錄下執行中的桌寵，再從專案根目錄開啟 PowerShell 執行

```powershell
.\build.ps1 -Test
```

程式輸出至 `dist/CripBroPet.exe`。測試會檢查移動邊界與轉向，並輸出 `dist/pet-preview.png`。

桌面漫遊的設計靈感來自 [dsh-pet](https://github.com/GwinL/dsh-pet)。本專案使用 C# 和 WPF 獨立執行。
