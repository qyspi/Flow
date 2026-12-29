Flow 1.4.0 для Windows 10 и Windows 11

Обновление
1. Щёлкни правой кнопкой по значку Flow возле часов и выбери «Выход».
2. Распакуй архив целиком и запусти Start-Flow.cmd.
3. Откроется Flow. Удалять настройки старой версии не нужно.

Первый запуск собирает %LOCALAPPDATA%\FlowKeys\Flow.exe через компилятор .NET Framework 4.x.
Сборка поддерживает 32- и 64-разрядные Windows 10/11 с .NET Framework 4.x.
На ранних выпусках Windows 10 системный заголовок окна может быть светлым.
Основной интерфейс и горячие клавиши не требуют эффектов Windows 11.
Для Windows 10/11 используется один архив и один EXE с манифестом совместимости.
Проверка запуска на реальной Windows 10 пока не выполнялась.
Цифровой подписи у сборки нет. Если Windows заблокирует запуск, не отключай защиту.

Язык интерфейса
Кнопка RU/EN рядом с «Новый бинд» меняет язык сразу, без перезапуска.
При первом запуске используется русский для русской Windows, английский для остальных.
Выбранный язык сохраняется в %APPDATA%\FlowKeys\language.txt.
Названия приложений и системные диалоги Windows сохраняют свой исходный язык.

Как добавить бинд
Нажми «Новый бинд», выбери программу или перетащи ярлык на верхнюю карточку.
Нажми сочетание, например Ctrl + Alt + D. Проверь клавиши и нажми «Сохранить».
Если нужно перезаписать сочетание, нажми на карточку клавиш. Esc отменяет запись.
Во время редактирования бинды временно приостанавливаются.

В разделе «Дополнительно» можно ввести ссылку, изменить название, добавить аргументы
или вручную выбрать модификаторы и клавишу через тёмный список с группами клавиш. Комбинации с Win удобнее задать вручную.
Для приложений из меню «Пуск» доступны поиск и переключатель системных инструментов.
Если нужного приложения нет в списке, нажми «Из файла…».

Ctrl + N открывает редактор. Ctrl + F переводит курсор в поиск.
Двойной щелчок по строке открывает редактор. ▶ запускает программу.
Меню «···» позволяет изменить, отключить или удалить бинд.
Крестик скрывает окно. Для полного выхода используй меню в трее.

Настройки хранятся в %APPDATA%\FlowKeys\bindings.xml
Предыдущая копия сохраняется в bindings.xml.bak рядом с настройками.
Журнал ошибок при сбое находится в %APPDATA%\FlowKeys\errors.log


============================================================
Flow 1.4.0 for Windows 10 and Windows 11

Update / installation
1. Right-click the Flow tray icon and select Exit (Выход).
2. Extract all files from the ZIP and run Start-Flow.cmd.
3. Flow installs to %LOCALAPPDATA%\FlowKeys\Flow.exe.
Existing bindings are preserved. No administrator rights are needed.
The app is compiled locally using the Windows .NET Framework 4.x compiler.
The build supports 32-bit and 64-bit Windows 10/11 with .NET Framework 4.x.
The executable is unsigned. Do not disable security protections if it is blocked.
Real Windows 10 execution has not been tested.

Language
Click RU or EN beside New binding to switch the interface instantly.
Russian is the default on Russian Windows; English is the default elsewhere.
The selected language is saved in %APPDATA%\FlowKeys\language.txt.
Windows-supplied dialogs, error details and application names retain their original language.

Usage
Click New binding, choose an application or drop a shortcut onto the application card.
Record a hotkey, for example Ctrl + Alt + D, then click Save.
Click the hotkey card again to change it. Esc cancels recording.
Existing hotkeys are temporarily paused while editing.
Advanced allows you to enter a path or URL, name, launch arguments and manually choose keys.
For Win shortcuts, use the manual modifier and key controls.
The app picker supports searching installed Start-menu shortcuts, and showing system apps.
Click Browse files if the desired application is not listed.

Ctrl + N opens the binding editor. Ctrl + F focuses search.
Double-click a row to edit, ▶ to launch, or ··· for more actions.
Closing the main window hides Flow in the tray. Use Exit to close it fully.

Settings: %APPDATA%\FlowKeys\bindings.xml
Backup: bindings.xml.bak in the same folder.
Error log: %APPDATA%\FlowKeys\errors.log
