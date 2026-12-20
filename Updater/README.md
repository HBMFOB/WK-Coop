# WKCoop Updater · Windows

Установите WKCoop обычным способом. Скопируйте WKCoopUpdater.dll и WKCoopRestart.exe вместе в BepInEx\plugins\WKCoopUpdater. Запускать EXE вручную не нужно.

При старте плагин запрашивает список файлов основной ветки HBMFOB/WK-Coop через GitHub API. Если версия новее, появится плашка. «Позже» скрывает её до следующего запуска. Завершите забег перед нажатием «Обновить и перезапустить». После загрузки и проверки игра закроется. Помощник ждёт до двух минут, заменяет только WKCoop.dll и открывает игру через Steam. Если Steam занят синхронизацией, запустите игру вручную.

Для отката закройте игру и замените WKCoop.dll файлом WKCoop.dll.bak в той же папке. Отключить проверку можно через Enabled = false в BepInEx\config\wkcoop.optional.updater.cfg.

Поддерживается формат установщика 0.4.15 с вложенной WKCoop.dll. При изменении зависимостей используйте полный установщик. Проверка размера, Git blob ID, GUID и версии выявляет несовпадения, но доверие к содержимому зависит от владельца репозитория. Подпись издателя не проверяется. Установщик не исполняется.

## Build and test

Use PowerShell 7 on Windows with .NET Framework 4.x and a White Knuckle installation with BepInEx 5. From this directory run

    ./Build.ps1 -Game 'D:\SteamLibrary\steamapps\common\White Knuckle'
    ./Test.ps1 -Game 'D:\SteamLibrary\steamapps\common\White Knuckle' -Setup '..\WKCoop-Setup-0.4.15.exe'

The test fixture is pinned to 0.4.15. Keep that installer for regression testing. Copy both bin files to BepInEx\plugins\WKCoopUpdater. To smoke-test, start with an older compatible WKCoop, defer once, relaunch and accept. Verify the backup, Steam restart and absence of a second prompt. No game files are included.
