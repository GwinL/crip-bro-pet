using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

sealed partial class Engineer
{
    static readonly Lazy<BitmapSource[]> tired=new Lazy<BitmapSource[]>(LoadFatigue);
    static readonly Geometry Z=Geometry.Parse("M0,0 H10 L0,12 H10");
    static readonly Geometry Bang=Geometry.Parse("M0,0 L6,0 4,14 2,14 Z M1,17 H5 V21 H1 Z");
    static readonly Pen Border=new Pen(Brushes.White,5);
    static readonly Pen Ink=new Pen(Brushes.MidnightBlue,2.5);
    static readonly Pen Outline=new Pen(Brushes.White,2);

    static BitmapSource[] LoadFatigue()
    {
        var sheet=Load("fatigue.png");
        var frames=new BitmapSource[12];
        int[] centers={161,474,787,1100,161,474,787,1100,161,465,767,1110};
        for(int i=0;i<12;i++)
            frames[i]=Crop(sheet,centers[i]-144,418*(i/4),288,414);
        return frames;
    }

    static void DrawSleepMarks(DrawingContext dc,double time)
    {
        for(int i=0;i<3;i++) {
            double t=(time/2.4+i/3.0)%1;
            double scale=.6+t*.65;
            dc.PushOpacity(Math.Min(1,5*Math.Min(t,1-t)));
            dc.PushTransform(new TranslateTransform(139+t*23+3*Math.Sin(6*t),68-57*t));
            dc.PushTransform(new ScaleTransform(scale,scale));
            dc.DrawGeometry(null,Border,Z);
            dc.DrawGeometry(null,Ink,Z);
            dc.Pop();
            dc.Pop();
            dc.Pop();
        }
    }

    static void DrawFatigue(DrawingContext dc,Motion motion)
    {
        Routine r=motion.Daily;
        double t=r.Elapsed,p=r.Progress;
        int i=r.FatigueFrame;
        double height=159+Math.Sin(t*2.6), lift=0, lean=0;
        bool mirror=motion.Direction>0;
        if(r.Current==Activity.Doze) {
            height-=6*r.Nod;
            lean=-2.5*r.Nod;
        } else if(r.Current==Activity.Wake) {
            lift=13*Math.Sin(Math.PI*Math.Min(1,t/.36));
            lean=5*Math.Sin(38*t)*Math.Exp(-4*t);

            if(p>.82) {
                DrawDaily(dc,motion);
                return;
            }
        } else if(r.Current==Activity.Stretch) {
            height+=14*Math.Sin(Math.PI*p);
            if(i==10) {
                if(p>.595) mirror=!mirror;
                lean=2*Math.Sin(12*Math.PI*p);
            }
        } else if(i==1 || i==2) {
            height+=4*Math.Sin(p*Math.PI);
        }

        dc.DrawEllipse(Shadow,null,new Point(98,181),40-lift*.45,4);
        dc.PushTransform(new TranslateTransform(98,180-lift));
        dc.PushTransform(new ScaleTransform(mirror ? -1 : 1,1));
        dc.PushTransform(new RotateTransform(lean));
        var box=new Rect(-56,-height,112,height);
        dc.DrawImage(tired.Value[i],box);
        if(i==7 && t>1.35 && t<2.05) {
            // Mirror just the glasses and eyes during the nervous glance.
            dc.PushClip(new EllipseGeometry(new Point(-7,-height*.705),29,13));
            dc.PushTransform(new ScaleTransform(-1,1,-7,0));
            dc.DrawImage(tired.Value[i],box);
            dc.Pop();
            dc.Pop();
        }
        if(mirror) {
            double x=i==10 ? 2 : i==9 ? 12 : i==11 ? 10 : 18;
            dc.PushClip(new RectangleGeometry(new Rect(x-6,-height*.467-3,12,6)));
            dc.PushTransform(new ScaleTransform(-1,1,x,0));
            dc.DrawImage(tired.Value[i],box);
            dc.Pop();
            dc.Pop();
        }
        dc.Pop();
        dc.Pop();
        dc.Pop();
        if(r.Current==Activity.Doze && t>.45) DrawSleepMarks(dc,t);
        if(i==6) {
            dc.PushTransform(new TranslateTransform(151,24-lift));
            dc.PushTransform(new RotateTransform(16));
            dc.DrawGeometry(Brushes.OrangeRed,Outline,Bang);
            dc.Pop();
            dc.Pop();
        }
    }
}
