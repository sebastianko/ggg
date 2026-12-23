# Dashboardy modułu Rynek POE2: parytet z Perplexity Finance

Status: Draft v0.1. Uzupełnia `README.md` (v0.3).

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

Kolumna Etap: MVP = kroki 1–3 z `README.md`, P1 = pierwszy etap po MVP, P2 = później, N/A = brak odpowiednika w POE2 lub brak danych.

| Funkcja w Perplexity Finance | Odpowiednik w POE2 (lokalna baza) | Etap |
|---|---|---|
| Pasek rynków (S&P, Nasdaq, Dow, VIX) | Pasek indeksów kategorii: zmiana 24h ważona wolumenem dla Currency, Fragments, Omens, Runes, Essences itd.; analog VIX = zmienność indeksu (odchylenie st. zwrotów godzinowych) | P1 |
| Market Summary (podsumowanie rynku) | Podsumowanie generowane szablonem z danych: największe ruchy, wolumen, zmienność. Wersja z lokalnym LLM opcjonalnie później | P1 |
| Heatmapa S&P 500 wg sektorów | Heatmapa: kategoria -> przedmiot, wielkość = wolumen, kolor = zmiana % | P1 |
| Top movers / trending | Najwięksi zwyżkujący i spadający (24h, 7d) z progiem wolumenu (FR-12) | P1 |
| Strona spółki: Overview | Strona przedmiotu: blok notowania (cena, zmiana, zakres 24h/7d/liga, wolumen) i wykres | MVP |
| Wykres świecowy ze średnimi kroczcymi | Świece OHLC z agregacji snapshotów godzinowych (1D, 1W, 1M, liga) + SMA/EMA | MVP (linia), P1 (świece i średnie) |
| Strona spółki: Financials | Płynność: wolumen i liczba ofert w czasie, tabele okresowe | P1 |
| Strona spółki: Historical Data | Tabela snapshotów/agregatów + eksport CSV | MVP (tabela), P1 (CSV) |
| Strona spółki: Analysis | Statystyki: zmienność, min/max, korelacja z Divine, trend | P1 |
| Strona spółki: Earnings i Earnings Hub | Oś zdarzeń (patche, start i koniec ligi, hotfixy) naniesiona na wykres (FR-10); kalendarz wydarzeń | P2 |
| Strona spółki: Holders | N/A (brak danych o posiadaczach) | N/A |
| Strona spółki: Predictions | N/A w MVP; opcjonalnie prosta prognoza trendu | N/A |
| Daily narrative (opis dnia notowania) | Dzienny opis szablonowy: zamknięcie, zmiana %, wolumen, zdarzenia | P2 |
| Watchlist (Follow, ruchy, porównanie) | Watchlista: obserwowane przedmioty, zestawienie ruchów, wykres porównawczy | MVP (lista), P1 (zestawienie i porównanie) |
| Alerty cenowe | Alerty cenowe i wolumenowe (FR-05) | P1 |
| Screener (język naturalny) | Screener z filtrami: kategoria, cena, zmiana %, wolumen, zmienność; język naturalny z lokalnym LLM opcjonalnie później | P1 |
| Porównanie tickerów | Porównanie do 5 pozycji (FR-07) | P1 |
| Portfolio | Wycena stasha i wartość posiadanych przedmiotów | P2 |
| Eksport danych do Excel/CSV | Eksport CSV (NFR-10) | P1 |
| Rynek krypto, opcje, fundusze i ETF | N/A | N/A |
| Prediction markets, Politicians | N/A | N/A |
| Wiadomości o spółce | Patche i ogłoszenia (ręczne lub z RSS), po stronie zdarzeń | P2 |

## 5. Konsekwencje dla MVP

Zakres MVP (kroki 1–3) obejmuje z macierzy: blok notowania i wykres liniowy, tabelę historii oraz podstawową watchlistę. Pozostałe dashboardy (indeksy, heatmapa, movers, świece, screener, porównania) to P1 i wymagają decyzji o rozszerzeniu zakresu.

Do realizacji P1 potrzebne są:
- agregaty OHLC godzinowe i dzienne w bazie (rozszerzenie ADR-002),
- definicja indeksu kategorii (waga = wolumen w Divine),
- biblioteka wykresów w Blazor obsługująca świece i heatmapę (otwarte pytanie z `README.md`).

## 6. Otwarte pytania

- Czy P1 wchodzi do zakresu MVP, czy zostaje jako etap 2?
- Czy podsumowania tekstowe mają być szablonowe, czy z lokalnym LLM?
- Definicja i waga indeksu kategorii (wolumen w Divine czy równe wagi).
