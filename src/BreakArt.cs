using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

sealed partial class Engineer
{
    static readonly Lazy<BitmapSource[]> breaks=new Lazy<BitmapSource[]>(delegate {
        var sheet=Load("breaks.png");
        var result=new BitmapSource[16];
        for(int i=0;i<16;i++)
            result[i]=Crop(sheet,(i%4)*sheet.PixelWidth/4,(i/4)*sheet.PixelHeight/4,
                           sheet.PixelWidth/4,sheet.PixelHeight/4);
        return result;
    });
    static readonly Geometry spark=Geometry.Parse("M0,-9 L2,-2 9,0 2,2 0,9 -2,2 -9,0 -2,-2 Z");
    static readonly Geometry bolt=Geometry.Parse("M1,-10 L-7,2 -1,2 -3,11 7,-3 2,-3 Z");
    static readonly Pen dark=new Pen(Brushes.MidnightBlue,1.6);
    static readonly Pen scribble=new Pen(Brushes.Black,1.45);
    static readonly Pen rim=new Pen(Brushes.White,4);
    static readonly FormattedText formTitle=new FormattedText("離職申請書",CultureInfo.GetCultureInfo("zh-TW"),
        FlowDirection.LeftToRight,new Typeface("Microsoft JhengHei UI"),13,Brushes.Maroon,1.0);

    static Geometry Tangle()
    {
        var g=new StreamGeometry();
        using(var ctx=g.Open()) {
            ctx.BeginFigure(new Point(-24,0),false,false);
            for(int i=0;i<175;i++) {
                double a=i*.49;
                ctx.LineTo(new Point(-16+32.0*i/174+11*Math.Sin(a),
                    (6+3*Math.Sin(a*.7))*Math.Cos(a)+2*Math.Sin(a*1.3)),true,true);
            }
        }
        g.Freeze();
        return g;
    }
    static readonly Geometry cloud=Tangle();

    internal static void DrawBreak(DrawingContext dc,Routine r)
    {
        double t=r.Elapsed,left=r.Duration-t;
        double angle=0,lift=0,size=156,baseY=180;
        int f;
        if(left<.65) {
            dc.DrawEllipse(Shadow,null,new Point(98,181),41,4);
            dc.DrawImage(daily.Value[0],new Rect(46,21,104,159));
            return;
        }
        if(r.Current==Activity.Flat) {
            f=t<1 ? 0 : t<2 ? 1 : left>2 ? 2 : 3;
            if(f==2) { size=182; baseY=207; }
            if(f==1) size=141;
            if(f==3) size=147;
        } else if(r.Current==Activity.Spin) {
            if(t<.85) f=8;
            else if(left<2) {
                f=9;
                angle=7*Math.Sin(9*left)*(left-.65);
            } else {
                // Six complete rotations with gradual acceleration and braking.
                double p=(t-.85)/(r.Duration-2.85);
                f=4+((int)(24*p*p*(3-2*p))%4);
                lift=6*Math.Sin(Math.PI*p);
            }
        } else {
            f=t<1.4 ? 10 : t<4.4 ? 11 : t<5.6 ? 12 : t<7.4 ? 13 : t<8.55 ? 14 : 15;
            if(f==13) angle=1.2*Math.Sin(31*t);
        }
        dc.DrawEllipse(Shadow,null,new Point(98,181),f==2 ? 78 : 40,4);
        dc.PushTransform(new RotateTransform(angle,98,180));
        if(f==10 && t<.7) dc.PushTransform(new ScaleTransform(-1,1,98,0));
        dc.DrawImage(breaks.Value[f],new Rect(98-size/2,baseY-size-lift,size,size));
        if(f==10 && t<.7) dc.Pop();
        dc.Pop();
        if(f<=2) {
            dc.PushTransform(new TranslateTransform(f==2 ? 46 : 98,(f==2 ? 75 : f==1 ? 37 : 13)+2*Math.Sin(5*t)));
            dc.PushTransform(new RotateTransform(7*Math.Sin(t*8)));
            dc.DrawGeometry(null,rim,cloud);
            dc.DrawGeometry(null,scribble,cloud);
            dc.Pop();
            dc.Pop();
        } else if(f>=4 && f<=9) {
            for(int i=0;i<5;i++) {
                double a=i*Math.PI*.4+t*(f==9 ? 2 : 5);
                double x=79*Math.Cos(a);
                double y=40+27*Math.Sin(a);
                if(Math.Abs(x)<54 && y>30) continue;
                dc.PushTransform(new TranslateTransform(98+x,y));
                dc.PushTransform(new RotateTransform(20*Math.Cos(a)));
                dc.DrawGeometry(i%2==0 ? Brushes.Gold : Brushes.Coral,dark,i%2==0 ? spark : bolt);
                dc.Pop();
                dc.Pop();
            }
        } else if(f>=11 && f<=14) {
            dc.DrawRoundedRectangle(Brushes.FloralWhite,dark,new Rect(57,1,82,22),4,4);
            dc.DrawText(formTitle,new Point(98-formTitle.Width/2,4));
        }
    }
}
