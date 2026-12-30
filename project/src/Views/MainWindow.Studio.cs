using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BetterBlox.Models;

namespace BetterBlox;

public partial class MainWindow
{
    static readonly (string Name,string Base,string Accent)[] Palettes = {
        ("Сине-белая","08142B","60B9FF"), ("Тёмная","111217","D6DAE4"),
        ("Глубокий океан","04212F","38D9C6"), ("Ледяной неон","072134","86EDFF"),
        ("Аметист","201336","BD93FF"), ("Сакура","301425","FF92C9"),
        ("Закат","301910","FF996B"), ("Изумруд","09261E","64EBAD"),
        ("Рубин","2D0E19","FF687E"), ("Янтарь","281F11","FFD36B"),
        ("Лаванда","161A37","9DA9FF"), ("Лайм","192411","B5EE67")
    };
    static readonly string[] FontsList = {"Segoe UI","Calibri","Arial","Verdana","Tahoma","Trebuchet MS","Georgia","Consolas"};
    static Color Hex(string v) => (Color)ColorConverter.ConvertFromString("#"+v);
    static Color Scale(Color c,double k,byte alpha=255) => Color.FromArgb(alpha,(byte)(c.R*k),(byte)(c.G*k),(byte)(c.B*k));
    void QuickMods(object sender,RoutedEventArgs e) { SubTabModding.IsChecked=true; OpenSettings_Click(sender,e); }
    void QuickStyle(object sender,RoutedEventArgs e) { SubTabAppearance.IsChecked=true; OpenSettings_Click(sender,e); }
    void InitStudio()
    {
        foreach(var p in Palettes) CmbTheme.Items.Add(new ComboBoxItem {Content=p.Name});
        var area=SystemParameters.WorkArea;
        double zoom=Math.Min(1,Math.Min(area.Width/1120,area.Height/680));
        if(zoom<1) {
            MinWidth=MinHeight=0;
            Width=1120*zoom; Height=680*zoom;
            RootFrame.LayoutTransform=new ScaleTransform(zoom,zoom);
        }
    }
    static TextBlock Caption(string s,double size=13) => new() {Text=s,Foreground=Brushes.White,
        VerticalAlignment=VerticalAlignment.Center,FontSize=size,FontWeight=FontWeights.SemiBold};
    Button ActionButton(string name,Action action)
    {
        var b=new Button {Content=name,Style=(Style)FindResource("PillButtonStyle"),Margin=new Thickness(0,0,6,0)};
        b.Click+=(_,_)=>action();
        return b;
    }
    void CommitStyle()
    {
        ApplyThemeVisuals();
        SaveSettingsFromUi();
    }
    void LoadStudio()
    {
        Studio.Children.Clear();
        var s=_settings;
        s.Theme=GetComboText(CmbTheme,Palettes[0].Name);
        s.Scene=Math.Clamp(s.Scene,0,3);
        s.Typeface=Math.Clamp(s.Typeface,0,FontsList.Length-1);
        void Row(string name,FrameworkElement control)
        {
            var line=new DockPanel {Margin=new Thickness(0,0,0,12)};
            var label=Caption(name); label.Width=195;
            line.Children.Add(label); line.Children.Add(control); Studio.Children.Add(line);
        }
        void Range(string name,int min,int max,int value,Action<int> change,string unit="")
        {
            value=Math.Clamp(value,min,max); change(value);
            var box=new DockPanel();
            var label=Caption(value+unit); label.TextAlignment=TextAlignment.Right; label.Width=62;
            DockPanel.SetDock(label,Dock.Right); box.Children.Add(label);
            var slider=new Slider {Minimum=min,Maximum=max,Value=value,IsSnapToTickEnabled=true,
                Style=(Style)FindResource("ModernSliderStyle"),VerticalAlignment=VerticalAlignment.Center};
            slider.ValueChanged+=(_,_)=>{change((int)slider.Value);label.Text=(int)slider.Value+unit;CommitStyle();};
            box.Children.Add(slider);Row(name,box);
        }
        void Choose(string name,string[] choices,int index,Action<int> change)
        {
            var list=new ComboBox {Style=(Style)FindResource("ModernComboBoxStyle")};
            foreach(var item in choices) list.Items.Add(new ComboBoxItem {Content=item});
            list.SelectedIndex=index;
            list.SelectionChanged+=(_,_)=>{change(list.SelectedIndex);CommitStyle();};
            Row(name,list);
        }
        var top=new DockPanel { Margin=new Thickness(0,0,0,14) };
        var preview=ActionButton("На главную",()=>BackToHome_Click(this,new RoutedEventArgs()));
        var reset=ActionButton("Сбросить стиль",()=>{
            s.Theme=Palettes[0].Name;s.Accent=s.Wallpaper="";s.Scene=s.Typeface=0;s.Corners=16;
            s.Stars=110;s.Speed=100;s.PlanetScale=90;s.PanelAlpha=94;s.Tint=55;s.PlayLabel="Играть";
            ChkParticles.IsChecked=true;
            CmbTheme.SelectedIndex=0; LoadStudio(); CommitStyle();
        });
        DockPanel.SetDock(reset,Dock.Right); DockPanel.SetDock(preview,Dock.Right);
        top.Children.Add(reset);top.Children.Add(preview);top.Children.Add(Caption("Палитра   /   "+s.Theme,16));Studio.Children.Add(top);
        var tiles=new UniformGrid {Columns=4,Margin=new Thickness(0,0,0,14)};
        foreach(var p in Palettes)
        {
            var tile=new Border {Background=new SolidColorBrush(Hex(p.Base)),BorderThickness=new Thickness(1.5),
                BorderBrush=p.Name==s.Theme?new SolidColorBrush(Hex(p.Accent)):new SolidColorBrush(Color.FromArgb(38,255,255,255)),
                CornerRadius=new CornerRadius(10),Margin=new Thickness(0,0,7,7),Padding=new Thickness(9,12,4,12)};
            var line=new StackPanel {Orientation=Orientation.Horizontal};
            line.Children.Add(new Border {Background=new SolidColorBrush(Hex(p.Accent)),Width=16,Height=16,CornerRadius=new CornerRadius(8),Margin=new Thickness(0,0,8,0)});
            line.Children.Add(Caption(p.Name,12));tile.Child=line;
            var button=new Button {Content=tile,Cursor=System.Windows.Input.Cursors.Hand,ToolTip=p.Name,
                Template=new ControlTemplate(typeof(Button)){VisualTree=new FrameworkElementFactory(typeof(ContentPresenter))}};
            button.Click+=(_,_)=>{s.Accent=""; SelectComboText(CmbTheme,p.Name);LoadStudio();CommitStyle();};
            tiles.Children.Add(button);
        }
        Studio.Children.Add(tiles);
        var colors=new WrapPanel();
        foreach(var p in Palettes) {
            var b=ActionButton("",()=>{s.Accent=p.Accent;CommitStyle();});
            b.Padding=new Thickness(4);b.ToolTip=p.Name;
            b.Content=new Border {Width=19,Height=19,CornerRadius=new CornerRadius(10),Background=new SolidColorBrush(Hex(p.Accent))};
            colors.Children.Add(b);
        }
        colors.Children.Add(ActionButton("Свой цвет",()=>{
            using var picker=new System.Windows.Forms.ColorDialog {FullOpen=true};
            if(picker.ShowDialog()==System.Windows.Forms.DialogResult.OK) {
                s.Accent=(picker.Color.ToArgb() & 0xFFFFFF).ToString("X6");CommitStyle();
            }
        }));
        Row("Акцент",colors);
        Choose("Шрифт меню",FontsList,s.Typeface,i=>s.Typeface=i);
        Range("Скругление",0,26,s.Corners,i=>s.Corners=i," px");
        Range("Плотность панелей",72,100,s.PanelAlpha,i=>s.PanelAlpha=i,"%");
        var text=new TextBox {Style=(Style)FindResource("ModernTextBoxStyle"),MaxLength=16,Text=s.PlayLabel};
        text.TextChanged+=(_,_)=>{s.PlayLabel=text.Text;CommitStyle();};
        Row("Текст кнопки запуска",text);
        var files=new WrapPanel();
        files.Children.Add(ActionButton("Выбрать обои",()=>{
            var d=new Microsoft.Win32.OpenFileDialog {Filter="Изображения|*.png;*.jpg;*.jpeg;*.bmp"};
            if(d.ShowDialog(this)==true){s.Wallpaper=d.FileName;CommitStyle(); LoadStudio();}
        }));
        files.Children.Add(ActionButton("Убрать",()=>{s.Wallpaper="";CommitStyle();LoadStudio();}));
        var filename=Caption(string.IsNullOrEmpty(s.Wallpaper)?"Без обоев":Path.GetFileName(s.Wallpaper),12);
        filename.MaxWidth=210;filename.TextTrimming=TextTrimming.CharacterEllipsis;files.Children.Add(filename);
        Row("Фон окна",files);
        Range("Затемнение обоев",0,100,s.Tint,i=>s.Tint=i,"%");
        Choose("Сцена",new[]{"Сатурн","Планета","Звёзды","Без частиц"},s.Scene,i=>s.Scene=i);
        Range("Размер планеты",40,120,s.PlanetScale,i=>s.PlanetScale=i,"%");
        Range("Скорость движения",0,250,s.Speed,i=>s.Speed=i,"%");
        Range("Количество звёзд",0,150,s.Stars,i=>s.Stars=i);
    }

    string? cachedPath;
    void ApplyThemeVisuals()
    {
        var s=_settings;
        var p=Palettes.First(x=>x.Name==s.Theme);
        var bg=Hex(p.Base);
        var accent=Hex(s.Accent is {Length:6} && s.Accent.All(Uri.IsHexDigit)?s.Accent:p.Accent);
        byte Light(byte n)=>(byte)(95+n*.627);
        var bright=Color.FromRgb(Light(accent.R),Light(accent.G),Light(accent.B));
        Resources["Highlight"]=new SolidColorBrush(bright);
        Resources["AccentColor"]=accent;
        Resources["DeepColor"]=Scale(accent,.65);
        Resources["TintBrush"]=new SolidColorBrush(Scale(accent,1,65));
        Resources["EdgeBrush"]=new SolidColorBrush(Scale(bright,1,85));
        Resources["PanelBrush"]=new SolidColorBrush(Scale(bg,.83,(byte)(s.PanelAlpha*255/100)));
        Resources["Round"]=new CornerRadius(s.Corners);
        RootFrame.Background=new LinearGradientBrush(Scale(bg,.42),Scale(bg,1.65),30);
        RootFrame.BorderBrush=TopNavbar.BorderBrush=(Brush)Resources["EdgeBrush"];
        TopNavbar.Background=new SolidColorBrush(Scale(bg,.7,230));
        WallpaperLayer.CornerRadius=new CornerRadius(s.Corners);
        if(cachedPath!=s.Wallpaper) {
            cachedPath=s.Wallpaper; WallpaperLayer.Background=null;
            if(!string.IsNullOrEmpty(cachedPath)) try {
                if(!Path.IsPathFullyQualified(cachedPath)||cachedPath.StartsWith(@"\\")||!File.Exists(cachedPath)) throw new IOException();
                var bitmap=new BitmapImage();
                bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth=1700;bitmap.UriSource=new Uri(cachedPath);bitmap.EndInit(); bitmap.Freeze();
                WallpaperLayer.Background=new ImageBrush(bitmap){Stretch=Stretch.UniformToFill};
            } catch {s.Wallpaper=cachedPath="";MessageBox.Show("Не удалось открыть обои. Выбери другое изображение.");}
        }
        WallpaperLayer.Opacity=1-s.Tint/100d;
        FontFamily=new FontFamily(FontsList[s.Typeface]);
        PlayText.Text=string.IsNullOrWhiteSpace(s.PlayLabel)?"Играть":s.PlayLabel;
        ParticleScene.Scene=s.Scene;
        ParticleScene.Visibility=s.Scene==3?Visibility.Collapsed:Visibility.Visible;
        ParticleScene.Stars=s.Stars;
        ParticleScene.Speed=s.Speed/100d;
        ParticleScene.PlanetScale=s.PlanetScale/100d;
        ParticleScene.Recolor(accent);
        ParticleScene.InvalidateVisual();
    }
}
