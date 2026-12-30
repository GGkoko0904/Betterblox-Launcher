using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using BetterBlox.Services;

namespace BetterBlox;
public partial class MainWindow
{
    private PlayerOutfit? _outfit;
    private void SetOutfit(PlayerOutfit? outfit)
    {
        _outfit=outfit;
        OutfitButton.Visibility=outfit==null ? Visibility.Collapsed : Visibility.Visible;
        if(outfit==null)return;
        OutfitType.Text=outfit.Rig;
        OutfitTitle.Text=outfit.Items.Length==1?"1 equipped item":$"{outfit.Items.Length} equipped items";
    }
    private void OpenOutfit(object sender,RoutedEventArgs args)
    {
        if(_outfit is not {} outfit || _profile is not {} player)return;
        var content=new StackPanel{Margin=new Thickness(25)};
        var popup=new Window{Owner=this,Title="Equipped items",WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Width=470,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,
            Background=new SolidColorBrush(Hex("10192D")),Content=content};
        content.Children.Add(Caption("@"+player.Name+"  ·  "+outfit.Rig,20));
        var list=new StackPanel{Margin=new Thickness(0,12,10,12)};
        foreach(var item in outfit.Items)
        {
            var row=new DockPanel{Margin=new Thickness(0,4,0,4)};
            var kind=Caption(item.Type,11);kind.Foreground=Brushes.LightSteelBlue;DockPanel.SetDock(kind,Dock.Right);
            row.Children.Add(kind);
            var label=Caption(item.Name,14);
            label.TextTrimming=TextTrimming.CharacterEllipsis;label.ToolTip=item.Name;label.Margin=new Thickness(0,0,10,0);
            row.Children.Add(label);
            list.Children.Add(new Border{Background=new SolidColorBrush(Hex("1C2942")),CornerRadius=new CornerRadius(10),
                Padding=new Thickness(12,7,12,7),Margin=new Thickness(0,4,0,0),Child=row});
        }
        if(outfit.Items.Length==0)list.Children.Add(Caption("No items listed on Roblox."));
        content.Children.Add(new ScrollViewer{MaxHeight=310,Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        content.Children.Add(ActionButton("View Roblox profile  ↗",()=>OpenWebProfile(player.Id)));
        popup.ShowDialog();
    }
    private void OpenWebProfile(long id)
    {
        try{Process.Start(new ProcessStartInfo($"https://www.roblox.com/users/{id}/profile"){UseShellExecute=true});}
        catch{ShowToast("Could not open the Roblox profile in your browser.");}
    }
    private void ViewAvatarProfile(object sender,RoutedEventArgs args)
    {
        if (_profile is {} player) OpenWebProfile(player.Id);
    }
}
