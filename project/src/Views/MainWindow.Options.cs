using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Collections.Generic;
namespace BetterBlox;
public partial class MainWindow
{
    void SetupClick(object sender,RoutedEventArgs e)
    {
        SetupOptions();
    }
    bool SetupOptions()
    {
        var box=new StackPanel {Margin=new Thickness(26)};
        var popup=new Window {Title="BetterBlox",Width=450,SizeToContent=SizeToContent.Height,
            WindowStartupLocation=WindowStartupLocation.CenterScreen,ResizeMode=ResizeMode.NoResize,
            Content=box,Background=new SolidColorBrush(Color.FromRgb(14,22,40)),Foreground=Brushes.White};
        box.Children.Add(new TextBlock {Text="BetterBlox",FontSize=26,FontWeight=FontWeights.Bold,Margin=new Thickness(0,0,0,14)});
        var links=new List<(CheckBox option,string path)>();
        void Link(Environment.SpecialFolder folder,string title)
        {
            string path=Path.Combine(Environment.GetFolderPath(folder),"BetterBlox.lnk");
            var option=new CheckBox {Content=title,Foreground=Brushes.White,Margin=new Thickness(0,15,0,0),IsChecked=File.Exists(path)};
            links.Add((option,path));
            box.Children.Add(option);
        }
        Link(Environment.SpecialFolder.DesktopDirectory,"Create a desktop shortcut");
        Link(Environment.SpecialFolder.Programs,"Add to the Start menu");
        var launch=new CheckBox {Content="Launch BetterBlox now",IsChecked=true,Foreground=Brushes.White,Margin=new Thickness(0,15,0,20)};
        if(IsLoaded) launch.Visibility=Visibility.Collapsed;
        box.Children.Add(launch);
        var save=new Button {Content="Save",Style=(Style)FindResource("AccentPillButtonStyle"),Height=40,IsDefault=true};
        box.Children.Add(save);
        save.Click+=(_,_)=>{
            try
            {
                dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true)!)!;
                foreach(var (option,path) in links)
                {
                    dynamic shortcut=shell.CreateShortcut(path);
                    if(option.IsChecked==true)
                    {
                        shortcut.TargetPath=Environment.ProcessPath!;
                        shortcut.WorkingDirectory=AppContext.BaseDirectory;
                        shortcut.Description="BetterBlox Portable";
                        shortcut.Save();
                    }
                    else if(File.Exists(path) && shortcut.Description=="BetterBlox Portable") File.Delete(path);
                }
                _settings.Language="English";
                _settings.SetupDone=true;
                _settings.Save();
                popup.DialogResult=true;
            }
            catch(Exception error){MessageBox.Show(error.Message);}
        };
        return popup.ShowDialog()==true && launch.IsChecked==true;
    }

}
