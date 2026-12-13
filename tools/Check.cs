using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;

class Check
{
    [STAThread] static void Main()
    {
        var e = new Engineer();
        var m = e.Motion;
        int turns = 0;
        for(int i=0;i<1000;i++){
            int old = m.Direction;
            m.Advance(.025,0,200);
            if(m.X<0 || m.X>200) throw new Exception();
            if(old!=m.Direction) turns++;
        }
        if(turns<8) throw new Exception();
        var result = new RenderTargetBitmap(900,182,96,96,PixelFormats.Pbgra32);
        for(int i=0;i<6;i++){
            e = new Engineer();
            e.Motion.X=100;
            e.Motion.Direction=i<3 ? -1 : 1;
            for(int j=0;j<i%3*2;j++) e.Motion.Advance(6.0/68,0,200);
            e.Measure(new Size(150,182));
            e.Arrange(new Rect(i*150,0,150,182));
            e.UpdateLayout();
            result.Render(e);
        }
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(result));
        using(var file=File.Create("dist/pet-preview.png")) png.Save(file);
        Console.WriteLine("Passed");
    }
}

