
# Testplan – Auktions-API (engelsk auktion)

**Version:** 1.0
**Ansvarig för dokumentet:** Sarwar
**Grupp:** Sarwar, Isac, Hamzeh
**Relaterade dokument:** [regler.md](regler.md), [avvikelser.md](avvikelser.md), testmanus.md

Status: ✅ Finns och körs · 🔜 Planerad

---

## 1. Syfte

Testplanen beskriver hur vi säkerställer att auktions-API:et följer reglerna i
`regler.md`. Den anger vad som testas, på vilka nivåer, med vilka verktyg, i vilken
miljö och när testningen räknas som klar.

## 2. Testobjekt

- **System:** REST-API byggt i C#/.NET 10 (Minimal API) med MySQL-databas.
- **Funktioner som testas:**
  - registrering, inloggning och utloggning (sessioner);
  - skapa och visa auktioner;
  - lägga bud och visa budhistorik;
  - avslut och vinnare;
  - nya funktioner enligt `regler.md`: startpris, beskrivning, kategori, status,
    sortering och filtrering, mina auktioner, mina bud, admin. ✅
- **Utanför omfattningen:** betalning, frakt, reservationspris, lösenordsåterställning,
  prestanda- och lasttester.

## 3. Teststrategi

- **Regelstyrd testning:** varje regel i `regler.md` har ett ID (R-xx). Testerna
  hänvisar till regel-ID så att det går att spåra från regel till test och tillbaka.
- **TDD för affärsregler:** ett test skrivs först och ska bli rött. Sedan skrivs koden
  tills testet blir grönt, och därefter refaktoreras den. Röda och gröna steg syns som
  separata commits.
- **Gränsvärden:** belopp och tider testas vid, strax under och strax över gränsen,
  till exempel bud 0 / 0,01, lika bud / högre bud, och bud exakt på sluttiden.
- **Manuell testning först, sedan automatisering:** fel som hittas manuellt i Postman
  dokumenteras som avvikelser och följs av ett automatiskt test (regressionstest).
- **Testpyramid:** flest snabba enhetstester, färre integrations- och API-tester,
  och ett fåtal end-to-end-tester via Postman och smoke test.

## 4. Testnivåer

| Nivå | Vad testas | Verktyg | Plats | Status |
|---|---|---|---|---|
| Enhetstester | Affärsregler isolerat (`BidRules`, `AuctionRules`, `AuctionQueryRules`) | xUnit | `auctionApi.UnitTests/` | ✅ 49 st |
| Testdubblar / mockning | Endpoints och logik utan riktig databas | xUnit, NSubstitute | `auctionApi.UnitTests/` | ✅ 6 st |
| API-tester | HTTP-svar och statuskoder (400, 401, 403) utan databas | xUnit, WebApplicationFactory | `auctionApi.ApiTests/` | ✅ 1 st (API-tester för inloggning och bud mot databas finns bland integrationstesterna) |
| Integrationstester | API + riktig MySQL-testdatabas | xUnit, WebApplicationFactory, MySQL | `auctionApi.IntegrationTests/` | ✅ 26 st |
| Systemtester (end-to-end) | Hela flöden via HTTP mot körande API | Postman, Newman | `.github/tests/SimpleAuctions.postman_collection.json` | ✅ |
| Manuella tester | Utforskande testning och testfall i testmanus | Postman | `testmanus.md` | ✅ |
| Smoke test | Att driftsatt API svarar efter deploy | curl / Newman i CI | `.github/workflows/tests.yml` | ✅ |
| Statisk analys | Kodfel och säkerhetsbrister | CodeQL | GitHub Actions | ✅ |
| Beroendekontroll | Kända sårbarheter i NuGet-paket | `dotnet list package --vulnerable` | GitHub Actions | ✅ |
| Säkerhetstest | Försök att gissa lösenord via upprepade inloggningar | curl / Postman | `avvikelser.md` (AV-09), `LoginRateLimitTests`, Postman-mappen "10. Säkerhet" | ✅ brist hittad och åtgärdad |

## 5. Testmiljöer

| Miljö | Databas | Konfiguration | Används för |
|---|---|---|---|
| Lokal | MySQL i Docker (`simple_auctions`) | user-secrets | Utveckling, manuella tester |
| Lokal test | MySQL i Docker (`simple_auctions_test`) | user-secrets / testinställning | Integrationstester |
| CI (GitHub Actions) | MySQL-servicecontainer | GitHub Secrets | Alla automatiska tester |
| Moln (produktion) | Moln-MySQL | Miljövariabler i molntjänsten | Smoke test efter deploy ✅ (Render) |

Lösenord och anslutningssträngar finns aldrig i koden. De ligger i user-secrets
lokalt och i GitHub Secrets i CI.

## 6. Testdata

- **Enhetstester:** data skapas direkt i testet (Arrange). Ingen databas.
- **API-tester:** en falsk anslutningssträng används, eftersom testerna inte når databasen.
- **Integrationstester:** testdatabasen töms och fylls med känd data före varje test,
  så att testerna är oberoende av varandra och kan köras i valfri ordning. 
- **Postman:** skapar egna användare och auktioner med unika e-postadresser per körning.
- **Testdata för gränsfall:** 0, 0,01, negativa belopp, tre decimaler, lika bud,
  tid exakt på sluttiden, auktion utan bud, auktion med ett bud.

## 7. Spårbarhet

| Regel | Testas av |
|---|---|
| R-20 Bud > 0 | `PositiveBidTests` |
| R-22 Strikt högre bud | `BidAmountTests` |
| R-25 Säljaren får inte buda | `SellerBidTests` |
| R-26 Bud före sluttid | `AuctionEndTimeTests` |
| R-41, R-43 Vinnare och inga bud | `AuctionEndTimeTests` |
| Tom body ger 400 (AV-06) | `BidEndpointTests` |
| R-14, R-16 Startpris och starttid | `NewFeatureRulesTests` (ValidateNew_…) |
| R-23 Första bud ≥ startpris | `NewFeatureRulesTests` (Validate_FirstBid_ComparedToStartPrice) |
| R-27 Bud före start eller på avbruten auktion | `NewFeatureRulesTests` (ValidateAuctionOpen_…) |
| R-46, R-61 Avbruten och avslutad auktion | `NewFeatureRulesTests` (GetWinnerId_CancelledAuction…, ValidateCancel_AlreadyEnded…) |
| R-50 Status | `NewFeatureRulesTests` (GetStatus_…) |
| R-52, R-53 Filtrering, sökning och sortering | `NewFeatureRulesTests` (Apply_…, Validate_UnknownQueryValues…) |
| R-04 och statuskoder 401/404/400/201 för bud | `BidEndpointsMockTests` (mockning) |
| R-06, R-07, R-56, R-57, R-60 Admin, mina auktioner och mina bud | Postman-samlingen |
| R-01 till R-05 Inloggning och behörighet | Postman-samlingen |
| R-01, R-08 Lösenordslängd och begränsning av inloggningsförsök (AV-09) | `LoginRateLimitTests`, Postman-mappen "10. Säkerhet (AV-09)" |

Tabellen uppdateras när nya funktioner och tester läggs till.

## 8. CI-pipeline

Workflows: `.github/workflows/tests.yml` och `.github/workflows/codeql.yml`.
Körs vid pull request mot `main`, vid push till `main` och manuellt.

```
dependency-check → unit-tests → api-tests → postman-tests ┐
                             └→ integration-tests ────────┴→ deploy (Render) → smoke test
```

- Varje jobb körs bara om det föregående har lyckats (`needs`).
- Testresultat sparas som artefakter (`.trx` och JUnit-XML), även när tester fallerar
  (`if: always()`).
- En pull request får inte mergas om pipelinen är röd.
- Deploy till Render körs bara vid push till `main` och bara om alla testjobb är gröna.
  Efter deploy körs ett smoke test mot `/health` och `/api/categories`. Verifierat grönt 2026-12-17.
- CodeQL analyserar C#-koden vid varje pull request, push och en gång i veckan.

## 9. Ingångs- och utgångskriterier

**Ingångskriterier (när testning kan börja):**
- Regeln finns beskriven i `regler.md` med ett ID.
- Koden bygger utan fel.
- Testmiljön (databas och konfiguration) finns tillgänglig.

**Utgångskriterier (när testningen är klar):**
- Alla automatiska tester är gröna i CI.
- Alla ✅-regler i `regler.md` har minst ett test.
- Alla avvikelser i `avvikelser.md` har status *Åtgärdad* och är omtestade, eller
  har en motiverad kvarvarande risk.
- Smoke test mot driftsatt API är grönt.

## 10. Avvikelsehantering

1. En avvikelse upptäcks (manuellt test, automatiskt test eller CI).
2. Den dokumenteras i `avvikelser.md` med ID (AV-xx), förväntat och faktiskt resultat
   och regel-ID.
3. Ett test skrivs som återskapar felet (rött).
4. Koden rättas (grönt).
5. Omtest görs i Postman och vid behov med en avsiktlig feländring.
6. Status sätts till *Åtgärdad*.

## 11. Risker

| Risk | Påverkan | Åtgärd |
|---|---|---|
| Samtidiga bud kan läsa samma högsta bud | Två bud med samma belopp kan sparas | Transaktion med `SELECT … FOR UPDATE` 🔜 |
| SQL-fel upptäcks inte av enhetstester | Fel i databasfrågor når produktion | Integrationstester mot testdatabas ✅ |
| Tester som är beroende av lokal konfiguration | Gröna lokalt, röda i CI | Testerna sätter egen konfiguration (åtgärdat för API-testerna) |
| Gamla ogiltiga bud finns kvar i databasen | Felaktig data vid manuella tester | Återställ testdatabasen före testning |
| Sessioner lagras i minnet | Utloggning vid omstart | Accepterad risk (avgränsning i `regler.md`) |
| Ingen begränsning av inloggningsförsök (AV-09) | Lösenord kunde gissas: 100 felaktiga försök på 11 sekunder stoppades inte, och lösenord på 1 tecken godkändes | Åtgärdat: högst 5 försök per minut och IP (429), lösenord minst 8 tecken ✅ |

## 12. Roller

| Person | Ansvar |
|---|---|
| Sarwar | `regler.md`, testplan, testmanus, dokumentation, AV-01, AV-02, AV-06, integrationstester för bud (`BidApiTests`) |
| Isac | Nya funktioner med TDD, AV-07, AV-08, AV-09, CodeQL, beroendekontroll, deploy till Render |
| Hamzeh | Integrationstester (`TestDatabase`, `BidRepositoryTests`, `AuthApiTests`), mockning, AV-03, AV-04, AV-05 |