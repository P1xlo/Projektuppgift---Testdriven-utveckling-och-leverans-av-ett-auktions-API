
# Testmanus – Auktions-API (engelsk auktion)

**Version:** 1.0
**Ansvarig för dokumentet:** Sarwar
**Relaterade dokument:** [regler.md](regler.md), [testplan.md](testplan.md), [avvikelser.md](avvikelser.md)
**Postman-samling:** `.github/tests/SimpleAuctions.postman_collection.json`

Status: ✅ Kan testas nu · 🔜 Planerad (funktionen byggs)

---

## 1. Syfte

Testmanuset beskriver manuella testfall steg för steg. Varje testfall hänvisar till
en regel i `regler.md` (R-xx) och vid behov till en avvikelse (AV-xx).
Testfallen motsvarar anropen i Postman-samlingen och kan köras manuellt i Postman,
ett i taget, eller automatiskt med Newman.

## 2. Förberedelser

1. Starta MySQL och kör `Database/auctions-new.sql` (tabeller) och sedan
   `Database/test-seed.sql` (kategorier och testadmin). Båda kan köras flera gånger.
2. Starta API:et: `dotnet run --project auctionApi`. Starta om API:et efter
   kodändringar, annars körs den gamla versionen.
3. Importera Postman-samlingen.
4. Kontrollera samlingens variabler:
   - `Base_URL` = `http://localhost:5000` (lokalt) eller Render-adressen (molnet).
   - `password` = `Testlosen123!` (minst 8 tecken, R-01)
   - `adminEmail` = `admin@simpleauctions.test` och `adminPassword` = `Adminlosen123!`
     (finns bara i testdatabasen via `test-seed.sql`)
5. Kör testfallen **i ordning**. Senare testfall använder användare, auktioner och
   cookies som skapats i tidigare testfall.

**Testdata:** e-postadresserna skapas unika vid varje körning
(`seller_<tid>@test.se`, `buyer_<tid>@test.se`). Därför kan manuset köras flera
gånger mot samma databas.

**Inloggning:** API:et använder sessionscookien `SimpleAuctions.Session`.
Postman sparar den automatiskt efter inloggning.

## 3. Testfall

Kolumnerna *Faktiskt* och *Resultat* (✅ Godkänd / ❌ Underkänd) fylls i vid testkörning.

### 3.1 Hälsa

| ID | Regel | Steg och testdata | Förväntat resultat | Faktiskt | Resultat |
|---|---|---|---|---|---|
| TM-01 | – | `GET /` | 200, `message` = "Simple Auctions API" | 200 0k, rätt meddelande | Godkänd |
| TM-02 | – | `GET /health` | 200 | 200 0k | Godkänd|

### 3.2 Användare och registrering

| ID | Regel | Steg och testdata | Förväntat resultat | Faktiskt | Resultat |
|---|---|---|---|---|---|
| TM-10 | R-01 | `POST /api/users` med säljarens e-post och lösenord | 201, svaret innehåller `id` och `email`, men inte lösenordshash | 201 Created, id: 3, rätt e-post, ingen lösenordshaash | Godkänd |
| TM-11 | R-01 | `POST /api/users` med köparens e-post och lösenord | 201 | 201 Created, id: 4, rätt e-post | Godkänd |
| TM-12 | R-01 | Registrera säljarens e-post igen | 409 | 409 Conflict, "Email is already registerad." | Godkänd |
| TM-13 | R-01 | `POST /api/users` med `"email": "inte-en-epost"` | 400 | 400 Bad Request, ogiltig e-postadress nekas | Godkänd |
| TM-14 | AV-06 | `POST /api/users` utan body | 400 (inte 500) | 400 Bad Request, inget serverfel | Godkänd |

### 3.3 Inloggning och behörighet

| ID | Regel | Steg och testdata | Förväntat resultat | Faktiskt | Resultat |
|---|---|---|---|---|---|
| TM-20 | R-04 | Ej inloggad: `POST /api/auctions` med namn och sluttid om 1 timme | 401 | 401 Unauthorized | Godkänd |
| TM-21 | R-02 | `POST /api/auth/login` med säljarens e-post och fel lösenord | 401 | 401 Unauthorized | Godkänd |
| TM-22 | R-02 | `POST /api/auth/login` med säljarens uppgifter | 200, rätt `user.id`, cookien `SimpleAuctions.Session` sätts | 200 ok, user.id: 3, sessioncookie finns | Godkänd |
| TM-23 | R-02 | `GET /api/auth/login` | 200, `authenticated: true` | 200 ok, authenticated: true, user.id: 3 | Godkänd |
| TM-24 | R-05 | `GET /api/users/{sellerId}` (egen användare) | 200 | 200 ok, rätt id och e-post efter ny inloggning | Godkänd |
| TM-25 | R-05 | `GET /api/users/{buyerId}` (annan användare) | 403 | 403 forbidden, åtkomst nekad | Godkänd |

### 3.4 Auktioner (inloggad som säljare)

| ID | Regel | Steg och testdata | Förväntat resultat | Faktiskt | Resultat |
|---|---|---|---|---|---|
| TM-30 | AV-06 | `POST /api/auctions` utan body | 400 (inte 500) | 400 Bad Request | Godkänd |
| TM-31 | R-12 | `POST /api/auctions` med sluttid 1 minut bakåt i tiden | 400 | 400 Bad Request, sluttid måste ligga i framtiden | Godkänd |
| TM-32 | R-10, R-11 | `POST /api/auctions` med `"name": "Cykel"` och sluttid om 1 timme | 201, `sellerId` = säljarens id | 201 Created, id: 4, sellerId: 3 | Godkänd |
| TM-33 | R-25, AV-05 | Säljaren lägger bud 3000 på sin egen auktion | 400, "Seller cannot bid on their own auction." | 400 Bad Request, rätt felmeddelande | Godkänd |
| TM-34 | R-45 | `GET /api/auctions/{id}` för den nya auktionen | 200, `ended: false`, `currentPrice: null`, `winnerId: null` | 200 ok, ended: false, currentPrice: null, winnerId: null, bids: [] | Godkänd |
| TM-35 | – | Skapa en kort auktion som slutar om 5 minuter | 201 (används i TM-40 och TM-50) | 201 Created, id: 5 | Godkänd |
| TM-36 | – | Skapa en kort auktion utan bud som slutar om 5 minuter | 201 (används i TM-52) | 201 Created, id: 6 | Godkänd |

### 3.5 Bud (inloggad som köpare)

Förutsättning: logga in som köpare (`POST /api/auth/login`, ska ge 200).

| ID | Regel | Steg och testdata | Förväntat resultat | Faktiskt | Resultat |
|---|---|---|---|---|---|
| TM-40 | R-26 | Bud 100 på den korta auktionen, före sluttid | 201 | 201 Created, amount: 100, buyerId: 4, auctionId: 5 | Godkänd |
| TM-41 | R-20, AV-03 | Bud `-100` | 400, "Bid must be greater than 0." | 400 Bad Request, rätt felmeddelande | Godkänd |
| TM-42 | R-20, AV-04 | Bud `0` | 400, "Bid must be greater than 0." | 400 Bad Request, rätt felmeddelande | Godkänd |
| TM-43 | R-21 | Bud `10.555` (tre decimaler) | 400, "Amount must have at most two decimal places." | 400 Bad Request, rätt felmddelande | Godkänd |
| TM-44 | R-22 | Första bud `1500` | 201, `amount` = 1500, `buyerId` = köparens id | 201 Created, amount: 1500, buyerId: 4. Omtest på auktion 7 utan tidigare bud | Godkänd |
| TM-45 | R-22, AV-01 | Lägre bud `500` | 400, "Bid must be higher than the current highest bid." | 400 Bad Request, rätt felmeddelande | Godkänd |
| TM-46 | R-22, AV-02 | Lika stort bud `1500` | 400, "Bid must be higher than the current highest bid." | 400 Bad Request, rätt felmeddelande | Godkänd |
| TM-47 | R-22 | Högre bud `1500.01` (minsta möjliga höjning) | 201 | 201 Created, amount: 1500.01, buyerId: 4 | Godkänd |
| TM-48 | AV-06 | Bud utan body | 400 (inte 500) | 400 bad request | Godkänd |
| TM-49 | – | Bud 100 på auktion `999999999` | 404 | 404 Not Found | Godkänd |
| TM-4A | R-30, R-54, R-55 | `GET /api/auctions/{id}/bids` | 200, exakt 2 bud (1500 och 1500.01) i tidsordning, äldsta först. Nekade bud finns inte med. | 200, 2 bud (1500 och 1500.01) vid omtest. Första körningen gav 3 bud eftersom budet 100 lades på fel auktion vid manuell körning (fel i testutförandet, inte i koden). | ✅ Godkänd efter omtest |
| TM-4B | R-45 | `GET /api/auctions/{id}` | 200, `ended: false`, `currentPrice` = 1500.01, `winnerId: null` | 200 ok, ended: false, currentPrice: 1500.01, winnerId: null | Godkänd |

### 3.6 Sluttid och vinnare

Förutsättning: vänta tills de korta auktionerna (TM-35, TM-36) har passerat sin sluttid.

| ID | Regel | Steg och testdata | Förväntat resultat | Faktiskt | Resultat |
|---|---|---|---|---|---|
| TM-50 | R-26, AV-07 | Bud 500 på den korta auktionen efter sluttid | 400, "Auction has ended." | 400 Bad Request, rätt felmeddelande efter korrigerad URL och ny inloggning | Godkänd |
| TM-51 | R-41, R-44, AV-08 | `GET /api/auctions/{shortAuctionId}` | 200, `ended: true`, `currentPrice` = 100, `winnerId` = köparens id, exakt 1 bud | 200 ok, ended: true, currentprice: 100, winnerId: 4 | Godkänd |
| TM-52 | R-43, AV-08 | `GET /api/auctions/{emptyAuctionId}` | 200, `ended: true`, `currentPrice: null`, `winnerId: null` | 200 ok, ended: true, currentPrice: null, winnerId: null, bids: [] | Godkänd |

### 3.7 Utloggning

| ID | Regel | Steg och testdata | Förväntat resultat | Faktiskt | Resultat |
|---|---|---|---|---|---|
| TM-60 | R-03 | `DELETE /api/auth/login` | 204 | 204 No Content | Godkänd |
| TM-61 | R-03, R-04 | Bud 5000 efter utloggning | 401 | 401 Unauthorized | Godkänd |

### 3.8 Kategorier

| ID | Regel | Steg och testdata | Förväntat resultat | Faktiskt | Resultat |
|---|---|---|---|---|---|
| TM-70 | R-15 | `GET /api/categories` | 200, listan innehåller kategorierna från test-seed.sql | | |

### 3.9 Skapa auktion med nya fält (inloggad som säljare)

| ID | Regel | Steg och testdata | Förväntat resultat | Faktiskt | Resultat |
|---|---|---|---|---|---|
| TM-71 | R-14 | `POST /api/auctions` med `"startPrice": -1` | 400, "Start price must be 0 or more with at most two decimals." | | |
| TM-72 | R-14 | `"startPrice": 10.555` | 400, samma meddelande | | |
| TM-73 | R-13 | `"description"` med 2001 tecken | 400, "Description can be at most 2000 characters." | | |
| TM-74 | R-13 | `"description"` med exakt 2000 tecken (gränsvärde) | 201 | | |
| TM-75 | R-16 | `"startTime"` efter `"endTime"` | 400, "StartTime must be before endTime." | | |
| TM-76 | R-15 | `"categoryId": 999999` | 400, "Category does not exist." | | |
| TM-77 | R-13–R-15 | Skapa auktion med `"startPrice": 100`, beskrivning och `"categoryId": 1` | 201. `GET /api/auctions/{id}` visar `startPrice`, `description` och `categoryId` | | |
| TM-78 | R-16, R-50 | Skapa auktion med `"startTime"` om 1 timme och `"endTime"` om 2 timmar | 201. `GET` visar `status: "notStarted"` | | |

### 3.10 Bud med startpris och status (inloggad som köpare)

| ID | Regel | Steg och testdata | Förväntat resultat | Faktiskt | Resultat |
|---|---|---|---|---|---|
| TM-79 | R-23 | Första bud `99.99` på auktionen från TM-77 (startpris 100) | 400, "Bid must be at least the start price." | | |
| TM-80 | R-23 | Första bud `100` (lika med startpriset, gränsvärde) | 201 | | |
| TM-81 | R-27 | Bud på auktionen från TM-78 (inte startad) | 400, "Auction has not started." | | |
| TM-82 | R-50 | `GET /api/auctions/{id}` på pågående auktion | `status: "ongoing"`, `cancelled: false` | | |

### 3.11 Lista, sök, filtrera och sortera

| ID | Regel | Steg och testdata | Förväntat resultat | Faktiskt | Resultat |
|---|---|---|---|---|---|
| TM-83 | R-51 | `GET /api/auctions` | 200, alla auktioner med `status`, sorterade på sluttid (tidigast först) | | |
| TM-84 | R-52 | `?search=<del av namnet>` | Bara auktioner vars namn eller beskrivning innehåller texten | | |
| TM-85 | R-52 | `?search=` med text ur beskrivningen i VERSALER | Matchar ändå (skiftlägesokänslig) | | |
| TM-86 | R-52 | `?search=%` | Matchar inte alla auktioner | | |
| TM-87 | R-52 | `?category=1` | Bara auktioner med `categoryId` 1 | | |
| TM-88 | R-52 | `?status=notStarted` och `?status=ongoing` | Bara auktioner med den statusen | | |
| TM-89 | R-53 | `?sort=name` | Sorterade på namn A–Ö | | |
| TM-90 | R-53 | `?sort=price&order=desc` | Högst pris först (aktuellt pris, eller startpris om bud saknas) | | |
| TM-91 | R-53 | `?sort=hacker` och `?sort=name;DROP TABLE auctions` | 400, "Sort must be one of: endTime, startTime, name, price." | | |
| TM-92 | R-53 | `?order=up` | 400, "Order must be asc or desc." | | |
| TM-93 | R-52 | `?status=foo` och `?status=1` | 400, "Status must be notStarted, ongoing or ended." | | |

### 3.12 Mina auktioner och mina bud

| ID | Regel | Steg och testdata | Förväntat resultat | Faktiskt | Resultat |
|---|---|---|---|---|---|
| TM-94 | R-56 | Som säljare: `GET /api/users/me/auctions` | 200, bara säljarens egna auktioner, även ej påbörjade och utan bud | | |
| TM-95 | R-57 | Som köpare: `GET /api/users/me/bids` | 200, bara köparens egna bud, äldsta först | | |
| TM-96 | R-04 | Utloggad: `GET /api/users/me/auctions` och `GET /api/users/me/bids` | 401 | | |

### 3.13 Admin avbryter auktion

Admin finns i test-seed.sql: `admin@simpleauctions.test` / `Adminlosen123!`
(bara i testdatabasen).

| ID | Regel | Steg och testdata | Förväntat resultat | Faktiskt | Resultat |
|---|---|---|---|---|---|
| TM-97 | R-07 | Som vanlig användare: `POST /api/auctions/{id}/cancel` | 403 | | |
| TM-98 | R-06 | Logga in som admin | 200 | | |
| TM-99 | – | Admin: `POST /api/auctions/999999999/cancel` | 404 | | |
| TM-100 | R-60 | Admin avbryter pågående auktion | 204 | | |
| TM-101 | R-46, R-50 | `GET /api/auctions/{id}` för den avbrutna | `status: "ended"`, `cancelled: true`, `winnerId: null` | | |
| TM-102 | R-60 | Admin avbryter samma auktion igen | 400, "Auction is already cancelled." | | |
| TM-103 | R-61 | Admin avbryter avslutad auktion | 400, "Auction has already ended." | | |
| TM-104 | R-62 | Som köpare: bud på avbruten auktion | 400, "Auction has been cancelled." | | |
| TM-105 | R-04 | Utloggad: `POST /api/auctions/{id}/cancel` | 401 | | |

### 3.14 Smoke test mot Render

Körs mot den driftsatta tjänsten med `Base_URL` = `https://projektuppgift-testdriven-utveckling-och.onrender.com`. En liknande kontroll
(`GET /health` och `GET /api/categories`) körs automatiskt i deploy-jobbet i
`.github/workflows/tests.yml` efter varje deploy.

| ID | Regel | Steg och testdata | Förväntat resultat | Faktiskt | Resultat |
|---|---|---|---|---|---|
| TM-111 | – | `GET /health` och `GET /api/auctions` mot Render | 200 på båda | 200 OK på båda | Godkänd |

### 3.15 Säkerhet: lösenord och inloggningsförsök (AV-09)

Körs sist. Efter TM-114 är inloggning från samma IP spärrad i upp till en minut.
Gränsen är 100 försök per minut lokalt (Development) och 5 på Render (Production).
Lokalt: Postman-mappen "10. Säkerhet (AV-09)" kör TM-114 automatiskt om och om igen tills API:et svarar 429.
På Render: kör `.github/tests/TM-114-Render.postman_collection.json` i Postman Runner (1 iteration, ingen fördröjning).
Den registrerar en egen testanvändare, gör 5 felaktiga inloggningar (401), en sjätte (429) och sedan TM-115.
Vänta minst en minut innan samlingen körs igen. Samlingen körs inte i CI.

| ID | Regel | Steg och testdata | Förväntat resultat | Faktiskt | Resultat |
|---|---|---|---|---|---|
| TM-112 | R-01 | `POST /api/users` med lösenordet `1234567` (7 tecken) | 400, "A valid email and password (8–128 characters) are required." | 400, meddelandet nämner 8-128 tecken | Godkänd |
| TM-113 | R-01 | `POST /api/users` med lösenordet `12345678` (8 tecken) | 201 | 201 Created | Godkänd |
| TM-114 | R-08 | `POST /api/auth/login` med en registrerad e-post och fel lösenord, upprepat. Lokalt: säljarens e-post, tills 429 (högst 101 försök). Render: testanvändaren `tm114_<tid>@test.se`, 6 försök | Lokalt: 401 tills gränsen (100) är nådd, sedan 429. Render: försök 1–5 ger 401, försök 6 ger 429. Meddelandet "Too many login attempts. Try again in a minute." | 401 tills gränsen nåddes, därefter 429 med felmeddelande | Godkänd |
| TM-115 | R-08 | Direkt efter TM-114: logga in med rätt lösenord | 429 och ingen sessionscookie | 429, ingen sessionscookie | Godkänd |

## 4. Testlogg

| Datum | Miljö | Testare | Testfall | Godkända | Underkända | Kommentar |
|---|---|---|---|---|---|---|
| 2026-12-13| Lokal | sarwar | TM-01 – TM-61 | 37 | 0 | Godkända efter omtest |
| 2026-12-14 | Lokal | Sarwar | TM-01 – TM-105 | 74 | 0 | Omtest efter uppdatering av lokal databas. Postman: 83 anrop, 137 av 137 testkontroller godkända, 0 fel. |
| 2026-12-17 | Render | Isac | TM-111 | 1 | 0 | Manuellt i Postman mot Render. `GET /health` och `GET /api/auctions` gav 200 på båda. |
| 2026-12-17 | Lokal | Sarwar & Isac | TM-112 – TM-115 | 4 | 0 | Postman-mappen "10. Säkerhet (AV-09)". Gräns 100 i Development: försök 101 gav 429. |
| 2026-12-17 | Render | Isac | TM-114 – TM-115 | 2 | 0 | `TM-114-Render.postman_collection.json`: 5 felaktiga inloggningar gav 401, den sjätte 429, rätt lösenord därefter 429 utan cookie (gräns 5 i Production). |

Underkända testfall dokumenteras som avvikelser i `avvikelser.md` (AV-xx) med
hänvisning till testfallets ID.