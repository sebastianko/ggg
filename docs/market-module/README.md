# Moduł Rynek POE2 (odpowiednik „Finanse”)

Status: Draft v0.3 (decyzje: MVP 1–3, Blazor, SQLite, kategorie = całe Currency Exchange)

## 1. Cel
Panel danych rynkowych dla Path of Exile 2 wzorowany na module Finanse: kursy, wykresy historyczne, watchlista, alerty, ruchy rynku, porównania i kalkulatory.

## 2. Mapowanie funkcji
| Finanse | POE2 Rynek |
|---|---|
| Notowanie (cena, zmiana %) | Kurs przedmiotu/waluty w Divine/Exalted |
| Wykres historyczny | Szereg czasowy ceny + wolumen, per liga |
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
- FR-02 [MVP]: Wykres historyczny (1D, 7D, 1M, całość ligi).
- FR-03 [MVP]: Wybór ligi (Standard, sezonowa, HC); dane rozdzielone per liga. W MVP jedna liga.
- FR-04 [MVP]: Watchlista użytkownika.
- FR-05: Alerty cenowe (próg, zmiana %), powiadomienia w web i w nakładce.
- FR-06: Top movers per kategoria.
- FR-07: Porównanie do 5 pozycji na jednym wykresie.
- FR-08: Kalkulator flippingu i arbitrażu walutowego.
- FR-09: Szybka wycena przedmiotu w nakładce (hotkey).
- FR-10: Oś wydarzeń (patche) nałożona na wykres.
- FR-11 [MVP]: Filtr kategorii, wyszukiwarka i sortowanie po wolumenie w tabeli notowań.
- FR-12 [MVP]: Próg minimalnego wolumenu (konfigurowalny). Pozycje poniżej progu oznaczane jako niskopłynne, bez wyliczania zmiany % (lub z ostrzeżeniem), cena jako mediana.

## 4. Wymagania niefunkcjonalne
- NFR-01: Przestrzeganie limitów i ToS API GGG oraz źródeł zewnętrznych (rate limiting, cache, backoff).
- NFR-02: Self-hosting, konfiguracja przez zmienne środowiskowe, sekrety poza repo.
- NFR-03: Dane historyczne przechowywane min. na czas całej ligi.
- NFR-04: Odpowiedź API dla notowań < 300 ms (z cache).
- NFR-05: Logowanie i metryki (OpenTelemetry).
- NFR-06: Obsługa ok. 300–600 pozycji na ligę (szacunek); snapshoty co godzinę w MVP, możliwość zagęszczenia do 5 min.

## 5. Architektura (.NET)
- **Ggg.Collector** (Worker Service): harmonogram pobierań, normalizacja, zapis snapshotów.
- **Ggg.Api** (ASP.NET Core): REST/SignalR dla web i nakładki.
- **Ggg.Web** (Blazor): dashboard. Decyzja: Blazor.
- **Ggg.Overlay** (WPF/WinUI, Windows): po MVP.
- **Baza**: SQLite (EF Core / Microsoft.Data.Sqlite). Decyzja: SQLite.

### Model danych (szkic)
- League(Id, Name, Type, StartUtc, EndUtc)
- Item(Id, Category, Name, BaseType, IconUrl)
- PriceSnapshot(ItemId, LeagueId, TimestampUtc, PriceDivine, PriceExalted, Volume, Listings, Source)
- WatchlistEntry(UserId, ItemId, LeagueId)
- Alert(Id, UserId, ItemId, Condition, Threshold, State)
- NewsEvent(Id, Type, TimestampUtc, Title, Url)

## 6. Use case’y
- UC-01 Przegląd rynku: użytkownik wybiera ligę i kategorię i widzi notowania oraz top movers.
- UC-02 Analiza przedmiotu: wykres, wolumen, spread, wydarzenia.
- UC-03 Watchlista i alert: dodanie pozycji, ustawienie progu, powiadomienie.
- UC-04 Wycena w grze: hotkey nad przedmiotem, nakładka pokazuje medianę i zakres cen.
- UC-05 Flipping: kalkulator wskazuje różnice kursów i marżę po kosztach.

## 7. ADR-001: Źródła danych
- Status: Proponowany.
- Kontekst: potrzebne ceny i wolumeny dla wszystkich kategorii Currency Exchange; źródła mają limity i warunki użycia.
- Opcje: (A) oficjalne publiczne API Currency Exchange GGG (realm poe2; godzinowe digesty handlu per rynek/para walut z wolumenem), (B) agregator poe.ninja (endpointy per kategoria), (C) hybryda.
- Decyzja wstępna: C. Poe.ninja do notowań i historii (ok. 14 zapytań na cykl), API GGG do wolumenów i weryfikacji. Do weryfikacji: aktualne ToS i dostępność endpointów POE2.
- Konsekwencje: warstwa abstrakcji `IPriceSource`, normalizacja par walut do waluty bazowej, możliwość podmiany źródeł (brak vendor lock-in).

## 8. ADR-002: Przechowywanie szeregów czasowych
- Status: Zaakceptowany.
- Kontekst: self-hosting, prosty deployment, jeden zapisujący proces (Collector).
- Decyzja: SQLite w trybie WAL. Tabela PriceSnapshot z indeksem złożonym (LeagueId, ItemId, TimestampUtc). Agregaty godzinowe i dzienne w osobnych tabelach.
- Konsekwencje: zero administracji bazy, jeden plik do backupu; zapis tylko z Collectora, API czyta; retencja surowych snapshotów ograniczona (np. 30 dni), agregaty bezterminowo. Dostęp do bazy przez abstrakcję (EF Core/repozytoria), by w razie potrzeby przejść na PostgreSQL.

## 9. ADR-003: Technologia web
- Status: Zaakceptowany.
- Decyzja: Blazor (jedna platforma .NET, współdzielone modele DTO z API).
- Konsekwencje: biblioteka wykresów kompatybilna z Blazor do wyboru w implementacji.

## 10. ADR-004: Kategorie w MVP
- Status: Zaakceptowany.
- Kontekst: u Ange (Currency Exchange) handluje się stackowalnymi przedmiotami: waluty, runy, Soul Cores, esencje, omeny, katalizatory, Distilled Emotions, fragmenty bossów, Uncut Gems i Support Gems.
- Decyzja: w MVP wszystkie kategorie z Currency Exchange. Poza zakresem: unikaty, waystone'y, tablety, rare/magic/normal, jewele i inne przedmioty z Merchant's Tab.
- Konsekwencje: Collector i baza obsługują wszystkie kategorie; UI wymaga filtra kategorii, wyszukiwarki i ikon (FR-11); konieczny próg wolumenu (FR-12). Szacowany wzrost nakładu na kroki 1–3 MVP: 25–40% względem samych walut.

## 11. Zakres MVP
W zakresie:
1. Collector + model danych + jedna liga, wszystkie kategorie Currency Exchange.
2. API: notowania, historia (z parametrem kategorii).
3. Web (Blazor): tabela z filtrem kategorii, wykres, watchlista.

Po MVP: alerty i nakładka, kalkulatory (flip, arbitraż, stash).

## 12. Ryzyka
- Zmiany lub brak API dla POE2, limity zapytań, ToS.
- Płytki rynek i pozycje niskopłynne: skoki cen i zmiany %, ceny odstające, manipulacje (mediana, próg wolumenu, filtrowanie).
- Giełda działa na parach walut: wymagana normalizacja do waluty bazowej.
- Reset ligi: nowy zestaw danych i migracja Standard.
- SQLite: ograniczona współbieżność zapisu; ograniczone przez jeden proces zapisujący.

## 13. Otwarte pytania
- Biblioteka wykresów dla Blazor.
- Potwierdzenie źródła danych i ToS (ADR-001).
- Domyślna wartość progu minimalnego wolumenu.
