# Smart Desktop 1.2

Компактная панель для Windows 10/11 на WPF (.NET 8).

## Возможности
- Часы и дата.
- Заметки с локальным сохранением.
- Быстрый запуск выбранных программ и файлов.
- История последних 8 текстовых фрагментов буфера обмена.
- Список задач: добавление и отметка выполнения двойным щелчком.
- Быстрые переходы в «Загрузки», Проводник, настройки Windows и Панель управления.
- Перетаскивание окна за верхнюю панель и блок часов.
- Режим «поверх остальных окон».
- Мониторинг загрузки процессора приложения, использования ОЗУ и занятого места на системном диске (обновление каждые 2 секунды).
- Переключатель автозапуска Windows.
- Регулировка прозрачности окна.
- GitHub Actions собирает self-contained `SmartDesktop.exe` для Windows x64.

Данные сохраняются локально: `%AppData%\\SmartDesktop\\data.json`.

## Сборка
Загрузи содержимое репозитория в GitHub, открой Actions и запусти workflow `Build Smart Desktop`. EXE появится в Artifacts.
Локальная сборка (Windows + .NET 8 SDK):
`dotnet publish SmartDesktop/SmartDesktop.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish`
