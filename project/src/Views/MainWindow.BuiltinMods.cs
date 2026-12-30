using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BetterBlox.Services;

namespace BetterBlox;

public partial class MainWindow
{
    private int modFilter;
    private readonly Dictionary<string,BitmapSource> previews = new();
    private readonly string[] modLabels = {
        "Quiet steps","Quiet jumps","8-bit death","Quiet explosions","Quiet falling","8-bit jump","Slider beep",
        "Dot reticle","Green cross","Blue spinner","Ring reticle","Red dot","Yellow diamond","Pink spinner","Dotted spinner",
        "Blue moon","Pink sun","Silent volume slider","Red moon","Green moon","Golden sun","Blue sun","Square moon"
    };

    private static int Section(BuiltinMod m) => m.Id switch {
        "misc_slider" => 3,
        "ui_loading" or "ui_loaddots" or "ui_loadpink" => 5,
        _ when m.Id.StartsWith("ui_") => 4,
        _ when m.Id.StartsWith("snd_") => 3,
        _ => 6
    };
    private void FilterChanged(object sender, RoutedEventArgs e)
    {
        if (!_loadingUi && ModGrid != null) { ModScroll.ScrollToTop(); BuildBuiltinMods(); }
    }
    private void ClearSearch(object sender,RoutedEventArgs e) { Query.Clear(); Query.Focus(); }
    private void ShowAllMods(object sender,RoutedEventArgs e)
    {
        modFilter=0;
        Query.Clear();
        FilterChanged(sender,e);
    }
    private static TextBlock Glyph(string glyph,double size,Brush color) => new() {
        Text=glyph, FontSize=size, Foreground=color, FontFamily=new FontFamily("Segoe MDL2 Assets"),
        VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center
    };
    private FrameworkElement Preview(BuiltinMod mod, int group)
    {
        if(group==3) return Glyph(mod.Id switch {
            "snd_beep"=>"\uE7F5", "snd_jump8"=>"\uE8D6", "snd_steps"=>"\uE805",
            "snd_boom"=>"\uE945", "snd_jump"=>"\uE74A", "snd_fall"=>"\uE74B", _=>"\uE74F"
        },24,new SolidColorBrush(Hex("9BE4D7")));
        if (!previews.TryGetValue(mod.Id, out var bitmap))
        {
            var asm=typeof(BuiltinMods).Assembly;
            var name=asm.GetManifestResourceNames().FirstOrDefault(n=>n.Replace('\\','/').StartsWith("mods/"+mod.Id+"/"));
            if(name==null) return Glyph("\uE722",22,Brushes.White);
            using var stream=asm.GetManifestResourceStream(name)!;
            var img=new BitmapImage();
            img.BeginInit(); img.CacheOption=BitmapCacheOption.OnLoad;
            img.StreamSource=stream; img.EndInit(); img.Freeze();
            bitmap=img;
            if(group==4)
            {
                int w=img.PixelWidth,h=img.PixelHeight;
                var rgba=new FormatConvertedBitmap(img,PixelFormats.Bgra32,null,0);
                byte[] a=new byte[w*h*4]; rgba.CopyPixels(a,w*4,0);
                int l=w,r=0,t=h,b=0;
                for(int i=0;i<w*h;i++) if(a[i*4+3]>64){
                    l=Math.Min(l,i%w);r=Math.Max(r,i%w);t=Math.Min(t,i/w);b=Math.Max(b,i/w);
                }
                if(r>=l && b>=t) bitmap=new CroppedBitmap(img,new Int32Rect(l,t,r-l+1,b-t+1));
            }
            previews[mod.Id]=bitmap;
        }
        double size=group==6?54:group==5?42:mod.Id is "ui_dot" or "ui_reddot"?11:26;
        return new Image{Source=bitmap,Width=size,Height=size,Stretch=Stretch.Uniform};
    }
    private void BuildBuiltinMods()
    {
        string[] names = {L("Все моды","All mods"),L("Избранное","Favorites"),L("Включённые","Enabled"),
            L("Звуки","Sounds"),L("Прицелы","Reticles"),L("Загрузка","Loading"),L("Солнце и луна","Sun and moon")};
        string[] icons={"\uECA5","\uE734","\uE73E","\uE767","\uE1D2","\uE895","\uE706"};
        var all = BuiltinMods.All.Where(m=>m.Id!="snd_death").ToList();
        bool Match(BuiltinMod m,int i)=>i switch {0=>true,1=>_settings.Favorites.Contains(m.Id),
            2=>_settings.EnabledBuiltinMods.Contains(m.Id),_=>Section(m)==i};
        ModFilters.Children.Clear();
        for(int i=0;i<names.Length;i++)
        {
            int idx=i;
            if(i==3) ModFilters.Children.Add(new Border{Height=1,Background=new SolidColorBrush(Hex("283552")),Margin=new Thickness(9,8,9,13)});
            var row=new DockPanel{Width=169};
            var icon=Glyph(icons[i],15,new SolidColorBrush(Hex("ABC9ED")));
            icon.Margin=new Thickness(0,0,12,0);
            row.Children.Add(icon);
            var total=Caption(all.Count(m=>Match(m,idx)).ToString(),12);
            total.Opacity=.65; DockPanel.SetDock(total,Dock.Right);row.Children.Add(total);
            row.Children.Add(new TextBlock{Text=names[i],VerticalAlignment=VerticalAlignment.Center,FontSize=14});
            var option=new RadioButton{Style=(Style)FindResource("SideTabStyle"),GroupName="Library",
                Content=row,IsChecked=modFilter==idx,Padding=new Thickness(13,11,10,11)};
            option.Checked+=(_,e)=>{modFilter=idx;FilterChanged(this,e);};
            ModFilters.Children.Add(option);
        }
        var term=Query.Text.Trim();
        ClearQuery.Visibility=Query.Text.Length>0?Visibility.Visible:Visibility.Collapsed;
        ModHint.Visibility=Query.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
        ModGrid.Children.Clear();
        foreach(var mod in all.OrderBy(m=>Section(m)==4?0:Section(m)==3?1:Section(m)))
        {
            var group=Section(mod);
            var en=modLabels[Array.IndexOf(BuiltinMods.All,mod)];
            if(!Match(mod,modFilter)||!(mod.Name+" "+mod.Category+" "+names[group]+" "+en).Contains(term,StringComparison.OrdinalIgnoreCase))continue;
            bool fav=Match(mod,1), on=Match(mod,2);
            var box=new Border{Margin=new Thickness(0,0,10,10),Height=93,Padding=new Thickness(14,10,10,10),
                CornerRadius=new CornerRadius(16),BorderThickness=new Thickness(1)};
            box.SetResourceReference(Border.BackgroundProperty,on?"TintBrush":"PanelBrush");
            box.SetResourceReference(Border.BorderBrushProperty,on?"Highlight":"EdgeBrush");
            box.MouseEnter+=(_,_)=>box.SetResourceReference(Border.BorderBrushProperty,"Highlight");
            box.MouseLeave+=(_,_)=>box.SetResourceReference(Border.BorderBrushProperty,on?"Highlight":"EdgeBrush");
            var line=new DockPanel();
            var preview=new Border{Width=56,Height=56,Margin=new Thickness(0,0,13,0),CornerRadius=new CornerRadius(14),
                Background=new SolidColorBrush(Hex(group==3?"16333E":group==4?"192947":group==5?"1B2340":"060817")),
                Child=Preview(mod,group)};
            line.Children.Add(preview);
            string title=L(mod.Name.Replace(" (Shift Lock)",""),en);
            var toggle=new CheckBox{Style=(Style)FindResource("ToggleSwitchStyle"),IsChecked=on,Margin=new Thickness(6,0,6,0),ToolTip=title};
            System.Windows.Automation.AutomationProperties.SetName(toggle,title);
            toggle.Click+=(_,_)=>ToggleBuiltinMod(mod,toggle.IsChecked==true);
            DockPanel.SetDock(toggle,Dock.Right);line.Children.Add(toggle);
            var star=new Button{Content=fav?"★":"☆",Style=(Style)FindResource("WinCtrlButtonStyle"),
                FontSize=20,Foreground=fav?Brushes.Gold:new SolidColorBrush(Hex("94AACB")),
                ToolTip=fav?L("Убрать из избранного","Remove favorite"):L("В избранное","Add favorite")};
            star.Click+=(_,_)=>{
                if(fav)_settings.Favorites.Remove(mod.Id);else _settings.Favorites.Add(mod.Id);
                _settingsSaveTimer.Stop(); _settingsSaveTimer.Start(); BuildBuiltinMods();
            };
            DockPanel.SetDock(star,Dock.Right);line.Children.Add(star);
            var info=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            var label=Caption(title,15);label.TextWrapping=TextWrapping.Wrap;
            info.Children.Add(label);
            info.Children.Add(new TextBlock{Text=(group==4?"Shift Lock":names[group])+(on?L("  ·  Включён","  ·  Active"):""),
                Margin=new Thickness(0,5,0,0),Foreground=on?Brushes.Aquamarine:new SolidColorBrush(Hex("9EB3D0")),FontSize=12});
            line.Children.Add(info);box.Child=line;ModGrid.Children.Add(box);
        }
        int shown=ModGrid.Children.Count;
        CountLabel.Text=L($"Показано  {shown} / {all.Count}",$"Showing  {shown} / {all.Count}");
        NoMods.Visibility=shown==0?Visibility.Visible:Visibility.Collapsed;
        UpdateDashboard();
    }

    private void ToggleBuiltinMod(BuiltinMod mod, bool on)
    {
        try
        {
            if (on)
            {
                foreach (var other in _settings.EnabledBuiltinMods.Where(id => BuiltinMods.Conflict(id, mod.Id)).ToList())
                {
                    BuiltinMods.Disable(other, _settings);
                    _settings.EnabledBuiltinMods.Remove(other);
                }
                if (BuiltinMods.Enable(mod.Id, _settings) == 0)
                    System.Windows.MessageBox.Show("Не нашёл в Roblox файлы для этого мода. Мод не включён.", "BetterBlox");
                else if (!_settings.EnabledBuiltinMods.Contains(mod.Id))
                    _settings.EnabledBuiltinMods.Add(mod.Id);
            }
            else
            {
                BuiltinMods.Disable(mod.Id, _settings);
                _settings.EnabledBuiltinMods.Remove(mod.Id);
            }
            _settings.Save();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show("Не получилось. Закрой Roblox и попробуй снова.\n" + ex.Message, "BetterBlox");
        }
        BuildBuiltinMods();
    }
}
