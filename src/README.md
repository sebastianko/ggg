# Szkielet solucji Ggg (moduł Rynek POE2)

Wymagania: .NET SDK 9.0.200+ (plik `Ggg.slnx`) lub dowolne SDK 8+ przy otwieraniu projektów osobno.

Projekty:
- `Ggg.Core` – DTO i interfejs `IPriceSource` (ADR-001).
- `Ggg.Data` – EF Core + SQLite (WAL), model danych (ADR-002).
- `Ggg.Collector` – Worker Service zapisujący snapshoty cen.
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

Uwaga: źródło `SamplePriceSource` generuje dane przykładowe. Prawdziwe źródła (poe.ninja, API GGG) wymagają weryfikacji ToS i endpointów (ADR-001).
