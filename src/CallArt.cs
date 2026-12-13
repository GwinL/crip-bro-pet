using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

sealed partial class Engineer
{
    static readonly Lazy<BitmapSource[]> calls=new Lazy<BitmapSource[]>(delegate {
        var result=new BitmapSource[18];
        var phone=Load("call.png");
        var leave=Load("leave.png");
        for(int i=0;i<9;i++) {
            int x=i%3*418,y=i/3*418;
            result[i]=Crop(phone,x,y,418,418);
            result[i+9]=Crop(leave,x,y,418,418);
        }
        return result;
    });

    internal static void DrawCall(DrawingContext dc, Motion m)
    {
        var c=m.Call;
        int f=c.Frame;
        if(f<0) return;
        double t=c.Time;
        double size=161, lift=0, angle=0;
        bool moving=f>=11 && f<=14;
        if(f==0 || f>=15) {
            lift=12*Math.Sin(Math.PI*Math.Min(t/.44,1));
            angle=5*Math.Sin(35*t)*Math.Exp(-3*t);
            if(f==15) size=143;
        } else if(f>=1 && f<=4) {
            double panic=f==3 ? 1 : .45;
            angle=panic*3*Math.Sin(30*t);
            lift=panic*4*Math.Abs(Math.Sin(16*t));
        } else if(f==7) {
            size-=6*Math.Sin((t%1.25-.76)*Math.PI/.49);
        } else if(f==10 || f==11 || f==12) {
            lift=10*Math.Abs(Math.Sin(t*14));
        } else if(f==13 || f==14) {
            size-=3*Math.Abs(Math.Cos(t*11.3));
        } else if(f==8) {
            size-=5*Math.Min(1,t);
        }
        dc.PushClip(new RectangleGeometry(new Rect(0,0,196,190)));
        dc.PushTransform(new TranslateTransform(98+c.Offset,180));
        dc.DrawEllipse(Shadow,null,new Point(0,1),42-lift*.4,4);
        dc.PushTransform(new RotateTransform(angle));
        if(moving && m.Direction>0) dc.PushTransform(new ScaleTransform(-1,1));
        dc.DrawImage(calls.Value[f],new Rect(-size/2,-size-lift,size,size));
        if(moving && m.Direction>0) dc.Pop();
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }
}
