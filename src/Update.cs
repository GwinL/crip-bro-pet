using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Windows;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Reflection;

[assembly:AssemblyVersion("1.1.2.0")]
[assembly:AssemblyFileVersion("1.1.2.0")]
[assembly:AssemblyProduct("瘸哥桌寵")]
[assembly:AssemblyTitle("CripBroPet")]

sealed partial class Pet
{
    const string Project="GwinL/crip-bro-pet";
    bool updating;

    internal static System.Collections.Generic.Dictionary<string,object> ReadRelease(byte[] data)
    {
        // Decode the API payload before parsing JSON, independent of the Windows code page.
        int offset=data.Length>=3 && data[0]==0xef && data[1]==0xbb && data[2]==0xbf ? 3 : 0;
        string json=new System.Text.UTF8Encoding(false,true).GetString(data,offset,data.Length-offset);
        return new JavaScriptSerializer().Deserialize<System.Collections.Generic.Dictionary<string,object>>(json);
    }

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
        UpdatePanel progress=null;
        try {
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            using(var web=new WebClient()) {
                web.Headers[HttpRequestHeader.UserAgent]="CripBroPet/1.0";
                byte[] data=await web.DownloadDataTaskAsync(new Uri("https://api.github.com/repos/"+Project+"/releases/latest"));
                var release=ReadRelease(data);
                Version next=ParseRelease((string)release["tag_name"]);
                if(!IsLoaded) return;
                if(next<=Assembly.GetExecutingAssembly().GetName().Version) {
                    if(!automatic) new UpdatePanel(this,"目前已是最新版",Theme.Version+" 已安裝，無需更新。").ShowDialog();
                    return;
                }
                object notes;
                string body=release.TryGetValue("body",out notes)?notes as string:null;
                if(String.IsNullOrWhiteSpace(body)) body="此版本未提供更新說明。";
                if(editing || new UpdatePanel(this,"發現新版 v"+next,body,true).ShowDialog()!=true) return;
                progress=new UpdatePanel(this,"","");
                progress.Progress("正在取得校驗碼…",-1);
                progress.Show();
                string url="https://github.com/"+Project+"/releases/download/v"+next+"/CripBroPet.exe";
                string exe=System.Windows.Forms.Application.ExecutablePath;
                temp=exe+"."+Guid.NewGuid().ToString("N")+".tmp";
                string checksum=await web.DownloadStringTaskAsync(new Uri(url+".sha256"));
                web.DownloadProgressChanged+=delegate(object sender,DownloadProgressChangedEventArgs args) {
                    if(progress!=null && args.TotalBytesToReceive>0)
                        progress.Progress("正在下載 v"+next+"  ·  "+args.ProgressPercentage+"%",args.ProgressPercentage);
                };
                await web.DownloadFileTaskAsync(new Uri(url),temp);
                progress.Progress("正在驗證檔案…",-1);
                await Task.Run(()=>VerifyRelease(temp,checksum,next));
                if(!IsLoaded) { progress.Finish(); return; }
                if(editing) throw new IOException("請關閉設定後再更新。");
                progress.Progress("正在安裝並等待新版啟動…",-1);
                installing=true;
                editing=true;
                IsEnabled=false;
                ring.Stop();
                timer.Stop();
                try { await Task.Run(()=>Install(exe,temp,30000)); }
                finally { installing=false; editing=false; IsEnabled=true; timer.Start(); }
                progress.Finish();
                progress=null;
                Close();
            }
        } catch(Exception ex) {
            if(progress!=null && progress.IsLoaded) progress.Finish();
            if(IsLoaded && (!automatic || temp!=null))
                new UpdatePanel(this,"更新未完成",ex.Message+"\n可稍後重試或前往 GitHub Releases 手動下載。").ShowDialog();
        } finally {
            updating=false;
            if(temp!=null && File.Exists(temp)) {
                try { File.Delete(temp); } catch(IOException) {} catch(UnauthorizedAccessException) {}
            }
        }
    }
}
