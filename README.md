# Yarik Launcher

Здесь лежит сам лаунчер, а не версии игры.

## Что в ветке
- `YarikLauncher.exe` — собранный лаунчер
- `icon-launcher.ico` — иконка
- `versions.json` — манифест версий игры
- `src/` — исходники на C# (.NET Framework 4)

## Сборка exe
```
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe ^
  /out:YarikLauncher.exe /win32icon:icon-launcher.ico ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll ^
  src\YarikLauncher.cs
```

## Где версии игры
Версии игры — в репозитории `yarikstrike`, вкладка Releases.