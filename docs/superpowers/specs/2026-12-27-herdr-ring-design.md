# Herdr Ring: projekt pełnej wersji

Status: do akceptacji. Data: 2026-12-27.

## Po co

Kto pracuje z agentami w Herdr i ma mysz Logitech z Actions Ring, ma sterować Herdr samą myszą: zobaczyć, kto czeka, przejść do niego, zmienić projekt, uruchomić agenta albo mod. Ma się to dać zrobić także wtedy, gdy Herdr jest wyłączony.

Dziś repo zawiera prototyp: jeden przycisk „Next blocked agent” i wibrację. Prototyp działa (zobacz `WYNIKI.md`), a jego rdzeń zostaje podstawą.

## Cele

1. Osobne kółko dla Herdr, które pojawia się samo, gdy okno Herdr jest aktywne, i jest gotowe bez ręcznego układania.
2. Uruchamianie Herdr ze zwykłego kółka, z dowolnej aplikacji.
3. Obsługa modów Herdr: każdy mod zainstalowany przez użytkownika pojawia się w kółku bez zmian w pluginie.
4. Jednym kliknięciem: uruchom Herdr i od razu otwórz wybrany mod w wybranym projekcie.
5. Wygląd zaakceptowany na podglądzie: ciemne krążki na cały przycisk, loga agentów, stan w obwódce.

## Czego nie robimy

- **Nie wbudowujemy Foremana.** To opcjonalny mod. W kodzie, układzie i paczce nie ma jego nazwy ani ikony. Bez niego kółko jest kompletne. Gdy jest zainstalowany, działa jak każdy inny mod.
- Klasyczny `herdr` (TUI) i jego pluginy: osobny, późniejszy etap.
- macOS: drugi etap. Kod systemowy (okno, ścieżki, potok) trzymamy w jednym miejscu, żeby go nie blokować.
- Instalowanie, aktualizowanie i konfigurowanie modów z kółka.
- Sterowanie agentami na zdalnych maszynach.

## Czego unikamy

- Przycisków, które zmieniają miejsce. Osiem głównych przycisków ma stałe znaczenie.
- Cichych porażek. Gdy klik się nie uda, przycisk to pokazuje.
- Pozycji, które wymagają wiedzy o konkretnym modzie.

## Ograniczenia

- Logi Plugin Service 6.4+, .NET 10, wyłącznie `PluginApi`. Zasady Marketplace: bez nieudokumentowanych API, licencja MIT, bez „Logi” w nazwie, opis do 120 znaków.
- Herdr App (`herdr-app` i `hc`). Plugin używa potoku `terminal.list` oraz poleceń `herdr-app ls`, `status` i `do`.
- Niepodpisany plugin wymaga zatwierdzenia w Options+ po każdej zmianie. Pierwsze wydania to `.lplug4` na GitHubie, Marketplace później.
- Wibracje działają tylko na MX Master 4.
- Dynamiczny folder z SDK (`PluginDynamicFolder`) nie pojawia się w kółku. Listy robimy ze zwykłych folderów profilu wypełnionych przyciskami na żywo.
- Usługa zmniejsza ikony wektorowe do 32 z 48 px. Przyciski na żywo oddajemy więc jako bitmapy.

## Rozważane podejścia

| Podejście | Za | Przeciw |
|---|---|---|
| **A. Aplikacja Herdr i jej mody (wybrane przez użytkownika)** | Prototyp już na niej stoi, ma polecenia do okna, projektów i modów | Klasyczny `herdr` musi poczekać |
| B. Klasyczny `herdr` i jego pluginy | Dużo gotowych pluginów | Inne API, brak okna do pokazania, prototyp do przepisania |
| C. Oba naraz | Najszersza grupa | Dwa źródła stanu i dwa zestawy testów przed pierwszym wydaniem |

Dla modów rozważyliśmy przyciski na stałe dla wybranych modów oraz obsługę ogólną. Użytkownik wybrał ogólną.

## Kółko Herdr

Układ „Pilot”, zgodnie z ruchem wskazówek zegara od góry. Miejsca 6 i 7 zajmował Foreman. Ich nowa zawartość to **moja propozycja**.

| # | Przycisk | Działanie |
|---|---|---|
| 1 | Czekają | Przechodzi do agenta, który czeka najdłużej. Pokazuje liczbę, a gdy nikt nie czeka, znak ✓ i klik nic nie robi |
| 2 | Agenci ▸ | 8 miejsc: czekający, pracujący, skończeni, wolni. Klik przechodzi do agenta |
| 3 | Projekty ▸ | 8 miejsc: otwarte, potem ostatnie. Klik przechodzi do projektu lub go otwiera |
| 4 | Nowy agent ▸ | Claude Code, Codex, OpenCode, Pi. Klik uruchamia agenta w nowej karcie bieżącego projektu |
| 5 | Mody ▸ | 8 miejsc: mody zainstalowane przez użytkownika. Klik otwiera mod |
| 6 | Nowy terminal | Nowa karta z powłoką w bieżącym projekcie |
| 7 | Zmiany | Otwiera wbudowany w Herdr widok zmian w git |
| 8 | Paleta komend | Otwiera paletę Herdr |

Użytkownik może podmienić każdy przycisk w Options+. Puste miejsca w folderach mają kropkę i nic nie robią.

## Przyciski do zwykłego kółka

- **Herdr:** wyłączony → uruchamia; ktoś czeka → przechodzi do niego; w innym razie pokazuje okno.
- **Mod:** osobna pozycja dla każdego zainstalowanego modu, np. „foreman”. Uruchamia Herdr, jeśli trzeba, i otwiera mod w ostatnio używanym projekcie.
- **Mod w projekcie:** jeden przycisk z dwoma polami w Options+: mod i projekt. To jest droga do „jednym klikiem Herdr z Foremanem w herdr-mx”.

Dotychczasowy „Next blocked agent” zostaje jako „Czekają”.

## Mody

- Lista: foldery w `~/.config/herdr-app/mods`, których nie ma w `installed.json`. Kolejność alfabetyczna.
- Ikona: `logo.svg`, potem `icon.svg`, potem `<nazwa>.svg` z folderu modu. Bez ikony: szary kafelek z inicjałami.
- Nazwa: `title` z `mod.json`, a gdy go nie ma, nazwa folderu.
- Otwieranie: `mod.open` działa jak przełącznik, więc najpierw sprawdzamy `status.overlays`. Otwarty mod zostaje otwarty.
- Mod sam wybiera folder według aktywnego projektu. Plugin tylko przełącza projekt przed otwarciem.
- Odinstalowany mod: przypięty przycisk szarzeje, a dymek mówi „brak modu <nazwa>”.
- Brak modów: pierwsze miejsce w folderze pokazuje „Brak modów”.

## Projekty

- Źródło: `spaces` i `recent` z `herdr-app ls`, tylko lokalne, bez powtórzeń tego samego folderu.
- Ostatnią listę zapisujemy na dysku, żeby działała przy wyłączonym Herdr.
- „Ostatnio używany” to projekt aktywny teraz lub aktywny przed zamknięciem Herdr.
- Nowego folderu nie wybiera się w kółku. Robi się to w Herdr.

## Wygląd

Wzór: podgląd z 2026-12-27.

- Tło `#1b1b1e`, znaki `#f4f1e9`, cienka jasna krawędź. Czerwony, żółty, zielony i niebieski oznaczają wyłącznie stan.
- Agent: logo w środku. Czeka: czerwona obwódka i `!`. Pracuje: żółta przerywana. Skończył: niebieska i ✓. Wolny: bez obwódki.
- Projekt: pełny kafelek = otwarty, sam obrys = ostatni. Inicjały z ostatniej części ścieżki, stały kolor z folderu.
- Loga agentów czytamy z `~/.config/herdr-app/icons`. Nie dołączamy ich do paczki. Białe tło pod kolorowym znakiem (Codex) pomijamy, więc widać sam znak na ciemnym krążku. Nieznany agent dostaje robota, a gdy brak pliku, inicjały.
- Dymek pokazuje pełną nazwę i stan, np. „Claude Code · herdr-mx · czeka”.
- Język: angielski jako podstawowy, polski, gdy system jest po polsku.

## Gdy coś nie działa

- Start Herdr: przycisk pokazuje „startuje”, limit 30 s.
- Każde inne polecenie: limit 5 s.
- Porażka: przycisk przez 3 s pokazuje znak błędu, dymek podaje powód, szczegóły są w logu.
- Kolejne kliknięcia w trakcie działania są pomijane.
- Herdr nie jest zainstalowany: przycisk Herdr jest szary, dymek mówi „zainstaluj Herdr”.
- Utrata połączenia: stan szary, ponawianie co sekundę, bez wibracji po powrocie.

## Budowa

- `HerdrRing.Core`: klient potoku, polecenia `herdr-app`, lista projektów i modów, jeden wspólny stan z powiadomieniem o zmianie. Bez zależności od Logitecha, w całości testowalny.
- `HerdrRingPlugin`: przyciski, rysowanie, układ kółka (`profiles/DefaultProfile72.lp5`), wibracje.
- Układ `.lp5` powstaje ze skryptu w repo, a nie z ręcznie edytowanego pliku.
- Odpytywanie co sekundę zostaje. Projekty i mody odświeżamy co 3 s.
- CI: testy i budowa `.lplug4` przy każdym wydaniu.

## Sprawdzone i niesprawdzone

Sprawdzone w pluginie testowym:

- osobny profil Herdr z całym układem tworzy się sam,
- foldery pokazują dane na żywo,
- mod otwiera się przy działającym Herdr w ok. 1,3 s,
- obrazy rysują się poprawnie konwerterem z SDK.

Do sprawdzenia na początku budowy, bo może zmienić projekt:

1. Nowy wygląd na prawdziwym kółku (czy bitmapa wypełnia krążek i nie wystaje w rogach).
2. Dodanie przycisków Herdr i Mod do zwykłego kółka, gdy plugin jest przypisany do aplikacji.
3. Zimny start: Herdr wyłączony → klik → otwarty mod.
4. Kliknięcia w folderach: agent, projekt, mod.
5. Pola wyboru w przycisku „Mod w projekcie”. Jeśli nie działają w kółku, zastąpią je gotowe pozycje „mod · projekt”.
6. „Nowy terminal” i „Zmiany” na działającym Herdr.

## Kiedy jest gotowe

- Na czystym Herdr bez dodatkowych modów kółko jest kompletne i nigdzie nie wspomina o Foremanie.
- Po zainstalowaniu dowolnego modu pojawia się on w „Mody” i na liście akcji bez restartu.
- Z innej aplikacji, przy wyłączonym Herdr, jedno kliknięcie kończy się otwartym modem we wskazanym projekcie.
- Testy Core przechodzą, a lista ręcznych prób na MX Master 4 jest zapisana w repo.
- README pozwala obcej osobie zainstalować plugin z pliku `.lplug4`.

## Zostaje dla budującego

Podział na klasy, format zapisanej listy projektów, sposób generowania `.lp5`, dokładny wygląd znaku błędu.
