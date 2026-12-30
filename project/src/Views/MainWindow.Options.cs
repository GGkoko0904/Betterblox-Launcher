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
        if (SetupOptions()) TranslateUi();
    }
    bool SetupOptions()
    {
        var box=new StackPanel {Margin=new Thickness(26)};
        var popup=new Window {Title="BetterBlox",Width=450,SizeToContent=SizeToContent.Height,
            WindowStartupLocation=WindowStartupLocation.CenterScreen,ResizeMode=ResizeMode.NoResize,
            Content=box,Background=new SolidColorBrush(Color.FromRgb(14,22,40)),Foreground=Brushes.White};
        box.Children.Add(new TextBlock {Text="BetterBlox",FontSize=26,FontWeight=FontWeights.Bold,Margin=new Thickness(0,0,0,14)});
        box.Children.Add(new TextBlock {Text="Язык меню / Interface language",Margin=new Thickness(0,0,0,6)});
        var lang=new ComboBox {ItemsSource=new[]{"Русский","English"},SelectedIndex=_settings.SetupDone && _settings.Language=="Русский" ? 0 : 1,Height=30};
        box.Children.Add(lang);
        var links=new List<(CheckBox option,string path)>();
        void Link(Environment.SpecialFolder folder,string title)
        {
            string path=Path.Combine(Environment.GetFolderPath(folder),"BetterBlox.lnk");
            var option=new CheckBox {Content=title,Foreground=Brushes.White,Margin=new Thickness(0,15,0,0),IsChecked=File.Exists(path)};
            links.Add((option,path));
            box.Children.Add(option);
        }
        Link(Environment.SpecialFolder.DesktopDirectory,"Рабочий стол / Desktop");
        Link(Environment.SpecialFolder.Programs,"Меню «Пуск» / Start menu");
        var launch=new CheckBox {Content="Открыть сразу / Launch now",IsChecked=true,Foreground=Brushes.White,Margin=new Thickness(0,15,0,20)};
        if(IsLoaded) launch.Visibility=Visibility.Collapsed;
        box.Children.Add(launch);
        var save=new Button {Content="Сохранить / Save",Height=38,IsDefault=true};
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
                _settings.Language=(string)lang.SelectedItem;
                _settings.SetupDone=true;
                _settings.Save();
                popup.DialogResult=true;
            }
            catch(Exception error){MessageBox.Show(error.Message);}
        };
        return popup.ShowDialog()==true && launch.IsChecked==true;
    }

    readonly Dictionary<FrameworkElement,string> originals=new();
    void TranslateUi()
    {
        bool english=_settings.Language=="English";
        void Visit(DependencyObject parent)
        {
            if(parent is FrameworkElement element)
            {
                string? value=element switch {TextBlock t when t.Inlines.Count<=1=>t.Text,ComboBoxItem => null,ContentControl c=>c.Content as string,_=>null};
                if(value!=null && EnglishLabels.TryGetValue(value,out var translated))
                {
                    originals[element]=value;
                    if(english) element.SetCurrentValue(element is TextBlock?TextBlock.TextProperty:ContentControl.ContentProperty,translated);
                }
                else if(!english && originals.TryGetValue(element,out var original))
                    element.SetCurrentValue(element is TextBlock?TextBlock.TextProperty:ContentControl.ContentProperty,original);
            }
            foreach(var child in LogicalTreeHelper.GetChildren(parent))
                if(child is DependencyObject obj) Visit(obj);
        }
        Visit(this);
        BuildBuiltinMods();
        UpdateModelUi();
        UpdateSoundName();
        UpdateDashboard();
        UpdateProfileLabels();
    }
    static readonly Dictionary<string,string> EnglishLabels=new()
    {
        ["Библиотека модов"]="Mod library",["Папка модов"]="Mods folder",["＋  Импорт ZIP"]="＋  Import ZIP",["Найти мод…"]="Search mods…",["Ничего не найдено"]="No matches",["Показать все моды"]="Show all mods",["Курсор и шрифт"]="Cursor and font",
        ["Закрой Roblox перед изменениями. При конфликте останется последний выбранный мод."]="Close Roblox before editing. If mods conflict, the last selection wins.",
        ["Главная"]="Home",["Моды"]="Mods",["Оформление"]="Appearance",["Файлы"]="Files",["Играть"]="Play",["Настройки"]="Settings",
        ["Настройки Roblox"]="Roblox settings",["Назад"]="Back",["Применить к Roblox"]="Apply to Roblox",
        ["Движок и Графика"]="Engine and graphics",["Интеграции"]="Integrations",["Запуск и Клиент"]="Launch and client",["Трей и Поведение"]="Tray and behavior",
        ["Поиск"]="Search",["Все моды"]="All mods",["Избранное"]="Favorites",["Включённые"]="Enabled",["Моды и Курсоры"]="Mods and cursors",
        ["Звук смерти"]="Death sound",["Выбрать файл…"]="Choose file…",["Открыть категорию"]="Open category",["Установить ZIP-мод"]="Install ZIP mod",["Открыть папку модов"]="Open mods folder",
        ["🔊 Звуки"]="Sounds",["🧩 Интерфейс"]="Interface",["📦 Прочее"]="Other",
        ["Язык игры при запуске Roblox"]="Roblox game language",["По умолчанию"]="Default",["Пресет:"]="Preset",["Максимум FPS"]="Maximum FPS",["Баланс"]="Balanced",["Экономия ресурсов"]="Power saving",["Ультра графика"]="Ultra",
        ["Сглаживание (MSAA)"]="Anti-aliasing (MSAA)",["Технология освещения"]="Lighting technology",["Без ограничения FPS (9999)"]="Unlimited FPS (9999)",["Показывать счётчик FPS в игре"]="Show FPS in game",
        ["Проверенные файлы"]="Verified files",["Обновить список"]="Refresh",["Место на диске"]="Disk space",["Проверить место"]="Check storage",["Открыть папку"]="Open folder",["Очистить кэш"]="Clear cache",["Импорт"]="Import",["Экспорт"]="Export",
        ["Набор курсора"]="Cursor set",["Применить сейчас"]="Apply now",["На главную"]="Home",["Сбросить стиль"]="Reset style",["Шрифт меню"]="Menu font",["Акцент"]="Accent",["Скругление"]="Corner radius",["Плотность панелей"]="Panel opacity",["Текст кнопки запуска"]="Play button text",["Фон окна"]="Wallpaper",["Выбрать обои"]="Choose image",["Убрать"]="Remove",["Сцена"]="Scene",["Свой цвет"]="Custom color",["Размер аватара"]="Avatar size",["Графика"]="Graphics",["Скорость движения"]="Animation speed",["Количество звёзд"]="Stars",["Затемнение обоев"]="Wallpaper dimming",["Анимация фона"]="Animate background"
    };
}
