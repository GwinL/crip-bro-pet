using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Fixed screen coordinates keep old clouds in place when the pet turns.
sealed class Poison : FrameworkElement
{
    struct Puff {
        public double X,Y,Age,Life,Wind,Rise,Phase,Size;
        public int Type;
    }
    readonly List<Puff> clouds=new List<Puff>(100);
    readonly Random rng=new Random(9487);
    double delay;
    public int Count { get { return clouds.Count; } }
    public void Clear() { clouds.Clear(); delay=0; InvalidateVisual(); }
    static readonly BitmapSource[][] sprites={Cloud(12),Cloud(27),Cloud(51)};
    static readonly Brush lime=Theme.Paint("#C4FF58");
    // Precompute turbulent cloud textures once, then animate only position and opacity.
    static BitmapSource[] Cloud(int seed)
    {
        const int n=112;
        var random=new Random(seed);
        var data=new byte[n*n*4];
        double[] field=new double[n*n];
        for(int size=28;size>=2;size/=2) {
            int width=n/size+2;
            var grid=new double[width*width];
            for(int i=0;i<grid.Length;i++) grid[i]=random.NextDouble()-.5;
            for(int y=0;y<n;y++) for(int x=0;x<n;x++) {
                int j=y/size*width+x/size;
                double a=(x%size)/(double)size,b=(y%size)/(double)size;
                a=a*a*(3-2*a); b=b*b*(3-2*b);
                field[y*n+x]+=Math.Sqrt(size/28.0)*((1-b)*(grid[j]*(1-a)+grid[j+1]*a)+
                    b*(grid[j+width]*(1-a)+grid[j+width+1]*a));
            }
        }
        for(int i=0;i<field.Length;i++) {
            double x=(i%n-56)/56.0,y=(i/n-56)/56.0;
            double r=Math.Sqrt(x*x+y*y),noise=field[i];
            double a=Clamp((1-r)*4)*Clamp(1.29-1.56*r+noise*.96);
            double light=Clamp(.95-r*.8+noise*.85);
            data[4*i]=(byte)(32+44*light);
            data[4*i+1]=(byte)(132+123*light);
            data[4*i+2]=(byte)(8+144*light*light);
            data[4*i+3]=(byte)(215*a);
        }
        var textures=new BitmapSource[17];
        var mapped=new byte[data.Length];
        for(int step=1;step<textures.Length;step++) {
            for(int i=0;i<data.Length;i+=4) {
                int a=data[i+3]*step/16;
                for(int j=0;j<3;j++) mapped[i+j]=(byte)(data[i+j]*a/255);
                mapped[i+3]=(byte)a;
            }
            textures[step]=BitmapSource.Create(n,n,96,96,PixelFormats.Pbgra32,null,mapped,n*4);
            textures[step].Freeze();
        }
        return textures;
    }
    static double Clamp(double v) { return Math.Max(0,Math.Min(1,v)); }
    static void Smoke(DrawingContext dc,int type,double x,double y,double r,double opacity)
    {
        int step=(int)(Clamp(opacity)*16+.5);
        if(step>0) dc.DrawImage(sprites[type%3][step],new Rect(x-r,y-r,2*r,2*r));
    }
    static readonly Brush core=Theme.Paint("#EEFF89");
    static readonly Brush glow=Theme.Paint("#56FF55");
    static void Vent(DrawingContext dc,double x,double y,int side,double t,double length)
    {
        for(int i=0;i<13;i++) {
            double u=(t*1.9+i/13.0)%1;
            double px=x+side*(u*32+8*Math.Sin(u*7-7*t)*u);
            double py=y-length*u;
            double fade=(1-u)*(1-u);
            if(i%2==0) Smoke(dc,i,px,py,9+19*u,1-u);
            dc.PushOpacity(fade);
            dc.DrawEllipse(glow,null,new Point(px,py),5+u*4,7);
            dc.DrawEllipse(core,null,new Point(px,py),2+u*2,4);
            dc.Pop();
        }
    }
    public static void Jet(DrawingContext dc,Alchemist kit)
    {
        Point p=HeroArt.Outlet(kit);
        if(kit.Surge) {
            double t=kit.Time-1.72;
            Vent(dc,p.X,p.Y,1,t,p.Y-2);
            for(int side=-1;side<=1;side+=2) {
                Vent(dc,98+side*44,133,side,t,111);
                Vent(dc,98+side*41,102,side,t+.12,91);
            }
        }
        for(int i=0;i<11;i++) {
            double u=(kit.Time*2.6+i/11.0)%1;
            Smoke(dc,i,p.X+u*(kit.Surge?48:34),p.Y-u*(kit.Surge?38:10)+Math.Sin(8*u+kit.Time*9)*u*5,
                5+u*16,.97-.64*u);
        }
    }
    public static void Aura(DrawingContext dc,double t)
    {
        double pulse=Clamp(1-t/.65);
        dc.PushOpacity(.67+pulse*.33);
        Vent(dc,67,148,-1,t,64+31*pulse);
        Vent(dc,125,144,1,t+.25,71+25*pulse);
        for(int i=0;i<18;i++) {
            double u=(t*1.65+i*.37)%1;
            double x=98+Math.Sin(i*4.7+u*1.6)*(37+pulse*19),y=167-u*(80+36*pulse);
            Smoke(dc,i,x,y,11+12*u,(1-u)*(.53+pulse*.38));
            dc.PushOpacity(1-u);
            dc.DrawEllipse(lime,null,new Point(x+7,y-9),1.6,2.5);
            dc.Pop();
        }
        dc.Pop();
    }
    public void Advance(Motion m,double dt,Point origin,double scale)
    {
        for(int i=clouds.Count-1;i>=0;i--) {
            var p=clouds[i]; p.Age+=dt;
            if(p.Age>=p.Life) clouds.RemoveAt(i); else clouds[i]=p;
        }
        var k=m.Kit;
        delay-=dt;
        if((k.Active==Skill.Q || k.Surge) && !m.Pressed && delay<=0) {
            bool r=k.Surge;
            delay=r?.061:.092;
            Point nozzle=HeroArt.Outlet(k);
            for(int j=0;j<(r?2:1);j++) {
                double offset=j==0?nozzle.X-98:rng.NextDouble()*84-42;
                clouds.Add(new Puff {
                    X=origin.X+(98-m.Direction*offset)*scale,Y=origin.Y+(j==0?nozzle.Y:134)*scale,
                    Wind=-m.Direction*(30+rng.NextDouble()*46)*scale,
                    Rise=(r?90+rng.NextDouble()*75:rng.NextDouble()*88-16)*scale,
                    Phase=rng.NextDouble()*6.28,Size=(43+rng.NextDouble()*36)*scale,
                    Life=r?1.6:6.0,Type=rng.Next(3)
                });
            }
        }
        InvalidateVisual();
    }
    public void Paint(DrawingContext dc)
    {
        foreach(var p in clouds) {
            double u=p.Age/p.Life;
            double x=p.X+p.Wind*(1-Math.Exp(-p.Age*3))+12*Math.Sin(p.Phase+p.Age*2)*u;
            double y=p.Y-p.Rise*Math.Sqrt(u)+14*Math.Sin(p.Phase+p.Age*2.2);
            double radius=p.Size*(.24+Math.Min(.78,p.Age*1.6)+.35*u);
            Smoke(dc,p.Type,x,y,radius,.57*(1-u*u));
            dc.PushOpacity(.82*(1-u));
            dc.DrawEllipse(lime,null,new Point(x+radius*.34,y-radius*.43),2,2);
            dc.Pop();
        }
    }
    protected override void OnRender(DrawingContext dc) { Paint(dc); }
}

sealed class MistWindow : Window
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    readonly Poison fog=new Poison();
    public MistWindow()
    {
        WindowStyle=WindowStyle.None;
        AllowsTransparency=true;
        Background=Brushes.Transparent;
        ResizeMode=ResizeMode.NoResize;
        ShowInTaskbar=false;
        ShowActivated=false;
        Focusable=false;
        IsHitTestVisible=false;
        Content=fog;
    }
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        Pet.MakePassive(new WindowInteropHelper(this).Handle);
    }
    public void Clear() { fog.Clear(); if(IsVisible) Hide(); }
    public void Step(Pet pet,Motion m,Rect work,double dt,double scale)
    {
        double h=Math.Min(work.Height,350*scale);
        if(Width!=work.Width || Left!=work.Left || Height!=h || Top!=work.Bottom-h) {
            fog.Clear();
            Width=work.Width; Left=work.Left; Height=h; Top=work.Bottom-h;
        }
        fog.Advance(m,dt,new Point(m.X-work.Left,h-190*scale-m.Height),scale);
        if(fog.Count==0) { if(IsVisible) Hide(); return; }
        if(Topmost!=pet.Topmost) Topmost=pet.Topmost;
        if(!IsVisible) {
            Show();
            // Keep the pet in front of its own trail.
            SetWindowPos(new WindowInteropHelper(this).Handle,new WindowInteropHelper(pet).Handle,0,0,0,0,0x13);
        }
    }
}

sealed partial class Pet
{
    MistWindow mist;
    internal static void MakePassive(IntPtr h)
    {
        // WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW
        SetWindowLong(h,-20,GetWindowLong(h,-20)|0x080000A0);
    }
    void UpdateMist(double dt)
    {
        var m=sprite.Motion;
        if(m.Hero==HeroKind.None || m.Paused || m.Dragging || ContextMenu.IsOpen) {
            if(mist!=null && mist.IsVisible) mist.Clear();
            return;
        }
        if(mist==null) mist=new MistWindow();
        mist.Step(this,m,work,dt,Width/196);
    }
}
