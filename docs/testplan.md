# Testplan - Simple Auctions


## 1. Syfte och omfattning
### Syfte
Simple Auctions är ett REST-API för en engelsk auktion där användare kan skapa auktioner för objekt de vill ha sålt. Högsta giltiga bud vinner när sluttiden har passerat.

Testarbetet ska visa att:
- auktionsreglerna följs, så att rätt person vinner till rätt pris
- endast behöriga användare kan skapa auktioner, lägga bud och utföra administrativa åtgärder.
- API:et svarar med korrekta statuskoder och inte kraschar vid felaktig indata
- data sparas och hämtas korrekt i databasen
- nya ändringar inte förstör befintlig funktionalitet

### Omfattning
Följande ingår i testningen:
- Registrering, inloggning och utloggning
- Skapa auktion med beskrivning, startpris och sluttid
- Lista, filtrera och sortera auktioner samt visa enskild auktion med budhistorik
- Lägga bud enligt budreglerna
- Avslut av auktion och utseende av vinnare
- Egna auktioner och auktioner användaren har budat på
- Behörighet för gäst, användare och administratör
- Kontroll av det driftsatta API:et efter leverans

## 2. Risker och prioritering

Riskerna bedöms utifrån sannolikhet och konsekvens. Högst prioritet har risker som påverkar vem som vinner och till vilket pris, eftersom det är programmets huvudfunktion.

| ID | Risk | Konsekvens | Sannolikhet | Prioritet | Hantering |
|---|---|---|---|---|---|
| R-01 | Ogiltiga bud godtas (negativa, noll, lägre än nuvarande) | Fel vinnare eller fel slutpris | Hög – inträffat (AV-01–AV-03) | Hög | Enhetstester av budregler, TDD vid rättning |
| R-02 | Bud godtas efter sluttid | Sent bud vinner, orättvist resultat | Hög – inträffat (AV-06) | Hög | Enhetstester där tiden skickas in som parameter, API-test av sent bud |
| R-03 | Säljare budar på egen auktion | Priset drivs upp på konstgjord väg | Hög – inträffat (AV-04) | Hög | Enhetstest av regeln, API-test |
| R-04 | Obehörig åtkomst (ej inloggad, fel användare, ej admin) | Användare gör sådant de inte får | Medel | Hög | API-tester av 401/403 för skyddade endpoints, bland annat admin-avbrytning (AD-01, AD-02), egna auktioner (EA-01) och `/my-bids` |
| R-05 | Samtidiga bud hanteras fel | Två bud med samma belopp godtas, eller ett lägre bud vinner | Medel – inträffat (AV-09) | Hög | Transaktion med radlås i `BidRepository.Create`, integrationstest AB-03 |
| R-06 | Ogiltig indata ger serverfel | 500 i stället för tydligt fel, dålig användarupplevelse | Hög – inträffat (AV-05) | Medel | Gränsvärdestester på enhets- och integrationsnivå |
| R-07 | Fel vinnare eller pris vid avslut | Felaktigt resultat | Låg | Hög | API-tester av vinnare mot seed-data (V-01–V-03) och för avbruten auktion (AD-03) |
| R-08 | Lösenord eller connection string checkas in | Databasen kan nås av obehöriga | Låg | Hög | Secrets i user-secrets/GitHub Secrets, granskning |
| R-09 | Fel i driftsatt miljö (konfiguration, databas) | API:et fungerar lokalt men inte i molnet | Medel | Medel | Kontroll av driftsatt API efter leverans |

**Prioritering:** R-01 till R-03 hanteras först eftersom de redan har inträffat och påverkar huvudfunktionerna direkt.


## 3. Teststrategi
### 3.1 Manuell och utforskande testning
Nya funktioner utforskas manuellt i Postman innan de automatiseras. Vi använder ekvivalensklasser och gränsvärden för att pröva både giltiga och ogiltiga anrop. Testfall, förväntat resultat och faktiskt resultat dokumenteras i `testmanus.md`. Den första utforskande testomgången hittade sex avvikelser (AV-01-AV-06) som inte framgick av specifikationen och som nu styr vilka automatiserade tester vi skriver först. Manuellt behålls även bedömning av felmeddelanden och kontroll av det driftsatta API:et.

### 3.2 Enhetstester
Budregler och validering testas isolerat med xUnit. Tid skickas in som parameter (`CheckTime(now, endTime)`, `AuctionRules.Validate(..., now)`), så att gränsfall exakt vid sluttiden kan testas utan att vänta. Moq används i API-testerna `Login_SeedUserWithMockedHasher_Returns200` och `MyAuctionsApiTests` för att ersätta lösenordshashningen. Då kan seed-användarna, som saknar riktiga lösenordshashar, logga in, och inloggningslogiken testas isolerat från hashningen. Då kan reglerna testas snabbt och isolerat, även exakt vid sluttiden.

### 3.3 Integrationstester
Integrationstester behövs för att vissa fel bara uppstår mot en riktig databas, till exempel kolumngränser (AV-05), unika index och samtidiga bud (AV-09, `ConcurrencyTests`).

### 3.4 API-tester
API-testerna (`AuthApiTests`, `AuctionApiTests`, `AdminApiTests`, `MyAuctionsApiTests`) startar hela API:et i minnet med
`WebApplicationFactory` och skickar riktiga HTTP-anrop mot det. De körs mot testdatabasen,
som återställs före varje test med `TestDatabase.ResetAsync()`. Testerna verifierar
statuskoder, svar och dataeffekter samt inloggning, utloggning och tillåten respektive nekad
åtkomst för varje skyddad endpoint. Behörighet testas på den här nivån eftersom det är först
här som hela kedjan med session, cookie och endpoint är med. Testfallen bygger på testmanusen
från den manuella testningen, och API-testerna hänvisar i kommentarer till testfallets ID.

### 3.5 TDD
Ny funktionalitet och buggrättningar utvecklas testdrivet: först ett test som misslyckas, sedan minsta kod som får testet att gå igenom, därefter refaktorering. Exempel: lösenordslängden (PR #26), där testerna för 7 och 8 tecken skrevs och var röda innan `UserRules` ändrades, samt admin-avbrytning och egna auktioner, där regel, röda tester och kod ligger i separata commits i den ordningen. Alla delar har inte gjorts testdrivet: filtreringen och den första versionen av avbrytningen skrevs före testerna. För att kontrollera att testerna faktiskt upptäcker fel gjorde vi också en avsiktlig feländring (PR #17), se avsnitt 6.

## 4. Testmiljö och testdata

### Testmiljöer
| Miljö | Används till | Databas | Status |
|---|---|---|---|
| Lokal utveckling | `dotnet run`, manuell testning i Postman | `user10` på kursens MySQL-server | I bruk |
| Lokal testkörning | `dotnet test SimpleAuctions.slnx` | `user10_tests` på kursens MySQL-server | I bruk |
| CI | Automatiska tester vid push och pull request | MySQL-container i GitHub Actions | I bruk |
| Driftsatt | Kontroll efter leverans (smoke test och Postman) | `user10_prod` på kursens server, API på Render | I bruk |

Automatiserade tester körs aldrig mot utvecklingsdatabasen.

### Testdatabas
Integrationstesterna använder hjälpklassen `TestDatabase`. Före testerna tar
`TestDatabase.ResetAsync()` bort alla tabeller i testdatabasen, skapar dem från
`Database/schema.sql` och laddar känd testdata från `Database/seed-test.sql`.
Varje test startar därmed från samma utgångsläge, och testdatabasen följer alltid
repots schema.

Två skydd gör testkörningen säker och stabil:
- **Rätt databas:** testerna vägrar köra om databasnamnet inte slutar på `_tests`.
  Det är viktigt eftersom samma databaskonto har full behörighet även på
  utvecklingsdatabasen.
- **Ingen parallellkörning:** alla databastester ligger i xUnit-collectionen
  `Database`, som körs en i taget. Annars kan en återställning ske mitt i ett annat
  test och ge slumpmässigt röda resultat.

### Testdata
All testdata är påhittad och använder fasta datum (2030 för pågående och 2020 för
avslutade auktioner), så att resultaten inte ändras över tid.

| Data i `seed-test.sql` | Syfte |
|---|---|
| Säljare (`seller@example.test`) | Skapar auktioner, testar att säljare inte får buda på egen auktion |
| Köpare 1 och 2 | Budar mot varandra, testar höjningsregel och vinnare |
| Användare utan aktivitet | Testar tomma listor |
| Pågående auktion utan bud | Första bud |
| Pågående auktion med bud | Höjningsregel |
| Avslutad auktion med bud | Vinnare och slutpris |
| Avslutad auktion utan bud | Ingen vinnare |
| Administratör (`admin@example.test`, `is_admin = 1`) | Dokumenterar admin-flaggan i känd testdata |

Avbrutna auktioner skapas i testet med `Cancel()` eller via API:et, så att övriga tester
behåller fyra auktioner med känd status. Tester som loggar in registrerar oftast egna användare
via API:et, eftersom seed-datan inte innehåller giltiga lösenordshashar. Admin-testerna gör den
registrerade användaren till administratör med `TestDatabase.MakeAdminAsync`. När seed-användarna
själva behövs ersätts lösenordskontrollen med en mock.

### Konfiguration
Anslutningsuppgifter hanteras utanför källkoden:
- API:et lokalt: user-secrets (`ConnectionStrings:AuctionDatabase`).
- Testerna lokalt: miljövariabeln `ConnectionStrings__AuctionDatabase`.
- CI: GitHub Secrets. Driftsatt API: miljövariabler i Render.

Instruktioner finns i README.

## 5. CI/CD

Pipelinen finns i `.github/workflows/ci.yml` och körs med GitHub Actions vid varje
push och pull request mot `dev` och `main`. Den består av fyra jobb: Bygg och testa, Dependency gate och CodeQL körs parallellt, och Driftsätt till Render körs efter att de två första är godkända. Resultatet syns längst ner i varje pull request och under fliken Actions.

| Jobb | Innehåll | Syfte | Stoppar? |
|---|---|---|---|
| Bygg och testa | `dotnet build` och `dotnet test SimpleAuctions.slnx` mot en MySQL-container (`ci_tests`) | Fångar kompileringsfel och verifierar regler, validering och databasåtkomst | Ja, vid fel |
| Dependency gate | `dotnet list package --vulnerable --include-transitive` | Stoppar leverans av sårbara beroenden | Ja, vid High eller Critical |
| Statisk kodanalys | CodeQL för C# | Hittar fel och säkerhetsproblem utan att köra koden | Nej, fynd rapporteras under Security |
| Driftsätt till Render | Deploy hook, väntan på ny version via `/version`, smoke test mot `/` och `/api/auctions` | Levererar och verifierar godkänd version. Körs endast vid push till `main` efter Bygg och testa och Dependency gate | Ja, vid misslyckat smoke test |

Enhetstester och integrationstester körs i samma steg. Integrationstesterna använder
samma `TestDatabase` som lokalt: tabellerna skapas från `Database/schema.sql` och fylls
med `Database/seed-test.sql`. CI testar därmed alltid repots schema, oberoende av
kursens server.

### Testresultat
Testresultaten sparas som TRX-fil i artefakten `test-results` och visas som tabell under
Checks i varje pull request. Därmed kan resultaten granskas i efterhand.

### Regel för dependency gate
Leveransen stoppas om något beroende, direkt eller transitivt, har en känd sårbarhet
med allvarlighetsgrad High eller Critical. Low och Moderate loggas men stoppar inte
leveransen. Gränsen är vald så att allvarliga risker alltid blockeras, medan mindre fynd
inte stoppar arbetet utan bedöms manuellt.

### Verifiering av dependency gate
Regeln verifierades i en testgren där paketet `Newtonsoft.Json 12.0.1`, som har en känd
sårbarhet med nivå High, lades till med flit (PR #16, stängd utan merge). Jobbet
Dependency gate stoppade leveransen medan övriga kontroller gick igenom.

![PR med endast Dependency gate rött](bilder/dependency-gate-pr.png)
![Logg: sårbart paket och stopp enligt regeln](bilder/dependency-gate-logg.png)

### Secrets och konfiguration
- **CI-databasen** är en container som skapas och raderas vid varje körning. Lösenordet
  i workflow-filen skyddar därför ingen data och är ingen hemlighet.
- **Riktiga anslutningsuppgifter** (kursens server, molntjänsten) finns aldrig i
  repositoryt. De sätts med user-secrets och miljövariabler lokalt, och med GitHub
  Secrets och molntjänstens miljövariabler vid driftsättning.

### Driftsättning
API:et driftsätts på Render (gratisnivå, Frankfurt) som Docker-container och använder
databasen `user10_prod` på kursens server. Connection string finns som miljövariabel i
Render, och deploy hook som GitHub Secret. Render valdes eftersom det inte kräver
kreditkort. Gratisnivån somnar efter 15 minuter utan trafik, vilket hanteras med upp till
10 minuters väntan och lång timeout i pipelinen.

Första automatiska driftsättningen (körning #20) visar att Render körde den gamla versionen
tills pipelinen startade publiceringen, och att smoke testet godkändes mot den nya.

![Pipeline med driftsättning efter godkända kontroller](bilder/driftsattning-actions.png)
![Väntan på ny version och smoke test](bilder/driftsattning-logg.png)
![/version visar samma commit som körningen](bilder/driftsattning-version.png)

Senaste driftsättningen (körning #61, PR #37) visar samma flöde: tre försök svarade med den
gamla versionen `73f075c` innan `1b2006b` var igång. Smoke testet visar fältet `cancelledAt`,
vilket bekräftar att migreringen av `user10_prod` gjordes före driftsättningen.

![Körning #61: väntan på ny version och smoke test](bilder/driftsattning-61-logg.png)

### Skyddade grenar
`dev` och `main` kräver pull request och att "Bygg och testa" och "Dependency gate" är
godkända innan merge. Det infördes efter att `dev` av misstag förlorade alla tester
(se Analys av misslyckade tester i avsnitt 6).


## 6. Resultat och avvikelser
### Manuella testomgångar
Detaljerade testfall och resultat finns i `testmanus.md`.

| Omgång | Datum | Version | Testfall | Godkända | Avvikelser |
|---|---|---|---|---|---|
| 1 | 2026-12-01 | `025347e` | 30 | 24 | 6 |
| 2 | 2026-12-16 | `9cd1bb9` | 9 | 7 | 2 |
| 3 | 2026-12-17 | – | 5 | 5 | 0 |
| 4 | 2026-12-17 | `73f075c` | 11 | 11 | 0 |
| 5 | 2026-12-19 | `feature/admin-avbryt` | 13 | 13 | 0 |

### Automatiserade tester
Körs med `dotnet test SimpleAuctions.slnx`. Körs lokalt och i CI vid varje pull request och push.

| Nivå | Testklasser | Antal | Godkända | Senaste körning |
|---|---|---:|---:|---|
| Enhet | `BidTests`, `UserRulesTests`, `AuctionRulesTests`, `AuctionListItemDtoTests` | 84 | 84 | 2026-12-19, lokalt och CI |
| Integration | `AuctionTests`, `BidRepositoryTests`, `ConcurrencyTests`, `TestDatabaseTests` | 18 | 18 | 2026-12-19, lokalt och CI |
| API | `AuthApiTests`, `AuctionApiTests`, `AdminApiTests`, `MyAuctionsApiTests` | 36 | 36 | 2026-12-19, lokalt och CI |
| **Totalt** | | **138** | **138** | |

### Analys av misslyckade tester och fel i miljön
| Datum | Symptom | Felet låg i | Orsak och åtgärd |
|---|---|---|---|
| 2026-12-01 | Alla anrop mot databasen gav 500 (`Access denied`) | Miljö | Databasanvändaren saknade rätt host eller lösenord. Användaren skapades om. |
| 2026-12-15 | `dev` saknade plötsligt alla tester | Versionshantering | PR #5 slogs ihop till `main`, och revert-PR:en (#6) till `dev`. Rättat genom att ångra revert-commiten (PR #8). Visar behovet av CI och skyddade grenar. |
| 2026-12-15 | `AuctionTests` kunde inte skapa auktioner mot `user10_tests` | Testdata / schema | Databasen hade kolumnen `description NOT NULL`, som saknas i repots schema och kod. Testdatabasen återskapas nu från repots `schema.sql`. Rättad i AV-08. |
| 2026-12-15 | Bygget misslyckades med `MSB3030` och allt längre sökvägar | Miljö (byggkonfiguration) | API-projektet kopierade testprojektets filer. Testmappen utesluts nu helt med `DefaultItemExcludes`. |

### Avsiktlig feländring
För att kontrollera att testerna faktiskt upptäcker fel ändrades villkoret i
`BidRules.Validate` från `amount <= 0` till `amount < 0` i en testgren (PR #17, stängd
utan merge). Ändringen återinför AV-02 (bud på 0 godtas).

Resultat: jobbet Bygg och testa blev rött med exakt ett misslyckat test,
`Validate_InvalidAmount_ReturnsError(amount: 0)`. Fallen med -1 och -100 gick igenom.
Testet fångar alltså gränsvärdet 0, där felet ligger. Övriga kontroller var gröna.

![PR med Bygg och testa rött](bilder/felandring-pr.png)
![Testrapport med det misslyckade testet](bilder/felandring-logg.png)

### Avvikelser
| ID | Beskrivning | Felet låg i | Krav | Regressionstest | Status |
|---|---|---|---|---|---|
| AV-01 | Negativa bud godtas | Kod | Budgivning: minst startpris | `BidTests.Validate_InvalidAmount_ReturnsError` (-1, -100) | Rättad |
| AV-02 | Bud på 0 godtas | Kod | Budgivning: minst startpris | `BidTests.Validate_InvalidAmount_ReturnsError` (0), verifierad med avsiktlig feländring (PR #17) | Rättad |
| AV-03 | Lägre bud än nuvarande godtas | Kod | Budgivning: minst 1 kr högre | `BidTests.ValidateNextBid_NotHigherAmount_ReturnsError`, `BidTests.NextBid_JustBelow_ReturnsError` | Rättad |
| AV-04 | Säljare kan buda på egen auktion | Kod | Budgivning: ej egen auktion | `BidTests.ValidateSellerBid_ReturnsExpectedResult`, `BidRepositoryTests.Create_SellerCannotBidOnOwnAuction_ReturnsError` | Rättad |
| AV-05 | För stort belopp gav 500 | Kod | Maxbud: 9 999 999 999,99 kr | `BidTests.Validate_AboveMaximumAmount_ReturnsError`, `BidTests.Validate_MaximumAmount_ReturnsNull`, `BidRepositoryTests.Create_AboveMaximumAmount_ReturnsErrorWithoutSaving` | Rättad |
| AV-06 | Bud godtas efter sluttid | Kod | Sluttid: inga bud vid eller efter | `BidTests.CheckTime_AtEndTime_ReturnsError`, `BidTests.CheckTime_AfterEndTime_ReturnsError` | Rättad |
| AV-07 | Budreglerna skiljde sig åt mellan BidRules och BidRepository | Kod | Budgivning: minst 1 kr högre. Sluttid | `BidTests.ValidateNextBid_NotHigherAmount_ReturnsError`, `BidRepositoryTests.Create_NextBidLessThanOneKrHigher_ReturnsError`, `BidRepositoryTests.Create_NextBidExactlyOneKrHigher_SavesToDatabase` | Rättad |
| AV-08 | Auktioner kunde inte skapas i utvecklingsdatabasen | Schema och kod | Skapa auktion: beskrivning, startpris och sluttid | `AuctionRulesTests`, `AuctionTests.Create_PersistsAuctionAndReturnsItsId`. Manuellt mot `user10` 2026-12-16: giltig auktion 201, utan beskrivning 400, startpris 0 400 | Rättad |
| AV-09 | Två samtidiga lika stora bud kunde båda godtas | Kod | Budgivning: minst 1 kr högre | `ConcurrencyTests.PlaceBid_ConcurrentEqualBids_OnlyOneSucceeds` | Rättad |

`BidRepository.Create` använder `BidRules` för budvalidering och sluttid. Nästa bud måste
vara minst 1 kr högre. Enhets- och integrationstester täcker 100,99 (avvisas) och 101
(godtas) efter ett bud på 100. API-testet `AuctionApiTests.PlaceBid_AfterEndTime_Returns400`
verifierar också sluttidskontrollen genom HTTP-kedjan.


## 7. Kvarvarande risker och begränsningar

### Det som inte testas
| Område | Varför | Konsekvens |
|---|---|---|
| Prestanda och belastning | Utanför projektets tidsram | Okänt hur API:et beter sig vid hög last |
| Samtidighet | Bara två samtidiga bud och avbrytning före bud testas (`ConcurrencyTests`), inte hög belastning | Kapplöpningsfel vid många samtidiga anrop kan finnas kvar |
| Webbläsarbeteende | API:et har inget gränssnitt, testas via Postman och xUnit | Cookie-hantering i webbläsare är overifierad |

### Kända begränsningar i systemet
- Sessioner lagras i serverns minne. De försvinner vid omstart och
  fungerar inte om API:et körs på flera instanser.
- Inget CSRF-skydd utöver SameSite-cookien.
- Startpris under 1 kr: startpris från 0,01 kr tillåts, men `LowestBidPossible` kräver minst 1 kr för första budet. En auktion med startpris 0,50 kan då inte få ett bud på startpriset.
- Sessionerna försvinner när Render-tjänsten somnar efter 15 minuter utan trafik.
- Avbryts en auktion samtidigt som ett bud läggs avgör ordningen i databasen utfallet: hinner budet först sparas det, annars avvisas det. Båda utfallen följer reglerna.
- Schemaändringar körs manuellt i `user10` och `user10_prod` (`Database/migrations/`). Glöms det bort går den driftsatta versionen sönder.
- Kategorier är inte implementerade. Filtrering sker på status.

### Säkerhetsrisk och föreslagen åtgärd
**Risk:** Inloggningen saknar begränsning av antalet försök.
**Konsekvens:** En angripare kan automatiskt gissa lösenord.
**Åtgärd, genomförd:** Krav på minst 8 tecken i lösenord vid registrering (regel 8 i
`AuctionRules.md`), utvecklat med TDD och verifierat med `UserRulesTests` och
`AuthApiTests.Register_PasswordShorterThan8Characters_Returns400`.
**Åtgärd, kvarstår:** Användare som registrerade sig innan kravet infördes kan ha kortare lösenord.

**Risk:** Det driftsatta API:et använder databaskontot `user10`, som har full behörighet även
på utvecklings- och testdatabasen. Ett läckt lösenord från Render ger åtkomst till all data.
**Åtgärd:** Ett eget databaskonto för `user10_prod` med endast `SELECT, INSERT, UPDATE, DELETE`.
Kräver att kursens administratör skapar kontot.


### Miljöskillnader
I CI körs de automatiserade testerna mot MySQL 8 i en container och lokalt mot kursens server, medan API:et driftsätts
på Render. Skillnader i konfiguration och databasversion kan ge
fel som inte syns i CI. Smoke test efter driftsättning minskar men tar
inte bort risken.

### Begränsningar i testningen
- Tester och kod bygger på samma tolkning av reglerna. Är en regel
  fel tänkt från början kan både kod och test vara fel samtidigt.
  Vi minskar risken genom att jämföra regler, kod, tester och
  dokumentation löpande.
- AI-stöd har använts för testförslag. AI-genererade tester granskas,
  och avsiktlig feländring används för att kontrollera att testerna
  faktiskt upptäcker fel.
- Godkända tester visar att de testade fallen fungerar, inte att
  systemet är felfritt.

### Accepterade risker
Inga ännu.
