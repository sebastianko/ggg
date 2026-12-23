# Szkielet solucji Ggg (moduł Rynek POE2)

Wymagania: .NET SDK 9.0.200+ (plik `Ggg.slnx`) lub dowolne SDK 8+ przy otwieraniu projektów osobno.

Projekty:
- `Ggg.Core` – DTO, `IPriceSource`, `ILeagueDiscovery` (ADR-001).
- `Ggg.Data` – EF Core + SQLite (WAL), model danych (ADR-002).
- `Ggg.Collector` – Worker Service zapisujący snapshoty cen (poe.ninja lub dane przykładowe).
- `Ggg.Api` – Minimal API: `/api/leagues`, `/api/categories`, `/api/quotes`, `/api/history/{key}`.
- `Ggg.Web` – Blazor (ADR-003), tabela notowań z filtrem kategorii.

Uruchomienie (trzy terminale):
```
dotnet run --project src/Ggg.Collector
dotnet run --project src/Ggg.Api
dotnet run --project src/Ggg.Web
```
Api: http://localhost:5080, Web: http://localhost:5090.
Baza: `%LOCALAPPDATA%/ggg/market.db` (nadpisanie: `Market:DbPath`).

## Źródło poe.ninja

- Konfiguracja Collectora: `Collector:Source` = `ninja` (domyślnie) lub `sample`; `Collector:League` = `auto` (pierwsza liga z `/poe2/api/economy/leagues`) albo konkretne id ligi.
- Endpoint: `GET /poe2/api/economy/exchange/current/overview?league={id}&type={type}`, 15 typów z dokumentacji poe.ninja; typ zwracający 404 jest pomijany.
- Zasady z dokumentacji poe.ninja: opisowy User-Agent z kontaktem (ustaw `PoeNinja:UserAgent`), zapytania warunkowe ETag, dane PoE 2 odświeżają się około raz na godzinę, bez agresywnego odpytywania. Collector robi jeden cykl na godzinę, z przerwą 3 s między typami. Odpowiedź 304 nie tworzy nowego snapshotu.
- `primaryValue` i `volumePrimaryValue` są w Divine Orb (wymagane `core.primary = divine`, inaczej typ jest pomijany). Pole `Volume` w bazie to więc wolumen w Divine; próg `minVolume` w API działa w tych samych jednostkach.
- Uwaga: poe.ninja nie gwarantuje stabilności API; zmiany mogą nastąpić bez uprzedzenia.
