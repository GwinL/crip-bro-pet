using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;

partial class Check
{
    static void HeroTests()
    {
        string dir="dist/hero-settings";
        new Preferences {Hero=HeroKind.Alchemist,Check=false}.Save(dir);
        Assert(Preferences.Read(dir).Hero==HeroKind.Alchemist && !Preferences.Read(dir).Check,"remember hero");
        var m=new Motion();
        m.Call.Begin(m,Area,false);
        m.SelectHero(HeroKind.Alchemist);
        Assert(!m.Call.Active && m.Kit.Active==Skill.Q,"enter hero");
        var counts=new int[4];
        double total=0,qTime=0;
        for(int roll=0;roll<100;roll++) {
            Skill skill=Alchemist.AutoSkill(roll);
            counts[(int)skill]++;
            m.Kit.Cast(skill);
            total+=m.Kit.Duration;
            if(skill==Skill.Q) qTime+=m.Kit.Duration;
            m.Press(new Point(),0);
            m.Release(new Point(),.1,Area,false);
            Assert(m.Kit.Active!=skill,"manual click changes skill");
        }
        Assert(counts[0]==70 && counts[1]==10 && counts[2]==10 && counts[3]==10,"auto weights");
        Console.WriteLine("Auto rolls Q/W/E/R = 70/10/10/10; expected Q time {0:F2}%",100*qTime/total);
        m.Kit.Cast(Skill.Q);
        var fog=new Poison();
        for(int i=0;i<200;i++) fog.Advance(m,.033,new Point(i,120),1);
        Assert(fog.Count>45 && fog.Count<80,"persistent trail");
        m.Kit.Cast(Skill.W);
        for(int i=0;i<200;i++) fog.Advance(m,.033,new Point(),1);
        Assert(fog.Count==0,"trail expires");
        m.Kit.Cast(Skill.R);
        m.Tick(1.6,Area);
        Assert(!m.Kit.Surge,"wait for drink");
        m.Tick(.2,Area);
        fog.Advance(m,.033,new Point(),1);
        Assert(m.Kit.Surge && m.Kit.Frame==7 && fog.Count==2,"tank and body burst");
        fog.Clear();
        Assert(fog.Count==0,"clear fog");
        var seen=new bool[4];
        for(int i=0;i<36000;i++) {
            m.Tick(.1,Area);
            seen[(int)m.Kit.Active]=true;
            Assert(m.Daily.Current==Activity.Walk && !m.Call.Active && m.X>=0 && m.X<=700,"hero only");
        }
        Assert(Array.TrueForAll(seen,b=>b),"four skills");
        m.Kit.Cast(Skill.W);
        m.Tick(2,Area);
        int direction=m.Direction;
        m.Kit.Cast(Skill.E);
        Assert(m.Kit.Sticky && m.Direction==-direction,"wafer combo");
        double time=m.Kit.Time;
        m.Paused=true;
        m.Tick(.2,Area);
        Assert(time==m.Kit.Time,"paused hero");
        m.Paused=false;
        m.Press(new Point(),0);
        m.Release(new Point(80,-145),.1,Area,false);
        Assert(m.Height==0 && m.State==ActionState.Walk,"hero drag");
        m.SelectHero(HeroKind.None);
        Assert(m.Hero==HeroKind.None,"daily mode");
        var result=new RenderTargetBitmap(784,760,96,96,PixelFormats.Pbgra32);
        double[] times={.3,1,2,4,.38,.86,1.7,2.1,.49,1.05,1.43,2.14,.15,.9,1.93,3};
        var visual=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);
        using(var dc=visual.RenderOpen()) {
            dc.DrawRectangle(Theme.Paint("#E4EEF1"),null,new Rect(0,0,784,760));
            for(int i=0;i<16;i++) {
                var actor=new Motion {X=660,Direction=-1};
                actor.SelectHero(HeroKind.Alchemist);
                actor.Kit.Cast((Skill)(i/4));
                actor.Tick(times[i],Area);
                dc.PushTransform(new TranslateTransform(i%4*196,i/4*190));
                HeroArt.Draw(dc,actor);
                dc.Pop();
            }
        }
        result.Render(visual);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(result));
        using(var dest=File.Create("dist/hero-preview.png")) png.Save(dest);
        var glue=new DrawingVisual();
        using(var dc=glue.RenderOpen()) {
            dc.DrawRectangle(Theme.Paint("#22324C"),null,new Rect(0,0,1305,760));
            double[] samples={.14,.43,.78,.94,1.7,2.4};
            for(int n=0;n<6;n++) {
                var a=new Motion {Direction=-1};
                a.SelectHero(HeroKind.Alchemist);
                a.Kit.Cast(Skill.W);
                a.Tick(samples[n],Area);
                dc.PushTransform(new TranslateTransform(n%3*392,n/3*380));
                dc.PushTransform(new ScaleTransform(2,2));
                HeroArt.Draw(dc,a);
                dc.Pop(); dc.Pop();
            }
        }
        var sheet=new RenderTargetBitmap(1305,760,96,96,PixelFormats.Pbgra32);
        sheet.Render(glue);
        var still=new PngBitmapEncoder();
        still.Frames.Add(BitmapFrame.Create(sheet));
        using(var dest=File.Create("dist/w-preview.png")) still.Save(dest);
        Film(Environment.GetEnvironmentVariable("PET_HERO_FRAMES")=="1");
        Console.WriteLine("Hero isolation, four skills, combo, pause, drag, return and render passed");
    }
    static void Film(bool all)
    {
        if(all) Directory.CreateDirectory("dist/hero-frames");
        var actor=new Motion {X=754,Direction=-1};
        actor.SelectHero(HeroKind.Alchemist);
        var fog=new Poison();
        var bounds=new Rect(0,0,764,300);
        for(int i=0;i<379;i++) {
            if(i==136) actor.Kit.Cast(Skill.W);
            if(i==205) actor.Kit.Cast(Skill.E);
            if(i==265) actor.Kit.Cast(Skill.R);
            actor.Tick(.05,bounds);
            fog.Advance(actor,.05,new Point(actor.X,130),1);
            if(!all && i!=102 && i!=305) continue;
            var visual=new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.Linear);
            using(var dc=visual.RenderOpen()) {
                dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(18,31,52),Color.FromRgb(40,63,82),90),null,new Rect(0,0,960,320));
                fog.Paint(dc);
                dc.PushTransform(new TranslateTransform(actor.X,130));
                HeroArt.Draw(dc,actor);
                dc.Pop();
            }
            var image=new RenderTargetBitmap(960,320,96,96,PixelFormats.Pbgra32);
            image.Render(visual);
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(image));
            string frame="dist/hero-frames/"+i.ToString("D3")+".png";
            string still=i==102?"dist/q-trail.png":"dist/r-surge.png";
            using(var file=File.Create(all?frame:still)) png.Save(file);
            if(all && (i==102 || i==305)) File.Copy(frame,still,true);
        }
    }
}
