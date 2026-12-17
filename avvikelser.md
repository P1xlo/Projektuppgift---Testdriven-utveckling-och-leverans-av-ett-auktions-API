
# Avvikelser - manuell utforskning

**Område:** Bud (engelsk auktion)
**Testat av:** Sarwar Rezai
**Datum:** 2026-11-30

## AV-01 - Lägre bud accepteras
- Beskrivning: Systemet accepterar ett bud som är lägre än det högsta befintliga budet.
- Auktions-ID: 1
- Befintligt högsta bud: 1500 kr.
- Testbud: 500 kr.
- Förväntat resultat: Budet ska nekas.
- Faktiskt resultat: 201 Created.

- Åtgärd: kontroll av högsta bud har implementerats.
- Omtest: Bud på 500 kr när högsta bud är 4000 kr.
- Resultat efter åtgärd: 400 Bad Request.
- Status: Åtgärdad.

## AV-02 - Lika stora bud accepteras
- Beskrivning: Systemet accepterar ett bud som är lika stort som det högsta budet.
- Auktions-ID: 1
- Befintligt högsta bud: 1500 kr.
- Testbud: 1500 kr.
- Förväntat resultat: Budet ska nekas.
- Faktiskt resultat: 201 Created.

- Åtgärd: kontroll av lika stora bud har implementerats.
- Omtest: Bud på 4000 kr när högsta bud är 4000 kr.
- Resultat efter åtgärd: 400 Bad Request.
- Unit test: Validate_EqualBid_shouldReturnError.
- Status: Åtgärdad.

## AV-03 - Negativa bud accepteras
- Beskrivning: Systemet tillåter negativa budbelopp.
- Auktions-ID: 1
- Testbud: -100 kr.   
- Förväntat resultat: Budet ska nekas.
- Faktiskt resultat: 201 Created.

- Regel: Ett bud måste vara större än 0 kr. Minsta tillåtna bud är 0,01 kr.
- Åtgärd: Kontroll `amount <= 0` i BidRules.Validate.
- Unit test: Validate_NegativeBid_ShouldReturnError (-100 och -0,01).
- Gränsvärde: Validate_SmallestPositiveBid_ShouldBeAccepted (0,01 kr godkänns).
- RED: Testerna misslyckades, negativa bud gav inget fel.
- GREEN: Alla 7 enhetstester godkändes.
- Manuellt omtest i Postman: Ej genomfört än.
- Status: Åtgärdad i kod, väntar på omtest i Postman.

## AV-04 - Nollbud accepteras
- Beskrivning: Systemet accepterar ett bud med noll beloppet.
- Auktions-ID: 1   
- Testbud: 0 kr.
- Förväntat resultat: Budet ska nekas.
- Faktiskt resultat: 201 Created.

- Åtgärd: Samma kontroll som AV-03 (`amount <= 0`).
- Unit test: Validate_ZeroBid_ShouldReturnError.
- RED: Testet misslyckades, 0 kr gav inget fel.
- GREEN: Alla 7 enhetstester godkändes.
- Feländring: Ändrade tillfälligt `<= 0` till `< 0`. Validate_ZeroBid_ShouldReturnError misslyckades.
- Återställning: Ändrade tillbaka till `<= 0`. Alla tester godkändes igen.
- Manuellt omtest i Postman: Ej genomfört än.
- Status: Åtgärdad i kod, väntar på omtest i Postman.

## AV-05 - Säljaren budar på egen auktion
- Beskrivning: Säljaren kan lägga bud på sin egen auktion.
- Auktions-ID: 1
- Säljar-ID: 1
- Budgivar-ID: 1  
- Testbud: 3000 kr.
- Förväntat resultat: Budet ska nekas.
- Faktiskt resultat: 201 Created.

- Regel: Säljaren får inte lägga bud på sin egen auktion.
- Åtgärd: Ny regel BidRules.ValidateBidder. BidRepository hämtar auktionens seller_id och kontrollerar budgivaren innan budet sparas.
- Statuskod: 400 Bad Request, samma som övriga budregler.
- Unit test: ValidateBidder_SellerBidsOnOwnAuction_ShouldReturnError och ValidateBidder_OtherUserBids_ShouldBeAccepted.
- RED: Testet misslyckades, säljaren fick inget fel.
- GREEN: Alla 9 enhetstester och API-testet godkändes.
- Feländring: Ändrade tillfälligt `==` till `!=`. Båda testerna misslyckades.
- Återställning: Ändrade tillbaka. Alla tester godkändes igen.
- Manuellt omtest i Postman: Ej genomfört än.
- AI-användning (AV-03/04/05): AI användes som stöd för tester och kod. Jag har granskat koden, kört testerna och gjort feländringarna själv.
- Status: Åtgärdad i kod, väntar på omtest i Postman.

## AV-06 - Tom Body ger serverfel
- Beskrivning: Systemet returnerar ett internt serverfel när body saknas.
- Auktions-ID: 1  
- Testdata: Body (none).
- Förväntat resultat: 400 Bad Request.
- Faktiskt resultat: 500 Internal server Error.

- Orsak: BadHttpRequestException hanterades som ett internt serverfel.
- Åtgärd: Lade till StatusCodeSelector i Program.cs för att behålla rätt HTTP-statuskod.
- API-test: PostBid_WithoutBody_ShouldReturnBadRequest.
- RED: Testet misslyckades med 500 Internal Server Error.
- GREEN: Alla 4 tester godkändes.
- Feländring: Återställde tillfälligt den gamla felhanteringen. API-testet misslyckades igen.
- Återställning: Använde git restore. Alla 4 tester godkändes igen.
- Manuellt omtest i Postman:
  - POST /api/auctions/1/bids: 400 Bad Request.
  - POST /api/auctions: 400 Bad Request.
  - POST /api/users: 400 Bad Request.
  - POST /api/auth/login: 400 Bad Request.
  - Testproblem: PATCH används istället för POST, vilket gav 405 Method Not Allowed.
  - Lösning: Ändrade till POST i API-testet.
  - AI-användning som stöd vid felsökning, skapande av integrationstest samt jag har själv granskat koden. 
- Status: Åtgärdad.


## AV-07 - Bud efter sluttiden accepteras
- Beskrivning: Systemet accepterar bud trots att auktionen har avslutats.
- Auktions-ID: 2
- Sluttid: 16:02:10 UTC. 
- Budets tid: 16:04:54 UTC.
- Testbud: 500 kr.
- Förväntat resultat: Budet ska nekas.
- Faktiskt resultat: 201 Created.

- Orsak: BidRepository.Create hämtade bara `seller_id`, aldrig `end_time`. Budets tid jämfördes inte med sluttiden.
- Regel: Ett bud måste läggas före auktionens sluttid. Ett bud exakt på sluttiden nekas, eftersom auktionen då räknas som avslutad (`ended = now >= EndTime`).
- Åtgärd: Ny regel BidRules.ValidateBidTime (`bidTime >= endTime` ger fel). BidRepository hämtar `seller_id` och `end_time` i samma fråga och kontrollerar tiden innan budet sparas.
- Statuskod: 400 Bad Request med meddelandet "Auction has ended.", samma som övriga budregler.
- Unit test (AuctionEndTimeTests):
  - ValidateBidTime_BidAfterEndTime_ShouldReturnError (budet 16:04:54 från avvikelsen).
  - ValidateBidTime_BidAfterEndTime_ShouldReturnError_Theory (1 s, 164 s, 1 h och 1 dag efter).
  - Gränsvärde: ValidateBidTime_BidExactlyAtEndTime_ShouldReturnError och ValidateBidTime_BidBeforeEndTime_ShouldBeAccepted (1 s före godkänns).
  - ValidateBidTime_BidAfterEndTimeInSwedishTime_ShouldReturnError (samma tidpunkt i +01:00).
- RED: Testerna misslyckades, sena bud gav inget fel.
- GREEN: Alla 29 enhetstester godkändes.
- Feländring: Ändrade tillfälligt `>=` till `>` i ValidateBidTime. ValidateBidTime_BidExactlyAtEndTime_ShouldReturnError misslyckades (1 av 27).
- Återställning: Ändrade tillbaka till `>=`. Alla 27 enhetstester och API-testet godkändes igen.
- Manuellt omtest i Postman: Ej genomfört än.
- AI-användning: AI användes som stöd för att hitta felet, skriva tester och kod. Jag har granskat koden och kört testerna.
- Status: Åtgärdad.

## AV-08 - Felaktig vinnare utses
- Beskrivning: En köpare blir vinnare trots att budet lades efter auktionens sluttid.
- Auktions-ID: 2 
- Förväntat resultat: 
- ended: true
- winnerId: null 
- Faktiskt resultat:
- ended: true
- winnerId: 2
- currentPrice: 500

- Orsak: AuctionEndpoints tog det högsta budet (`history.FirstOrDefault()`) som pris och vinnare utan att kontrollera budets tid. Sena bud räknades därför med.
- Regel: Bara bud som lagts före sluttiden räknas som pris och vinnare. Ingen vinnare utses innan auktionen är slut eller om giltiga bud saknas.
- Åtgärd: Ny klass AuctionRules med GetHighestValidBid och GetWinnerId. AuctionEndpoints använder dem för `currentPrice` och `winnerId`. Budhistoriken visar fortfarande alla bud.
- Varför AV-07 inte räcker: Det sena budet på auktion 2 finns redan i databasen och måste ignoreras när vinnaren räknas ut.
- Unit test (AuctionEndTimeTests):
  - GetWinnerId_OnlyBidAfterEndTime_ShouldReturnNoWinner (samma fall som avvikelsen).
  - GetWinnerId_HigherBidAfterEndTime_ShouldNotWin och GetWinnerId_LateBid_ShouldNotWin_Theory (0 s, 1 s och 164 s efter).
  - GetWinnerId_AuctionEnded_HighestValidBidShouldWin, GetWinnerId_AuctionNotEnded_ShouldReturnNoWinner och GetWinnerId_NoBids_ShouldReturnNoWinner.
- RED: Testerna misslyckades, det sena budet vann.
- GREEN: Alla 29 enhetstester godkändes.
- Förväntat vid omtest av auktion 2: `ended: true`, `winnerId: null`, `currentPrice: null`.
- Feländring: Tog tillfälligt bort filtret `b.Time < endTime` i GetHighestValidBid. 5 av 27 tester misslyckades: GetWinnerId_OnlyBidAfterEndTime_ShouldReturnNoWinner, GetWinnerId_HigherBidAfterEndTime_ShouldNotWin och alla tre fall av GetWinnerId_LateBid_ShouldNotWin_Theory.
- Återställning: Lade tillbaka filtret. Alla 27 enhetstester och API-testet godkändes igen.
- Manuellt omtest i Postman: Ej genomfört än.
- AI-användning: AI användes som stöd för att hitta felet, skriva tester och kod. Jag har granskat koden och kört testerna.
- Status: Åtgärdad.

## AV-09 - Säkerhetsfynd: obegränsade inloggningsförsök
- Typ: Säkerhetsbrist (lösenordsgissning, "brute force").
- Hittad: Vid kodgranskning av `AuthEndpoints.cs`, sedan återskapad mot API:et.
- Testat av: Isac, 2026-12-17.
- Regel: R-01 till R-05 (inloggning och behörighet).
- Beskrivning: `POST /api/auth/login` har ingen gräns för hur många gånger man får försöka. Ett felaktigt lösenord ger alltid 401, och kontot spärras aldrig. Dessutom godkänner `POST /api/users` lösenord från 1 tecken, så korta lösenord kan gissas snabbt.
- Testdata:
  1. `POST /api/users` med `{ "email": "offer@test.se", "password": "1" }`.
  2. 100 anrop i rad till `POST /api/auth/login` med samma e-post och fel lösenord (`fel1` … `fel100`).
  3. Ett anrop med rätt lösenord (`1`).
- Förväntat resultat: Efter några misslyckade försök ska fler försök stoppas tillfälligt (429 Too Many Requests), och registreringen ska kräva ett längre lösenord.
- Faktiskt resultat (2026-12-17, lokalt mot en tillfällig testdatabas):
  - Registreringen med lösenordet `1` gav 201 Created.
  - Alla 100 felaktiga inloggningar gav 401 Unauthorized. Det tog 11 sekunder, ungefär 9 försök per sekund, utan att något stoppades.
  - Inloggningen med rätt lösenord direkt efteråt gav 200 OK. Kontot var inte spärrat.
- Risk: En angripare kan prova vanliga lösenord mot en känd e-postadress tills ett fungerar. Svaga lösenord gör det ännu lättare.
- Åtgärd:
  1. `Program.cs`: ASP.NET Cores inbyggda `RateLimiter` med policyn `login`. Högst 5 försök per minut och IP-adress (fast fönster), därefter 429 med meddelandet "Too many login attempts. Try again in a minute.". Gränsen läses från `RateLimiting:LoginPermitLimit`.
  2. `AuthEndpoints.cs`: `.RequireRateLimiting("login")` på `POST /api/auth/login`. Bara inloggningen begränsas.
  3. `Program.cs`: `UseForwardedHeaders`, eftersom API:et på Render ligger bakom en proxy. Utan den skulle alla användare dela på proxyns IP och därmed på samma gräns. Bara den sista adressen i `X-Forwarded-For` används, den som Render lägger till.
  4. `UserEndpoints.cs`: lösenordet måste vara 8–128 tecken (R-01).
  5. `appsettings.Development.json`: gränsen är 100 i Development (lokalt och i CI), eftersom Postman-samlingen loggar in flera gånger inom en minut. På Render (Production) gäller 5.
- Tester (`auctionApi.IntegrationTests/LoginRateLimitTests.cs`, gränsen satt till 5 som i produktion):
  - `Login_SixWrongPasswords_SixthShouldReturnTooManyRequests`: 401 på de fem första, 429 på det sjätte.
  - `Login_CorrectPasswordAfterLimit_ShouldReturnTooManyRequests`: även rätt lösenord stoppas när gränsen är nådd.
  - `Register_ShortPassword_ShouldReturnBadRequest` (`1` och `1234567`): 400.
  - `Register_EightCharacterPassword_ShouldReturnCreated`: exakt 8 tecken ger 201 (gränsvärde).
- GREEN: Alla tester godkändes (55 enhetstester, 1 API-test, 26 integrationstester).
- Feländring: Tog tillfälligt bort `.RequireRateLimiting("login")` och kontrollen `Length < 8`. 4 av 5 nya tester misslyckades (de två 429-testerna och båda fallen med kort lösenord). Testet med 8 tecken godkändes fortfarande, som väntat.
- Återställning: Lade tillbaka koden. Alla tester godkändes igen.
- Postman: Ny mapp "10. Säkerhet (AV-09)" sist i samlingen: 7 tecken ger 400, 8 tecken ger 201, upprepade felaktiga inloggningar tills API:et svarar 429, och rätt lösenord ger 429 utan sessionscookie. Mappen ligger sist eftersom inloggning från samma IP är spärrad i en minut efteråt.
- Omtest mot API:et lokalt (Development, gräns 100): 7 tecken gav 400, 8 tecken gav 201, försök 101 gav 429, och rätt lösenord direkt efteråt gav 429.
- AI-användning: AI användes som stöd för att hitta bristen, köra försöket, skriva åtgärden och testerna. Resultatet har granskats av gruppen.
- Status: Åtgärdad.

## Felsökningsövning - CI-pipeline
- Typ: Avsiktlig fel i programkoden.
- Beskrivning: Ändrade villkoret från amount <= 0 till < 0 i BidRules.cs för att kontrollera att CI-pipelinen upptäcker fel.
- Förväntat resultat: Ett bud på 0 kr ska avvisas.
- Faktisk resultat: valideringen accepterade ett bud på 0 kr.
- Testresultat: 27 enhetstester kördes, 26 godkändes och 1 misslyckades och testet Validate_ZeroBid_ShouldReturn-Error misslyckades.
- API- och Postman-testerna hoppades över.
- Testresultatet sparades som en artefakt trots felet.
- Orsak: Felaktigt jämförelsevillkor i programkoden.
- Åtgärd: Återställde villkoret till amount <= 0 och körde testerna igen.
- Slutresultat: Alla 27 enhetstester godkändes och samtliga tre CI-jobb lyckades.
- Branch: sarwar-ci-debug.
- Pull Request: #8 - stängd utan merge.






