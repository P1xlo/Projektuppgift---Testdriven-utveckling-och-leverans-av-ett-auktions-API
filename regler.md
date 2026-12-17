
# Auktionsregler – Engelsk auktion

**Auktionstyp:** Engelsk auktion (stigande, öppna bud)
**Produkttyp:** Begagnade varor 
**Kategorier:** Elektronik, Möbler, Kläder, Övrigt


Varje regel har ett ID (R-xx) som används i tester, testmanus och avvikelser,
så att det går att spåra från regel till test.

Status: ✅ Implementerad och testad · 🔜 Planerad

---

## 1. Användare och behörighet 

| ID | Regel | Status |
|---|---|---|
| R-01 | Alla kan registrera sig med e-post och lösenord (8–128 tecken). E-post är unik. Dubblett ger 409. | ✅ |
| R-02 | Inloggning sker med e-post och lösenord. Fel uppgifter ger 401. | ✅ |
| R-03 | Utloggning tömmer sessionen. Därefter ger skyddade anrop 401. | ✅ |
| R-04 | Endast inloggade användare får skapa auktioner och lägga bud. Annars 401. | ✅ |
| R-05 | En användare får bara se sin egen användarprofil. Annars 403. | ✅ |
| R-06 | En användare är vanlig användare eller admin (fältet is_admin). Admin sätts i databasen, inte via API:et. | ✅ |
| R-07 | Endast admin får avbryta en auktion. Andra får 403. | ✅ |
| R-08 | Högst 5 inloggningsförsök per minut och IP-adress. Därefter 429 tills minuten har gått, även med rätt lösenord (AV-09). | ✅ |

## 2. Skapa auktion

| ID | Regel | Status |
|---|---|---|
| R-10 | Alla inloggade användare får skapa auktioner. Skaparen blir säljare. | ✅ |
| R-11 | Namn krävs, 1–200 tecken. | ✅ |
| R-12 | Sluttid krävs och måste ligga i framtiden. Tider anges i UTC (ISO 8601). | ✅ |
| R-13 | Beskrivning är valfri, högst 2000 tecken. | ✅ |
| R-14 | Startpris är valfritt (standard 0), måste vara ≥ 0 och ha högst två decimaler. | ✅ |
| R-15 | Kategori är valfri. Om den anges måste den finnas i GET /api/categories, annars 400. | ✅ |
| R-16 | Starttid är valfri. Utan starttid startar auktionen direkt. Starttid måste vara före sluttid. | ✅ |
| R-17 | En auktion kan inte ändras eller raderas av säljaren efter att den skapats. | ✅ (det finns ingen endpoint för att ändra eller radera) |

## 3. Bud

| ID | Regel | Status | Avvikelse |
|---|---|---|---|
| R-20 | Budbeloppet måste vara större än 0. | ✅ | AV-03, AV-04 |
| R-21 | Budbeloppet får ha högst två decimaler. | ✅ | – |
| R-22 | Ett bud måste vara strikt högre än nuvarande högsta bud. Lika bud nekas. | ✅ | AV-01, AV-02 |
| R-23 | Första budet måste vara minst lika med startpriset. | ✅ | – |
| R-24 | Inget minsta budsteg utöver R-22. Medvetet val för att hålla reglerna enkla och testbara. | ✅ | – |
| R-25 | Säljaren får inte buda på sin egen auktion. | ✅ | AV-05 |
| R-26 | Ett bud räknas bara om det kommer in före sluttiden. Ett bud exakt vid sluttiden nekas. | ✅ | AV-07 |
| R-27 | Bud på en auktion som inte har startat eller som är avbruten nekas. | ✅ | – |
| R-28 | En budgivare får höja sitt eget ledande bud. | ✅ | – |
| R-29 | Budets tid och budgivare sätts av servern, aldrig av klienten. | ✅ | – |
| R-30 | Nekade bud sparas inte. | ✅ | – |

**Felsvar för bud:**

| Situation | Statuskod |
|---|---|
| Ej inloggad | 401 |
| Auktionen finns inte | 404 |
| Body saknas eller är ogiltig | 400 |
| Bud bryter mot R-20–R-27 | 400 med ett meddelande |

## 4. Auktionens avslut och vinnare

| ID | Regel | Status | Avvikelse |
|---|---|---|---|
| R-40 | Auktionen är avslutad när aktuell tid ≥ sluttid. | ✅ | – |
| R-41 | Vinnare är den som lagt det högsta giltiga budet före sluttiden. | ✅ | AV-08 |
| R-42 | Slutpriset är vinnarens eget bud. | ✅ | – |
| R-43 | Inga giltiga bud betyder ingen vinnare (`winnerId: null`) och inget pris. | ✅ | AV-08 |
| R-44 | Ett enda giltigt bud: den budgivaren vinner och betalar sitt bud. | ✅ | – |
| R-45 | Under pågående auktion visas ingen vinnare (`winnerId: null`). | ✅ | – |
| R-46 | En avbruten auktion har ingen vinnare. | ✅ | – |
| R-47 | Reservationspris används inte. | – | – |

## 5. Gränsfall

| Fall | Hur det hanteras |
|---|---|
| **Lika bud** | Kan inte uppstå, eftersom R-22 kräver strikt högre bud. |
| **Samtidiga bud** | Två bud som kommer exakt samtidigt kan båda läsa samma högsta bud. **Känd risk.** Planerad åtgärd: transaktion med radlås (`SELECT … FOR UPDATE`). 🔜 |
| **Bud exakt vid sluttid** | Nekas (R-26). Servertiden avgör, inte klientens tid. |
| **Inga bud** | Auktionen avslutas utan vinnare (R-43). |
| **Ett bud** | Budgivaren vinner (R-44). |
| **Sena bud i databasen** | Bud med tid ≥ sluttid räknas aldrig vid vinnarberäkningen (R-41). |

## 6. Status, listning och visning

| ID | Regel | Status |
|---|---|---|
| R-50 | Statusen räknas ut från tiderna och lagras inte: notStarted, ongoing, ended. En avbruten auktion får status ended och cancelled: true. | ✅ |
| R-51 | `GET /api/auctions` visar alla auktioner, sorterade på sluttid (tidigast först). | ✅ |
| R-52 | Listan kan filtreras på kategori (category), status (status) och söktext i namn eller beskrivning (search). Ogiltiga värden ger 400. | ✅ |
| R-53 | Listan kan sorteras (sort) på endTime, startTime, name eller price, stigande eller fallande (order). Ogiltiga värden ger 400. | ✅ |
| R-54 | `GET /api/auctions/{id}` visar auktionen, status, nuvarande pris, vinnare och budhistorik. | ✅ |
| R-55 | Budhistoriken visas i tidsordning, äldsta först. | ✅ |
| R-56 | "Mina auktioner" (GET /api/users/me/auctions) visar säljarens alla auktioner, även ej påbörjade och avslutade, med och utan bud. | ✅ |
| R-57 | "Mina bud" (GET /api/users/me/bids) visar alla användarens bud, äldsta först, även på avslutade auktioner. | ✅ |

## 7. Admin

| ID | Regel | Status |
|---|---|---|
| R-60 | Admin kan avbryta en pågående eller ej påbörjad auktion. | ✅ |
| R-61 | En avslutad auktion kan inte avbrytas. | ✅ |
| R-62 | Efter avbrytning nekas nya bud (R-27) och auktionen saknar vinnare (R-46). | ✅ |

**Felsvar för avbrytning:**

| Situation | Statuskod |
|---|---|
| Ej inloggad | 401 |
| Inte admin | 403 |
| Auktionen finns inte | 404 |
| Auktionen är redan avslutad eller avbruten | 400 |

## 8. Avgränsningar

- Betalningar, frakt och reservationspris ingår inte.
- Ingen ändring eller radering av auktioner och bud.
- Inget fullständigt kontosystem (ingen lösenordsåterställning eller e-postverifiering).
- Sessioner lagras i serverns minne och försvinner vid omstart.

## 9. Beslut

| Datum | Beslut | Motivering |
|---|---|---|
| 2026-12-10 | Produkttyp: begagnad elektronik, fem fasta kategorier | Används redan i testdata. En fast lista ger tydliga tester (giltig → 201, okänd → 400). |
| 2026-12-10 | Beskrivning 1–2000 tecken (R-13) | Köpare behöver veta skick och modell. Ger tydliga gränsvärden att testa. |
| 2026-12-10 | Inget budsteg (R-24) | Enkelt att förstå och testa, R-22 räcker. |
| 2026-12-10 | Höja eget bud tillåts (R-28) | Ingen risk, vanligt på auktionssajter. |
| 2026-12-10 | Budhistorik efter tid, senaste först (R-55) | Historiken ska visa förloppet. |
| 2026-12-14 | Beskrivning och kategori valfria, startpris ≥ 0 (R-13–R-15) | Ändrat vid implementationen. Gör det enklare att skapa auktioner. Gränserna testas fortfarande. |
| 2026-12-14 | Avbruten auktion visas som ended med cancelled: true (R-50) | Färre statusvärden. Avbrytningen syns ändå i svaret. |
| 2026-12-14 | Sortering på namn och starttid i stället för antal bud, sökning tillagd (R-52, R-53) | Ändrat vid implementationen. Sökning ger mer nytta för användaren. |
| 2026-12-14 | Budhistorik och mina bud i tidsordning, äldsta först (R-55, R-57) | Visar budförloppet från början till slut. |
| 2026-12-17 | Lösenord minst 8 tecken och högst 5 inloggningsförsök per minut (R-01, R-08) | Åtgärd för säkerhetsfyndet AV-09. Gör det svårt att gissa lösenord. |

## 10. Databasfält (tillagda)

| Tabell | Fält | Regel |
|---|---|---|
| categories | id, name (unik) | R-15 |
| auctions | description VARCHAR(2000) NULL | R-13 |
| auctions | start_price DECIMAL(12,2) NOT NULL DEFAULT 0, CHECK ≥ 0 | R-14 |
| auctions | category_id INT NULL → categories | R-15 |
| auctions | start_time DATETIME(6) NOT NULL, CHECK start_time < end_time | R-16 |
| auctions | cancelled_at DATETIME(6) NULL, cancelled_by INT NULL → users | R-46, R-60 |
| users | is_admin TINYINT(1) NOT NULL DEFAULT 0 | R-06 |