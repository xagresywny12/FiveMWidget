# FiveMWidget

Widget na pasek zadań Windows 10/11. Pokazuje liczbę graczy na serwerze FiveM/RedM i poziom baterii urządzeń bezprzewodowych.

## Instalacja

1. Pobierz [FiveMWidget.exe](https://github.com/xagresywny12/FiveMWidget/raw/main/FiveMWidget.exe) i zapisz go w stałym miejscu, w którym masz prawo zapisu (nie w `Program Files`).
2. Uruchom plik i wpisz adres serwera.

Widget uruchamia się razem z Windowsem, a kolejne wersje instalują się same. Jedno i drugie można wyłączyć w panelu, który otwiera prawy przycisk myszy na widgecie.
Plik `wersja.txt` zawiera numer i podpis aktualizacji, nie trzeba go pobierać.

## Bezpieczeństwo

- Widget nie otwiera portów, nie wymaga uprawnień administratora i nie zbiera haseł ani danych.
- Łączy się tylko z podanym serwerem FiveM (albo z API Cfx.re, jeśli podano kod) i z GitHubem po aktualizacje.
- Instaluje wyłącznie aktualizacje podpisane kluczem autora. Podmieniony plik odrzuca.
- Autostart i automatyczne aktualizacje można wyłączyć w panelu, w zakładce System.
- Kod źródłowy jest w folderze [kod](kod). Plik `zbuduj.bat` buduje program kompilatorem wbudowanym w Windows.

## Informacje

Projekt nieoficjalny, niezwiązany z FiveM ani Cfx.re.
Część odczytów baterii pochodzi z projektu [Battery Hub](https://github.com/battery-hub/battery-hub), licencja w pliku [LICENCJA-Battery-Hub.txt](LICENCJA-Battery-Hub.txt).

Wbudowane czcionki Inter, Barlow, Rajdhani, Orbitron, Chakra Petch, Russo One i Teko: licencja OFL w pliku [LICENCJA-czcionki.txt](LICENCJA-czcionki.txt).
