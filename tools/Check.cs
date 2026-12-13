using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;

class Check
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
    [STAThread] static void Main()
    {
        Physics();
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
