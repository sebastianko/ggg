# Moduł Rynek POE2 (odpowiednik „Finanse”)

Status: Draft v0.2 (decyzje: MVP 1–3, Blazor, SQLite)

## 1. Cel
Panel danych rynkowych dla Path of Exile 2 wzorowany na module Finanse: kursy, wykresy historyczne, watchlista, alerty, ruchy rynku, porównania i kalkulatory.

## 2. Mapowanie funkcji
| Finanse | POE2 Rynek |
|---|---|
| Notowanie (cena, zmiana %) | Kurs przedmiotu/waluty w Divine/Exalted |
| Wykres historyczny | Szereg czasowy ceny + wolumen, per liga |
| Indeksy | Indeksy kategorii (Currency, Fragments, Omens, Runes, Uniques, Gems) |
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

## 4. Wymagania niefunkcjonalne
- NFR-01: Przestrzeganie limitów i ToS API GGG oraz źródeł zewnętrznych (rate limiting, cache, backoff).
- NFR-02: Self-hosting, konfiguracja przez zmienne środowiskowe, sekrety poza repo.
- NFR-03: Dane historyczne przechowywane min. na czas całej ligi.
- NFR-04: Odpowiedź API dla notowań < 300 ms (z cache).
- NFR-05: Logowanie i metryki (OpenTelemetry).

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
- Kontekst: potrzebne ceny i wolumeny; źródła mają limity i warunki użycia.
- Opcje: (A) oficjalne API trade GGG, (B) agregator (np. poe.ninja) jeśli ToS i API na to pozwalają, (C) hybryda.
- Decyzja wstępna: C. Agregat do notowań i historii, API GGG do wyceny punktowej. Do weryfikacji: aktualne ToS i dostępność endpointów POE2.
- Konsekwencje: warstwa abstrakcji `IPriceSource`, możliwość podmiany źródeł (brak vendor lock-in).

## 8. ADR-002: Przechowywanie szeregów czasowych
- Status: Zaakceptowany.
- Kontekst: self-hosting, prosty deployment, jeden zapisujący proces (Collector).
- Decyzja: SQLite w trybie WAL. Tabela PriceSnapshot z indeksem złożonym (LeagueId, ItemId, TimestampUtc). Agregaty godzinowe i dzienne w osobnych tabelach.
- Konsekwencje: zero administracji bazy, jeden plik do backupu; zapis tylko z Collectora, API czyta; retencja surowych snapshotów ograniczona (np. 30 dni), agregaty bezterminowo. Dostęp do bazy przez abstrakcję (EF Core/repozytoria), by w razie potrzeby przejść na PostgreSQL.

## 9. ADR-003: Technologia web
- Status: Zaakceptowany.
- Decyzja: Blazor (jedna platforma .NET, współdzielone modele DTO z API).
- Konsekwencje: biblioteka wykresów kompatybilna z Blazor do wyboru w implementacji.

## 10. Zakres MVP
W zakresie:
1. Collector + model danych + jedna liga.
2. API: notowania, historia.
3. Web (Blazor): tabela, wykres, watchlista.

Po MVP: alerty i nakładka, kalkulatory (flip, arbitraż, stash).

## 11. Ryzyka
- Zmiany lub brak API dla POE2, limity zapytań, ToS.
- Płytki rynek: ceny odstające, manipulacje (stosować medianę i filtrowanie).
- Reset ligi: nowy zestaw danych i migracja Standard.
- SQLite: ograniczona współbieżność zapisu; ograniczone przez jeden proces zapisujący.

## 12. Otwarte pytania
- Które kategorie przedmiotów w MVP?
- Biblioteka wykresów dla Blazor.
- Potwierdzenie źródła danych (ADR-001).
