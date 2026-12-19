using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;

partial class Check
{
    static readonly Rect Area = new Rect(0,0,700,600);
    static void Assert(bool ok,string label) { if (!ok) throw new Exception(label); }
    static Motion Toss()
    {
        var m = new Motion { X=220 };
        m.Press(new Point(300,550),0);
        m.Move(new Point(480,210),.3,Area);
        Assert(m.Dragging && m.Height==340,"drag");
        m.Release(new Point(600,175),.38,Area,false);
        Assert(m.State==ActionState.Air && m.VX>1000,"release");
        return m;
    }
    static void Physics()
    {
        var m = new Motion();
        int turns = 0;
        for(int i=0;i<1000;i++) {
            int old = m.Direction;
            m.Advance(.025,0,200);
            Assert(m.X>=0 && m.X<=200,"walk bounds");
            if(old!=m.Direction) turns++;
        }
        Assert(turns>=8,"turns");
        m.Press(new Point(),0);
        m.Release(new Point(2,1),.1,Area,false);
        Assert(m.State==ActionState.Smile && m.Pulse>0,"tap");
        m.Press(new Point(),1);
        m.Move(new Point(300,-50),1.05,Area);
        m.Release(new Point(300,-50),1.5,Area,false);
        Assert(m.VX==0,"stale speed");
        for(int i=0;i<80;i++) m.Tick(.025,Area);
        Assert(m.State==ActionState.Walk && m.CrutchTime==0,"gentle drop");
        m.Press(new Point(),2);
        m.Move(new Point(-800,-800),2.1,Area);
        m.Release(new Point(),2.2,Area,true);
        Assert(m.X==0 && m.Height==600 && m.VX==0 && !m.Pressed,"capture loss");
        foreach(double dt in new[]{.008,.025,.075}) {
            m=Toss();
            bool wall=false,bounce=false,down=false,rise=false,smile=false,sticks=false;
            for(double t=0;t<14;t+=dt) {
                double vy=m.VY;
                m.Tick(dt,Area);
                Assert(m.X>=0 && m.X<=700 && m.Height>=0 && m.Height<=600,"flight bounds");
                wall |= m.VX<0;
                bounce |= vy<0 && m.VY>0;
                down |= m.State==ActionState.Down;
                rise |= down && m.State==ActionState.Rising;
                smile |= rise && m.State==ActionState.Smile;
                sticks |= smile && m.State==ActionState.Walk && m.CrutchTime>0;
            }
            Assert(wall && bounce && sticks && m.CrutchTime==0,"recovery");
        }
    }

    static void Draw(RenderTargetBitmap target,Engineer e,int i)
    {
        e.Measure(new Size(196,190));
        e.Arrange(new Rect(i%4*196,i/4*190,196,190));
        e.UpdateLayout();
        target.Render(e);
    }
    static void Autonomy()
    {
        var r=new Routine(new Random(42));
        var previous=r.Current;
        int[] seen=new int[Enum.GetValues(typeof(Activity)).Length];
        int lastCup=-1000;
        for(int i=0;i<36000;i++) {
            int before=r.Cups;
            double age=r.Elapsed;
            r.Tick(.1);
            if (r.Elapsed<age) {
                Assert(previous!=r.Current,"adjacent activities");
                previous=r.Current;
                seen[(int)previous]++;
            }
            if (r.Cups>before) {
                Assert(i-lastCup>=300,"coffee cooldown");
                lastCup=i;
            }
        }
        for(int i=0;i<seen.Length;i++) Assert(i==(int)Activity.Caught ? seen[i]==0 : seen[i]>0,"activity reachability");
        Console.WriteLine("Simulated hour: {0} changes, {1} cups",System.Linq.Enumerable.Sum(seen),r.Cups);
        var m = new Motion { X=200 };
        m.Daily.Start(Activity.Coffee);
        m.Tick(m.Daily.Duration*.4,Area);
        m.Paused=true;
        double elapsed=m.Daily.Elapsed;
        m.Tick(5,Area);
        Assert(m.X==200 && m.Daily.Elapsed==elapsed,"pause");
        m.Paused=false;
        m.Press(new Point(),0);
        m.Release(new Point(),.1,Area,false);
        m.Tick(1,Area);
        Assert(m.Daily.Cups==0 && m.Daily.Current==Activity.Walk,"interrupted cup");
        m.Daily.Start(Activity.Coffee);
        m.Tick(m.Daily.Duration*.65,Area);
        m.Tick(.1,Area);
        Assert(m.Daily.Cups==1,"count once");
        m.Daily.Start(Activity.Daze);
        m.Press(new Point(),0);
        m.Move(new Point(100,-100),.1,Area);
        Assert(m.Dragging && m.Height==100,"interrupt daze");
    }

    static void Preview()
    {
        var result=new RenderTargetBitmap(784,570,96,96,PixelFormats.Pbgra32);
        double[] times={0,.3,.67,.9,.14,.45,.74,.98,.2,.33,.53,.84};
        for(int i=0;i<12;i++) {
            var e=new Engineer();
            var r=e.Motion.Daily;
            e.Motion.Direction=-1;
            r.Start((Activity)(1+i/4));
            if(i==3) {
                while(!r.Blinking) r.Tick(.02);
            } else {
                double target=times[i]*r.Duration;
                while (r.Elapsed<target) r.Tick(.02);
                while (r.Blinking && i<3) r.Tick(.02);
            }
            Draw(result,e,i);
        }
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(result));
        using(var file=File.Create("dist/daily-preview.png")) png.Save(file);
    }
    static void Sleep()
    {
        var m=new Motion { X=240 };
        var r=m.Daily;
        r.Start(Activity.Doze);
        Assert(r.Duration>=10 && r.Duration<=25,"sleep duration");
        m.Tick(2,Area);
        m.Paused=true;
        m.Tick(6,Area);
        Assert(r.Elapsed==2 && m.X==240,"frozen sleep");
        m.Paused=false;
        m.Press(new Point(),0);
        m.Release(new Point(1,2),.1,Area,false);
        Assert(r.Current==Activity.Wake && r.FatigueFrame==6,"tap wake");
        r.Start(Activity.Doze);
        m.Press(new Point(),1);
        m.Move(new Point(20,-30),1.1,Area);
        Assert(m.Dragging && m.Height==30,"drag sleeper");

        int normal=0,after=0,coffee=0;
        var test=new Routine(new Random(17));
        for(int i=0;i<1000;i++) {
            test.Start(Activity.Yawn);
            test.Tick(test.Duration);
            if(test.Current==Activity.Doze) normal++;
            test.Start(Activity.Wake);
            test.Tick(test.Duration);
            if(test.Current==Activity.Coffee) coffee++;
            test.Start(Activity.Coffee);
            test.Tick(test.Duration*.6);
            Assert(test.Caffeinated,"coffee effect");
            test.Start(Activity.Yawn);
            test.Tick(test.Duration);
            if(test.Current==Activity.Doze) after++;
            test.Start(Activity.Wake);
            test.Tick(test.Duration);
            Assert(test.Current!=Activity.Coffee,"wake respects cooldown");
            for(int j=0;j<5;j++) {
                test.Start(Activity.Walk);
                test.Tick(9);
            }
            Assert(!test.Caffeinated,"coffee wears off");
        }
        Assert(normal>550 && after<200 && coffee>550,"linked actions");
        Console.WriteLine("1000 trials: doze {0}, caffeinated {1}, wake coffee {2}",normal,after,coffee);
        var result=new RenderTargetBitmap(784,760,96,96,PixelFormats.Pbgra32);
        double[] phases={.1,.32,.56,.85, .06,.15,.35,.6, .05,.34,.53,.94, .1,.32,.55,.95};
        for(int i=0;i<16;i++) {
            var e=new Engineer();
            e.Motion.Direction=-1;
            var routine=e.Motion.Daily;
            routine.Start((Activity)(4+i/4));
            routine.Tick(i/4==1 ? new[]{.55,1.7,3.5,5.1}[i%4] : routine.Duration*phases[i]);
            Draw(result,e,i);
        }
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(result));
        using(var file=File.Create("dist/fatigue-preview.png")) png.Save(file);
    }
    static void Devices()
    {
        var r=new Routine(new Random(32));
        int wins=0, phoneGame=0, stretch=0, coffees=0, yawns=0;
        for(int i=0;i<1000;i++) {
            r.Start(Activity.Phone);
            r.Tick(r.Duration);
            if(r.Current==Activity.Gaming) phoneGame++;
            r.Start(Activity.Gaming);
            bool victory=r.Won;
            if(victory) wins++;
            r.Tick(r.Duration-2);
            Assert(r.DeviceFrame==(victory ? 3 : 4),"game result");
            r.Tick(1);
            Assert(r.DeviceFrame==(victory ? 3 : 5),"game ending");
            r.Tick(1.01);
            if(r.Current==Activity.Stretch) stretch++;
            r.Start(Activity.Overtime);
            r.Tick(r.Duration);
            if(r.Current==Activity.Coffee) coffees++;
            if(r.Current==Activity.Yawn) yawns++;
        }
        Assert(wins>250 && wins<350 && stretch>350 && phoneGame>300 && coffees>350 && yawns>300,"links");
        Console.WriteLine("1000 trials: wins {0}, phone to game {1}, stretch {2}, coffee {3}, yawn {4}",wins,phoneGame,stretch,coffees,yawns);
        foreach(var kind in new[]{Activity.Phone,Activity.Caught,Activity.Gaming,Activity.Overtime}) {
            var m=new Motion { X=220 };
            m.Daily.Start(kind);
            m.Paused=true;
            m.Tick(2,Area);
            Assert(m.Daily.Elapsed==0,"device pause");
            m.Paused=false;
            if(kind==Activity.Phone) {
                m.Tick(m.Daily.Duration*.4,Area);
                m.Press(new Point(),0);
                m.Release(new Point(),.1,Area,false);
                Assert(m.Daily.Current==Activity.Caught && m.Daily.DeviceFrame==4,"caught");
                m.Tick(.6,Area);
                Assert(m.Daily.DeviceFrame==5,"hide");
                m.Daily.Start(kind);
            }
            m.Press(new Point(),1);
            m.Move(new Point(100,-110),1.1,Area);
            Assert(m.Dragging && m.Height==110,"drag while using device");
        }
        var result=new RenderTargetBitmap(1176,570,96,96,PixelFormats.Pbgra32);
        double[] phases={.04,.12,.27,.45,.02,.6, 0,.22,.65,0,0,0, .03,.24,.42,.57,.83,.96};
        for(int i=0;i<18;i++) {
            var e=new Engineer();
            var daily=e.Motion.Daily;
            var kind=i<4 ? Activity.Phone : i<6 ? Activity.Caught : i<12 ? Activity.Gaming : Activity.Overtime;
            daily.Start(kind);
            if(i>=9 && i<=11) {
                while(daily.Won!=(i==9)) daily.Start(kind);
                daily.Tick(daily.Duration-(i==10 ? 2 : .9));
            } else daily.Tick(i==7 ? 1.8 : daily.Duration*phases[i]);
            Assert(daily.DeviceFrame==i%6,"preview frame "+i);
            e.Measure(new Size(196,190));
            e.Arrange(new Rect(i%6*196,i/6*190,196,190));
            e.UpdateLayout();
            result.Render(e);
        }
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(result));
        using(var file=File.Create("dist/devices-preview.png")) png.Save(file);
    }
    static void RingCheck()
    {
        var o=new RingOptions { FileName=Path.GetFullPath("private/ringtone.mp3"), Start=0, Seconds=12, Volume=30 };
        var dir=Path.Combine("dist","ring-test");
        o.Save(dir);
        var restored=RingOptions.Load(dir);
        Assert(restored.Start==0 && restored.Seconds==12 && restored.Enabled && restored.Volume==30 && restored.FileName==o.FileName,"settings roundtrip");
        File.Delete(Path.Combine(dir,"ring.txt"));
        var ring=new Ringtone { SilentTest=true };
        string report="";
        ring.Status+=delegate(string s) { report=s; };
        restored.Enabled=false;
        ring.Play(restored);
        Assert(report=="鈴聲已靜音","mute");
        Snapshot(new RingDialog(new RingOptions()),"settings");
        if(Environment.GetEnvironmentVariable("PET_MEDIA_TEST")!="1") return;
        ring.Status+=delegate(string s){ Console.WriteLine(s); };
        foreach(var opt in new[]{new RingOptions {Seconds=10,FileName="missing.wav"},o}) {
            var frame=new System.Windows.Threading.DispatcherFrame();
            var timer=new System.Windows.Threading.DispatcherTimer {Interval=TimeSpan.FromMilliseconds(100)};
            var watch=System.Diagnostics.Stopwatch.StartNew();
            double high=0;
            report="";
            timer.Tick+=delegate {
                high=Math.Max(high,ring.Position);
                if(report=="已停止播放" || report.StartsWith("無法") || watch.Elapsed.TotalSeconds>18) frame.Continue=false;
            };
            Console.WriteLine(opt.HasFile ? "MP3" : "Fallback WAV");
            ring.Play(opt);
            timer.Start();
            System.Windows.Threading.Dispatcher.PushFrame(frame);
            timer.Stop();
            Console.WriteLine("Elapsed {0:F1}s, reached {1:F1}s",watch.Elapsed.TotalSeconds,high);
            Assert(report=="已停止播放" && high>=opt.Start+opt.Seconds-.8 && high<=opt.Start+opt.Seconds+.5,"media timing");
        }
    }
    static void Calls()
    {
        var preview=new RenderTargetBitmap(1176,570,96,96,PixelFormats.Pbgra32);
        bool[] seen=new bool[18];
        foreach(var kind in new[]{Activity.Walk,Activity.Gaming,Activity.Doze,Activity.Coffee})
        foreach(int length in new[]{10,12,15})
        foreach(bool leave in new[]{false,true})
        foreach(int x in new[]{150,550}) {
            var e=new Engineer();
            var m=e.Motion;
            var c=m.Call;
            m.X=x;
            m.Daily.Start(kind);
            double now=0,started=-1,ended=-1,away=0;
            int rings=0;
            c.RingSeconds=length;
            c.Ring+=delegate(bool on) { if(on) { rings++; started=now; } else ended=now; };
            c.Begin(m,Area,leave);
            if(!leave && kind!=Activity.Walk)
                Assert(c.Frame==(kind==Activity.Gaming ? 15 : kind==Activity.Doze ? 16 : 17),"context");
            while (c.Active && now<45) {
                int f=c.Frame;
                if(c.Phase==CallPhase.Away) away+=.025;
                if(f>=0 && !seen[f] && Math.Abs(c.Offset)<1 && c.Time>.15) {
                    seen[f]=true;
                    // Render the live state synchronously before advancing it.
                    var tile=new DrawingVisual();
                    using(var dc=tile.RenderOpen()) {
                        dc.PushTransform(new TranslateTransform(f%6*196,f/6*190));
                        Engineer.DrawCall(dc,m);
                        dc.Pop();
                    }
                    preview.Render(tile);
                }
                now+=.025;
                m.Tick(.025,Area);
                Assert(m.X>=Area.Left && m.X<=Area.Right,"window bounds");
            }
            Assert(!c.Active && m.Daily.Current==Activity.Overtime && c.Offset==0,"back to work");
            Assert(!leave || (away>=2.99 && away<5.05),"away duration");
            Assert(rings==1 && Math.Abs(ended-started-length)<.05 && c.Wait>=1800,"ring timing");
            c.Begin(m,Area,false);
            m.Press(new Point(),now);
            Assert(!c.Active && ended==now,"stop on grab");
        }
        for(int i=0;i<seen.Length;i++) Assert(seen[i],"missing pose "+i);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(preview));
        using(var file=File.Create("dist/call-preview.png")) png.Save(file);
        var auto=new Motion();
        int count=0;
        double last=0,clock=0;
        auto.Call.Ring+=delegate(bool on) {
            if(on) { Assert(clock-last>=1799.9,"cooldown"); last=clock; count++; }
        };
        for(int i=0;i<72000;i++) { clock+=.1; auto.Tick(.1,Area); }
        Assert(count>=2 && count<=3,"automatic events");
        Console.WriteLine("48 call paths, 18 poses, two hours of automatic cooldown passed");
    }
    static void Breaks()
    {
        var preview=new RenderTargetBitmap(784,760,96,96,PixelFormats.Pbgra32);
        int i=0;
        foreach(var kind in new[]{ Activity.Flat,Activity.Spin,Activity.Resign }) {
            var m=new Motion { X=300 };
            var r=m.Daily;
            r.Interrupt(kind);
            m.Paused=true;
            m.Tick(.5,Area);
            Assert(r.Elapsed==0,"pause special");
            m.Paused=false;
            int rings=0;
            m.Call.Ring+=delegate(bool on){ if(on) rings++; };
            double[] samples=kind==Activity.Flat ? new[]{.5,1.5,4,r.Duration-1.5} :
                kind==Activity.Spin ? new[]{.4,1.1,.85+(r.Duration-2.85)*.34,.85+(r.Duration-2.85)*.48,r.Duration-1.6,r.Duration-.3} :
                new[]{.4,2,4.6,6.2,7.9,9};
            foreach(double t in samples) {
                m.Tick(t-r.Elapsed,Area);
                var tile=new DrawingVisual();
                using(var dc=tile.RenderOpen()) {
                    dc.PushTransform(new TranslateTransform(i%4*196,i/4*190));
                    Engineer.DrawBreak(dc,r);
                    dc.Pop();
                }
                preview.Render(tile);
                i++;
            }
            Assert(m.X==300,"stationary during event");
            m.Tick(r.Duration-r.Elapsed+.01,Area);
            Assert(r.Current==(kind==Activity.Resign ? Activity.Coffee : Activity.Walk),"event ending");
            Assert(rings==0,"silent event");
            r.Interrupt(kind);
            m.Press(new Point(),0);
            m.Move(new Point(45,-30),.1,Area);
            Assert(m.Dragging,"drag special");
            var random=new Routine(new Random(32));
            random.Start(kind);
            random.Tick(random.Duration+.01);
            double cooldown=kind==Activity.Resign ? 300 : kind==Activity.Spin ? 180 : 120;
            for(int n=0;n<cooldown*10-2;n++) {
                random.Tick(.1);
                Assert(random.Current!=kind,"event cooldown");
            }
        }
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(preview));
        using(var file=File.Create("dist/breaks-preview.png")) png.Save(file);
        Console.WriteLine("Three silent events, recovery, pause, drag and cooldown passed");
    }
    static void Snapshot(Window panel,string name)
    {
        var root=(FrameworkElement)panel.Content;
        panel.Content=null;
        root.Measure(new Size(428,double.PositiveInfinity));
        int h=(int)Math.Ceiling(root.DesiredSize.Height);
        root.Arrange(new Rect(0,0,428,h));
        root.UpdateLayout();
        var output=new RenderTargetBitmap(428,h,96,96,PixelFormats.Pbgra32);
        output.Render(root);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(output));
        using(var dest=File.Create("dist/"+name+".png")) png.Save(dest);
        panel.Close();
    }
    static void Desktop()
    {
        var pref=new Preferences { Screen="secondary", Size=150, Eco=true, Check=true, Through=true, Top=false };
        string dir=Path.Combine("dist","settings-test");
        pref.Save(dir);
        var p=Preferences.Read(dir);
        Assert(p.Screen==pref.Screen && p.Size==150 && p.Eco && p.Check && p.Through && !p.Top,"settings");
        File.WriteAllText(Path.Combine(dir,"desktop.txt"),"bad");
        Assert(Preferences.Read(dir).Size==100,"defaults");
        Rect area=Pet.WorkArea(new System.Drawing.Rectangle(-1920,-300,1920,1080),new Matrix(.8,0,0,.8,0,0));
        Assert(area.Left==-1536 && area.Top==-240 && area.Height==864,"DPI");
        var m=new Motion { X=300 };
        m.Press(new Point(310,850),0);
        m.ChangeFloor(-250);
        m.Move(new Point(-700,300),.2,new Rect(-1500,-300,1300,900));
        Assert(m.Dragging && m.Height==300 && m.X==-710,"move across displays");
        const string note="英雄模式自動選招改為 Q 70%、W 10%、E 10%、R 10%。\r\n\r\n左鍵換招，右鍵指定技能。🧪";
        string payload="{\"tag_name\":\"v1.1.1\",\"body\":\""+note.Replace("\r\n","\\r\\n")+"\"}";
        foreach(string prefix in new[]{"","\uFEFF"}) {
            var result=Pet.ReadRelease(System.Text.Encoding.UTF8.GetBytes(prefix+payload));
            Assert((string)result["body"]==note && (string)result["tag_name"]=="v1.1.1","UTF-8 release text");
        }
        string fixture=Environment.GetEnvironmentVariable("PET_RELEASE_FIXTURE");
        if(!String.IsNullOrEmpty(fixture)) {
            var actual=Pet.ReadRelease(File.ReadAllBytes(fixture));
            string body=(string)actual["body"];
            Assert(body.Trim().Replace("\r\n","\n")==File.ReadAllText(Path.Combine(Path.GetDirectoryName(fixture),"publish-v1.1.1","notes.md")).Trim().Replace("\r\n","\n"),"GitHub v1.1.1 release notes");
            Snapshot(new UpdatePanel(null,"v1.1.1 更新說明",body,true),"release-utf8");
        }
        Console.WriteLine("UTF-8 release JSON, Chinese text, CRLF, emoji and BOM passed");
        var v=Pet.ParseRelease("v1.1.2");
        Assert(v>Pet.ParseRelease("v0.4.2"),"compare versions");
        string exe=Path.GetFullPath("dist/CripBroPet.exe");
        string hash;
        using(var input=File.OpenRead(exe))
        using(var sha=System.Security.Cryptography.SHA256.Create())
            hash=BitConverter.ToString(sha.ComputeHash(input)).Replace("-","");
        Pet.VerifyRelease(exe,hash,v);
        try { Pet.VerifyRelease(exe,"bad",v); throw new Exception("checksum bypass"); }
        catch(InvalidDataException) {}
        string file=Path.Combine(dir,"installed"),patch=file+".tmp";
        File.WriteAllText(file,"old");
        File.WriteAllText(patch,"new");
        try { Pet.ReplaceAndStart(file,patch,Guid.NewGuid().ToString("N"),delegate {throw new IOException();}); }
        catch(IOException) {}
        Assert(File.ReadAllText(file)=="old" && File.ReadAllText(patch)=="new","rollback");
        Pet.ReplaceAndStart(file,patch,Guid.NewGuid().ToString("N"),delegate(string path) {Assert(File.ReadAllText(path)=="new","install");});
        Assert(new Preferences().Check,"check by default");
        var off=new Preferences { Check=false };
        off.Save(dir);
        Assert(!Preferences.Read(dir).Check,"keep opt-out");
        string sandbox=Path.GetFullPath(Path.Combine(dir,Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(sandbox);
        string lockName=@"Local\CripBroTest-"+Guid.NewGuid().ToString("N");
        using(var first=Pet.EnterSession(lockName)) {
            Assert(first!=null && Pet.EnterSession(lockName)==null,"duplicate not blocked");
            Environment.SetEnvironmentVariable("CRIPBRO_HANDOFF",Guid.NewGuid().ToString("N"));
            Assert(Pet.EnterSession(lockName)==null,"invalid handoff accepted");
            Environment.SetEnvironmentVariable("CRIPBRO_HANDOFF",null);
        }
        using(var restart=Pet.EnterSession(lockName)) Assert(restart!=null,"restart blocked");
        string self=typeof(Check).Assembly.Location;
        foreach(string mode in new[]{"exit","hang","ready"}) {
            string target=Path.Combine(sandbox,mode+".exe");
            File.WriteAllText(target,"old");
            File.Copy(self,target+".tmp");
            try { Pet.Install(target,target+".tmp",mode=="hang"?800:10000); Assert(mode=="ready","unexpected success"); }
            catch(IOException) { Assert(mode!="ready" && File.ReadAllText(target)=="old","failed to recover"); }
            for(int i=0;i<50 && Directory.GetFiles(sandbox,"*.bak").Length!=0;i++) System.Threading.Thread.Sleep(50);
            Assert(Directory.GetFiles(sandbox,"*.bak").Length==0,"backup remains");
        }
        string parent=Path.Combine(sandbox,"ready.exe");
        File.Copy(self,parent+".tmp");
        using(var running=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(parent,"--self-swap-test"){UseShellExecute=false})) {
            Assert(running.WaitForExit(15000) && running.ExitCode==0,"running executable replacement");
        }
        for(int i=0;i<100 && Directory.GetFiles(sandbox,"*.bak").Length!=0;i++) System.Threading.Thread.Sleep(100);
        Assert(Directory.GetFiles(sandbox,"*.bak").Length==0,"locked backup remains");
        Pet.DesktopLink(sandbox,sandbox,exe);
        Pet.DesktopLink(sandbox,sandbox,exe);
        string shortcut=Path.Combine(sandbox,"瘸哥桌寵.lnk");
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        Assert(File.Exists(shortcut) && shell.CreateShortcut(shortcut).TargetPath==exe,"desktop link");
        File.Delete(shortcut);
        Pet.DesktopLink(sandbox,sandbox,exe);
        Assert(!File.Exists(shortcut),"respect deleted link");
        dynamic other=shell.CreateShortcut(shortcut);
        other.TargetPath=self;
        other.Save();
        File.Delete(Path.Combine(sandbox,"desktop-link.txt"));
        Pet.DesktopLink(sandbox,sandbox,exe);
        Assert(shell.CreateShortcut(shortcut).TargetPath==self,"unrelated shortcut overwritten");
        Directory.Delete(sandbox,true);
        Pet.PreviewMenu();
        Snapshot(new DesktopDialog(new Preferences()),"desktop-preview");
        Snapshot(new UpdatePanel(null,"發現新版","• 改善設定介面與右鍵選單頭像\n• 降低背景耗用，避免重複啟動",true),"update-preview");
        var panel=new UpdatePanel(null,"","");
        panel.Progress("正在下載  ·  62%",62);
        panel.Busy=false;
        Snapshot(panel,"progress-preview");
        Console.WriteLine("Preferences, display geometry, update verification, install and rollback passed");
    }
    [STAThread] static int Main()
    {
        var token=Environment.GetEnvironmentVariable("CRIPBRO_HANDOFF");
        if(token!=null) {
            string path=typeof(Check).Assembly.Location;
            if(path.EndsWith("hang.exe")) System.Threading.Thread.Sleep(60000);
            string lockName="CripBroTest-"+token;
            using(var first=Pet.EnterSession(lockName))
            using(var next=Pet.EnterSession(lockName))
                return next!=null && path.EndsWith("ready.exe") && Pet.ConfirmStart(path,token)?0:1;
        }
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--self-swap-test")>=0) {
            string path=typeof(Check).Assembly.Location;
            try { Pet.Install(path,path+".tmp",10000); return 0; }
            catch(Exception error) { Console.Error.WriteLine(error); return 1; }
        }
        try { RunTests(); return 0; }
        catch(Exception ex) { Console.Error.WriteLine(ex.ToString()); return 1; }
    }
    static void RunTests()
    {
        if(Environment.GetEnvironmentVariable("PET_DISPLAY_TEST")=="1") Pet.TestScreenWindows();
        HeroTests();
        Desktop();
        RingCheck();
        Breaks();
        Calls();
        Physics();
        Devices();
        Autonomy();
        Sleep();
        Preview();
        var result = new RenderTargetBitmap(784,760,96,96,PixelFormats.Pbgra32);
        for(int i=0;i<16;i++) {
            var e=new Engineer();
            var m=e.Motion;
            m.X=350;
            m.Direction=-1;
            if(i<6) m.Advance((i+.1)*12/78,0,700);
            else if(i==6) { m.State=ActionState.Smile; m.Age=.2; }
            else if(i==7) { m.State=ActionState.Air; m.VX=930; }
            else if(i<12) {
                m.State=new[]{ActionState.Held,ActionState.Down,ActionState.Rising,ActionState.Rising}[i-8];
                m.Age=i==11?.78:.2;
            } else {
                m.Press(new Point(),0);
                m.Release(new Point(0,-400),.5,Area,false);
                for(int k=0;k<500 && m.State!=ActionState.Walk;k++) m.Tick(.01,Area);
                for(int k=0;k<(i-12)*26+1;k++) m.Tick(.01,Area);
                Assert(m.CrutchTime>0,"crutch preview");
            }
            if (i==7) m.Direction=1;
            Draw(result,e,i);
        }
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(result));
        using(var file=File.Create("dist/pet-preview.png")) png.Save(file);
        Console.WriteLine("Walk, click, drag, capture, throw, collisions, recovery and render passed");
    }
}

sealed partial class Pet
{
    internal static void PreviewMenu()
    {
        var pet=new Pet();
        pet.sprite.Motion.SelectHero(HeroKind.None);
        var menu=pet.ContextMenu;
        menu.IsOpen=true;
        menu.UpdateLayout();
        var group=(System.Windows.Controls.MenuItem)menu.Items[7];
        group.IsSubmenuOpen=true;
        menu.UpdateLayout();
        var popup=(System.Windows.Controls.Primitives.Popup)group.Template.FindName("PART_Popup",group);
        var sub=(FrameworkElement)PresentationSource.FromVisual(popup.Child).RootVisual;
        sub.UpdateLayout();
        if(!popup.IsOpen || sub.ActualHeight<100) throw new Exception("submenu missing");
        var bitmap=new RenderTargetBitmap((int)(menu.ActualWidth+sub.ActualWidth+10), (int)menu.ActualHeight+10,96,96,PixelFormats.Pbgra32);
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen()) {
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(234,241,239)),null,new Rect(0,0,bitmap.PixelWidth,bitmap.PixelHeight));
            dc.DrawRectangle(new VisualBrush(menu){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(menu.RenderSize)},null,new Rect(5,5,menu.ActualWidth,menu.ActualHeight));
            dc.DrawRectangle(new VisualBrush(sub){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(sub.RenderSize)},null,new Rect(menu.ActualWidth-4,group.TranslatePoint(new Point(),menu).Y-6,sub.ActualWidth,sub.ActualHeight));
        }
        bitmap.Render(visual);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using(var dest=File.Create("dist/menu-preview.png")) png.Save(dest);
        menu.IsOpen=false;
        pet.Close();
    }
    internal static void TestScreenWindows()
    {
        var pet=new Pet();
        pet.prefs=new Preferences();
        pet.Show();
        try {
            var hwnd=new System.Windows.Interop.WindowInteropHelper(pet).Handle;
            foreach(var screen in System.Windows.Forms.Screen.AllScreens) {
                pet.prefs.Screen=screen.DeviceName;
                foreach(int n in Preferences.Sizes) {
                    pet.prefs.Size=n;
                    pet.ApplyDesktop(true);
                    pet.UpdateLayout();
                    var origin=pet.PointToScreen(new Point());
                    var end=pet.PointToScreen(new Point(pet.Width,pet.Height));
                    var area=screen.WorkingArea;
                    if(origin.X<area.Left-2 || end.X>area.Right+2 || origin.Y<area.Top-2 ||
                        Math.Abs(end.Y-area.Bottom)>2) throw new Exception("Window outside display: "+origin+" "+end+" "+area);
                }
                Console.WriteLine("6 sizes passed: "+screen.DeviceName+" "+screen.WorkingArea);
            }
            pet.sprite.Motion.SelectHero(HeroKind.Alchemist);
            pet.UpdateMist(.05);
            var fogHwnd=new System.Windows.Interop.WindowInteropHelper(pet.mist).Handle;
            if(!pet.mist.IsVisible || (GetWindowLong(fogHwnd,-20)&0x08000020)!=0x08000020)
                throw new Exception("Mist must pass clicks through and never activate");
            pet.sprite.Motion.SelectHero(HeroKind.None);
            pet.UpdateMist(.05);
            if(pet.mist.IsVisible) throw new Exception("Mist visible outside hero mode");
            Console.WriteLine("Smoke overlay, click-through, no activation and clear passed");
            pet.SetThrough(true);
            if((GetWindowLong(hwnd,-20)&32)==0) throw new Exception("Through flag missing");
            pet.SetThrough(false);
            if((GetWindowLong(hwnd,-20)&32)!=0) throw new Exception("Through flag remains");
        } finally { pet.Close(); }
    }
}
