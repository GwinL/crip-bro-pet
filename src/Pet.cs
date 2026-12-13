using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;

using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

sealed class Engineer : FrameworkElement
{
    static readonly Rect Sheet = new Rect(0,0,1254,1254);
    static readonly Geometry Upper = Geometry.Parse("M0,0 H1254 V945 L875,946 854,989 Q720,1015 616,1024 Q452,1003 375,952 L0,952 Z");
    static readonly Geometry LeftLeg = Geometry.Parse("M300,946 L610,1015 613,1045 584,1090 580,1254 H300 Z");
    static readonly Geometry RightLeg = Geometry.Parse("M610,1015 L864,966 910,1254 H584 L584,1090 613,1045 Z");
    static readonly Geometry Logo = Geometry.Parse("M747,694 L839,689 841,728 748,732 Z");
    readonly BitmapSource art;
    readonly Brush pants = new SolidColorBrush(Color.FromRgb(28,31,49));
    public readonly Walk Motion = new Walk();

    public Engineer()
    {
        using (Stream input = Assembly.GetExecutingAssembly().GetManifestResourceStream("engineer.png"))
            art = BitmapFrame.Create(input, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        art.Freeze();
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
    }

    void Part(DrawingContext dc, Geometry clip)
    {
        dc.PushClip(clip);
        dc.DrawImage(art, Sheet);
        dc.Pop();
    }

    void Leg(DrawingContext dc, Geometry clip, double hip, double swing, double lift)
    {
        dc.PushTransform(new TranslateTransform(0,-lift));
        dc.PushTransform(new RotateTransform(swing,hip,1000));
        Part(dc,clip);
        dc.Pop();
        dc.Pop();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double angle = Motion.Phase * 2 * Math.PI;
        double step = Math.Cos(angle), up = -Math.Sin(angle);
        double bounce = 27 * up * up;
        dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(55,15,19,34)),null,new Point(75,174),46,4);
        dc.PushTransform(new TranslateTransform(75,10));
        dc.PushTransform(new ScaleTransform(-Motion.Direction * .126,.126));
        dc.PushTransform(new TranslateTransform(-627,0));
        // Overlap the hips behind the jacket as each leg pivots.
        dc.DrawEllipse(pants,null,new Point(619,975-bounce/2),202,66);
        Leg(dc,RightLeg,720,-18*step,Math.Max(0,-up)*77);
        Leg(dc,LeftLeg,505,18*step,Math.Max(0,up)*77);
        dc.PushTransform(new TranslateTransform(0,-bounce));
        dc.PushTransform(new RotateTransform(2.1*step,620,990));
        Part(dc,Upper);
        if (Motion.Direction > 0)
        {
            // Keep the lettering readable after turning around.
            dc.PushTransform(new ScaleTransform(-1,1,794,711));
            Part(dc,Logo);
            dc.Pop();
        }
        for (int i=0;i<5;i++) dc.Pop();
    }
}

sealed class Pet : Window
{
    readonly Engineer sprite = new Engineer();
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(25) };
    bool paused;

    Pet()
    {
        Title = "瘸哥桌寵";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowActivated = ShowInTaskbar = false;
        Width = 150;
        Height = 182;
        Content = sprite;
        Rect area = SystemParameters.WorkArea;
        Left = sprite.Motion.X = area.Left + (area.Width - Width) * .35;
        Top = area.Bottom - Height;

        var menu = new ContextMenu();
        var pause = new MenuItem {Header="暫停走路"};
        pause.Click += delegate {
            paused = !paused;
            pause.Header = paused ? "繼續走路" : "暫停走路";
        };
        var quit = new MenuItem {Header="關閉瘸哥"};
        quit.Click += delegate { Close(); };
        menu.Items.Add(pause);
        menu.Items.Add(quit);
        ContextMenu = menu;
        timer.Tick += delegate {
            double elapsed = clock.Elapsed.TotalSeconds;
            clock.Restart();
            if (menu.IsOpen) return;
            Rect bounds = SystemParameters.WorkArea;
            sprite.Motion.Advance(paused ? 0 : elapsed,bounds.Left,bounds.Right-Width);
            Left = sprite.Motion.X;
            Top = bounds.Bottom - Height;
            if (!paused) sprite.InvalidateVisual();
        };
        Loaded += delegate { clock.Restart(); timer.Start(); };
        Closed += delegate { timer.Stop(); };
    }

    [STAThread]
    static void Main()
    {
        new Application().Run(new Pet());
    }
}

