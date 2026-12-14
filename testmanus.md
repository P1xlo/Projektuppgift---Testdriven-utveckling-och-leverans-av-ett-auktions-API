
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

1. Starta MySQL och kör `Database/script.sql` om databasen saknas.
2. Starta API:et: `dotnet run --project auctionApi`
3. Importera Postman-samlingen.
4. Kontrollera samlingens variabler:
   - `Base_URL` = `http://localhost:5000` (lokalt) eller Render-adressen (molnet).
   - `password` = `Testlosen123!`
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
| TM-4A | R-30, R-54 | `GET /api/auctions/{id}/bids` | 200, exakt 2 bud (1500 och 1500.01). Nekade bud finns inte med. | 200 ok, 3 bud (100, 1500 och 1500.01) | Underkänd, behöver omtest|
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

## 4. Planerade testfall 🔜

Läggs till och körs när funktionerna är byggda. Endpoints och svar kan behöva
justeras efter implementationen.

| ID | Regel | Testfall | Förväntat resultat |
|---|---|---|---|
| TM-70 | R-13 | Skapa auktion utan beskrivning / med 2001 tecken | 400 |
| TM-71 | R-13 | Skapa auktion med beskrivning på 1 och 2000 tecken | 201 |
| TM-72 | R-14 | Startpris 0 / negativt / tre decimaler | 400 |
| TM-73 | R-15 | Okänd kategori | 400 |
| TM-74 | R-15 | Kategori "Laptops" | 201 |
| TM-75 | R-23 | Första bud under startpris / lika med startpris | 400 / 201 |
| TM-76 | R-16, R-27 | Bud på auktion som inte har startat | 400 |
| TM-77 | R-50 | Hämta auktion före start, under och efter sluttid | Status Ej påbörjad / Pågående / Avslutad |
| TM-78 | R-52 | Filtrera listan på kategori och status | Bara matchande auktioner |
| TM-79 | R-53 | Sortera på sluttid, pris och antal bud | Rätt ordning |
| TM-80 | R-55 | Hämta budhistorik | Senaste budet först |
| TM-81 | R-56 | "Mina auktioner" som säljare | Alla egna auktioner, även avslutade och utan bud |
| TM-82 | R-57 | "Mina bud" som köpare | Alla auktioner köparen budat på, även avslutade |
| TM-83 | R-07, R-60 | Vanlig användare avbryter auktion | 403 |
| TM-84 | R-60, R-46 | Admin avbryter pågående auktion | Status Avbruten, ingen vinnare |
| TM-85 | R-61 | Admin avbryter avslutad auktion | 400 |
| TM-86 | R-62 | Bud på avbruten auktion | 400 |
| TM-87 | – | Smoke test mot Render: `GET /health` och `GET /api/auctions` | 200 på båda |

## 5. Testlogg

| Datum | Miljö | Testare | Testfall | Godkända | Underkända | Kommentar |
|---|---|---|---|---|---|---|
| 2026-12-13| Lokal | sarwar | TM-01 – TM-61 | 37 | 0 | Godkända efter omtest |
| | Render | | TM-01 – TM-61 | | | |

Underkända testfall dokumenteras som avvikelser i `avvikelser.md` (AV-xx) med
hänvisning till testfallets ID.