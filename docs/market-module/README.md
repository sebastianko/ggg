# Moduł Rynek POE2 (odpowiednik „Finanse”)

Status: Draft v0.5 (decyzje: Blazor, SQLite, kategorie = całe Currency Exchange, interwał 60/min 15, P1 w MVP, wykresy: Radzen + Lightweight Charts)

Dashboardy i parytet z Perplexity Finance: zobacz `dashboards.md`.

## 1. Cel
Panel danych rynkowych dla Path of Exile 2 wzorowany na module Finanse: kursy, wykresy historyczne, watchlista, alerty, ruchy rynku, porównania i kalkulatory. Dashboardy działają wyłącznie na lokalnej bazie.

## 2. Mapowanie funkcji
| Finanse | POE2 Rynek |
|---|---|
| Notowanie (cena, zmiana %) | Kurs przedmiotu/waluty w Divine/Exalted |
| Wykres historyczny | Szereg czasowy ceny + wolumen, per liga; świece OHLC |
| Indeksy | Indeksy kategorii (Currency, Fragments, Omens, Runes, Essences, Soul Cores, Uncut Gems itd.) |
| Zwyżkujący/spadający | Top movers 24h/7d |
| Watchlista | Obserwowane przedmioty + alerty |
| Porównanie | Porównanie przedmiotów/kursów |
| Fundamenty | Podaż, liczba ofert, płynność, spread |
| Wiadomości | Patche, hotfixy, zmiany ligowe |
| Kalkulatory | Flipping, arbitraż walutowy, wycena stasha |

## 3. Wymagania funkcjonalne
Zakres MVP oznaczono [MVP]; pozostałe po MVP.
- FR-01 [MVP]: Lista notowań z ceną, zmianą 24h/7d, wolumenem.
- FR-02 [MVP]: Wykres historyczny (1D, 7D, 1M, całość ligi): liniowy i świecowy (OHLC) ze średnimi SMA/EMA.
- FR-03 [MVP]: Wybór ligi (Standard, sezonowa, HC); dane rozdzielone per liga. W MVP jedna liga.
- FR-04 [MVP]: Watchlista użytkownika z zestawieniem ruchów i wykresem porównawczym.
- FR-05 [MVP]: Alerty cenowe i wolumenowe (próg, zmiana %), powiadomienia w web. Powiadomienia w nakładce po MVP.
- FR-06 [MVP]: Top movers per kategoria.
- FR-07 [MVP]: Porównanie do 5 pozycji na jednym wykresie.
- FR-08: Kalkulator flippingu i arbitrażu walutowego.
- FR-09: Szybka wycena przedmiotu w nakładce (hotkey).
- FR-10: Oś wydarzeń (patche) nałożona na wykres (P2).
- FR-11 [MVP]: Filtr kategorii, wyszukiwarka i sortowanie po wolumenie w tabeli notowań.
- FR-12 [MVP]: Próg minimalnego wolumenu (konfigurowalny). Pozycje poniżej progu oznaczane jako niskopłynne, bez wyliczania zmiany % (lub z ostrzeżeniem), cena jako mediana.
- FR-13 [MVP]: Pasek indeksów kategorii (zmiana 24h ważona wolumenem, zmienność indeksu).
- FR-14 [MVP]: Heatmapa kategorii i przedmiotów (wielkość = wolumen, kolor = zmiana %).
- FR-15 [MVP]: Podsumowanie rynku generowane szablonem z danych.
- FR-16 [MVP]: Strona przedmiotu: Overview, płynność, dane historyczne, analiza (zmienność, min/max, korelacja z Divine, trend).
- FR-17 [MVP]: Screener z filtrami (kategoria, cena, zmiana %, wolumen, zmienność).
- FR-18 [MVP]: Eksport CSV danych historycznych.

## 4. Wymagania niefunkcjonalne
- NFR-01: Przestrzeganie limitów i ToS API GGG oraz źródeł zewnętrznych (rate limiting, cache, backoff).
- NFR-02: Self-hosting, konfiguracja przez zmienne środowiskowe, sekrety poza repo.
- NFR-03: Dane historyczne przechowywane min. na czas całej ligi.
- NFR-04: Odpowiedź API dla notowań < 300 ms (z cache).
- NFR-05: Logowanie i metryki (OpenTelemetry).
- NFR-06: Obsługa ok. 300–600 pozycji na ligę (szacunek); snapshoty co godzinę, możliwość zagęszczenia do minimum 15 min.
- NFR-07..10: patrz `dashboards.md` (tylko lokalna baza, odtwarzalność, znacznik aktualności, eksport CSV).

## 5. Architektura (.NET)
- **Ggg.Collector** (Worker Service): harmonogram pobierań (domyślnie 60 min, minimum 15 min), normalizacja, zapis snapshotów i agregatów OHLC.
- **Ggg.Api** (ASP.NET Core): REST/SignalR dla web i nakładki.
- **Ggg.Web** (Blazor, tryb Interactive Server dla stron z wykresami): dashboardy. Decyzja: Blazor.
- **Ggg.Overlay** (WPF/WinUI, Windows): po MVP.
- **Baza**: SQLite (EF Core / Microsoft.Data.Sqlite). Decyzja: SQLite.

### Model danych (szkic)
- League(Id, Name, Type, StartUtc, EndUtc)
- Item(Id, Category, Name, BaseType, IconUrl)
- PriceSnapshot(ItemId, LeagueId, TimestampUtc, PriceDivine, PriceExalted, Volume, Listings, Source)
- OhlcAggregate(ItemId, LeagueId, Interval, PeriodStartUtc, Open, High, Low, Close, Volume)
- WatchlistEntry(UserId, ItemId, LeagueId)
- Alert(Id, UserId, ItemId, Condition, Threshold, State)
- NewsEvent(Id, Type, TimestampUtc, Title, Url)

## 6. Use case’y
- UC-01 Przegląd rynku: użytkownik wybiera ligę i kategorię i widzi indeksy, heatmapę, notowania oraz top movers.
- UC-02 Analiza przedmiotu: wykres liniowy i świecowy, wolumen, płynność, analiza.
- UC-03 Watchlista i alert: dodanie pozycji, ustawienie progu, powiadomienie w web.
- UC-04 Wycena w grze: hotkey nad przedmiotem, nakładka pokazuje medianę i zakres cen (po MVP).
- UC-05 Flipping: kalkulator wskazuje różnice kursów i marżę po kosztach (po MVP).
- UC-06 Screener: filtrowanie przedmiotów po cenie, zmianie, wolumenie i zmienności.

## 7. ADR-001: Źródła danych
- Status: Proponowany.
- Kontekst: potrzebne ceny i wolumeny dla wszystkich kategorii Currency Exchange; źródła mają limity i warunki użycia.
- Opcje: (A) oficjalne publiczne API Currency Exchange GGG (realm poe2; godzinowe digesty handlu per rynek/para walut z wolumenem), (B) agregator poe.ninja (endpointy per kategoria), (C) hybryda.
- Decyzja wstępna: C. Poe.ninja do notowań i historii (ok. 15 zapytań na cykl, User-Agent z kontaktem, ETag), API GGG do wolumenów i weryfikacji. Zaimplementowane źródło poe.ninja; poe.ninja nie gwarantuje stabilności API i zabrania bezpośredniej replikacji swojej strony.
- Konsekwencje: warstwa abstrakcji `IPriceSource`, normalizacja par walut do waluty bazowej, możliwość podmiany źródeł (brak vendor lock-in).

## 8. ADR-002: Przechowywanie szeregów czasowych
- Status: Zaakceptowany.
- Kontekst: self-hosting, prosty deployment, jeden zapisujący proces (Collector).
- Decyzja: SQLite w trybie WAL. Tabela PriceSnapshot z indeksem złożonym (LeagueId, ItemId, TimestampUtc). Agregaty OHLC godzinowe i dzienne w osobnej tabeli (OhlcAggregate), liczone przez Collector po zapisie snapshotów.
- Konsekwencje: zero administracji bazy, jeden plik do backupu; zapis tylko z Collectora, API czyta; retencja surowych snapshotów ograniczona (np. 30 dni), agregaty bezterminowo. Dostęp do bazy przez abstrakcję (EF Core/repozytoria), by w razie potrzeby przejść na PostgreSQL.

## 9. ADR-003: Technologia web
- Status: Zaakceptowany.
- Decyzja: Blazor (jedna platforma .NET, współdzielone modele DTO z API).
- Konsekwencje: biblioteki wykresów wybrane w ADR-006.

## 10. ADR-004: Kategorie w MVP
- Status: Zaakceptowany.
- Kontekst: u Ange (Currency Exchange) handluje się stackowalnymi przedmiotami: waluty, runy, Soul Cores, esencje, omeny, katalizatory, Distilled Emotions, fragmenty bossów, Uncut Gems i Support Gems.
- Decyzja: w MVP wszystkie kategorie z Currency Exchange. Poza zakresem: unikaty, waystone'y, tablety, rare/magic/normal, jewele i inne przedmioty z Merchant's Tab.
- Konsekwencje: Collector i baza obsługują wszystkie kategorie; UI wymaga filtra kategorii, wyszukiwarki i ikon (FR-11); konieczny próg wolumenu (FR-12).

## 11. ADR-005: Zakres MVP
- Status: Zaakceptowany.
- Decyzja: do MVP wchodzą kroki 1–3 oraz wszystkie dashboardy oznaczone P1 w `dashboards.md`.
- Konsekwencje: zakres MVP rośnie istotnie względem v0.3; dodatkowe elementy: agregaty OHLC, indeksy kategorii, heatmapa, movers, screener, porównania, alerty w web, eksport CSV.

## 12. ADR-006: Biblioteki wykresów
- Status: Zaakceptowany.
- Kontekst: potrzebne wykresy liniowe i świecowe ze średnimi, porównania oraz heatmapa i treemapa. Perplexity Finance korzysta z wykresów TradingView.
- Decyzja (opcja B): Radzen.Blazor (MIT, natywny Blazor) dla heatmapy, treemapy i pozostałych wykresów; TradingView Lightweight Charts (Apache-2.0) przez cienką warstwę JS interop dla wykresu ceny przedmiotu (linia, świece, SMA/EMA, wolumen, porównanie).
- Konsekwencje:
  - plik JS Lightweight Charts hostowany lokalnie w `wwwroot/lib/lightweight-charts/` (bez CDN, zgodnie z NFR-07 i self-hostingiem);
  - licencja wymaga wskazania TradingView jako twórcy biblioteki: notka atrybucji w stopce aplikacji i plik NOTICE;
  - Lightweight Charts nie obsługuje heatmapy ani treemapy; te widoki robi Radzen;
  - strony z wykresami działają w trybie Interactive Server;
  - dwie biblioteki to większa złożoność utrzymania.
- Do zweryfikowania: wersja i zgodność Radzen.Blazor 13.4.1 z docelową wersją .NET oraz działanie heatmapy/treemapy na prototypie. Fallback: własny widok SVG/CSS.

## 13. Zakres MVP
W zakresie:
1. Collector + model danych + jedna liga, wszystkie kategorie Currency Exchange, agregaty OHLC.
2. API: notowania, historia, OHLC, indeksy, movers, screener, watchlista, alerty, eksport CSV.
3. Web (Blazor): tabela z filtrem kategorii, wykresy liniowe i świecowe, heatmapa, pasek indeksów, strona przedmiotu, watchlista z porównaniem, screener, alerty w web.

Po MVP (P2): nakładka Windows, kalkulatory (flip, arbitraż, stash), oś zdarzeń i kalendarz, opisy dzienne, portfolio, wiadomości.

## 14. Ryzyka
- Zmiany lub brak API dla POE2, limity zapytań, ToS.
- Płytki rynek i pozycje niskopłynne: skoki cen i zmiany %, ceny odstające, manipulacje (mediana, próg wolumenu, filtrowanie).
- Giełda działa na parach walut: wymagana normalizacja do waluty bazowej.
- Reset ligi: nowy zestaw danych i migracja Standard.
- SQLite: ograniczona współbieżność zapisu; ograniczone przez jeden proces zapisujący.
- Dane godzinowe: świece i zmienność są zgrubne; luki przy odpowiedziach 304.
- Wzrost zakresu MVP: ryzyko opóźnień.
- Dwie biblioteki wykresów i JS interop: większa złożoność, wymagana atrybucja TradingView.

## 15. Otwarte pytania
- Waga indeksu kategorii: wolumen w Divine (propozycja) czy równe wagi.
- Domyślna wartość progu minimalnego wolumenu (kod: 10 Divine).
- Sposób dostarczania alertów w web (SignalR, e-mail, oba).
