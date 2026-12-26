# herdr-ring

Prototyp wtyczki do Logitech Actions Ring. Przycisk **Next blocked agent** pokazuje, czy jakiś agent w Herdr czeka na Ciebie, a kliknięcie otwiera tego, który czeka najdłużej. MX Master 4 wibruje raz, gdy agent się zablokuje.

Działa na Windowsie z nową aplikacją Herdr (`herdr-app` + `hc`). Nie obsługuje klasycznego `herdr`. Wyniki testów są w [WYNIKI.md](WYNIKI.md).

## Wymagania

- .NET 10 SDK
- Logi Options+ z Logi Plugin Service 6.4 lub nowszym
- uruchomiona aplikacja Herdr

## Budowanie i podłączenie

```powershell
dotnet test tests/HerdrRing.Tests
dotnet build src/HerdrRingPlugin -p:LinkPlugin=true
```

Druga komenda buduje wtyczkę i tworzy plik `%LOCALAPPDATA%\Logi\LogiPluginService\Plugins\HerdrRingPlugin.link`, który wskazuje na folder projektu. Potem w Options+:

1. Zatwierdź **Herdr Ring** („Zatwierdź i załaduj”). Jeśli nie ma prośby, w ustawieniach kliknij **Restart Logi Plugin Service**. Po każdej zmianie kodu zgodę trzeba powtórzyć.
2. Przeciągnij **Next blocked agent** (grupa „Herdr”) na Actions Ring.

Log wtyczki: `%LOCALAPPDATA%\Logi\LogiPluginService\Logs\plugin_logs\HerdrRing.log`

Podgląd agentów bez Logitecha: `dotnet run --project src/HerdrRing.Console`. Przejście do agenta: `dotnet run --project src/HerdrRing.Console -- --focus t7`.

## Odinstalowanie

1. Usuń przycisk z Actions Ring w Options+.
2. Usuń plik `.link`:

   ```powershell
   Remove-Item "$env:LOCALAPPDATA\Logi\LogiPluginService\Plugins\HerdrRingPlugin.link"
   ```

3. W ustawieniach Options+ kliknij **Restart Logi Plugin Service**.

## Źródła

Sposób pakowania i podłączania wtyczki pochodzi z [mx-dev-kit](https://github.com/lesjoiesducode/mx-dev-kit) (MIT), zobacz [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
