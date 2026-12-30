using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using BetterBlox.Services;

namespace BetterBlox;

public partial class MainWindow
{
    private void FilterChanged(object sender, RoutedEventArgs e)
    {
        if (!_loadingUi && ModGrid != null) BuildBuiltinMods();
    }

    // Добавляет переключатели в карточки категорий
    private void BuildBuiltinMods()
    {
        int count = 0;
        foreach (Border card in ModGrid.Children.OfType<Border>())
        {
            var panel = (StackPanel)card.Child;
            foreach (var old in panel.Children.OfType<Grid>().ToList()) panel.Children.Remove(old);
            var button = panel.Children.OfType<System.Windows.Controls.Button>().First();
            var category = (string)button.Tag;

            foreach (var mod in BuiltinMods.All.Where(m => m.Category == category && m.Id != "snd_death"))
            {
                bool favorite = _settings.Favorites.Contains(mod.Id);
                if (!(category + " " + mod.Name).Contains(Query.Text.Trim(), StringComparison.OrdinalIgnoreCase)
                    || Filter.SelectedIndex == 1 && !favorite
                    || Filter.SelectedIndex == 2 && !_settings.EnabledBuiltinMods.Contains(mod.Id)) continue;
                count++;
                var row = new Grid { Margin = new Thickness(0, 7, 0, 0) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
                row.ColumnDefinitions.Add(new ColumnDefinition());
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.Children.Add(new TextBlock
                {
                    Text = mod.Name, FontSize = 13, TextWrapping = TextWrapping.Wrap,
                    Foreground = (System.Windows.Media.Brush)FindResource("BrushTextPrimary"),
                    VerticalAlignment = VerticalAlignment.Center
                });
                var toggle = new System.Windows.Controls.CheckBox
                {
                    Style = (Style)FindResource("ToggleSwitchStyle"),
                    IsChecked = _settings.EnabledBuiltinMods.Contains(mod.Id)
                };
                Grid.SetColumn(row.Children[0], 1);
                var star = new Button { Style = (Style)FindResource("WinCtrlButtonStyle"),
                    Content = favorite ? "★" : "☆", FontSize = 17, ToolTip = favorite ? "Убрать из избранного" : "В избранное" };
                star.SetResourceReference(ForegroundProperty, favorite ? "Highlight" : "BrushTextMuted");
                star.Click += (_, _) => {
                    if (favorite) _settings.Favorites.Remove(mod.Id); else _settings.Favorites.Add(mod.Id);
                    SaveSettingsFromUi();
                    BuildBuiltinMods();
                };
                row.Children.Add(star);
                Grid.SetColumn(toggle, 2);
                toggle.Click += (_, _) => ToggleBuiltinMod(mod, toggle.IsChecked == true);
                row.Children.Add(toggle);
                panel.Children.Insert(panel.Children.IndexOf(button), row);
            }
            card.Visibility = panel.Children.OfType<Grid>().Any() ? Visibility.Visible : Visibility.Collapsed;
        }
        CountLabel.Text = count == 0 ? "Нет совпадений. Измени запрос или фильтр." :
            $"Найдено {count} из {BuiltinMods.All.Length}     •     Включено {_settings.EnabledBuiltinMods.Count}     •     В избранном {_settings.Favorites.Count}";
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
