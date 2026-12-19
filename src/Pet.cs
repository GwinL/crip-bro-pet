using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

sealed partial class Engineer : FrameworkElement
{
    static readonly Brush Shadow = new SolidColorBrush(Color.FromArgb(60,15,19,34));
    internal static readonly BitmapSource master = Load("engineer.png");
    static readonly BitmapSource walk = Load("walk.png");
    public readonly Motion Motion = new Motion();

    static BitmapSource Load(string name)
    {
        using (Stream input = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) {
            var art = BitmapFrame.Create(input, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            // Ignore barely visible alpha noise so empty pixels pass clicks through.
            var source = new FormatConvertedBitmap(art, PixelFormats.Bgra32, null, 0);
            int stride = source.PixelWidth*4;
            byte[] pixels = new byte[stride*source.PixelHeight];
            source.CopyPixels(pixels,stride,0);
            for (int i=3;i<pixels.Length;i+=4)
                if (pixels[i]<96) pixels[i]=0;
            var bitmap = BitmapSource.Create(source.PixelWidth,source.PixelHeight,96,96,
                PixelFormats.Bgra32,null,pixels,stride);
            bitmap.Freeze();
            return bitmap;
        }
    }

    static BitmapSource Crop(BitmapSource source,int x,int y,int w,int h)
    {
        var sprite = new CroppedBitmap(source,new Int32Rect(x,y,w,h));
        sprite.Freeze();
        return sprite;
    }

    static readonly Lazy<BitmapSource[]> daily = new Lazy<BitmapSource[]>(DailyFrames);
    static BitmapSource[] DailyFrames()
    {
        var sheet=Load("daily.png");
        var frames=new BitmapSource[9];
        int[] center={235,627,1019};
        for(int i=0;i<9;i++)
            frames[i]=Crop(sheet,center[i%3]-134,i/3*418,268,412);
        return frames;
    }

    static void DrawDaily(DrawingContext dc,Motion m)
    {
        var r=m.Daily;
        int index=r.Frame;
        // The final sip frames face the opposite way. Keep the cup on the same side.
        bool mirror=(m.Direction>0) != (index>=7);
        double breath=Math.Sin(r.Elapsed*2.3);
        double h=159+1.25*breath;
        if (index==8) h+=1.8*Math.Sin((r.Progress-.4)*Math.PI/.23);
        if (index==5) h-=2;
        dc.DrawEllipse(Shadow,null,new Point(98,181),40,4);
        dc.PushTransform(new TranslateTransform(98,180));
        dc.PushTransform(new ScaleTransform(mirror ? -1 : 1,1));
        var box=new Rect(-52,-h,104,h);
        dc.DrawImage(daily.Value[index],box);
        if (mirror && index!=6) {
            // Keep jacket embroidery legible.
            double logoX=18;
            dc.PushClip(new RectangleGeometry(new Rect(logoX-6,-h*.47-3,12,6)));
            dc.PushTransform(new ScaleTransform(-1,1,logoX,0));
            dc.DrawImage(daily.Value[index],box);
            dc.Pop();
            dc.Pop();
        }
        dc.Pop();
        dc.Pop();
    }
    static readonly Lazy<BitmapSource[]> reactionFrames=new Lazy<BitmapSource[]>(delegate {
        var fall=Load("fall.png");
        return new BitmapSource[] {
            Crop(fall,52,0,498,616), Crop(fall,600,150,654,390),
            Crop(fall,40,668,560,581), Crop(fall,710,628,475,626)
        };
    });
    static BitmapSource[] reaction { get { return reactionFrames.Value; } }
    static readonly Lazy<BitmapSource[]> recoveryFrames=new Lazy<BitmapSource[]>(delegate {
        var sticks=Load("crutches.png");
        return new BitmapSource[] {
            Crop(sticks,46,0,520,619), Crop(sticks,674,0,520,619),
            Crop(sticks,46,629,520,619), Crop(sticks,674,629,520,619)
        };
    });
    static BitmapSource[] recovery { get { return recoveryFrames.Value; } }

    // Anchor each pose at the belt and sole. Keep the cup in one hand throughout.
    static readonly BitmapSource[] steps = {
        Crop(walk,60,6,340,433), Crop(walk,503,6,340,433),
        Crop(walk,946,6,340,433),
        Crop(walk,1390,448,340,433), Crop(walk,503,448,340,433),
        Crop(walk,946,448,340,433)
    };
    static readonly Geometry Trousers = Geometry.Parse("M0,333 L105,333 118,307 220,307 233,345 340,345 V433 H0 Z");
    static readonly Geometry Torso = Geometry.Parse("M0,0 H340 V345 H233 L220,311 118,311 105,333 H0 Z");

    // Lettering stays left-to-right when the body faces right.
    static void DrawPose(DrawingContext dc, BitmapSource pose, Rect box, bool right)
    {
        dc.DrawImage(pose,box);
        if (!right) return;
        Rect patch;
        if (pose==master) patch = new Rect(749,693,91,36);
        else if (pose==steps[0]) patch = new Rect(176,221,37,16);
        else if (reactionFrames.IsValueCreated && pose==reaction[0]) patch = new Rect(281,305,46,26);
        else if (reactionFrames.IsValueCreated && pose==reaction[1]) patch = new Rect(320,266,48,28);
        else if (reactionFrames.IsValueCreated && pose==reaction[2]) patch = new Rect(302,261,49,28);
        else if (reactionFrames.IsValueCreated && pose==reaction[3]) patch = new Rect(280,322,55,28);
        else if (pose==recovery[0]) patch = new Rect(264,248,39,28);
        else if (pose==recovery[1]) patch = new Rect(264,245,40,26);
        else if (pose==recovery[2]) patch = new Rect(257,249,44,26);
        else patch = new Rect(261,245,44,27);
        double scale = box.Height/pose.PixelHeight;
        patch.Scale(scale,scale);
        patch.Offset(box.X,box.Y);
        dc.PushClip(new RectangleGeometry(patch));
        dc.PushTransform(new ScaleTransform(-1,1,patch.X+patch.Width/2,0));
        dc.DrawImage(pose,box);
        dc.Pop();
        dc.Pop();
    }
    void Stride(DrawingContext dc, BitmapSource legs, Rect box, double phase)
    {
        dc.PushTransform(new TranslateTransform(box.X,box.Y));
        dc.PushTransform(new ScaleTransform(box.Width/340,box.Height/433));
        Rect local = new Rect(0,0,340,433);
        dc.PushClip(Trousers);
        dc.DrawImage(legs,local);
        dc.Pop();
        dc.PushTransform(new RotateTransform(1.6*Math.Sin(phase*2*Math.PI),170,310));
        dc.PushClip(Torso);
        DrawPose(dc,steps[0],local,Motion.Direction>0);
        for(int i=0;i<4;i++) dc.Pop();
    }
    public Engineer()
    {
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
    }

    protected override void OnRender(DrawingContext dc)
    {
        Motion m = Motion;
        if (m.Hero!=HeroKind.None) { HeroArt.Draw(dc,m); return; }
        if (m.Call.Active) { DrawCall(dc,m); return; }
        double age = m.Age;
        double pulse = m.Pulse > 0 ? Math.Sin(m.Pulse*15)*m.Pulse : 0;
        if (m.State == ActionState.Down) pulse *= .55;
        bool striding = false;
        double tilt = 0, height = 158, lift = 0;
        BitmapSource pose = master;
        if (m.State == ActionState.Held || m.State == ActionState.Air) {
            pose = reaction[0];
            height = 147;
            tilt = m.Dragging ? 7*Math.Sin(age*10) : Math.Max(-23,Math.Min(23,m.VX*.021));
        } else if (m.State == ActionState.Down) {
            pose = reaction[1];
            height = 101;
        } else if (m.State == ActionState.Rising) {
            pose = reaction[age < .53 ? 2 : 3];
            height = 133 + 21*age;
        } else if (m.State == ActionState.Walk) {
            if (m.CrutchTime > 0) {
                double phase = ((Motion.Recovery-m.CrutchTime)/1.04)%1;
                pose = recovery[(int)(phase*4)];
                height = 158 + 3*Math.Sin(phase*2*Math.PI);
            } else if (m.Daily.Current!=Activity.Walk) {
                if (m.Daily.Current>=Activity.Flat) DrawBreak(dc,m.Daily);
                else if (m.Daily.Current>=Activity.Phone) DrawDevice(dc,m);
                else if (m.Daily.Current>=Activity.Yawn) DrawFatigue(dc,m);
                else DrawDaily(dc,m);
                return;
            } else {
                striding = m.Turn == 0;
                if (striding) pose = steps[(int)(m.Phase*steps.Length)];
                height = 158 - 3*Math.Cos(m.Phase*4*Math.PI);
            }
        } else {
            lift = 8*Math.Sin(Math.Min(1,age/.32)*Math.PI);
        }

        if (m.Height < 30)
            dc.DrawEllipse(Shadow,null,new Point(98,181),46*(1-m.Height/30),4);
        double w = height*pose.PixelWidth/pose.PixelHeight;
        dc.PushTransform(new TranslateTransform(98,180-lift));
        dc.PushTransform(new RotateTransform(tilt,0,-height/2));
        dc.PushTransform(new ScaleTransform(-m.Direction*(1-pulse*.28),1+pulse*.40));
        Rect box = new Rect(-w/2,-height,w,height);
        if (striding) Stride(dc,pose,box,m.Phase);
        else DrawPose(dc,pose,box,m.Direction>0);
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }
}
sealed partial class Pet : Window
{
    readonly Engineer sprite = new Engineer();
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(25) };
    // Convert the screen point back to desktop DIPs, independent of window motion.
    Point Pointer(MouseEventArgs e)
    {
        Point physical = PointToScreen(e.GetPosition(this));
        return PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice.Transform(physical);
    }

    Rect Limits()
    {

        return new Rect(work.Left,work.Top,Math.Max(0,work.Width-Width),Math.Max(0,work.Height-Height));
    }

    void Display()
    {
        Left = sprite.Motion.X;
        Top = work.Bottom - Height - sprite.Motion.Height;
        sprite.InvalidateVisual();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        timer.Interval=TimeSpan.FromMilliseconds(25);
        if(mist!=null) mist.Clear();
        if (CaptureMouse()) sprite.Motion.Press(Pointer(e),clock.Elapsed.TotalSeconds);
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!sprite.Motion.Pressed) return;
        Point cursor=Pointer(e);
        FollowPointer(cursor);
        sprite.Motion.Move(cursor,clock.Elapsed.TotalSeconds,Limits());
        Display();
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {

        Point cursor=Pointer(e);
        if(sprite.Motion.Dragging) FollowPointer(cursor);
        sprite.Motion.Release(cursor,clock.Elapsed.TotalSeconds,Limits(),false);
        if (sprite.Motion.State==ActionState.Air) Remember();
        ReleaseMouseCapture();
        Display();
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        sprite.Motion.Release(new Point(),clock.Elapsed.TotalSeconds,Limits(),true);
        base.OnLostMouseCapture(e);
    }

    readonly Ringtone ring=new Ringtone();
    void AddAction(MenuItem group,string label,Activity kind)
    {
        var item=new MenuItem {Header=label};
        item.Click+=delegate { sprite.Motion.Call.Cancel(); sprite.Motion.Daily.Interrupt(kind); Display(); };
        group.Items.Add(item);
    }

    Pet()
    {
        Title = "瘸哥桌寵";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowActivated = ShowInTaskbar = false;
        Width = 196;
        Height = 190;
        sprite.Width=196;
        sprite.Height=190;
        Content=new Viewbox { Child=sprite };
        work=SystemParameters.WorkArea;
        Left = sprite.Motion.X = work.Left + (work.Width - Width) * .35;
        Top = work.Bottom - Height;

        var call=sprite.Motion.Call;
        var options=RingOptions.Load(RingOptions.Folder);
        call.RingSeconds=options.Seconds;
        call.Ring+=delegate(bool on) { if(on) ring.Play(options); else ring.Stop(); };
        var menu = new ContextMenu();
        var pause = new MenuItem {Header="暫停自主活動"};
        pause.Click += delegate {
            ring.Stop();
            if (call.Active) {
                call.Cancel();
                sprite.Motion.Daily.Start(Activity.Walk);
                Display();
            }
            sprite.Motion.Paused = !sprite.Motion.Paused;
            if(mist!=null) mist.Clear();
            pause.Tag=sprite.Motion.Paused ? "\uE768" : "\uE769";
            pause.Header = sprite.Motion.Paused ? "繼續自主活動" : "暫停自主活動";
        };
        var daily=new MenuItem {Header="日常動作"};
        var tired=new MenuItem {Header="疲勞動作"};
        var fun=new MenuItem {Header="娛樂與工作"};
        AddAction(daily,"散步",Activity.Walk);
        AddAction(daily,"待機張望",Activity.Idle);
        AddAction(daily,"發呆",Activity.Daze);
        AddAction(daily,"喝咖啡",Activity.Coffee);
        AddAction(daily,"偷滑手機",Activity.Phone);
        AddAction(tired,"打哈欠",Activity.Yawn);
        AddAction(tired,"打個瞌睡",Activity.Doze);
        AddAction(tired,"突然驚醒",Activity.Wake);
        AddAction(tired,"伸懶腰",Activity.Stretch);
        AddAction(fun,"打電動",Activity.Gaming);
        AddAction(fun,"加班",Activity.Overtime);
        var eventsMenu=new MenuItem {Header="特殊事件"};
        var incoming=new MenuItem {Header="公司來電"};
        var leaving=new MenuItem {Header="下班又被叫回來"};
        incoming.Click+=delegate { call.Begin(sprite.Motion,Limits(),false); Display(); };
        leaving.Click+=delegate { call.Begin(sprite.Motion,Limits(),true); Display(); };
        eventsMenu.Items.Add(incoming);
        eventsMenu.Items.Add(leaving);
        eventsMenu.Items.Add(new Separator());
        AddAction(eventsMenu,"厭世躺平",Activity.Flat);
        AddAction(eventsMenu,"發瘋旋轉",Activity.Spin);
        AddAction(eventsMenu,"離職申請書",Activity.Resign);
        menu.Opened += delegate {
            var m=sprite.Motion;
            daily.IsEnabled=tired.IsEnabled=fun.IsEnabled=eventsMenu.IsEnabled=
                !m.Paused && !m.Pressed && m.State==ActionState.Walk && m.CrutchTime<=0;
        };
        var settings=new MenuItem {Header="手機鈴聲…"};
        settings.Click+=delegate {
            ring.Stop();
            timer.Stop();
            editing=true;
            try { new RingDialog {Owner=this}.ShowDialog(); }
            finally {
                editing=false;
                options=RingOptions.Load(RingOptions.Folder);
                call.RingSeconds=options.Seconds;
                timer.Start();
            }
        };
        var quit = new MenuItem {Header="關閉瘸哥"};
        quit.Click += delegate { Close(); };
        using(var stream=typeof(Pet).Assembly.GetManifestResourceStream("Menu.xaml"))
            menu.Resources=(ResourceDictionary)System.Windows.Markup.XamlReader.Load(stream);
        menu.Style=(Style)menu.Resources[typeof(ContextMenu)];
        var title=(MenuItem)menu.Resources["Title"];

        title.DataContext=new { Version=Theme.Version, Face=new CroppedBitmap(Engineer.master,new Int32Rect(285,8,655,655)) };
        menu.Items.Add(title);
        var normal=new MenuItem {Tag="\uE80F"};
        var heroes=new MenuItem {Header="英雄模式",Tag="\uE7C1"};
        var alchemist=new MenuItem {Header="辛吉德瘸哥"};
        heroes.Items.Add(alchemist);
        menu.Items.Add(normal);
        menu.Items.Add(heroes);
        menu.Items.Add(new Separator());
        menu.Items.Add(daily);
        menu.Items.Add(tired);
        menu.Items.Add(fun);
        menu.Items.Add(eventsMenu);
        var skills=new MenuItem[4];
        for(int i=0;i<skills.Length;i++) {
            var skill=(Skill)i;
            var item=skills[i]=new MenuItem {Header=Alchemist.Labels[i],Tag="\uE945"};
            item.Click+=delegate {
                sprite.Motion.Kit.Cast(skill);
                Display();
            };
            menu.Items.Add(item);
        }
        Action syncMode=delegate {
            var m=sprite.Motion;
            bool hero=m.Hero!=HeroKind.None;
            normal.Header=hero?"日常模式":"日常模式    ✓";
            heroes.Header=hero?"英雄模式    ✓":"英雄模式";
            alchemist.Header=hero?"辛吉德瘸哥    ✓":"辛吉德瘸哥";
            foreach(var group in new[]{daily,tired,fun,eventsMenu})
                group.Visibility=hero?Visibility.Collapsed:Visibility.Visible;
            foreach(var skill in skills) {
                skill.Visibility=hero?Visibility.Visible:Visibility.Collapsed;
                skill.IsEnabled=!m.Paused && !m.Pressed;
                skill.Tag=skill==skills[(int)m.Kit.Active]?"\uE73E":"\uE945";
            }
        };
        Action<HeroKind> switchMode=delegate(HeroKind mode) {
            if(sprite.Motion.Hero==mode) return;
            ring.Stop();
            sprite.Motion.SelectHero(mode);
            if(mist!=null) mist.Clear();
            prefs.Hero=mode;
            Remember();
            syncMode();
            Display();
        };
        normal.Click+=delegate { switchMode(HeroKind.None); };
        alchemist.Click+=delegate { switchMode(HeroKind.Alchemist); };
        if(prefs.Hero!=HeroKind.None) sprite.Motion.SelectHero(prefs.Hero);
        menu.Opened+=delegate { syncMode(); };
        syncMode();
        menu.Items.Add(new Separator());
        var desktop=new MenuItem {Header="桌面設定…"};
        desktop.Click+=delegate { Settings(); };
        var updates=new MenuItem {Header="檢查更新…"};
        updates.Click+=delegate { CheckRelease(false); };
        menu.Items.Add(desktop);
        menu.Items.Add(settings);
        menu.Items.Add(updates);
        menu.Items.Add(pause);
        menu.Items.Add(new Separator());
        menu.Items.Add(quit);
        var commands=new[]{daily,tired,fun,eventsMenu,desktop,settings,updates,pause,quit};
        string[] icons={"\uE706","\uE708","\uE7FC","\uE734","\uE713","\uE717","\uE895","\uE769","\uE7E8"};
        for(int n=0;n<commands.Length;n++) commands[n].Tag=icons[n];

        quit.Foreground=new SolidColorBrush(Color.FromRgb(180,60,65));
        ContextMenu = menu;
        double last = 0;
        Closed+=delegate { if(mist!=null) mist.Close(); };
        timer.Tick += delegate {
            double now = clock.Elapsed.TotalSeconds;
            double elapsed = Math.Min(now-last,.15);
            last = now;
            if (menu.IsOpen) { if(mist!=null && mist.IsVisible) mist.Clear(); return; }
            if(now>=refresh) { refresh=now+2; RefreshScreen(false); }
            var m=sprite.Motion;
            bool quiet=!call.Active && m.State==ActionState.Walk && m.CrutchTime<=0 && m.Daily.Current!=Activity.Walk && m.Daily.Current!=Activity.Wake && m.Daily.Current!=Activity.Spin;
            bool stopped=m.Paused && m.State==ActionState.Walk;
            var interval=TimeSpan.FromMilliseconds(stopped ? 650 : quiet ? (prefs.Eco ? 125 : 80) : m.State==ActionState.Walk && !call.Active ? (prefs.Eco ? 65 : 33) : (prefs.Eco ? 50 : 25));
            if (timer.Interval!=interval) timer.Interval=interval;
            Rect limits=Limits();
            if (stopped && !m.Pressed && m.X>=limits.Left && m.X<=limits.Right &&
                Top==work.Bottom-Height) return;
            m.Tick(elapsed,limits);
            UpdateMist(elapsed);
            Display();
        };
        Loaded += delegate { SetupDesktop(); clock.Restart(); timer.Start(); };
        Closed += delegate { timer.Stop(); ring.Stop(); };
    }

    [STAThread]
    static void Main()
    {
        using(var instance=EnterSession(@"Local\GwinL.CripBroPet")) {
            if(instance!=null) RunDesktop();
        }
    }
    internal static System.Threading.Mutex EnterSession(string name)
    {
        bool first;
        var instance=new System.Threading.Mutex(false,name,out first);
        if(first || PendingUpdate()) return instance;
        instance.Dispose();
        return null;
    }
    static void RunDesktop()
    {
        var app=new Application();
        var pet=new Pet();
        pet.ContentRendered+=pet.FirstRender;
        pet.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){ e.Cancel=pet.installing; };
        app.Run(pet);
    }
}
