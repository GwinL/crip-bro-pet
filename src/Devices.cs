using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

sealed partial class Engineer
{
    // Decode each 3 x 2 sheet on first use, outside the per-frame loop.
    static readonly Lazy<BitmapSource[]> phones=SheetFrames("phone.png");
    static readonly Lazy<BitmapSource[]> games=SheetFrames("gaming.png");
    static readonly Lazy<BitmapSource[]> jobs=SheetFrames("overtime.png");

    static Lazy<BitmapSource[]> SheetFrames(string name)
    {
        return new Lazy<BitmapSource[]>(delegate {
            var sheet=Load(name);
            var frames=new BitmapSource[6];
            for(int i=0;i<6;i++) frames[i]=Crop(sheet,i%3*512,i/3*512,512,512);
            return frames;
        });
    }

    // Move just the thumb or fingers while keeping the laptop and feet planted.
    static void Gesture(DrawingContext dc,BitmapSource pose,double x,double y,
                        double width,double height,double dx,double dy)
    {
        dc.PushClip(new EllipseGeometry(new Point(x,y),width,height));
        dc.DrawImage(pose,new Rect(dx,dy,512,512));
        dc.Pop();
    }

    static void DrawDevice(DrawingContext dc, Motion motion)
    {
        var r=motion.Daily;
        int frame=r.DeviceFrame;
        bool playing=r.Current==Activity.Gaming;
        bool working=r.Current==Activity.Overtime;
        bool caught=r.Current==Activity.Caught;
        double t=r.Elapsed;
        var pose=(playing ? games : working ? jobs : phones).Value[frame];
        double size=playing ? 153 : working ? 141 : 162;
        double floor=playing ? 485 : working ? 500 : 501;
        double lift=0,lean=0;
        if(caught) {
            lift=13*Math.Sin(Math.PI*Math.Min(1,t/.4));
            lean=4*Math.Sin(t*35)*Math.Exp(-t*2);
        } else if(playing && frame==3) {
            lift=9*Math.Abs(Math.Sin((3-r.Duration+t)*6));
        } else if(playing && frame==4) {
            lean=1.8*Math.Sin(t*29);
        } else if(working && frame==4) {
            size-=3*Math.Sin((r.Progress-.78)*Math.PI/.14);
        } else if(!playing && !working && frame==3) {
            lean=.8*Math.Sin(t*16);
        }
        size+=Math.Sin(t*2.6);
        dc.DrawEllipse(Shadow,null,new Point(98,181),playing || working ? 59 : 39,4);
        dc.PushTransform(new TranslateTransform(98,180-lift));
        dc.PushTransform(new RotateTransform(lean));
        dc.PushTransform(new ScaleTransform(size/512,size/512));
        dc.PushTransform(new TranslateTransform(-256,-floor));
        dc.DrawImage(pose,new Rect(0,0,512,512));
        if(playing && (frame==1 || frame==2)) {
            Gesture(dc,pose,326,410,37,25,0,5*Math.Sin(33*t));
            if(frame==1) Gesture(dc,pose,68,419,51,42,5*Math.Sin(9*t),0);
        } else if(working && (frame==1 || frame==2)) {
            double tap=5*Math.Sin((frame==1 ? 20 : 35)*t);
            Gesture(dc,pose,242,364,24,24,0,tap);
            Gesture(dc,pose,302,367,37,23,0,-tap);
        } else if(working && frame==3) {
            double phase=(r.Progress-.52)/.11;
            double push=phase<.36 ? Math.Sin(Math.PI*phase/.36) : 0;
            Gesture(dc,pose,261,163,90,45,0,-7*push);
            Gesture(dc,pose,198,204,34,38,2*Math.Sin(14*t),3*Math.Cos(14*t)-7*push);
        } else if(!playing && !working && !caught && frame==0 && t<.55) {
            Gesture(dc,pose,225,142,104,34,-7,0);
        } else if(!playing && !working && !caught && (frame==2 || frame==3)) {
            Gesture(dc,pose,282,289,22,23,0,-7*Math.Max(0,Math.Sin(6*t)));
        }
        for(int i=0;i<4;i++) dc.Pop();
    }
}
