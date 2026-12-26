# Wyniki prototypu herdr-ring

Status: etap 0 w toku.

## Środowisko (sprawdzone 2026-12-26)

| Element | Stan |
|---|---|
| System | Windows 11, kompilacja 26300 |
| .NET SDK | 9.0.321; brak SDK 10 (jest tylko środowisko uruchomieniowe 10.0.16) |
| Klasyczny Herdr (`herdr`) | 0.9.5, zainstalowany, serwer nie działa |
| Herdr App (`herdr-app`) | 0.1.21, działa |
| Herdr Core (`hc`) | 0.1.23, działa natywnie na Windowsie |
| Logi Options+ | 3.10.1050079 |
| Logi Plugin Service | 6.5.0.3860 (wymagane 6.4+) |
| Mysz | do potwierdzenia |
| Actions Ring | do potwierdzenia |

## Różnice względem instrukcji

Instrukcja opisuje klasyczny Herdr. Na tym komputerze działa nowsza aplikacja z innym silnikiem i innym API.

| Potrzeba | Instrukcja (klasyczny Herdr) | Herdr App / Core |
|---|---|---|
| Lista agentów | `herdr api snapshot` (zwraca `server_not_running`) | `hc ls --json` |
| Zmiany na żywo | odpytywanie co sekundę | `hc events` (jeszcze niesprawdzone) |
| Przejście do agenta | `pane.focus` | `herdr-app do agent.focus --terminal <t>` (jeszcze niesprawdzone) |
| Adres | `%APPDATA%\herdr\herdr.sock` | potok `\\.\pipe\herdr-core-<user>-default.sock` |
| Statusy | `blocked`, `working`, `done`, `idle`, `unknown` | `blocked`, `working`, `done`, `idle`, `error` albo brak statusu |
| Kolejność czekania | `state_change_seq` | brak tego pola w `hc ls`; czas trzeba będzie prawdopodobnie zapamiętywać w pluginie |

## Etapy

| Etap | Wynik |
|---|---|
| 0. Środowisko | w toku |
| 1. Połączenie z Herdr | nie rozpoczęty |
| 2. Przycisk w Actions Ring | nie rozpoczęty |
| 3. Połączenie obu części | nie rozpoczęty |
| 4. Wibracja | nie rozpoczęty |
