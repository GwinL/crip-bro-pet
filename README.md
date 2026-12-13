# 瘸哥桌寵 · Crip Bro Pet

一杯咖啡、一個讚，還有招牌尷尬笑。瘸哥會沿著 Windows 主螢幕的工作區底部散步，走到邊緣就回頭。

![瘸哥走路、比讚、甩飛、摔趴、起身及拄拐杖的動作](docs/pet-preview.png)

**[下載 Windows 免安裝版](https://github.com/GwinL/crip-bro-pet/releases/latest/download/CripBroPet.exe)** · [版本與校驗碼](https://github.com/GwinL/crip-bro-pet/releases/latest) · [安裝指南](INSTALL.md)

下載後雙擊 `CripBroPet.exe`。右鍵點瘸哥可以暫停、繼續走路或關閉。透明視窗會保持在最上層。程式離線運作，不需要帳號、AI 或管理員權限。

## V0.3.0 自主活動

![待機張望、眨眼、發呆嘆氣和喝咖啡](docs/daily-preview.png)

瘸哥先散步，接著自己挑下一個動作。右鍵「暫停自主活動」可以讓他留在原地，仍可點擊或拖曳。

| 動作 | 抽選權重 | 時間 |
| --- | ---: | ---: |
| 走路 | 25 | 10～25 秒 |
| 待機、眨眼與張望 | 15 | 5～10 秒 |
| 放空、嘆氣再回神 | 15 | 5～15 秒 |
| 喝咖啡 | 10 | 4～8 秒 |

每次從可用的動作按權重抽選，排除剛做完的動作。喝下咖啡後有 30 秒冷卻。杯數只在本次執行期間記錄。暫停、拖曳、摔倒和拄拐杖期間不推進自主活動計時。

## 互動

- 左鍵點一下，瘸哥會彈一下，對你尷尬笑、比讚。
- 按住左鍵拖曳。靠近地面停一下再放手，就能輕放。快速移動時放手可以甩出去，碰到工作區邊緣會反彈。
- 從高處摔下或用力撞牆，瘸哥會趴地、撐起身來、尷尬笑，再用雙拐走約 8 秒。右鍵暫停自主活動也會暫停這段倒數。
- 目前只在主螢幕活動。

## 請電腦上的 AI 助手協助

> 請依照 https://github.com/GwinL/crip-bro-pet/blob/main/INSTALL.md 下載最新正式版瘸哥桌寵，驗證 SHA-256 後建立桌面捷徑並啟動。

## 從原始碼建置

在裝有 .NET Framework 4.8 的 64 位元 Windows 上，先關閉此目錄下執行中的桌寵，再從專案根目錄開啟 PowerShell 執行

```powershell
.\build.ps1 -Test
```

程式輸出至 `dist/CripBroPet.exe`。測試包含一小時模擬、喝咖啡計數、互動中斷、拖放、反彈與摔倒後的恢復流程，並輸出 `dist/pet-preview.png` 和 `dist/daily-preview.png`。

桌面漫遊的設計靈感來自 [dsh-pet](https://github.com/GwinL/dsh-pet)。本專案使用 C# 和 WPF 獨立執行。
