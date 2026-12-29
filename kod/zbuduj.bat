@echo off
rem Buduje FiveMWidget.exe kompilatorem wbudowanym w Windows (.NET Framework 4).
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /win32icon:ikona.ico /out:FiveMWidget.exe /resource:okna.ico,okna.ico /resource:logo.png,logo.png /resource:czcionki\LICENCJA-czcionki.txt,LICENCJA-czcionki.txt /resource:czcionki\f1b.ttf,f1b.ttf /resource:czcionki\f1s.ttf,f1s.ttf /resource:czcionki\f2b.ttf,f2b.ttf /resource:czcionki\f2s.ttf,f2s.ttf /resource:czcionki\f3b.ttf,f3b.ttf /resource:czcionki\f3s.ttf,f3s.ttf /resource:czcionki\f4b.ttf,f4b.ttf /resource:czcionki\f4s.ttf,f4s.ttf /resource:czcionki\f5b.ttf,f5b.ttf /resource:czcionki\f5s.ttf,f5s.ttf /resource:czcionki\f6b.ttf,f6b.ttf /resource:czcionki\f6s.ttf,f6s.ttf /resource:czcionki\f7b.ttf,f7b.ttf /resource:czcionki\f7s.ttf,f7s.ttf /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll FiveMWidget.cs
pause
