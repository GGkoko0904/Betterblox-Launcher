# Betterblox

**Этот лаунчер для Roblox под Windows x64 сделали с помощью вайбкодинга.**

## Что умеет Betterblox

- Сохраняет настройки FPS, графики и языка запуска Roblox.
- Позволяет выбрать стандартный звук смерти, 8-битный вариант или свой OGG.
- Поддерживает поиск модов, избранное и фильтр включённых модов.
- Предлагает 12 палитр, свои обои, шрифты и настройку анимации.

## Установка

Скачайте MSI из раздела Releases, если он доступен, или соберите его по инструкции ниже. Выберите English или Русский, отметьте нужные ярлыки и нажмите Install. Английский выбран по умолчанию. Часть интерфейса остаётся на русском.

Закройте Roblox перед сменой модов. Betterblox сохраняет копии заменяемых файлов в `%LOCALAPPDATA%\BetterBlox\Backups`. После обновления Roblox запустите клиент через Betterblox для повторного применения модов.

## Сборка версии 2.2.3

Понадобятся Windows x64, .NET SDK 10.0.405 и доступ к NuGet для восстановления зависимостей WiX. Из корня репозитория выполните в PowerShell

```powershell
cd project
dotnet publish src -c Release -o ../portable
dotnet build setup/Installer.wixproj -c Release
```

Лаунчер появится в `portable/BetterBlox.exe`, установщик — в `project/setup/bin/Release/BetterBlox-2.2.3-x64.msi`.

## Исходный код

- [Интерфейс WPF](project/src/Views)
- [Запуск Roblox и применение модов](project/src/Services)
- [Настройки](project/src/Models)
- [Установщик WiX](project/setup)

Betterblox — независимый проект. Roblox Corporation не участвует в его разработке.
