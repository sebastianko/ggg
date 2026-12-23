# Dashboardy modułu Rynek POE2: parytet z Perplexity Finance

Status: Draft v0.4 (indeksy: ADR-007). Uzupełnia `README.md` (v0.6).

## 1. Zasada nadrzędna

Dashboardy mają być funkcjonalnym odwzorowaniem 1:1 modułu Finance z Perplexity. Zamiast danych giełdowych działają wyłącznie na danych z lokalnej bazy SQLite.

Definicja „1:1 funkcjonalnie”: każda funkcja Finance, która ma sens dla rynku POE2 i da się zrealizować z danych, które zbieramy, ma odpowiednik o tym samym przeznaczeniu i układzie. Funkcje bez odpowiednika w POE2 są jawnie oznaczone jako N/A (sekcja 4).

## 2. Wymagania przekrojowe

- NFR-07: UI i API czytają tylko z lokalnej bazy. Żadne zapytanie użytkownika nie powoduje wywołania poe.ninja ani API GGG. Jedynym połączeniem z zewnątrz jest Collector.
- NFR-08: Odtwarzalność: wszystkie wskaźniki, indeksy i podsumowania są wyliczane z zapisanych snapshotów i muszą dać się przeliczyć wstecz.
- NFR-09: Każdy widok pokazuje znacznik „aktualne na” (czas ostatniego snapshotu) oraz źródło danych.
- NFR-10: Eksport CSV dla tabel danych historycznych.

## 3. Polityka odświeżania (decyzja)

- Domyślny interwał Collectora: 60 minut (`Collector:IntervalMinutes`).
- Minimalny interwał: 15 minut. Wartości niższe są podnoszone do 15 z ostrzeżeniem (wymuszone w kodzie).
- Konsekwencja: dane są godzinowe, więc dashboardy nie są „real-time”. Perplexity Finance też nie strumieniuje notowań tick po ticku, tylko pobiera je na żądanie.
- Każdy widok pokazuje wiek danych (NFR-09).

## 4. Macierz parytetu

Kolumna Etap: MVP = zakres pierwszego wydania (kroki 1–3 z `README.md` oraz dawne P1, przeniesione decyzją ADR-005), P2 = po MVP, N/A = brak odpowiednika w POE2 lub brak danych. Kolumna Wykres wskazuje bibliotekę z ADR-006: LWC = TradingView Lightweight Charts, RZ = Radzen.

| Funkcja w Perplexity Finance | Odpowiednik w POE2 (lokalna baza) | Etap | Wykres |
|---|---|---|---|
| Pasek rynków (S&P, Nasdaq, Dow, VIX) | Pasek indeksów kategorii i indeksu całego rynku wg ADR-007 (łańcuchowy, ważony obrotem z 7 dni, limit 25%, bez Divine); analog VIX = zmienność indeksu (odchylenie st. godzinowych zwrotów logarytmicznych z 24 h) | MVP | RZ (sparkline) |
| Market Summary (podsumowanie rynku) | Podsumowanie generowane szablonem z danych: największe ruchy, wolumen, zmienność. Wersja z lokalnym LLM opcjonalnie później | MVP | - |
| Heatmapa S&P 500 wg sektorów | Heatmapa: kategoria -> przedmiot, wielkość = wolumen, kolor = zmiana % | MVP | RZ (heatmapa/treemapa) |
| Top movers / trending | Najwięksi zwyżkujący i spadający (24h, 7d) z progiem wolumenu (FR-12) | MVP | - |
| Strona spółki: Overview | Strona przedmiotu: blok notowania (cena, zmiana, zakres 24h/7d/liga, wolumen) i wykres | MVP | LWC |
| Wykres świecowy ze średnimi kroczcymi | Świece OHLC z agregacji snapshotów (dzienne i tygodniowe; widok 1D liniowy) + SMA/EMA | MVP | LWC |
| Strona spółki: Financials | Płynność: wolumen i liczba ofert w czasie, tabele okresowe | MVP | LWC (histogram) |
| Strona spółki: Historical Data | Tabela snapshotów/agregatów + eksport CSV | MVP | - |
| Strona spółki: Analysis | Statystyki: zmienność, min/max, korelacja z Divine, trend | MVP | - |
| Strona spółki: Earnings i Earnings Hub | Oś zdarzeń (patche, start i koniec ligi, hotfixy) naniesiona na wykres (FR-10); kalendarz wydarzeń | P2 | LWC (markery) |
| Strona spółki: Holders | N/A (brak danych o posiadaczach) | N/A | - |
| Strona spółki: Predictions | N/A w MVP; opcjonalnie prosta prognoza trendu | N/A | - |
| Daily narrative (opis dnia notowania) | Dzienny opis szablonowy: zamknięcie, zmiana %, wolumen, zdarzenia | P2 | - |
| Watchlist (Follow, ruchy, porównanie) | Watchlista: obserwowane przedmioty, zestawienie ruchów, wykres porównawczy | MVP | LWC (porównanie) |
| Alerty cenowe | Alerty cenowe i wolumenowe (FR-05), powiadomienia w web | MVP | - |
| Screener (język naturalny) | Screener z filtrami: kategoria, cena, zmiana %, wolumen, zmienność; język naturalny z lokalnym LLM opcjonalnie później | MVP (filtry) | - |
| Porównanie tickerów | Porównanie do 5 pozycji (FR-07) | MVP | LWC |
| Portfolio | Wycena stasha i wartość posiadanych przedmiotów | P2 | - |
| Eksport danych do Excel/CSV | Eksport CSV (NFR-10) | MVP | - |
| Rynek krypto, opcje, fundusze i ETF | N/A | N/A | - |
| Prediction markets, Politicians | N/A | N/A | - |
| Wiadomości o spółce | Patche i ogłoszenia (ręczne lub z RSS), po stronie zdarzeń | P2 | - |

## 5. Konsekwencje dla MVP

MVP obejmuje całą macierz poza pozycjami P2 i N/A. Wymaga to:
- agregatów OHLC dziennych i tygodniowych oraz godzinowych serii w bazie (ADR-002),
- liczenia indeksów wg ADR-007 w Collectorze (tabele IndexValue i IndexWeight),
- bibliotek wykresów z ADR-006 (Lightweight Charts dla cen, Radzen dla heatmapy i pozostałych),
- modułu alertów po stronie Collectora lub API (ocena po każdym cyklu zbierania).

## 6. Otwarte pytania

- Sposób dostarczania alertów w web (SignalR, e-mail, oba).
