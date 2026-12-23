# Szkielet solucji Ggg (moduł Rynek POE2)

Wymagania: .NET SDK 9.0.200+ (plik `Ggg.slnx`) lub dowolne SDK 8+ przy otwieraniu projektów osobno.

Projekty:
- `Ggg.Core` – DTO, `IPriceSource`, `ILeagueDiscovery`, wskaźniki (SMA/EMA), `OverlayBuilder`, `CandleBuilder` (OHLC), `IndexCalculator` i `IndexStats` (indeksy).
- `Ggg.Data` – EF Core + SQLite (WAL), model danych (ADR-002).
- `Ggg.Collector` – Worker Service zapisujący snapshoty cen (poe.ninja lub dane przykładowe), agregaty OHLC, indeksy i świece indeksów.
- `Ggg.Api` – Minimal API: `/api/leagues`, `/api/categories`, `/api/quotes`, `/api/history/{key}`, `/api/ohlc/{key}?interval=daily|weekly`, `/api/indices`, `/api/indices/history?key=`, `/api/indices/ohlc?key=&interval=daily|weekly`.
- `Ggg.Web` – Blazor (ADR-003): pasek indeksów, tabela notowań, strona przedmiotu `/item/{key}` (linia, świece 1D i 1W, SMA/EMA) i strona indeksu `/index?key=` z wykresem liniowym i świecowym (ADR-006).
- `tests/Ggg.Core.Tests` – testy jednostkowe (xUnit): `dotnet test`.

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
- Zasady z dokumentacji poe.ninja: opisowy User-Agent z kontaktem (ustaw `PoeNinja:UserAgent`), zapytania warunkowe ETag, dane PoE 2 odświeżają się około raz na godzinę, bez agresywnego odpytywania. Domyślny interwał to 60 minut, minimum 15 minut (wymuszone w kodzie). Odpowiedź 304 nie tworzy nowego snapshotu.
- `primaryValue` i `volumePrimaryValue` są w Divine Orb (wymagane `core.primary = divine`, inaczej typ jest pomijany). Pole `Volume` w bazie to więc wolumen w Divine; próg `minVolume` w API działa w tych samych jednostkach.
- Uwaga: poe.ninja nie gwarantuje stabilności API; zmiany mogą nastąpić bez uprzedzenia.

## Agregaty OHLC

- Tabela `Ohlc` (encja `OhlcAggregate`): świece dzienne i tygodniowe per liga i przedmiot; okresy w UTC, tydzień zaczyna się w poniedziałek.
- Dzienne świece liczone z snapshotów (open = pierwszy, close = ostatni odczyt dnia); tygodniowe z dziennych.
- Pola wolumenu: `VolumeAvg` (średnia odczytów w okresie) i `VolumeClose` (ostatni odczyt). Semantyka wolumenu źródła (okno czasowe) nie jest zweryfikowana, dlatego wolumen nie jest sumowany. `/api/ohlc/{key}` zwraca w polu `Volume` wartość `VolumeAvg`.
- Po każdym cyklu Collector przelicza ostatnie `Ohlc:DailyLookbackDays` dni (domyślnie 2). Przy pierwszym uruchomieniu na istniejącej bazie wykonuje backfill od najstarszego snapshotu.
- `SchemaUpgrades` tworzy brakujące tabele (`Ohlc`, `IndexValues`, `IndexWeights`, `IndexOhlc`) w istniejącej bazie (EnsureCreated nie dodaje tabel); wywołują go Collector i API. Docelowo migracje EF.
- Nie ma świec godzinowych: przy danych godzinowych miałyby jeden punkt (O=H=L=C).

## Wykres przedmiotu

- Widok linii: snapshoty z 30 dni, średnie SMA 24 i EMA 24 (w snapshotach, czyli ok. doby przy danych godzinowych).
- Widok świec 1D: 90 dni, SMA 7 i EMA 21 liczone z cen zamknięcia. Widok świec 1W: 365 dni, SMA 4 i EMA 8.
- Okresy średnich są stałe w kodzie strony `Item.razor`; przy krótkiej historii średnie nie pojawią się do końca rozgrzewki.

## Indeksy (ADR-007)

- Tabele: `IndexWeights` (wagi na dzień i indeks), `IndexValues` (wartości indeksu w czasie) i `IndexOhlc` (świece indeksu). Klucze indeksów: `market` oraz `cat:{Kategoria}`.
- Wzór łańcuchowy na względnych zmianach cen: I(t) = I(t-1) * suma(w * P(t)/P(t-1)) / suma(w), po pozycjach z ceną w obu momentach. Wartość bazowa 100 przy pierwszym obliczeniu.
- Wagi: średni obrót (`Volume`) z `Index:WindowDays` dni (domyślnie 7), przeliczany raz na dobę UTC, z limitem `Index:MaxWeight` (domyślnie 0,25; przy mniej niż 4 pozycjach limit rośnie do 1/n).
- Kwalifikacja: `Index:MinPoints` odczytów (domyślnie 24) i średni obrót co najmniej `Index:MinAvgVolume` (domyślnie 10 Divine); klucze z `Index:ExcludeKeys` (domyślnie `divine`) są pomijane. Id waluty bazowej w poe.ninja trzeba potwierdzić na prawdziwych danych.
- Luki: ostatnia cena jest przenoszona do `Index:MaxStaleHours` godzin (domyślnie 24).
- Świece indeksu: `IndexOhlcService` buduje je z zapisanej serii `IndexValues` tym samym `CandleBuilder` co świece przedmiotów (dzienne w UTC, tygodniowe od poniedziałku). Po każdym cyklu przelicza ostatnie `Index:OhlcLookbackDays` dni (domyślnie 2), przy pierwszym uruchomieniu robi backfill od najstarszej wartości indeksu. Indeks nie ma wolumenu, więc `/api/indices/ohlc` zwraca `Volume = 0`.
- API `/api/indices`: ostatnia wartość, zmiana względem najstarszego punktu z okna 25 h (wymaga min. 1 h rozpiętości) i zmienność (odchylenie standardowe logarytmicznych zwrotów z tego okna, w procentach). Liczone z zapisanej serii, bez pobierania danych z zewnątrz.
- Brak backfillu serii indeksu: indeksy zaczynają się od pierwszego cyklu, w którym istnieją kwalifikujące się pozycje. Nie wdrożono jeszcze dziennej kontroli dryfu.
