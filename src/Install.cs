using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

sealed partial class Pet
{
    const string Handoff="CRIPBRO_HANDOFF";
    const string Prefix=@"Local\CripBroPet-";
    bool installing;
    internal static void Install(string file,string patch,int timeout)
    {
        string token=Guid.NewGuid().ToString("N");
        using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,Prefix+token))
        using(var commit=new EventWaitHandle(false,EventResetMode.ManualReset,Prefix+token+"-ok"))
        {
            ReplaceAndStart(file,patch,token,delegate(string path) {
                var start=new ProcessStartInfo(path){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(path)};
                start.EnvironmentVariables[Handoff]=token;
                using(var child=Process.Start(start)) {
                    if(child==null) throw new IOException("無法啟動新版。");
                    try {
                        var elapsed=Stopwatch.StartNew();
                        while(!ready.WaitOne(100)) {
                            if(child.HasExited || elapsed.ElapsedMilliseconds>=timeout)
                                throw new IOException("新版未能完成啟動。");
                        }
                        if(child.WaitForExit(500)) throw new IOException("新版提前結束。");
                        commit.Set();
                    } catch {
                        if(!child.HasExited) {
                            try { child.Kill(); } catch(InvalidOperationException) {}
                            child.WaitForExit(5000);
                        }
                        throw;
                    }
                }
            });
        }
    }

    internal static bool ConfirmStart(string exe,string token)
    {
        Guid id;
        if(!Guid.TryParseExact(token,"N",out id)) return false;
        try {
            using(var ready=EventWaitHandle.OpenExisting(Prefix+token))
            using(var commit=EventWaitHandle.OpenExisting(Prefix+token+"-ok")) {
                ready.Set();
                if(!commit.WaitOne(10000)) return false;
            }
            RemoveBackup(exe+"."+token+".bak");
            return true;
        } catch(WaitHandleCannotBeOpenedException) { return false; }
    }

    static bool PendingUpdate()
    {
        Guid id;
        string token=Environment.GetEnvironmentVariable(Handoff);
        if(!Guid.TryParseExact(token,"N",out id)) return false;
        try {
            using(var ready=EventWaitHandle.OpenExisting(Prefix+token))
            using(var commit=EventWaitHandle.OpenExisting(Prefix+token+"-ok"))
                return !ready.WaitOne(0) && !commit.WaitOne(0);
        } catch(WaitHandleCannotBeOpenedException) { return false; }
    }

    static void RemoveBackup(string path)
    {
        // The old image may remain mapped until the previous process exits.
        for(int i=0;i<100;i++) {
            try { File.Delete(path); return; }
            catch(IOException) {} catch(UnauthorizedAccessException) {}
            Thread.Sleep(150);
        }
    }

    internal static void LegacyCleanup(string exe)
    {
        // v1.0.0 had no handoff. Only remove exact copies of the published binary.
        const string previous="9D7C916903E1548B326F2258484D7F235DE9FB518FF83B5F484D7D507574F511";
        try {
            foreach(string file in Directory.GetFiles(Path.GetDirectoryName(exe),Path.GetFileName(exe)+".????????.bak")) {
                if(!System.Text.RegularExpressions.Regex.IsMatch(file.Substring(exe.Length),@"^\.[a-f0-9]{8}\.bak$")) continue;
                try {
                    VerifyRelease(file,previous,new Version(1,0,0));
                    RemoveBackup(file);
                } catch(InvalidDataException) {} catch(IOException) {} catch(UnauthorizedAccessException) {}
            }
        } catch(IOException) {} catch(UnauthorizedAccessException) {}
    }

    internal static void DesktopLink(string desktop,string folder,string exe)
    {
        if(string.IsNullOrWhiteSpace(desktop)) return;
        string marker=Path.Combine(folder,"desktop-link.txt");
        string version=typeof(Pet).Assembly.GetName().Version+"|"+exe;
        if(File.Exists(marker) && File.ReadAllText(marker)==version) return;
        string linkFile=Path.Combine(desktop,"瘸哥桌寵.lnk");
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=shell.CreateShortcut(linkFile);
        if(File.Exists(linkFile) && link.Description!="CripBroPet" &&
            !String.Equals((string)link.TargetPath,exe,StringComparison.OrdinalIgnoreCase)) return;
        link.TargetPath=exe;
        link.WorkingDirectory=Path.GetDirectoryName(exe);
        link.Arguments="";
        link.Description="CripBroPet";
        link.IconLocation=exe+",0";
        link.Save();
        Directory.CreateDirectory(folder);
        File.WriteAllText(marker,version);
    }

    async void FirstRender(object sender,EventArgs args)
    {
        ContentRendered-=FirstRender;
        string exe=System.Windows.Forms.Application.ExecutablePath;
        string token=Environment.GetEnvironmentVariable(Handoff);
        Environment.SetEnvironmentVariable(Handoff,null);
        if(token!=null) {
            if(!await Task.Run(()=>ConfirmStart(exe,token))) { Close(); return; }
        } else {
            await Task.Run(()=>LegacyCleanup(exe));
        }
        if(!IsLoaded) return;
        try { DesktopLink(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),RingOptions.Folder,exe); }
        catch(Exception ex) { Trace.WriteLine(ex); }
        if(token!=null)
            new UpdatePanel(this,"已更新至 "+Theme.Version,"新版已成功啟動，桌面設定和鈴聲偏好已保留。").ShowDialog();
        else if(prefs.Check) CheckRelease(true);
    }
}
