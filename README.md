# Simple Auctions

Ett auktions-API (engelsk auktion) som vi byggt i kursen **Test, integration, leverans**. C#/.NET 10 Minimal API med MySQL och MySqlConnector.

**Grupp:** Sarwar, Isac, Hamzeh

**Driftsatt API:** LÄGG IN RENDER-ADRESSEN HÄR

## Starta tjänsten lokalt

Du behöver .NET 10 SDK och MySQL 8.4 (eller Docker).

1. Klona repot och gå till projektmappen.
2. Skapa databasen genom att köra `Database/auctions-new.sql` i din SQL-klient.
3. Lägg in anslutningen som user secret (inget lösenord i repot):

```bash
cd auctionApi
dotnet user-secrets set "ConnectionStrings:AuctionDatabase" "Server=localhost;Port=3306;Database=simple_auctions;User ID=DIN_ANVÄNDARE;Password=DITT_LÖSENORD;"
dotnet run
```

API:et startar på `http://localhost:5000`. Det går också att använda miljövariabeln `ConnectionStrings__AuctionDatabase`.

## Förbered testdatabasen

Integrationstesterna tömmer tabellerna före varje test. Använd därför **en egen testdatabas**, aldrig den riktiga eller lärarens gemensamma. Testerna stoppar själva om databasen inte ligger på `localhost`/`127.0.0.1`.

Enklast är en MySQL i Docker:

```bash
docker run -d --name auction-testdb -e MYSQL_ROOT_PASSWORD=DITT_LÖSENORD -e MYSQL_DATABASE=simple_auctions -p 3307:3306 mysql:8.4
```

Ladda in tabellerna (och testdatan för Postman):

```bash
docker exec -i auction-testdb mysql -u root -pDITT_LÖSENORD simple_auctions < Database/auctions-new.sql
docker exec -i auction-testdb mysql -u root -pDITT_LÖSENORD simple_auctions < Database/test-seed.sql
```

Sätt sedan anslutningen som testerna använder:

```bash
# Git Bash
export ConnectionStrings__AuctionTestDatabase="Server=127.0.0.1;Port=3307;Database=simple_auctions;User ID=root;Password=DITT_LÖSENORD;"
```

```powershell
# PowerShell
$env:ConnectionStrings__AuctionTestDatabase = "Server=127.0.0.1;Port=3307;Database=simple_auctions;User ID=root;Password=DITT_LÖSENORD;"
```

## Köra testerna

| Tester | Kommando | Behöver databas |
| --- | --- | --- |
| Enhetstester (regler + mockning) | `dotnet test auctionApi.UnitTests` | Nej |
| API-tester | `dotnet test auctionApi.ApiTests` | Nej |
| Integrationstester (databas + auth) | `dotnet test auctionApi.IntegrationTests` | Ja, testdatabasen |
| Postman | Kör `.github/tests/SimpleAuctions.postman_collection.json` i Postman eller med Newman | Ja, API:et måste vara igång |

Alla tester på en gång: `dotnet test auctionApi.slnx` (kräver testdatabasen).

Postman med Newman:

```bash
newman run .github/tests/SimpleAuctions.postman_collection.json --env-var "Base_URL=http://localhost:5000"
```

## Pipeline (GitHub Actions)

Pipelinen körs vid pull request och push till `main` (`.github/workflows/tests.yml`):

1. **Sårbara paket** – stoppar om något NuGet-paket har en känd sårbarhet.
2. **Enhetstester**
3. **API-tester** och **integrationstester** (med en egen MySQL som bara finns under körningen).
4. **Postman-tester** med Newman mot API:et.
5. **Deploy till Render** – bara vid push till `main` och bara om alla tester gick igenom. Efter deploy körs ett röktest mot `/health` och `/api/categories`.

Dessutom kör **CodeQL** (`.github/workflows/codeql.yml`) statisk kodanalys. Lösenord och nycklar ligger som GitHub Secrets.

## Endpoints

| Metod | URL | Funktion |
| --- | --- | --- |
| POST | /api/users | Registrera användare |
| GET | /api/users/{id} | Visa egen användare (inloggning krävs) |
| GET | /api/users/me/auctions | Mina auktioner |
| GET | /api/users/me/bids | Mina bud |
| POST | /api/auth/login | Logga in |
| GET | /api/auth/login | Kontrollera inloggning |
| DELETE | /api/auth/login | Logga ut |
| GET | /api/auctions | Lista auktioner |
| GET | /api/auctions/{id} | Visa auktion, bud och resultat |
| POST | /api/auctions | Skapa auktion |
| POST | /api/auctions/{id}/cancel | Avbryt auktion |
| GET | /api/auctions/{id}/bids | Visa bud |
| POST | /api/auctions/{id}/bids | Lägg bud |
| GET | /api/categories | Lista kategorier |
| GET | /health | Hälsokontroll |

## Dokumentation

| Fil | Innehåll |
| --- | --- |
| [regler.md](regler.md) | Krav och auktionsregler |
| [testplan.md](testplan.md) | Testplan och arbetsfördelning |
| [testmanus.md](testmanus.md) | Manuella testmanus och resultat |
| [avvikelser.md](avvikelser.md) | Hittade avvikelser och åtgärder |

## Arbetsfördelning

| Person | Ansvar |
| --- | --- |
| Sarwar | Regler, testplan, testmanus, dokumentation, AV-01, AV-02, AV-06 |
| Isac | Nya funktioner med TDD, deploy till Render, CodeQL, AV-07, AV-08 |
| Hamzeh | Integrationstester, mockning, API-tester för auth, CI/CD, AV-03, AV-04, AV-05 |

## Kända begränsningar

- Sessioner sparas i minnet. De försvinner när tjänsten startas om och delas inte mellan flera instanser.
- Inget skydd mot många inloggningsförsök och inget CSRF-skydd.
- Det finns inget API för att bli admin, admin läggs in direkt i databasen.
