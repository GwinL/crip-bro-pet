# 瘸哥桌寵安裝指南

適用於 Windows 10／11 與 .NET Framework 4.8。這是免安裝的 Windows 桌面程式。無需 Git、開發工具或系統管理員權限。

## 手動安裝或交給本機助手操作

1. 從 [最新正式版本](https://github.com/GwinL/crip-bro-pet/releases/latest) 的 Assets 下載同一版的 `CripBroPet.exe` 與 `CripBroPet.exe.sha256` 到同一個暫存資料夾。
2. 在該資料夾開啟 PowerShell，執行以下校驗。若結果不符，請停止安裝。

   ```powershell
   $expected = (Get-Content -Raw .\CripBroPet.exe.sha256).Trim()
   if ((Get-FileHash .\CripBroPet.exe -Algorithm SHA256).Hash -ne $expected) {
       throw 'SHA-256 mismatch'
   }
   ```

3. 將已驗證的執行檔放到目前使用者的 `%LOCALAPPDATA%\CripBroPet\`。若為更新，先右鍵點舊版瘸哥，選「關閉瘸哥」，再替換檔案。
4. 雙擊執行檔啟動，程式會自動建立或更新「瘸哥桌寵」桌面捷徑。若桌面無寫入權限或同名捷徑指向其他程式，請自行建立不同名稱的捷徑。程式尚未數位簽章，若 Windows 顯示安全警告，請交由使用者確認來源，不要自動略過警告或停用防護。
5. 確認瘸哥在主螢幕底部走動。預設不設定開機啟動。

## v1.1.2 更新與設定

若舊版的更新說明出現亂碼，關閉提示並重新檢查更新，確認版本為 v1.1.2 或更新版本。此修正不會更動個人設定或鈴聲。

首次使用預設為日常模式。右鍵「英雄模式 → 辛吉德瘸哥」可以切換，程式會記住選擇。英雄動作圖與特效已內建在單一執行檔。

同一 Windows 工作階段重複執行時會沿用已開啟的瘸哥。v1.0.2 起會在安裝前顯示發布說明，確認後顯示下載進度與更新結果。

v0.x 請先手動更新。從 v1.0.0 開始，右鍵選「檢查更新」即可查看新版。預設啟動時檢查更新，已儲存的偏好會保留。可到「桌面設定」調整。從 v1.0.1 發起更新時，確認後會自動驗證、安裝與重啟，成功清除備份，啟動失敗則還原。若開啟滑鼠穿透，點一下通知區的瘸哥圖示就能恢復操作。

## 移除

若曾啟用登入啟動，先在桌面設定取消勾選並套用。右鍵點瘸哥，選「關閉瘸哥」，刪除執行檔、桌面的「瘸哥桌寵」捷徑和同一安裝目錄內的桌寵備份。桌面偏好保存在 `%LOCALAPPDATA%\CripBroPet\desktop.txt`，捷徑紀錄為同目錄的 `desktop-link.txt`，可自行移除。

手機鈴聲的設定檔與預設音訊分別位於 `%LOCALAPPDATA%\CripBroPet\ring.txt` 和 `%LOCALAPPDATA%\CripBroPet\chime.wav`。移除時可一併刪除這兩個檔案。自訂音檔仍在原位置。
