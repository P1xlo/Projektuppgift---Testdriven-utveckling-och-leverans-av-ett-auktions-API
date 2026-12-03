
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

## AV-04 - Nollbud accepteras
- Beskrivning: Systemet accepterar ett bud med noll beloppet.
- Auktions-ID: 1   
- Testbud:   0 kr.
- Förväntat resultat: Budet ska nekas.
- Faktiskt resultat: 201 Created.

## AV-05 - Säljaren budar på egen auktion
- Beskrivning: Säljaren kan lägga bud på sin egen auktion.
- Auktions-ID: 1
- Säljar-ID: 1
- Budgivar-ID: 1  
- Testbud:   3000 kr.
- Förväntat resultat: Budet ska nekas.
- Faktiskt resultat: 201 Created.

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






