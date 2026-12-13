using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

sealed class RingDialog : Window
{
    readonly Ringtone ring=new Ringtone();
    readonly TextBlock source=new TextBlock {TextTrimming=TextTrimming.CharacterEllipsis,Width=260,VerticalAlignment=VerticalAlignment.Center};
    readonly TextBlock status=new TextBlock {FontSize=13,Foreground=Brushes.SlateGray};
    readonly CheckBox enabled=new CheckBox {Content="啟用手機鈴聲",VerticalContentAlignment=VerticalAlignment.Center};
    readonly Slider volume=new Slider {Minimum=0,Maximum=100,IsSnapToTickEnabled=true};
    readonly Slider length=new Slider {Minimum=10,Maximum=15,IsSnapToTickEnabled=true};
    readonly TextBox start=new TextBox {Width=72,Padding=new Thickness(6,3,6,3)};
    readonly StackPanel panel=new StackPanel {Margin=new Thickness(24)};
    readonly TextBlock amount=new TextBlock(), seconds=new TextBlock();
    string path;

    static Button ButtonFor(string text,Action clicked,bool accent=false)
    {
        var button=new Button { Content=text,Padding=new Thickness(12,6,12,6),Margin=new Thickness(0,0,8,0),
            BorderThickness=new Thickness(0),Background=accent ? Brushes.Teal : Brushes.WhiteSmoke,
            Foreground=accent ? Brushes.White : Brushes.DarkSlateGray };
        button.Click+=delegate { clicked(); };
        return button;
    }
    void Row(params UIElement[] items)
    {
        var line=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(0,16,0,0)};
        foreach(var item in items) line.Children.Add(item);
        panel.Children.Add(line);
    }
    static TextBlock LabelFor(string text)
    {
        return new TextBlock {Text=text,Width=94,VerticalAlignment=VerticalAlignment.Center};
    }
    void Apply(RingOptions o)
    {
        ring.Stop();
        path=o.FileName;
        source.Text=path=="" ? "預設雙音鈴聲" : Path.GetFileName(path);
        source.ToolTip=path;
        enabled.IsChecked=o.Enabled;
        start.Text=o.Start.ToString();
        start.IsEnabled=o.HasFile;
        volume.Value=o.Volume;
        length.Value=o.Seconds;
        UpdateValues();
        status.Text=path!="" && !o.HasFile ? "找不到自訂音檔，將使用預設鈴聲。" : "只有按下試聽才會播放，日常活動保持安靜。";
    }
    void UpdateValues()
    {
        amount.Text="  "+volume.Value+"%";
        seconds.Text="  "+length.Value+" 秒";
    }
    RingOptions Read()
    {
        int n=0;
        if(start.IsEnabled && (!int.TryParse(start.Text,out n) || n<0 || n>86400)) {
            status.Text="起點請輸入 0 到 86400 的整數秒數。";
            return null;
        }
        return new RingOptions {FileName=path,Start=n,Seconds=(int)length.Value,
            Volume=(int)volume.Value,Enabled=enabled.IsChecked==true};
    }
    void Choose()
    {
        ring.Stop();
        var dialog=new OpenFileDialog {Filter="音訊檔案 (*.mp3, *.wav)|*.mp3;*.wav",Title="選擇手機鈴聲"};
        if(dialog.ShowDialog(this)!=true) return;
        start.Text="0";
        var options=Read();
        options.FileName=dialog.FileName;
        Apply(options);
    }
    void Save()
    {
        var options=Read();
        if(options==null) return;
        try { options.Save(RingOptions.Folder); Close(); }
        catch(IOException) { status.Text="無法儲存設定，請檢查資料夾。"; }
        catch(UnauthorizedAccessException) { status.Text="沒有寫入設定的權限。"; }
    }
    public RingDialog(RingOptions options=null)
    {
        Title="瘸哥桌寵 · 手機鈴聲";
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        SizeToContent=SizeToContent.WidthAndHeight;
        ResizeMode=ResizeMode.NoResize;
        Topmost=true;
        FontFamily=new FontFamily("Microsoft JhengHei UI");
        FontSize=14;
        Foreground=Brushes.DarkSlateGray;
        Content=panel;
        panel.Children.Add(new TextBlock {Text="手機鈴聲",FontSize=22,FontWeight=FontWeights.Bold});
        Row(enabled);
        Row(source,ButtonFor("選擇音檔",Choose));
        Row(LabelFor("開始秒數"),start);
        volume.Width=length.Width=210;
        Row(LabelFor("播放長度"),length,seconds);
        Row(LabelFor("鈴聲音量"),volume,amount);
        Row(ButtonFor("試聽",delegate { var o=Read(); if(o!=null) ring.Play(o); },true),
            ButtonFor("停止",ring.Stop),ButtonFor("恢復預設",delegate { Apply(new RingOptions()); }));
        Row(status);
        Row(ButtonFor("儲存設定",Save,true),ButtonFor("取消",Close));
        ring.Status+=delegate(string text){ status.Text=text; };
        volume.ValueChanged+=delegate { UpdateValues(); ring.Stop(); };
        length.ValueChanged+=delegate { UpdateValues(); ring.Stop(); };
        start.TextChanged+=delegate { ring.Stop(); };
        enabled.Unchecked+=delegate { ring.Stop(); };
        Closed+=delegate { ring.Stop(); };
        Apply(options ?? RingOptions.Load(RingOptions.Folder));
    }
}
