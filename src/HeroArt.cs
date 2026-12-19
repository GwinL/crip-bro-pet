using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

static class HeroArt
{
    static readonly Brush ink=Theme.Paint("#172337"), EngineerShade=Theme.Paint("#462B3545");
    static readonly Pen edge=new Pen(ink,2.5), white=new Pen(Brushes.White,1.5);
    static readonly Brush silicon=new LinearGradientBrush(new GradientStopCollection {
        new GradientStop(Colors.DarkSlateBlue,0), new GradientStop(Colors.MediumTurquoise,.28),
        new GradientStop(Colors.Plum,.5), new GradientStop(Colors.RoyalBlue,.72),new GradientStop(Colors.Teal,1)},37);

    static readonly BitmapSource[][] frames=new BitmapSource[4][];
    // The supplied JPEG sheets have a white matte. Key only near-white pixels at decode time.
    static readonly BitmapSource[] adhesive=new BitmapSource[3];
    // The hand-painted atlas includes three isolated pieces of glue in its bottom row.
    // Split only those pixels so the projectile can move independently of the thrower.
    static void ReadAdhesive(byte[] pixels,int stride)
    {
        for(int frame=0;frame<3;frame++) {
            int w=frame==0?150:224,h=frame==0?110:126;
            int top=frame==0?140:386;
            var patch=new byte[w*h*4];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
                int py=top+y;
                if(frame==0 && x>=(py<200?150:py<207?127:104)) continue;
                if(frame==1 && (x>=199 || (py<410 && x>=143))) continue;
                if(frame==2 && x>=223) continue;
                int src=(512+py)*stride+(512*frame+x)*4;
                Buffer.BlockCopy(pixels,src,patch,(y*w+x)*4,4);
                pixels[src+3]=0;
            }
            adhesive[frame]=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,patch,w*4);
            adhesive[frame].Freeze();
        }
    }
    static BitmapSource[] Load(Skill skill)
    {
        int cols=skill==Skill.W?3:4,rows=skill==Skill.R?4:2;
        using(var input=typeof(Pet).Assembly.GetManifestResourceStream(skill==Skill.W?"W.png":skill+".jpg")) {
            var raw=BitmapFrame.Create(input,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
            var source=new FormatConvertedBitmap(raw,PixelFormats.Bgra32,null,0);
            int width=source.PixelWidth,height=source.PixelHeight,stride=width*4;
            var pixels=new byte[stride*height];
            source.CopyPixels(pixels,stride,0);
            if(skill==Skill.W) {
                for(int i=3;i<pixels.Length;i+=4) if(pixels[i]<75) pixels[i]=0;
                ReadAdhesive(pixels,stride);
            }
            else for(int i=0;i<pixels.Length;i+=4) {
                int low=Math.Min(pixels[i],Math.Min(pixels[i+1],pixels[i+2]));
                if(low>=237) pixels[i+3]=0;
                else if(low>200) pixels[i+3]=(byte)((237-low)*255/37);
            }
            var image=BitmapSource.Create(width,height,96,96,PixelFormats.Bgra32,null,pixels,stride);
            image.Freeze();
            var result=new BitmapSource[cols*rows];
            int w=width/cols,h=height/rows;
            for(int i=0;i<result.Length;i++) {
                var frame=new CroppedBitmap(image,new Int32Rect(i%cols*w,i/cols*h,w,h));
                frame.Freeze();
                result[i]=frame;
            }
            return result;
        }
    }
    static readonly int[] qx={252,254,249,225,246,238,245,224},qy={108,125,107,97,105,126,107,96};
    public static Point Outlet(Alchemist k)
    {
        int f=k.Frame;
        if(k.Active==Skill.Q) return new Point(98+(qx[f]-168)*.44,18+qy[f]*.44);
        if(f==7) return new Point(126,76);
        return new Point(111,52+(f%4==1?10:0));
    }
    static double Limit(double n) { return Math.Min(1,Math.Max(0,n)); }
    static void Oval(DrawingContext d,Brush fill,Pen p,double x,double y,double w,double h)
    { d.DrawEllipse(fill,p,new Point(x,y),w,h); }
    static void Line(DrawingContext d,Pen p,double x,double y,double x2,double y2)
    { d.DrawLine(p,new Point(x,y),new Point(x2,y2)); }
    static void Wafer(DrawingContext d,double t,bool sticky)
    {
        double u=Limit((t-1.18)/.85);
        double x=t<.55?56:t<.79?62:t<1.01?64:75+87*u;
        double y=t<.55?158:t<.79?124:t<1.01?74:43+115*u*u-104*u*(1-u);
        if(!sticky && t>2.03) y-=Math.Abs(Math.Sin((t-2.03)*9))*18*(1-Limit((t-2.03)/.87));
        d.PushOpacity(Limit(t*5)*Limit((3.1-t)*3));
        Oval(d,EngineerShade,null,x,175,18,3);
        d.PushTransform(new TranslateTransform(x,y));
        d.PushTransform(new RotateTransform(450*u-25));
        d.PushTransform(new ScaleTransform(.82+.17*Math.Cos(4*Math.PI*u),1));
        Oval(d,silicon,edge,0,0,19,19);
        for(int i=-3;i<=3;i++) {
            double b=Math.Sqrt(324-i*i*25);
            Line(d,grid,i*5,-b,i*5,b);
            Line(d,grid,-b,i*5,b,i*5);
        }
        Oval(d,null,white,0,0,17.7,17.7);
        Oval(d,ink,null,0,18,2,2);
        d.Pop();d.Pop();d.Pop();d.Pop();
    }
    static readonly Pen grid=new Pen(Brushes.White,.55);
    static void Glue(DrawingContext d,double t)
    {
        if(t<.91) return;
        if(t<1.56) {
            double u=(t-.91)/.65;
            double x=42-14*u,y=80+91*u-46*4*u*(1-u);
            d.PushTransform(new TranslateTransform(x,y));
            d.PushTransform(new RotateTransform(42-132*u));
            d.DrawImage(adhesive[0],new Rect(-12,-16,45,33));
            d.Pop();d.Pop();
        } else if(t<1.91) {
            double u=(t-1.56)/.35;
            double height=29+18*Math.Sin(u*Math.PI);
            d.DrawImage(adhesive[1],new Rect(1,184-height,74,height));
        } else {
            d.DrawImage(adhesive[2],new Rect(-1,149,69,41));
        }
    }

    public static void Draw(DrawingContext d,Motion m)
    {
        var k=m.Kit;
        int id=(int)k.Active;
        if(frames[id]==null) frames[id]=Load(k.Active);
        var sprite=frames[id][k.Frame];
        double scale=k.Active==Skill.R?.65:k.Active==Skill.W?.33:.44;
        double w=sprite.PixelWidth*scale,h=sprite.PixelHeight*scale;
        d.PushTransform(new ScaleTransform(-m.Direction,1,98,0));
        Oval(d,EngineerShade,null,98,181,44,4);
        if(k.Sticky) {
            d.PushTransform(new ScaleTransform(-1,1,98,0));
            Glue(d,Math.Max(2,k.Time+.5));
            d.Pop();
        }
        if(k.Active==Skill.Q || k.Surge) Poison.Jet(d,k);
        double left=98-w/2;
        if(k.Active==Skill.W) left+=k.Frame==0?-16:k.Frame==3?-6:k.Frame==5?2:0;
        d.DrawImage(sprite,new Rect(left,184-h,w,h));
        if(k.Surge) Poison.Aura(d,k.Time-1.72);
        if(k.Active==Skill.E) Wafer(d,k.Time,k.Sticky);
        if(k.Active==Skill.W) Glue(d,Math.Min(k.Time,3.04));
        d.Pop();
    }
}
