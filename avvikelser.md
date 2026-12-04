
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






