# Testmanus – Simple Auctions API

Manuella testfall framtagna genom utforskande testning i Postman. Varje testfall har förutsättningar, testdata, steg och förväntat resultat. Faktiskt resultat antecknas vid genomförandet.

## Testomgång

| Fält | Värde |
|---|---|
| Datum | 2026-12-01 |
| Testare | Philip Sandberg |
| Version (commit) | `025347e` |
| Miljö | Lokal, `http://localhost:5000`, MySQL i Docker |
| Verktyg | Postman, samlingen `Simple Auctions` |

## Testomgång 2

| Fält | Värde |
|---|---|
| Datum | 2026-12-16 |
| Testare | Philip Sandberg |
| Version (commit) | `9cd1bb9` |
| Miljö | Lokal, API mot user10_tests (seed-data) |
| Verktyg | Postman, samlingen `Simple Auctions` |

## Testdata

| Användare | E-post | Lösenord | Roll |
|---|---|---|---|
| Säljare | `seller@example.test` | `DemoPassword123!` | Skapar auktioner |
| Köpare | `buyer@example.test` | `DemoPassword123!` | Lägger bud |

Auktion 1: skapad av säljaren, `endTime` = `2030-01-01T12:00:00Z`.

## Teckenförklaring

- **Status**: ✅ Godkänd · ❌ Avvikelse · ⏭️ Ej genomförd
- **Automatisera**: föreslagen testnivå för automatisering – *Enhet*, *Integration*, *API* eller *Manuell* (behålls manuellt)

---

## 1. Grundflöde

| ID | Testfall | Förutsättning | Steg och testdata | Förväntat | Faktiskt | Status | Automatisera |
|---|---|---|---|---|---|---|---|
| G-01 | Skapa användare | E-posten finns inte | `POST /api/users` `{"email":"seller@example.test","password":"DemoPassword123!"}` | 201, svar med `id` och `email`, ingen hash | 201, `id` och `email`, ingen hash | ✅ | API: AuthApiTests.Register_ValidUser_Returns201WithoutPasswordHash |
| G-02 | Logga in | G-01 klar | `POST /api/auth/login` med säljarens uppgifter | 200, sessionscookie sätts | 200, cookie sattes | ✅ | API: AuthApiTests.Login_ThenLogout_CheckLoginGoesFrom200To401 |
| G-03 | Kolla inloggning | Inloggad | `GET /api/auth/login` | 200, `authenticated: true` | 200, `authenticated: true` | ✅ | API: AuthApiTests.Login_ThenLogout_CheckLoginGoesFrom200To401 |
| G-04 | Skapa auktion | Inloggad som säljare | `POST /api/auctions` `{"name":"Gammal synt","description":"Fungerar fint","startPrice":500,"endTime":"2030-01-01T12:00:00Z"}` | 201, `Location`-header, svar med `id` | 201, auktion med `id` | ✅ | API: AuctionApiTests.CreateAuction_LoggedIn_Returns201AndCanBeFetched |
| G-05 | Lista auktioner | Minst en auktion finns | `GET /api/auctions` | 200, lista som innehåller auktionen | 200, auktionen finns i listan | ✅ | API: AuctionApiTests.ListAuctions_NotLoggedIn_Returns200 |
| G-06 | Visa auktion | Auktion 1 finns | `GET /api/auctions/1` | 200, `ended: false`, `currentPrice: null` om inga bud | 200, `ended: false` | ✅ | API: AuctionApiTests.PlaceBid_LoggedIn_Returns201AndUpdatesCurrentPrice |
| G-07 | Lägg bud | Inloggad som köpare | `POST /api/auctions/1/bids` `{"amount":100}` | 201, budet returneras | 201, budet returnerades | ✅ | API: AuctionApiTests.PlaceBid_LoggedIn_Returns201AndUpdatesCurrentPrice |
| G-08 | Visa bud | G-07 klar | `GET /api/auctions/1/bids` | 200, budet finns, högst först | 200, budet listas | ✅ | Integration |
| G-09 | Visa egen användare | Inloggad | `GET /api/users/{eget id}` | 200, `id` och `email` | 200, `id` och `email` | ✅ | API: AuthApiTests.GetOwnUser_LoggedIn_Returns200 |
| G-10 | Logga ut | Inloggad | `DELETE /api/auth/login` | 204, efteråt ger G-03 401 | 204, G-03 gav sedan 401 | ✅ | API: AuthApiTests.Login_ThenLogout_CheckLoginGoesFrom200To401 |

## 2. Felfall och åtkomst

| ID | Testfall | Förutsättning | Steg och testdata | Förväntat | Faktiskt | Status | Automatisera |
|---|---|---|---|---|---|---|---|
| F-01 | Skapa auktion ej inloggad | Utloggad | `POST /api/auctions` `{"name":"Test","endTime":"2030-01-01T12:00:00Z"}` | 401 | 401 | ✅ | API: AuctionApiTests.CreateAuction_NotLoggedIn_Returns401 |
| F-02 | Lägg bud ej inloggad | Utloggad | `POST /api/auctions/1/bids` `{"amount":100}` | 401 | 401 | ✅ | API: AuctionApiTests.PlaceBid_NotLoggedIn_Returns401 |
| F-03 | Fel lösenord | Användaren finns | `POST /api/auth/login` `{"email":"seller@example.test","password":"FelLosenord"}` | 401 | 401 | ✅ | API: AuthApiTests.Login_WrongPassword_Returns401 |
| F-04 | Dubblett användare | G-01 klar | `POST /api/users` med samma e-post | 409 | 409 | ✅ | API: AuthApiTests.Register_DuplicateEmail_Returns409 |
| F-05 | Kolla inloggning ej inloggad | Utloggad | `GET /api/auth/login` | 401 | 401 | ✅ | API: AuthApiTests.CheckLogin_NotLoggedIn_Returns401 |
| F-06 | Sluttid bakåt i tiden | Inloggad | `POST /api/auctions` `{"name":"Test","description":"Test","startPrice":100,"endTime":"2020-01-01T12:00:00Z"}` | 400 | 400 | ✅ | Enhet: AuctionRulesTests.Validate_EndTimeExactlyNow_ReturnsError |
| F-07 | Bud med tre decimaler | Inloggad | `POST /api/auctions/1/bids` `{"amount":10.555}` | 400 | 400 | ✅ | Enhet: BidTests.Validate_TooManyDecimals_ReturnsError |
| F-08 | Bud på okänd auktion | Inloggad | `POST /api/auctions/99999/bids` `{"amount":100}` | 404 | 404 | ✅ | API: AuctionApiTests.PlaceBid_UnknownAuction_Returns404 |
| F-09 | Visa annan användare | Inloggad som användare 1 | `GET /api/users/2` | 403 | 403 | ✅ | API: AuthApiTests.GetOtherUser_LoggedIn_Returns403 |

## 3. Gränsvärden

| ID | Testfall | Förutsättning | Steg och testdata | Förväntat | Faktiskt | Status | Automatisera |
|---|---|---|---|---|---|---|---|
| B-01 | Namn 200 tecken | Inloggad | `POST /api/auctions`, `name` med exakt 200 tecken | 201 | 201 | ✅ | Enhet |
| B-02 | Namn 201 tecken | Inloggad | `POST /api/auctions`, `name` med 201 tecken | 400 | 400 | ✅ | Enhet |
| B-03 | Tomt namn | Inloggad | `POST /api/auctions` `{"name":"","endTime":"2030-01-01T12:00:00Z"}` | 400 | 400 | ✅ | Enhet |
| B-04 | Största tillåtna belopp | Inloggad som köpare | `POST /api/auctions/1/bids` `{"amount":9999999999.99}` | 201 | 201 | ✅ | Integration |
| B-05 | Bud med två decimaler | Inloggad som köpare | `POST /api/auctions/1/bids` `{"amount":10.55}` | 201 | 201 | ✅ | Enhet |
| B-10 | Lösenord 7 tecken | E-posten finns inte | `POST /api/users` med lösenord `kort123` | 400 | 400 | ✅ | API: AuthApiTests.Register_PasswordShorterThan8Characters_Returns400. Enhet: UserRulesTests.Validate_Password7Characters_ReturnsError |
| B-11 | Lösenord 8 tecken | E-posten finns inte | `POST /api/users` med lösenord `lösen123` | 201 | 201 | ✅ | Enhet: UserRulesTests.Validate_Password8Characters_ReturnsNoError |

## 4. Misstänkta buggar

Förväntat resultat beskriver önskat beteende enligt våra auktionsregler. Avvikelser förs in i avsnitt 5.

| ID | Testfall | Förutsättning | Steg och testdata | Förväntat | Faktiskt | Status | Automatisera |
|---|---|---|---|---|---|---|---|
| X-01 | Negativt bud | Inloggad som köpare | `POST /api/auctions/1/bids` `{"amount":-50}` | 400 | 201, budet sparades | ❌ | Enhet |
| X-02 | Bud på 0 | Inloggad som köpare | `POST /api/auctions/1/bids` `{"amount":0}` | 400 | 201, budet sparades | ❌ | Enhet |
| X-03 | Lägre bud än nuvarande | Bud på 100 finns | `POST /api/auctions/1/bids` `{"amount":50}` | 400 | 201, budet sparades | ❌ | Enhet |
| X-04 | Säljaren budar på egen auktion | Inloggad som säljaren av auktionen | `POST /api/auctions/{id}/bids` `{"amount":500}` | 400 eller 403 | 201, budet sparades | ❌ | Enhet |
| X-05 | För stort bud | Inloggad som köpare | `POST /api/auctions/1/bids` `{"amount":99999999999}` | 400 | 500 Internal Server Error | ❌ | Enhet + Integration |
| X-06 | Bud efter sluttid | Auktion med `endTime` om 30 s, vänta tills den passerat, inloggad som köpare | `POST /api/auctions/{id}/bids` `{"amount":100}` och sedan `GET /api/auctions/{id}` | 400, budet räknas inte som vinnare | 201, sent bud räknas som vinnare (`ended: true`) | ❌ | Enhet: BidTests.CheckTime_AtEndTime_ReturnsError. API: AuctionApiTests.PlaceBid_AfterEndTime_Returns400 |

## 5. Avvikelser

### AV-01: Negativa bud godtas

| Fält | Värde |
|---|---|
| Testfall | X-01 |
| Upptäckt | 2026-12-01, av Philip Sandberg |
| Allvarlighet | Hög |
| Förväntat | 400, budet avvisas |
| Faktiskt | 201, budet sparas |
| Felet ligger i | Kod. `BidRules.Validate` kontrollerar bara antal decimaler. |
| Krav som berörs | Budregler i `Rules/AuctionRules.md` |
| Åtgärd | Rättas med TDD |
| Regressionstest | `BidTests.Validate_InvalidAmount_ReturnsError` (-1, -100) |
| Status | Rättad |

### AV-02: Bud på 0 godtas

| Fält | Värde |
|---|---|
| Testfall | X-02 |
| Upptäckt | 2026-12-01, av Philip Sandberg |
| Allvarlighet | Hög |
| Förväntat | 400, budet avvisas |
| Faktiskt | 201, budet sparas |
| Felet ligger i | Kod. Samma orsak som AV-01. |
| Krav som berörs | Budregler i `Rules/AuctionRules.md` |
| Åtgärd | Rättas med TDD |
| Regressionstest | `BidTests.Validate_InvalidAmount_ReturnsError` (0), verifierad med avsiktlig feländring (PR #17) |
| Status | Rättad |

### AV-03: Bud lägre än nuvarande högsta godtas

| Fält | Värde |
|---|---|
| Testfall | X-03 |
| Upptäckt | 2026-12-01, av Philip Sandberg |
| Allvarlighet | Hög |
| Förväntat | 400, budet avvisas |
| Faktiskt | 201, budet sparas |
| Felet ligger i | Kod. `BidRepository.Create` jämför inte med högsta bud. |
| Krav som berörs | Budregler i `Rules/AuctionRules.md` |
| Åtgärd | Rättas med TDD |
| Regressionstest | `BidTests.ValidateNextBid_NotHigherAmount_ReturnsError`, `BidTests.NextBid_JustBelow_ReturnsError` |
| Status | Rättad |

### AV-04: Säljaren kan buda på egen auktion

| Fält | Värde |
|---|---|
| Testfall | X-04 |
| Upptäckt | 2026-12-01, av Philip Sandberg |
| Allvarlighet | Medel |
| Förväntat | 400 eller 403 |
| Faktiskt | 201, budet sparas |
| Felet ligger i | Kod. Ingen kontroll av `seller_id` mot `buyer_id`. |
| Krav som berörs | Budregler i `Rules/AuctionRules.md` |
| Åtgärd | Säljarens ID jämförs med budgivarens före lagring |
| Regressionstest | `BidTests.ValidateSellerBid_ReturnsExpectedResult`, `BidRepositoryTests.Create_SellerCannotBidOnOwnAuction_ReturnsError` |
| Status | Rättad |

### AV-05: För stort belopp ger serverfel

| Fält | Värde |
|---|---|
| Testfall | X-05 |
| Upptäckt | 2026-12-01, av Philip Sandberg |
| Allvarlighet | Medel |
| Förväntat | 400 med felmeddelande |
| Faktiskt | 500 Internal Server Error, databasen avvisar värdet |
| Felet ligger i | Kod. Kolumnen är `DECIMAL(12,2)` och beloppet valideras inte mot maxvärdet. |
| Krav som berörs | Budregler i `Rules/AuctionRules.md` |
| Åtgärd | `BidRules.Validate` avvisar belopp över 9 999 999 999,99 kr före databasskrivning. |
| Regressionstest | `BidTests.Validate_AboveMaximumAmount_ReturnsError`, `BidTests.Validate_MaximumAmount_ReturnsNull`, `BidRepositoryTests.Create_AboveMaximumAmount_ReturnsErrorWithoutSaving` |
| Status | Rättad |

### AV-06: Bud godtas efter sluttid

| Fält | Värde |
|---|---|
| Testfall | X-06 |
| Upptäckt | 2026-12-01, av Philip Sandberg |
| Allvarlighet | Hög |
| Förväntat | 400, auktionen är avslutad |
| Faktiskt | 201, och det sena budet räknas som vinnare |
| Felet ligger i | Kod. `BidRepository.Create` kontrollerar inte `end_time`. |
| Krav som berörs | Budregler i `Rules/AuctionRules.md` |
| Åtgärd | Rättas med TDD |
| Regressionstest | `BidTests.CheckTime_AtEndTime_ReturnsError`, `BidTests.CheckTime_AfterEndTime_ReturnsError`, `BidRepositoryTests.Create_EndedAuction_ReturnsError`, `AuctionApiTests.PlaceBid_AfterEndTime_Returns400` |
| Status | Rättad |

### AV-07: Budreglerna finns på två ställen och säger olika saker

| Fält | Värde |
|---|---|
| Upptäckt | 2026-12-16, vid granskning av kod mot regler |
| Allvarlighet | Medel |
| Förväntat | En regel: nytt bud minst 1 kr högre (`AuctionRules.md`), testad där den används |
| Faktiskt | `BidRules.ValidateNextBid` godkände höjningar under 1 kr (100,01 efter 100), och `BidRepository` hade egen kod för höjning och sluttid. Enhetstesterna testade alltså inte koden som kördes. |
| Felet ligger i | Kod (dubblerad logik, avvikelse mellan regler och kod) |
| Krav som berörs | Budgivning: minst 1 kr högre. Sluttid |
| Åtgärd | `BidRepository` använder `BidRules` för sluttidskontroll och budregler. `ValidateNextBid` kräver minst 1 kr höjning. |
| Regressionstest | `BidTests.ValidateNextBid_NotHigherAmount_ReturnsError`, `BidRepositoryTests.Create_NextBidLessThanOneKrHigher_ReturnsError`, `BidRepositoryTests.Create_NextBidExactlyOneKrHigher_SavesToDatabase`, `AuctionApiTests.PlaceBid_AfterEndTime_Returns400` |
| Status | Rättad |

### AV-08: Auktioner kunde inte skapas i utvecklingsdatabasen

| Fält | Värde |
|---|---|
| Upptäckt | 2026-12-15, vid granskning av databasen i DBeaver |
| Allvarlighet | Hög |
| Förväntat | `POST /api/auctions` skapar en auktion (201) |
| Faktiskt | `user10` hade kolumnerna `description` (NOT NULL), `start_price` och `is_admin`, som saknades i `schema.sql` och koden. Att skapa en auktion gav 500 |
| Felet ligger i | Schema och kod: databasen och repot stämde inte överens |
| Krav som berörs | Skapa auktion: beskrivning, startpris och sluttid |
| Åtgärd | Kolumnerna lades till i `schema.sql`, seed-data, modell, DTO och repository. Valideringen flyttades till `AuctionRules` |
| Regressionstest | `AuctionRulesTests`, `AuctionTests.Create_PersistsAuctionAndReturnsItsId`. Manuellt mot `user10` 2026-12-16: giltig auktion 201, utan beskrivning 400, startpris 0 400 |
| Status | Rättad |

### AV-09: Två samtidiga lika stora bud kunde båda godtas

| Fält | Värde |
|---|---|
| Upptäckt | 2026-12-18, vid granskning av `BidRepository.Create` mot reglerna |
| Allvarlighet | Medel |
| Förväntat | Av två samtidiga bud på samma belopp godtas ett. Det andra avvisas eftersom det inte är minst 1 kr högre |
| Faktiskt | `Create` läste högsta budet och sparade det nya utan transaktion. Båda anropen kunde läsa samma högsta bud och båda bud sparas |
| Felet ligger i | Kod: ingen låsning mellan kontroll och insättning |
| Krav som berörs | Budgivning: minst 1 kr högre än nuvarande högsta bud |
| Åtgärd | `Create` körs i en transaktion och låser auktionsraden med `SELECT ... FOR UPDATE` (PR #34). Nästa bud väntar tills det första är sparat |
| Regressionstest | `ConcurrencyTests.PlaceBid_ConcurrentEqualBids_OnlyOneSucceeds` |
| Status | Rättad |

## 6. Observationer

- ~~Lösenord saknar minimilängd, så `"a"` godtas.~~ Åtgärdat 2026-12-17: lösenord kräver nu 8–128 tecken (regel 8 i `AuctionRules.md`).
- `GET /api/auctions` - Historisk observation från testomgång 1: `GET /api/auctions` listade avslutade auktioner utan status. Funktionen har sedan ändrats. Den nya listningen testas i testomgång 3 och automatiseras i API-testerna.
- Ingen begränsning av antalet misslyckade inloggningsförsök.
- Inloggning mot en användare vars lösenordshash är ogiltig ger 500 i stället för 401. Upptäckt i testomgång 2 mot seed-data. Låg allvarlighet: uppstår bara vid felaktig data i databasen.

## 7. Vad den manuella testningen tillförde

**Vad utforskandet hittade**
README:n anger bara en budregel, belopp får max ha två decimaler. Genom att testa negativa belopp, noll, lägre än nuvarande bud etc hittades sex avvikelser (AV-01 - AV-06). Ingen av de framgick i specifikationen. De visar istället vad specifikationen saknar.

**Vad som var svårt manuellt**
Tidsberoende fall som X-06 kräver att man väntar på att sluttiden passerar och resultatet beror på exakt timing. Fall som kräver olika inloggade användare blev omständiga, eftersom man var tvungen att logga ut och in mellan stegen. Samtidiga bud är väldigt svårt att testa för hand och därför inte genomförts. De här fallen passar bättre för automatisering.

**Vad som automatiseras och vad som förblir manuellt**
Statuskoder, åtkomstkontroll och budregler upprepas vid varje ändring och automatiseras på API- och enhetsnivå. Manuellt behåller vi utforskande sessioner när ny funktionalitet läggs till.


## 8. Testomgång 2: omtest av avvikelser

Datum: 2026-12-16. Version: `9cd1bb9`. API mot `user10_tests` med känd seed-data.
Användare registrerades för omgången (`omtest-seller@example.test`, `omtest-buyer@example.test`).

| ID | Testfall | Testdata | Förväntat | Faktiskt | Status |
|---|---|---|---|---|---|
| X-01 | Negativt bud | Auktion 1, `-50` | 400 | 400 | ✅ |
| X-02 | Bud på 0 | Auktion 1, `0` | 400 | 400 | ✅ |
| X-03 | Lägre bud än nuvarande | Auktion 2 (högsta 150), `50` | 400 | 400 | ✅ |
| X-04 | Säljaren budar på egen auktion | Ny auktion, säljaren inloggad, `500` | 400 | 201 | ❌ |
| X-05 | För stort bud | Auktion 1, `99999999999` | 400 | 500 | ❌ |
| X-06 | Bud efter sluttid | Auktion 3 (avslutad), `300` | 400 | 400 | ✅ |
| B-08 | Mindre än 1 kr högre | Auktion 2 (högsta 150), `150.99` | 400 | 400 | ✅ |
| B-09 | Exakt 1 kr högre | Auktion 2 (högsta 150), `151` | 201 | 201 | ✅ |
| – | Regression: mappen Felfall | Se avsnitt 2 | Oförändrat | Samma statuskoder som omgång 1 (401, 401, 401, 409, 400, 400, 404, 403) | ✅ |

## 9. Testomgång 3: listning, budgivning och mina bud

Datum: 2026-12-17. Verktyg: Postman, samlingen `Simple Auctions`.
L-01 och L-02 testades mot `user10`, övriga mot `user10_tests` med seed-data.

| ID | Testfall | Anrop | Förväntat | Faktiskt | Status | Automatisera |
|---|---|---|---|---|---|---|
| L-01 | Lista alla auktioner | `GET /api/auctions` | 200. Raderna innehåller `status` och `ended`, sorterade på sluttid stigande | Som förväntat | ✅ | `AuctionApiTests.ListAuctions_NotLoggedIn_Returns200` |
| L-02 | Filtrera pågående auktioner | `GET /api/auctions?status=active` | 200. Alla rader har `status: "active"` | Som förväntat | ✅ | `AuctionApiTests.ListAuctions_StatusActive_ReturnsOnlyActiveAuctions` |
| L-03 | Filtrera avslutade auktioner | `GET /api/auctions?status=ended` | 200. Alla rader har `status: "ended"` | Som förväntat | ✅ | `AuctionApiTests.ListAuctions_StatusEnded_ReturnsOnlyEndedAuctions` |
| L-04 | Sortera startpris fallande | `GET /api/auctions?sortBy=startPrice&sortDirection=desc` | 200. Startpris 100, 100, 50, 50 | Som förväntat | ✅ | `AuctionApiTests.ListAuctions_SortByStartPriceDescending_ReturnsHighestPriceFirst` |
| L-05 | Ogiltig status | `GET /api/auctions?status=unknown` | 400 | 400 | ✅ | `AuctionApiTests.ListAuctions_InvalidStatus_Returns400` |
| BP-01 | Lägga giltigt bud | `POST /api/auctions/1/bids` `{"amount":100}` | 201 | 201 | ✅ | `AuctionApiTests.PlaceBid_LoggedIn_Returns201AndUpdatesCurrentPrice` |
| BP-02 | Hämta budhistorik | `GET /api/auctions/2/bids` | 200 | 200 | ✅ | `BidRepositoryTests.GetByAuction_ReturnsBids` |
| BP-03 | Bud under startpris | Auktion 1 (startpris 50), `{"amount":49}` | 400 | 400 | ✅ | `BidTests.ValidateFirstBid_BelowStartPrice_ReturnsError` |
| BP-04 | Bud under högsta bud | Auktion 2 (högsta 150), `{"amount":140}` | 400 | 400 | ✅ | `BidRepositoryTests.Create_NextBidLessThanOneKrHigher_ReturnsError` |
| BP-05 | Bud minst 1 kr högre | Auktion 2 (högsta 150), `{"amount":151}` | 201 | 201 | ✅ | `BidRepositoryTests.Create_NextBidExactlyOneKrHigher_SavesToDatabase` |
| BP-06 | Bud efter sluttid | Auktion 3, `{"amount":300}` | 400 | 400 | ✅ | `AuctionApiTests.PlaceBid_AfterEndTime_Returns400` |
| BP-07 | Mina bud, utloggad | `GET /api/auctions/my-bids` | 401 | 401 | ✅ | `AuctionApiTests.MyBids_NotLoggedIn_Returns401` |
| BP-08 | Mina bud, inloggad utan bud | `GET /api/auctions/my-bids` | 200 `[]` | 200 `[]` | ✅ | Manuellt. `BidRepositoryTests.GetAuctionsByBuyer` testar köpare med bud |

## 10. Testomgång 4: driftsatt API

Datum: 2026-12-17. Version: `73f075c`. API: https://simple-auctions-jzv0.onrender.com (`user10_prod`).
Användare: `demo-seller@example.test`, `demo-buyer@example.test`.

| ID | Testfall | Testdata | Förväntat | Faktiskt | Status |
|---|---|---|---|---|---|
| D-01 | För kort lösenord | `abc1234` | 400 | 400 | ✅ |
| D-02 | Registrera säljare och köpare | lösenord 11 tecken | 201 | 201 | ✅ |
| D-03 | Mina bud, utloggad | – | 401 | 401 | ✅ |
| D-04 | Skapa auktion | startpris 100 | 201 | 201 | ✅ |
| D-05 | Säljaren budar på egen auktion (AV-04) | 150 | 400 | 400 | ✅ |
| D-06 | Bud under startpris | 99 | 400 | 400 | ✅ |
| D-07 | Bud på startpris | 100 | 201 | 201 | ✅ |
| D-08 | Höjning under 1 kr (AV-07) | 100.99 | 400 | 400 | ✅ |
| D-09 | För stort belopp (AV-05) | 10000000000 | 400 | 400 | ✅ |
| D-10 | Mina bud, inloggad köpare | – | 200, auktionen med | 200, auktionen med | ✅ |
| D-11 | Lista pågående | `?status=active` | 200, `status: "active"` | 200, som förväntat | ✅ |

Alla rättningar som verifierats lokalt och i CI fungerar även i den driftsatta miljön.

## 11. Avbrutna auktioner och samtidighet – automatiserade tester

| ID | Testfall | Förutsättning | Testdata | Förväntat | Faktiskt | Automatisera |
|---|---|---|---|---|---|---|
| AB-01 | Lista avbrutna auktioner | Auktion 1 har avbrutits | `status=cancelled` | Listan innehåller auktion 1 | Godkänt | `AuctionApiTests.ListAuctions_StatusCancelled_ReturnsCancelledAuction` |
| AB-02 | Status efter sluttid | Auktionen är avbruten och sluttiden har passerat | `Ended=true`, `CancelledAt` har värde | Status är `cancelled` | Godkänt | `AuctionListItemDtoTests.Status_WhenCancelledAndEnded_ReturnsCancelled` |
| AB-03 | Samtidiga lika stora bud (AV-09) | Auktion 1 är pågående utan bud | Två bud på 100 kr samtidigt | Endast ett bud accepteras | Godkänt | `ConcurrencyTests.PlaceBid_ConcurrentEqualBids_OnlyOneSucceeds` |
| AB-04 | Bud på avbruten auktion | Auktion 1 har avbrutits | Bud på 100 kr | Avvisas, inget bud sparas | Godkänt | `ConcurrencyTests.Create_CancelledAuction_ReturnsErrorWithoutSaving` |

AB-04 ersatte ett tidigare test där avbrytning och bud kördes samtidigt. Det testet godkändes
oavsett om budet sparades eller inte och kunde därför inte upptäcka något fel. Vad som händer
vid exakt samtidig avbrytning och budgivning står under kända begränsningar i testplanen.

## 12. Testomgång 5: admin, egna auktioner och vinnare

Datum: 2026-12-19. Version: grenen `feature/admin-avbryt`. Verktyg: Postman mot `user10` (lokalt API) och automatiserade tester mot `user10_tests`.
Förutsättning för AD-fallen: en registrerad användare som gjorts till administratör med
`UPDATE users SET is_admin = 1 WHERE email = '...'`, en vanlig inloggad användare och en pågående auktion.

| ID | Testfall | Förutsättning | Anrop och testdata | Förväntat | Faktiskt | Status | Automatisera |
|---|---|---|---|---|---|---|---|
| AD-01 | Avbryta utan inloggning | Utloggad | `POST /api/auctions/1/cancel` | 401 | 401 | ✅ | `AdminApiTests.Cancel_NotLoggedIn_Returns401` |
| AD-02 | Avbryta som vanlig användare | Inloggad, inte admin | `POST /api/auctions/1/cancel` | 403, auktionen pågår fortfarande | 403, status fortfarande `active` | ✅ | `AdminApiTests.Cancel_LoggedInNotAdmin_Returns403` |
| AD-03 | Admin avbryter pågående auktion | Inloggad admin, auktion med bud | `POST /api/auctions/2/cancel`, sedan `GET /api/auctions/2` | 200. Status `cancelled`, `winnerId` null, buden finns kvar | 200, status `cancelled`, `winnerId` null, buden kvar | ✅ | `AdminApiTests.Cancel_AdminOngoingAuction_Returns200AndStatusCancelled`, `AuctionRulesTests.ValidateCancel_OngoingAuction_ReturnsNull` |
| AD-04 | Avbryta en redan avbruten auktion | AD-03 klar | `POST /api/auctions/2/cancel` igen | 409 | 409 | ✅ | `AdminApiTests.Cancel_AdminAlreadyCancelled_Returns409`, `AuctionRulesTests.ValidateCancel_AlreadyCancelled_ReturnsError` |
| AD-05 | Avbryta en avslutad auktion | Inloggad admin | `POST /api/auctions/3/cancel` | 409 | 409 | ✅ | `AdminApiTests.Cancel_AdminEndedAuction_Returns409`, `AuctionRulesTests.ValidateCancel_EndedAuction_ReturnsError` (vid och efter sluttid) |
| AD-06 | Avbryta okänd auktion | Inloggad admin | `POST /api/auctions/99999/cancel` | 404 | 404 | ✅ | `AdminApiTests.Cancel_AdminUnknownAuction_Returns404` |
| AD-07 | Bud på avbruten auktion | AD-03 klar, inloggad köpare | `POST /api/auctions/2/bids` `{"amount":500}` | 400, inget bud sparas | 400, inget bud sparat | ✅ | `AdminApiTests.PlaceBid_CancelledAuction_Returns400` |
| EA-01 | Egna auktioner utan inloggning | Utloggad | `GET /api/auctions/mine` | 401 | 401 | ✅ | `MyAuctionsApiTests.MyAuctions_NotLoggedIn_Returns401` |
| EA-02 | Egna auktioner, alla statusar | Säljaren har pågående och avslutade auktioner, med och utan bud | `GET /api/auctions/mine` | 200. Alla säljarens auktioner med rätt `status` | 200, pågående och avslutade auktioner med rätt status | ✅ | `MyAuctionsApiTests.MyAuctions_Seller_ReturnsOngoingAndEndedWithAndWithoutBids` |
| EA-03 | Andras auktioner visas inte | Inloggad användare med en egen auktion | `GET /api/auctions/mine` | 200. Bara den egna auktionen | 200, bara den egna auktionen | ✅ | `MyAuctionsApiTests.MyAuctions_OtherUser_ReturnsOnlyOwnAuctions` |
| V-01 | Vinnare, avslutad med bud | Auktion 3 (bud 200 av köpare 2) | `GET /api/auctions/3` | `winnerId` 2, `currentPrice` 200 | `winnerId` satt till högsta budgivaren | ✅ | `AuctionApiTests.GetAuction_EndedWithBids_ReturnsHighestBidderAsWinner` |
| V-02 | Ingen vinnare utan bud | Auktion 4 | `GET /api/auctions/4` | `winnerId` null | `winnerId` null | ✅ | `AuctionApiTests.GetAuction_EndedWithoutBids_HasNoWinner` |
| V-03 | Ingen vinnare före sluttid | Auktion 2 (pågående, högsta bud 150) | `GET /api/auctions/2` | `winnerId` null, `currentPrice` 150 | `winnerId` null, `currentPrice` satt | ✅ | `AuctionApiTests.GetAuction_OngoingWithBids_HasNoWinnerYet` |

Auktionsnumren ovan gäller seed-datan i `user10_tests`. I Postman mot `user10` användes motsvarande auktioner där.
Avslutade auktioner för AD-05, EA-02 och V-01–V-02 skapades med en sluttid några minuter fram och testades när sluttiden passerat,
eftersom API:et inte tillåter sluttid i dåtid (F-06).

**Resultat:** 13 av 13 testfall gav förväntat resultat.

**Observation (miljö):** Postman sparade inte sessionskakan automatiskt i den lokala Git-workspacen, så anrop efter
inloggning gav 401. Kakan skickades i stället manuellt som header (`Cookie: SimpleAuctions.Session=...`).
Felet låg i verktyget, inte i API:et: samma flöden går igenom i de automatiserade API-testerna.

