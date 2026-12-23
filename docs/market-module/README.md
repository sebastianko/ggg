# Moduł Rynek POE2 (odpowiednik „Finanse”)

Status: Draft v0.9 (decyzje: Blazor, SQLite, kategorie = całe Currency Exchange, interwał 60/min 15, P1 w MVP, wykresy: Radzen + Lightweight Charts, indeksy: ADR-007 z korektą wzoru, zmiennością i świecami OHLC indeksu)

Dashboardy i parytet z Perplexity Finance: zobacz `dashboards.md`.

## 1. Cel
Panel danych rynkowych dla Path of Exile 2 wzorowany na module Finanse: kursy, wykresy historyczne, watchlista, alerty, ruchy rynku, porównania i kalkulatory. Dashboardy działają wyłącznie na lokalnej bazie.

## 2. Mapowanie funkcji
| Finanse | POE2 Rynek |
|---|---|
| Notowanie (cena, zmiana %) | Kurs przedmiotu/waluty w Divine/Exalted |
| Wykres historyczny | Szereg czasowy ceny + wolumen, per liga; świece OHLC |
| Indeksy | Indeksy kategorii (Currency, Fragments, Omens, Runes, Essences, Soul Cores, Uncut Gems itd.) wg ADR-007 |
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
- FR-13 [MVP]: Pasek indeksów kategorii liczonych wg ADR-007 (wartość, zmiana 24h, zmienność indeksu) oraz indeks całego rynku.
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
- **Ggg.Collector** (Worker Service): harmonogram pobierań (domyślnie 60 min, minimum 15 min), normalizacja, zapis snapshotów, agregatów OHLC, wartości indeksów i świec indeksów.
- **Ggg.Api** (ASP.NET Core): REST/SignalR dla web i nakładki.
- **Ggg.Web** (Blazor, tryb Interactive Server dla stron z wykresami): dashboardy. Decyzja: Blazor.
- **Ggg.Overlay** (WPF/WinUI, Windows): po MVP.
- **Baza**: SQLite (EF Core / Microsoft.Data.Sqlite). Decyzja: SQLite.

### Model danych (szkic)
- League(Id, Name, Type, StartUtc, EndUtc)
- Item(Id, Category, Name, BaseType, IconUrl)
- PriceSnapshot(ItemId, LeagueId, TimestampUtc, PriceDivine, PriceExalted, Volume, Listings, Source)
- OhlcAggregate(ItemId, LeagueId, Interval, PeriodStartUtc, Open, High, Low, Close, VolumeAvg, VolumeClose, PointCount)
- IndexValue(LeagueId, IndexKey, TimestampUtc, Value, ConstituentCount)
- IndexWeight(LeagueId, IndexKey, EffectiveDateUtc, ItemId, Weight)
- IndexCandle, tabela IndexOhlc(LeagueId, IndexKey, Interval, PeriodStartUtc, Open, High, Low, Close, PointCount)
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
- Decyzja: SQLite w trybie WAL. Tabela PriceSnapshot z indeksem złożonym (LeagueId, ItemId, TimestampUtc). Agregaty OHLC dzienne i tygodniowe w osobnej tabeli (OhlcAggregate), liczone przez Collector po zapisie snapshotów; świece indeksów w tabeli IndexOhlc. Świece godzinowe pominięte, bo przy danych godzinowych mają jeden punkt.
- Konsekwencje: zero administracji bazy, jeden plik do backupu; zapis tylko z Collectora, API czyta; retencja surowych snapshotów ograniczona (np. 30 dni), agregaty bezterminowo. Dostęp do bazy przez abstrakcję (EF Core/repozytoria), by w razie potrzeby przejść na PostgreSQL. Schemat tworzony przez EnsureCreated i idempotentne DDL (SchemaUpgrades); docelowo migracje EF.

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
- Konsekwencje: plik JS Lightweight Charts hostowany lokalnie w `wwwroot/lib/lightweight-charts/` (bez CDN); atrybucja TradingView w stopce i plik NOTICE; heatmapa i treemapa w Radzenie; strony z wykresami w trybie Interactive Server; większa złożoność utrzymania.
- Do zweryfikowania: zgodność Radzen.Blazor 13.4.1 z docelową wersją .NET oraz heatmapa/treemapa na prototypie. Fallback: własny widok SVG/CSS.

## 13. ADR-007: Metodyka indeksów kategorii
- Status: Zaakceptowany (v0.7: korekta wzoru; v0.8: doprecyzowanie zmiany i zmienności; v0.9: świece OHLC indeksu wdrożone).
- Kontekst: pasek indeksów (FR-13) wymaga zdefiniowanych wag. Nie mamy podaży przedmiotów, więc nie da się liczyć kapitalizacji. Dane są godzinowe, ceny w Divine.
- Decyzja:
  - indeks łańcuchowy, liczony przy każdym cyklu zbierania (domyślnie co godzinę) na względnych zmianach cen: I(t) = I(t-1) * suma(w_i * P_i(t) / P_i(t-1)) / suma(w_i), gdzie suma obejmuje pozycje z ceną w momentach t i t-1 (wagi renormalizowane); wartość bazowa 100 przy pierwszym obliczeniu per liga i indeks;
  - korekta względem v0.6: wcześniejszy zapis I(t) = I(t-1) * suma(w_i * P_i(t)) / suma(w_i * P_i(t-1)) ważyłby ceny, a nie udziały wartości. Przy wagach będących udziałami obrotu faworyzowałby drogie pozycje; poprawny jest wzór na względnych zmianach cen;
  - waga w_i = średni obrót pozycji z ostatnich 7 dni w Divine, przeliczana raz na dobę (00:00 UTC) i stała w ciągu doby;
  - limit wagi 25% na pozycję; nadwyżka rozdzielana proporcjonalnie na pozostałe (iteracyjnie); gdy pozycji jest mniej niż 4, limit rośnie do 1/n;
  - kwalifikacja: średni obrót co najmniej na poziomie progu z FR-12 oraz min. 24 punkty historii;
  - wyłączenie waluty bazowej (Divine) ze wszystkich indeksów, bo jej cena w Divine zawsze wynosi 1; indeks pokazuje siłę nabywczą Divine względem reszty rynku;
  - luki: brak snapshotu = przeniesienie ostatniej ceny (do 24 h), potem pozycja wypada z danej godziny, a wagi są renormalizowane;
  - indeksy: po jednym na kategorię (klucz `cat:{Kategoria}`) oraz indeks całego rynku (klucz `market`), te same zasady;
  - zmiana indeksu (od v0.8): różnica procentowa między ostatnim a najstarszym punktem okna 25 h, liczona przez API z zapisanej serii; przy rozpiętości krótszej niż 1 h brak wartości. W pierwszej dobie historii jest to zmiana z dostępnego okna, a nie pełna zmiana 24h;
  - zmienność indeksu (od v0.8): próbkowe odchylenie standardowe logarytmicznych zwrotów między kolejnymi punktami z okna 25 h (do 24 zwrotów godzinowych), wyrażone w procentach i liczone przez API z zapisanej serii; brak wartości przy mniej niż 2 zwrotach;
  - świece OHLC indeksu (od v0.9): liczone przez Collector z zapisanej serii indeksu (nie z ważenia świec pozycji) tym samym `CandleBuilder` co świece przedmiotów; tylko dzienne (UTC) i tygodniowe (od poniedziałku), tabela IndexOhlc; przy pierwszym uruchomieniu backfill z istniejącej serii, później przeliczanie ostatnich 2 dni (`Index:OhlcLookbackDays`). Indeks nie ma wolumenu, więc API zwraca Volume = 0. Widok 1D jest liniowy, bo przy danych godzinowych świeca godzinowa ma jeden punkt;
  - kontrola dryfu łańcucha: raz na dobę porównanie z indeksem bezpośrednim (wagi z jednego dnia), ostrzeżenie w logu przy odchyleniu powyżej 1%;
  - parametry w konfiguracji `Index:*` (WindowDays, MaxWeight, MinAvgVolume, MinPoints, MaxStaleHours, ExcludeKeys, OhlcLookbackDays).
- Stan wdrożenia: wdrożone są wagi, limit, kwalifikacja, łańcuch, przenoszenie cen, zapis do tabel IndexWeights i IndexValues oraz świece dzienne i tygodniowe w IndexOhlc (Collector), endpointy `/api/indices`, `/api/indices/history` i `/api/indices/ohlc` (API) oraz pasek indeksów i strona `/index?key=` z przyciskami Linia, Świece 1D i Świece 1W (Web). Niewdrożone: kontrola dryfu, backfill historii serii indeksu. Kod nie był jeszcze kompilowany ani testowany na rzeczywistych danych.
- Konsekwencje: nowe tabele IndexValues, IndexWeights i IndexOhlc; Collector liczy indeksy i ich świece po zapisie snapshotów; wyniki są odtwarzalne z snapshotów (NFR-08). Rozważone i odrzucone: równe wagi (szum z pozycji niskopłynnych) oraz formuły Fisher/Törnqvist (nadmiar złożoności dla danych godzinowych).

## 14. Zakres MVP
W zakresie:
1. Collector + model danych + jedna liga, wszystkie kategorie Currency Exchange, agregaty OHLC, indeksy kategorii.
2. API: notowania, historia, OHLC, indeksy, movers, screener, watchlista, alerty, eksport CSV.
3. Web (Blazor): tabela z filtrem kategorii, wykresy liniowe i świecowe, heatmapa, pasek indeksów, strona przedmiotu, watchlista z porównaniem, screener, alerty w web.

Po MVP (P2): nakładka Windows, kalkulatory (flip, arbitraż, stash), oś zdarzeń i kalendarz, opisy dzienne, portfolio, wiadomości.

## 15. Ryzyka
- Zmiany lub brak API dla POE2, limity zapytań, ToS.
- Płytki rynek i pozycje niskopłynne: skoki cen i zmiany %, ceny odstające, manipulacje (mediana, próg wolumenu, filtrowanie).
- Giełda działa na parach walut: wymagana normalizacja do waluty bazowej.
- Reset ligi: nowy zestaw danych i migracja Standard.
- SQLite: ograniczona współbieżność zapisu; ograniczone przez jeden proces zapisujący.
- Dane godzinowe: świece i zmienność są zgrubne; luki przy odpowiedziach 304.
- Wzrost zakresu MVP: ryzyko opóźnień.
- Dwie biblioteki wykresów i JS interop: większa złożoność, wymagana atrybucja TradingView.
- Dryf indeksu łańcuchowego przy dużych wahaniach cen oraz zmiany składu po rebalansowaniu dziennym; kontrola dryfu nie jest jeszcze wdrożona.
- Id waluty bazowej w poe.ninja (domyślnie `divine`) i semantyka wolumenu źródła nie są zweryfikowane na prawdziwych danych.
- Brak backfillu indeksów: zmiana i zmienność są puste lub zgrubne w pierwszej dobie po starcie.

## 16. Otwarte pytania
- Domyślna wartość progu minimalnego wolumenu (kod: 10 Divine) i jej wpływ na kwalifikację do indeksów.
- Sposób dostarczania alertów w web (SignalR, e-mail, oba).
- Potwierdzenie identyfikatora Divine Orb i okna czasowego wolumenu w danych poe.ninja.
