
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
- Resultat efter åtgärd: 400 Bad Requset.
- Status: Åtgärdad.

## AV-02 - Lika  stora bud accepteras
- Beskrivning: Systemet acceterar ett bud som är lika stort som det högsta budet.
- Auktions-ID: 1
- Befintligt högsta bud: 1500 kr.
- Testbud:   1500 kr.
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
- Testbud:   0 kr.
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
- Testbud:   3000 kr.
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
  - Testproblem: PATCH används iställett för post, vilket gav 405 Method Not Allowed.
  - Lösning: Ändrade till POST i API-testet.
  - AI-användning som stöd vid felsökning, skapande av integrationstest samt jag har själv granskat koden. 
- Status: Åtgärdad.


## AV-07 - Bud efter sluttiden accepteras
- Beskrivning: Systemet accepterar bud trots att auktionen har avslutats.
- Auktions-ID: 2
- Sluttid: 16:02:10 UTC. 
- Budets tid: 16:04:54 UTC.
- Testbud:   500 kr.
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






