using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

static class Theme
{
    public static readonly Brush Ink=Paint("#164E50"), Accent=Paint("#13766D"), Mist=Paint("#E5F3EF");
    public static Brush Paint(string hex)
    {
        var b=(Brush)new BrushConverter().ConvertFromString(hex);
        b.Freeze();
        return b;
    }
    public static readonly string Version="v"+typeof(Pet).Assembly.GetName().Version.ToString(3);
    public static Button ButtonFor(string text,Action click,bool primary=false)
    {
        var button=new Button {Content=text,Background=primary?Accent:Mist,
            Foreground=primary?Brushes.White:Ink,Margin=new Thickness(0,0,8,0)};
        button.Click+=delegate { click(); };
        return button;
    }
    public static void Setup(Window window,StackPanel body,string title,string icon)
    {
        window.Title="瘸哥桌寵 · "+title;
        window.WindowStartupLocation=WindowStartupLocation.CenterScreen;
        window.SizeToContent=SizeToContent.WidthAndHeight;
        window.ResizeMode=ResizeMode.NoResize;
        window.Topmost=true;
        window.MaxHeight=SystemParameters.WorkArea.Height;
        var root=new StackPanel { Width=428, Background=Paint("#F0F6F4"),UseLayoutRounding=true };
        using(var input=typeof(Pet).Assembly.GetManifestResourceStream("Panel.xaml"))
            root.Resources=(ResourceDictionary)System.Windows.Markup.XamlReader.Load(input);
        System.Windows.Documents.TextElement.SetFontFamily(root,new FontFamily("Microsoft JhengHei UI"));
        System.Windows.Documents.TextElement.SetFontSize(root,14);
        System.Windows.Documents.TextElement.SetForeground(root,Paint("#233A42"));
        var header=new DockPanel {Margin=new Thickness(15,14,16,14)};
        header.Children.Add(new TextBlock {Text=icon,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=21,
            Foreground=Paint("#95E4CF"),Margin=new Thickness(0,0,11,0),VerticalAlignment=VerticalAlignment.Center});
        var badge=new Border {Background=Paint("#336868"),CornerRadius=new CornerRadius(11),Padding=new Thickness(9,4,9,4),
            Child=new TextBlock {Text=Version,Foreground=Brushes.White,FontSize=12,FontFamily=new FontFamily("Segoe UI")}};
        DockPanel.SetDock(badge,Dock.Right);
        header.Children.Add(badge);
        header.Children.Add(new TextBlock {Text=title,FontSize=19,FontWeight=FontWeights.Bold,Foreground=Brushes.White});
        root.Children.Add(new Border {Background=Ink,CornerRadius=new CornerRadius(12),Child=header,Margin=new Thickness(12,12,12,0)});
        body.Margin=new Thickness(18,9,14,18);
        root.Children.Add(new Border {Background=Brushes.White,CornerRadius=new CornerRadius(12),Child=body,Margin=new Thickness(12,9,12,12)});
        window.Content=new ScrollViewer {Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    }
}

sealed class UpdatePanel : Window
{
    readonly StackPanel body=new StackPanel();
    readonly TextBlock heading=new TextBlock {FontSize=17,FontWeight=FontWeights.Bold,Foreground=Theme.Ink,Margin=new Thickness(0,9,0,9)};
    readonly TextBlock details=new TextBlock {TextWrapping=TextWrapping.Wrap,LineHeight=23};
    readonly ProgressBar bar=new ProgressBar {Height=6,Minimum=0,Maximum=100,Foreground=Theme.Accent,
        Margin=new Thickness(0,15,0,0),Visibility=Visibility.Collapsed};
    readonly StackPanel actions=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(0,17,0,0)};
    public bool Busy;
    public UpdatePanel(Window owner,string title,string text,bool offer=false)
    {
        if(owner!=null) Owner=owner;
        Theme.Setup(this,body,"版本更新","\uE895");
        heading.Text=title;
        details.Text=text;
        body.Children.Add(heading);
        body.Children.Add(new ScrollViewer {Content=details,MaxHeight=215,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        body.Children.Add(bar);
        body.Children.Add(actions);
        if(offer) {
            actions.Children.Add(Theme.ButtonFor("下載並安裝",delegate { DialogResult=true; },true));
            actions.Children.Add(Theme.ButtonFor("稍後再說",Close));
        } else actions.Children.Add(Theme.ButtonFor("知道了",Close,true));
        Closing+=delegate(object s,System.ComponentModel.CancelEventArgs e) { e.Cancel=Busy; };
    }
    public void Progress(string text,int percent)
    {
        Busy=true;
        actions.Visibility=Visibility.Collapsed;
        heading.Text=text;
        details.Text="新版啟動後會清除備份，若啟動失敗會還原舊版。";
        bar.Visibility=Visibility.Visible;
        bar.IsIndeterminate=percent<0;
        bar.Value=Math.Max(0,percent);
    }
    public void Finish() { Busy=false; Close(); }
}
