using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Windows;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Reflection;

[assembly:AssemblyVersion("1.0.1.0")]
[assembly:AssemblyFileVersion("1.0.1.0")]
[assembly:AssemblyProduct("瘸哥桌寵")]
[assembly:AssemblyTitle("CripBroPet")]

sealed partial class Pet
{
    const string Project="GwinL/crip-bro-pet";
    bool updating;

    internal static Version ParseRelease(string tag)
    {
        Version version;
        if(tag==null || !tag.StartsWith("v") || !Version.TryParse(tag.Substring(1),out version) ||
           version.Build<0 || version.Revision>=0 || "v"+version.ToString()!=tag)
            throw new InvalidDataException("無法辨識版本。");
        return version;
    }
    internal static void VerifyRelease(string file,string checksum,Version version)
    {
        string hash;
        using(var input=File.OpenRead(file))
        using(var sha=SHA256.Create())
            hash=BitConverter.ToString(sha.ComputeHash(input)).Replace("-","");
        if(!hash.Equals(checksum.Trim(),StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("下載檔案的 SHA-256 不符。");
        var info=FileVersionInfo.GetVersionInfo(file);
        if(info.ProductName!="瘸哥桌寵" || info.FileVersion!=version.ToString()+".0")
            throw new InvalidDataException("程式版本與發布標籤不符。");
    }
    internal static void ReplaceAndStart(string file,string replacement,string token,Action<string> run)
    {
        string backup=file+"."+token+".bak";
        File.Move(file,backup);
        try {
            File.Move(replacement,file);
            try { run(file); }
            catch { File.Move(file,replacement); throw; }
        } catch { File.Move(backup,file); throw; }
    }
    async void CheckRelease(bool automatic)
    {
        if(updating) return;
        updating=true;
        string temp=null;
        try {
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            using(var web=new WebClient()) {
                web.Headers[HttpRequestHeader.UserAgent]="CripBroPet/1.0";
                string json=await web.DownloadStringTaskAsync(new Uri("https://api.github.com/repos/"+Project+"/releases/latest"));
                var release=new JavaScriptSerializer().Deserialize<System.Collections.Generic.Dictionary<string,object>>(json);
                Version next=ParseRelease((string)release["tag_name"]);
                if(!IsLoaded) return;
                if(next<=Assembly.GetExecutingAssembly().GetName().Version) {
                    if(!automatic) MessageBox.Show(this,"目前已是最新版。","瘸哥桌寵");
                    return;
                }
                if(MessageBox.Show(this,"下載並安裝 v"+next+"？驗證後將重新啟動桌寵，新版啟動成功後會清除備份，失敗則還原舊版。","瘸哥桌寵更新",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
                string url="https://github.com/"+Project+"/releases/download/v"+next+"/CripBroPet.exe";
                string exe=System.Windows.Forms.Application.ExecutablePath;
                temp=exe+"."+Guid.NewGuid().ToString("N")+".tmp";
                string checksum=await web.DownloadStringTaskAsync(new Uri(url+".sha256"));
                await web.DownloadFileTaskAsync(new Uri(url),temp);
                VerifyRelease(temp,checksum,next);
                if(!IsLoaded) return;
                if(editing) throw new IOException("請關閉設定後再更新。");
                installing=true;
                editing=true;
                IsEnabled=false;
                ring.Stop();
                timer.Stop();
                try { await Task.Run(()=>Install(exe,temp,30000)); }
                finally { installing=false; editing=false; IsEnabled=true; timer.Start(); }
                Close();
            }
        } catch(Exception ex) {
            if(IsLoaded && (!automatic || temp!=null))
                MessageBox.Show(this,ex.Message+"\n可前往 GitHub Releases 手動下載。","無法更新");
        } finally {
            updating=false;
            if(temp!=null && File.Exists(temp)) {
                try { File.Delete(temp); } catch(IOException) {} catch(UnauthorizedAccessException) {}
            }
        }
    }
}
