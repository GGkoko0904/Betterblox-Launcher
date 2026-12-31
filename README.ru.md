# Betterblox 2.7.3

Betterblox — независимый лаунчер Roblox для Windows x64 и Linux (предварительная версия), созданный с помощью вайбкодинга. Roblox Corporation не участвует в разработке.

[Windows MSI](https://github.com/GGkoko0904/Betterblox-Launcher/releases/download/v2.7.3/BetterBlox-Setup-2.7.3.msi) · [Linux TAR.GZ](https://github.com/GGkoko0904/Betterblox-Launcher/releases/download/v2.7.3/Betterblox-2.7.3-linux.tar.gz) · [Linux ZIP](https://github.com/GGkoko0904/Betterblox-Launcher/releases/download/v2.7.3/Betterblox-2.7.3-linux.zip) · [English](README.md)

## Linux — предварительная версия

Распакуйте один из архивов Linux и откройте терминал в папке `Betterblox-Linux`. Если вы клонировали репозиторий, перейдите в каталог `linux/`. Нужны графическая среда, Python 3.9+, Tk 8.6 (`python3-tk` в Ubuntu/Debian или `python3-tkinter` в Fedora) и [Flatpak с настроенным Flathub](https://flatpak.org/setup/).

```bash
flatpak install flathub org.vinegarhq.Sober
python3 betterblox.py
```

Нажмите **Play**, чтобы завершить настройку и войти в Roblox через [Sober](https://sober.vinegarhq.org/). Это сторонний экспериментальный клиент. **Game settings** открывает [настройки Sober](https://vinegarhq.org/Sober/Configuration/index.html). В **Launcher settings** можно выбрать цвет интерфейса и включить закрытие лаунчера после запуска игры.

Для создания ярлыка в меню приложений выполните `python3 betterblox.py --install`. Оставьте распакованную папку на месте. Инструкция по удалению ярлыка есть в [руководстве Linux](linux/README.md). Моды Windows, автоопределение профиля и редактор FastFlags в этой версии пока недоступны.

## Windows x64

![Главное окно с публичным профилем Roblox](docs/home.png)

## Установка

Запустите `BetterBlox-Setup-2.7.3.msi`. Выберите, где создать ярлыки и нужно ли открыть лаунчер после установки. Интерфейс лаунчера и установщика на английском. Язык игры можно выбрать в **Game settings → Engine and graphics**.

Если включены обе настройки трея, при закрытии окна Betterblox остаётся в трее без уведомления. Дважды щёлкните по значку, чтобы вернуть окно. Для полного выхода выберите **Exit** в меню значка. Чтобы лаунчер завершал работу при закрытии окна, отключите **Keep running in the system tray** в **Launcher settings → Tray and behavior**.

## Профиль и аватар

Лаунчер определяет последний локальный аккаунт по журналам Roblox Player и показывает статичное изображение аватара из Roblox. Нажмите на карандаш, чтобы ввести другое имя или ID для просмотра. Кнопка **Detect on this PC** возвращает автоматическое определение. Выбор профиля в лаунчере не меняет аккаунт или персонажа в игре.

Кнопка **View Roblox profile** открывает профиль в браузере. Нажмите на значок R6 или R15, чтобы посмотреть надетые предметы и анимации. Данные можно обновить вручную. Лаунчер также проверяет их при возврате в окно через три минуты.

## Стиль интерфейса

**Liquid Glass** включён по умолчанию после установки и при переходе с предыдущих версий. Полупрозрачные панели размывают фон внутри лаунчера и подстраиваются под палитру и обои.

Чтобы вернуть [прежний вид](docs/classic.png), откройте **Launcher settings → Appearance → Interface style** и выберите **Classic**. Стиль меняется сразу, палитра, цвет акцента и обои сохраняются. Лаунчер запоминает выбор. Кнопка **Reset style** возвращает Liquid Glass и стандартные цвета.

## Звуки и эффекты кнопок

![Настройки звуков и эффектов](docs/feedback.png)

Откройте **Launcher settings → Appearance → Button feedback**. Выберите набор звуков **Bubble**, **Crystal** или **Arcade**, настройте громкость и включите искры **Sparkles** или кольца **Ripple**. Нажмите **Preview** для проверки. Звук и анимацию можно отключить отдельно с помощью **Off**. При установке и обновлении звук и анимация выключены. Кнопка **Turn off both** отключает их вместе. Если анимация отключена в Windows, эффекты нажатия не воспроизводятся.

Обычные кнопки, вкладки, включение и выключение переключателей и кнопка Play звучат по-разному. Звуки создаются на компьютере и работают только в лаунчере.

## Запуск без модов

Закройте Roblox и нажмите **Play without mods** на главном экране. Кнопка **Play** вернёт ваши моды. Применённые ранее настройки игры сохраняются.

## Курсор

Закройте Roblox, откройте **Game settings → Cursor, sounds and font**, выберите **Windows** и нажмите **Apply now**. Размер стрелки зависит от настроек Windows. Для своего PNG расположите кончик стрелки в левом верхнем углу. Пункт **Roblox original** возвращает стандартные текстуры.

## Моды и настройки

![Библиотека модов](docs/mods.png)

В лаунчере есть настройки FPS, графики и оформления, включая 12 цветовых палитр. В библиотеке доступны 22 встроенных мода, поиск, избранное, фильтр **Enabled** и импорт из ZIP. Звук смерти выбирается в списке над карточками.

Закройте Roblox перед сменой модов. Если два мода заменяют один файл, действует последний выбранный мод. Оригиналы сохраняются в `%LOCALAPPDATA%\BetterBlox\Backups`.

## Сборка

Понадобятся Windows x64, .NET SDK 10.0.405 и доступ к NuGet для восстановления зависимостей WiX. Из корня репозитория выполните в PowerShell

```powershell
cd project
dotnet publish src/BetterBlox.csproj -c Release -o ../portable
dotnet build setup/Installer.wixproj -c Release
```

Лаунчер появится в `portable/BetterBlox.exe`, установщик — в `project/setup/bin/Release/BetterBlox-2.7.3-x64.msi`.

[Интерфейс](project/src/Views) · [Сервисы](project/src/Services) · [Настройки](project/src/Models) · [Установщик](project/setup)


