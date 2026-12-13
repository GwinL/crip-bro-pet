using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Threading;

sealed class RingOptions
{
    public static readonly string Folder=Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CripBroPet");
    public string FileName="";
    public int Volume=30, Start=0, Seconds=12;
    public bool Enabled=true;

    public static RingOptions Load(string folder)
    {
        try {
            string[] lines=File.ReadAllLines(Path.Combine(folder,"ring.txt"));
            int start,length,volume;
            if(lines.Length==5 && int.TryParse(lines[1],out start) && start>=0 && start<=86400 &&
               int.TryParse(lines[2],out length) && length>=10 && length<=15 &&
               int.TryParse(lines[3],out volume) && volume>=0 && volume<=100)
                return new RingOptions {FileName=lines[0],Start=start,Seconds=length,Volume=volume,Enabled=lines[4]=="1"};
        } catch(IOException) {} catch(UnauthorizedAccessException) {}
        return new RingOptions();
    }
    public void Save(string folder)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllLines(Path.Combine(folder,"ring.txt"),new[]{FileName,Start.ToString(),
            Seconds.ToString(),Volume.ToString(),Enabled ? "1" : "0"});
    }

    public bool HasFile {
        get {
            return FileName.Length>3 && FileName[1]==':' && (FileName[2]=='\\' || FileName[2]=='/') &&
                (FileName.EndsWith(".wav",StringComparison.OrdinalIgnoreCase) ||
                 FileName.EndsWith(".mp3",StringComparison.OrdinalIgnoreCase)) && File.Exists(FileName);
        }
    }
}

sealed class Ringtone
{
    readonly DispatcherTimer limit = new DispatcherTimer();
    MediaPlayer player;
    public event Action<string> Status;
    internal bool SilentTest { get; set; }
    internal double Position { get { return player==null ? 0 : player.Position.TotalSeconds; } }
    void Report(string text) { if(Status!=null) Status(text); }
    public Ringtone() { limit.Tick+=delegate { Stop(); }; }
    public void Stop()
    {
        limit.Stop();
        var old=player;
        player=null;
        if(old!=null) { old.Close(); Report("已停止播放"); }
    }

    public void Play(RingOptions options)
    {
        Stop();
        if(!options.Enabled || options.Volume==0) { Report("鈴聲已靜音"); return; }
        bool custom=options.HasFile;
        string file=options.FileName;
        if(!custom) {
            try { file=DefaultTone(); }
            catch(IOException) { Report("無法建立預設鈴聲"); return; }
            catch(UnauthorizedAccessException) { Report("無法寫入鈴聲資料夾"); return; }
        }
        var current=new MediaPlayer();
        player=current;
        current.IsMuted=SilentTest;
        current.Volume=options.Volume/100.0;
        current.MediaOpened+=delegate {
            if(current!=player) return;
            int start=custom ? options.Start : 0;
            if(!current.HasAudio || !current.NaturalDuration.HasTimeSpan ||
               current.NaturalDuration.TimeSpan.TotalSeconds-start<options.Seconds-.05) {
                Stop();
                Report("音檔剩餘長度不足，請調早起點或更換檔案。");
                return;
            }
            current.Position=TimeSpan.FromSeconds(start);
            current.Play();
            limit.Stop();
            limit.Interval=TimeSpan.FromSeconds(options.Seconds);
            limit.Start();
            Report(custom ? "正在試聽自訂鈴聲" : "正在試聽預設鈴聲");
        };
        current.MediaEnded+=delegate { if(current==player) Stop(); };
        current.MediaFailed+=delegate {
            if(current!=player) return;
            Stop();
            Report("無法播放，請檢查音檔格式。");
        };
        limit.Interval=TimeSpan.FromSeconds(8);
        limit.Start();
        Report("正在開啟音檔…");
        current.Open(new Uri(file,UriKind.Absolute));
    }

    // A quiet pair of original chimes, synthesized locally as 16-bit mono PCM.
    internal static string DefaultTone()
    {
        Directory.CreateDirectory(RingOptions.Folder);
        string path=Path.Combine(RingOptions.Folder,"chime.wav");
        const int rate=22050, samples=15*rate;
        if(File.Exists(path) && new FileInfo(path).Length==44+2*samples) return path;
        using(var w=new BinaryWriter(File.Create(path))) {
            w.Write("RIFF".ToCharArray()); w.Write(36+samples*2);
            w.Write("WAVEfmt ".ToCharArray()); w.Write(16);
            w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate*2);
            w.Write((short)2); w.Write((short)16);
            w.Write("data".ToCharArray()); w.Write(samples*2);
            for(int i=0;i<samples;i++) {
                double t=(i/(double)rate)%2.25;
                double hz=t<.32 ? 659.25 : 880;
                if(t>=.32) t-=.32;
                double env=Math.Min(1,t*100)*Math.Exp(-5*t);
                w.Write((short)(11000*env*Math.Sin(t*2*Math.PI*hz)));
            }
        }
        return path;
    }
}
