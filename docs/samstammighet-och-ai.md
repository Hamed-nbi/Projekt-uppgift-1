# Samstämmiga underlag och AI-stöd

Projektet har flera parallella källor till sanning: kraven (`Rules/AuctionRules.md`), källkoden,
databasschemat (`Database/schema.sql`), de automatiserade testerna, Postman-samlingen och
dokumentationen (testmanus, testplan, README). Det här dokumentet beskriver hur vi har hållit dem
samstämmiga, med konkreta exempel, och hur vi har använt och kontrollerat AI-stöd.

## Hur vi jämför underlagen

- **Regel först.** En ny regel skrivs i `AuctionRules.md` innan test och kod. Testets förväntade
  resultat hämtas från regeln, inte från hur koden råkar bete sig.
- **Testfall kopplas till ID.** Varje automatiserat API-test hänvisar till testfallets ID i
  testmanuset (G-01, F-03 osv.), och kolumnen "Automatisera" visar vilket test som täcker vilket
  manuellt fall.
- **Avvikelser dokumenteras med var felet låg.** Varje avvikelse (AV-01–AV-08) anger om felet låg i
  kod, test, testdata, schema eller miljö, vilket krav som berörs och vilket regressionstest som
  skyddar rättningen.
- **CI testar repots schema.** Pipelinen skapar en tom databas från `schema.sql`. Stämmer schemat
  inte med koden blir testerna röda.
- **Granskning i pull requests.** Varje ändring granskas av en annan gruppmedlem, och granskaren
  jämför kod, tester och dokumentation.

## Exempel 1: Databasen och repot stämde inte överens (AV-08)

**Upptäckt:** Vid granskning av utvecklingsdatabasen `user10` i DBeaver (2026-12-15) visade det sig
att tabellen `auctions` hade kolumnerna `description` (NOT NULL, utan standardvärde) och
`start_price`, och att `users` hade `is_admin`. Ingen av dem fanns i `schema.sql` eller i koden.

**Följd:** `POST /api/auctions` gav 500 mot utvecklingsdatabasen, eftersom MySQL i strikt läge
vägrade spara en auktion utan beskrivning. Alla automatiserade tester var ändå gröna, eftersom
testdatabasen skapades från repots schema. Kod, tester och testdatabas var alltså samstämmiga med
varandra, men inte med den riktiga databasen.

**Beslut:** Repots `schema.sql` ska vara facit. Kraven (`AuctionRules.md`) sa redan att en auktion
ska ha beskrivning och startpris, så koden fick komma ikapp.

**Underlag som uppdaterades (PR #21):**

| Underlag | Ändring |
|---|---|
| `Database/schema.sql` | Kolumnerna lades till, exakt som i databasen |
| `Database/seed-test.sql` | Testdata fick beskrivning och startpris |
| `Rules/AuctionRules.cs` (ny) | Validering av namn, beskrivning, startpris och sluttid, flyttad från endpointen |
| Modell, DTO, repository, endpoint | Hanterar beskrivning och startpris |
| Enhetstester | `AuctionRulesTests`, 20 testfall med gränsvärden, skrivna före koden |
| Integrationstester | `AuctionTests` kontrollerar att värdena sparas och läses tillbaka |
| Postman | Request-bodies för att skapa auktion |
| README | Tabeller, regler, exempel. "Kända avvikelser" togs bort |
| Testmanus och testplan | AV-08 med orsak, åtgärd och regressionstest |

**Verifiering:** Manuellt mot `user10`: giltig auktion gav 201 (tidigare 500), utan beskrivning 400,
startpris 0 gav 400.

**Lärdom:** Samstämmiga underlag kan dela samma felaktiga antagande. Antagandet var att
databasen såg ut som `schema.sql`.

## Exempel 2: Budreglerna fanns på två ställen (AV-07)

**Upptäckt:** Vid granskning av kod mot regler (2026-12-16).

| Underlag | Vad det sa om nästa bud |
|---|---|
| `AuctionRules.md` | Minst 1 kr högre än nuvarande högsta bud |
| `BidRepository` | Minst 1 kr högre (egen kod, anropar inte `BidRules` för detta) |
| `BidRules.ValidateNextBid` | Allt som är högre godtas, även 100,01 efter 100 |
| Enhetstesterna | Testade `BidRules`, som inte används för den kontrollen |

Alla tester var gröna, men enhetstesterna testade inte koden som faktiskt körs. På samma sätt
kontrollerades sluttiden med egen kod i `BidRepository`, medan `BidRules.CheckTime` inte anropades.

**Hantering:** Avvikelsen dokumenterades som AV-07. Rättningarna AV-03 och AV-06 verifierades därför
även manuellt i testomgång 2. När API-testerna infördes (PR #22) täcktes sluttidskontrollen genom
hela kedjan (`AuctionApiTests.PlaceBid_AfterEndTime_Returns400`). Själva dubbleringen är öppen.

## Exempel 3: Regel för lösenordslängd

Observationen "lösenord saknar minimilängd" från testomgång 1 blev en säkerhetsåtgärd (PR för
`feature/password-min-length`). Ändringen gjordes i ordningen regel, test, kod, dokumentation:

1. Regel 8 i `AuctionRules.md`: lösenord 8–128 tecken
2. Tester som misslyckades: `UserRulesTests.Validate_Password7Characters_ReturnsError` och
   `AuthApiTests.Register_PasswordShorterThan8Characters_Returns400`
3. Koden i `UserRules`
4. Testmanus (B-10, B-11, observationen markerad som åtgärdad) och testplan (säkerhetsrisken)

## Hur vi har använt AI

Vi har använt AI-assistenter (Claude och ChatGPT) för förslag på implementation och tester, granskning av
kod och dokumentation, felsökning och utkast till dokumentation. Vi har behandlat förslagen som
förslag, och kontrollerat dem på följande sätt.

| Kontroll | Exempel |
|---|---|
| **Testet först, och det ska bli rött** | AI-föreslagna tester committades och kördes innan koden fanns, för att se att de misslyckades av rätt anledning (t.ex. `AuctionRulesTests`, testerna för lösenordslängd) |
| **Avsiktlig feländring** | `amount <= 0` ändrades till `amount < 0` i en testgren (PR #17). Exakt ett test blev rött, vilket visade att testet fångar gränsvärdet |
| **Kontrollerna i pipelinen prövades** | Ett känt sårbart paket lades till i en testgren (PR #16) för att se att dependency gate faktiskt stoppar |
| **Förväntat resultat från kraven** | I testomgång 2 var AI:ns förutsägelser av svaren ett stöd, men faktiskt resultat antecknades från Postman. Förväntat resultat för X-04 hämtades från regeln (400), inte från vad API:et svarade (201) |
| **Bygg och tester före merge** | Förslag kördes med `dotnet test` lokalt innan commit, och varje PR måste ha grönt CI innan merge (krav sedan grenskyddet infördes). Det fångade till exempel ett saknat kommatecken i `schema.sql`. Två fel i workflow-filen (tom fil, fel indrag) syntes dock inte i CI, eftersom deploy-jobbet bara körs från `main`. De upptäcktes vid granskning |

### När AI-förslagen var fel eller ofullständiga

- **Paketversion:** Förslaget att lägga till `Microsoft.AspNetCore.Mvc.Testing` utan version gav
  version 11.x, som kräver .NET 11. Felet syntes direkt vid bygget, och vi valde 10.0.16.
- **Onödig kod:** AI:n föreslog först att ersätta ett hårdkodat lösenord i `BidTest.cs` med en
  miljövariabel. Vid granskning av PR:en visade det sig att databasanslutningen inte användes alls,
  så den togs bort i stället.
- **Antaganden om miljön:** AI:n antog först en lokal MySQL i Docker. När vi granskade den riktiga
  miljön (kursens server) fick testdatabasens skydd ändras från namn som slutar på `_test` till
  `_tests`.
- **Felaktig första diagnos** Hade problem med en ett av CI-testerna och tog hjälp av AI för att hitta vad. AI:n trodde först att de va att fanns dubbla    kolumnerna i schema.sql som var anledningen. Men det visade sig istället vara att budtesternas hjälpfunktion saknade en description som den var tvungen att ha. Alltså så var den första diagnosen ofullständig.


## Kvarstående

- Utvecklingsdatabasen kan ändras manuellt utan att repot uppdateras. Åtgärd: alla schemaändringar
  görs i `schema.sql` och via pull request.
