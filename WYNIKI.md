# Wyniki prototypu herdr-ring

Ten plik opisuje prototyp 0.1.0. Próby wersji 0.2.0 są w [docs/manual-checks.md](docs/manual-checks.md).

**Odpowiedź: działa.** Wszystkie trzy cele są spełnione na tym komputerze: przycisk pokazuje stan na żywo, kliknięcie przenosi do agenta, a MX Master 4 wibruje po zablokowaniu. Sprawdzone z jednym prawdziwym agentem (Claude Code).

## Środowisko (sprawdzone 2026-12-26)

| Element | Stan |
|---|---|
| System | Windows 11, kompilacja 26300 |
| .NET SDK | 10.0.405 (doinstalowany przez winget), obok 9.0.321 |
| Klasyczny Herdr (`herdr`) | 0.9.5, zainstalowany, serwer nie działa |
| Herdr App (`herdr-app`) | 0.1.21, działa |
| Herdr Core (`hc`) | 0.1.23, działa natywnie na Windowsie |
| Logi Options+ | 3.10.1050079 |
| Logi Plugin Service | 6.5.0.3860 (wymagane 6.4+) |
| Mysz | MX Master 4 |
| Actions Ring | otwiera się |

## Różnice względem instrukcji

Instrukcja opisuje klasyczny Herdr. Na tym komputerze działa nowsza aplikacja z innym silnikiem i innym API.

| Potrzeba | Instrukcja (klasyczny Herdr) | Herdr App / Core |
|---|---|---|
| Lista agentów | `herdr api snapshot` (zwraca `server_not_running`) | `hc ls --json`; plugin pyta przez potok metodą `terminal.list` |
| Zmiany na żywo | odpytywanie co sekundę | odpytywanie co sekundę; `events.subscribe` istnieje, na razie niepotrzebne |
| Przejście do agenta | `pane.focus` | `herdr-app do agent.focus --terminal <t>` (działa) |
| Adres | `%APPDATA%\herdr\herdr.sock` | potok `\\.\pipe\herdr-core-<user>-default.sock` |
| Statusy | `blocked`, `working`, `done`, `idle`, `unknown` | `blocked`, `working`, `done`, `idle`, `error` albo brak statusu |
| Kolejność czekania | `state_change_seq` | `status_ms`, czyli czas ostatniej zmiany statusu; najmniejszy = czeka najdłużej |

## Etapy

| Etap | Wynik |
|---|---|
| 0. Środowisko | działa |
| 1. Połączenie z Herdr | działa: `blocked` prawdziwego agenta Claude Code widoczne po 0,7-0,8 s, `--focus` przełącza kartę w obie strony. Odłączenie i ponowne połączenie sprawdzone tylko na atrapie serwera w testach |
| 2. Przycisk w Actions Ring | działa: użytkownik potwierdził, że liczba zmienia się przy otwartym kółku, a po ponownym otwarciu jest aktualna; kliknięcie widoczne w logu |
| 3. Połączenie obu części | działa: przycisk zrobił się czerwony 0,9 s po zablokowaniu prawdziwego agenta, a kliknięcie wysunęło zasłonięte okno Herdr i pokazało właściwą kartę (potwierdził użytkownik) |
| 4. Wibracja | działa: dokładnie jedna wibracja po zablokowaniu (potwierdził użytkownik), jedno zdarzenie w logu |

## Opóźnienie

Od zmiany statusu w Herdr do zlecenia odświeżenia ikony: 303, 934 i 985 ms (trzy pomiary z logu). Wtyczka pyta co sekundę, więc zwykle będzie to do ok. 1 s. Czasu samego rysowania w kółku nie zmierzono.

## Czego nie sprawdzono na żywo

- Wyłączenie i ponowne włączenie Herdr: wygląd „offline” i brak wibracji po powrocie. Połączenie i wykrywanie blokad są pokryte testami na atrapach.
- Kilku czekających agentów naraz. Wybór najdłużej czekającego sprawdzają tylko testy.
- Inni agenci niż Claude Code, zdalne maszyny, macOS i odinstalowanie według README.

## Znane problemy

- Logi Plugin Service nie ładuje niepodpisanego pluginu (`PackageNotSigned`), dopóki użytkownik go nie zatwierdzi. Zgoda dotyczy jednej kompilacji: po zmianie kodu trzeba ją powtórzyć. Działa tylko z Options+ (po restarcie Logi Plugin Service); link uruchomiony z terminala kończy się `AccessDenied`.
- `LogiPluginTool.exe` z folderu Logi Plugin Service nie działa (brak pliku DLL). Na razie nie jest potrzebny.
- NuGet zgłasza lukę w `YamlDotNet` 16.3.0. To zależność SDK Logitecha i nie trafia do plików pluginu.
- Według dokumentacji `hc` status na Windowsie nie znika po wyjściu agenta do powłoki, więc przycisk może pokazywać nieaktualny stan.
- Status `error` nie był opisany w instrukcji. Liczy się jako czekający, bo agent też nie ruszy bez użytkownika.

## Rekomendacja

Rozwijać osobno. `herdr-logi-plugin` jest według swojego opisu tylko na macOS i MX Keypad oraz korzysta z API klasycznego Herdr, a tutaj inne są system, urządzenie i API.

Przed dalszą rozbudową warto najpierw:

1. Sprawdzić na żywo wyłączenie Herdr i kilku agentów naraz.
2. Rozwiązać zatwierdzanie po każdej kompilacji, np. sprawdzić paczkę `.lplug4`.
3. Zamienić odpytywanie na `events.subscribe`, jeśli opóźnienie do 1 s okaże się za duże.
