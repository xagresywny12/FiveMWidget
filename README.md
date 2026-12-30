# FiveMWidget

Widget na pasek zadań Windows 10/11. Pokazuje liczbę graczy na serwerze FiveM/RedM poziom baterii urządzeń bezprzewodowych i kto jest z Tobą na kanale głosowym Discorda.

## Instalacja

1. Pobierz [FiveMWidget.exe](https://github.com/xagresywny12/FiveMWidget/raw/main/FiveMWidget.exe) i zapisz go w stałym miejscu, w którym masz prawo zapisu (nie w `Program Files`).
2. Uruchom plik i wpisz adres serwera.

Widget uruchamia się razem z Windowsem, a kolejne wersje instalują się same. Jedno i drugie można wyłączyć w panelu, który otwiera prawy przycisk myszy na widgecie.
Plik `wersja.txt` zawiera numer i podpis aktualizacji, nie trzeba go pobierać.

## Serwer i układ

Serwer FiveM można wyłączyć w panelu (zakładka Serwer), zostają wtedy baterie i Discord. W zakładce Wygląd da się rozdzielić osoby, baterie i serwer i ustawić każdy kawałek w innym miejscu paska. Widget omija zegar, ikonki paska i pogodę, a rozdzielone kawałki nie nakładają się na siebie. Wielkość ustawia się suwakiem, a widget działa też na pasku z lewej i z prawej.

W zakładce **Wygląd** można wybrać styl na pasku: Czysty, Kapsułki albo Paski.

Czas pracy na baterii widget szacuje sam: uczy się na Twoim komputerze, ile schodzi na każdy procent. Na początku pokazuje widełki.

## Discord (opcjonalnie)

Awatary osób z Twojego kanału na pasku, obwódka przy mówiącym i ikonki wyciszenia. Po najechaniu lista z przyciskami mikrofonu i słuchawek oraz suwakiem głośności każdej osoby (tylko u Ciebie). Po zamknięciu widgetu Discord cofa zmiany zrobione z widgetu. Każdy korzysta z własnej, darmowej aplikacji Discorda: kroki są w panelu widgetu, w zakładce Discord, pod przyciskiem „Instrukcja”. Pod przyciskiem „Skróty” ustawisz własne klawisze do mikrofonu i słuchawek.

## Bezpieczeństwo

- Widget nie otwiera portów, nie wymaga uprawnień administratora, nie zbiera haseł i nie wysyła nikomu Twoich danych.
- Łączy się tylko z podanym serwerem FiveM (albo z API Cfx.re, jeśli podano kod) i z GitHubem po aktualizacje. Po włączeniu funkcji Discord także z aplikacją Discorda na tym komputerze i z serwerami Discorda (logowanie, awatary).
- Klucz Twojej aplikacji Discorda i przepustki logowania są zapisane tylko na Twoim komputerze, zaszyfrowane przez Windows.
- Instaluje wyłącznie aktualizacje podpisane kluczem autora. Podmieniony plik odrzuca.
- Autostart i automatyczne aktualizacje można wyłączyć w panelu, w zakładce System.
- Kod źródłowy jest w folderze [kod](kod). Plik `zbuduj.bat` buduje program kompilatorem wbudowanym w Windows.

## Informacje

Projekt nieoficjalny, niezwiązany z FiveM ani Cfx.re.
Część odczytów baterii pochodzi z projektu [Battery Hub](https://github.com/battery-hub/battery-hub), licencja w pliku [LICENCJA-Battery-Hub.txt](LICENCJA-Battery-Hub.txt).

Wbudowane czcionki Inter, Barlow, Rajdhani, Orbitron, Chakra Petch, Russo One i Teko: licencja OFL w pliku [LICENCJA-czcionki.txt](LICENCJA-czcionki.txt).
