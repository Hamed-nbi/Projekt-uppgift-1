# Simple Auctions

REST-API för en engelsk auktion, byggt i C#/.NET 10 med Minimal API, MySQL och MySqlConnector.
Projektet är vidareutvecklat och kvalitetssäkrat inom kursen **Test, integration, leverans**.

Driftsatt API: https://simple-auctions-jzv0.onrender.com

Gratisnivån på Render somnar efter 15 minuter utan trafik. Första anropet kan då ta ungefär en minut.

## Kom igång

Du behöver .NET 10 SDK. Projektet använder kursens MySQL-server (MySQL 8) med två databaser:

| Databas | Används till |
| --- | --- |
| `user10` | Utveckling och manuell testning (Postman) |
| `user10_tests` | Automatiserade integrationstester |

Lösenord checkas aldrig in. De sätts lokalt med user-secrets och miljövariabler enligt nedan.

### Starta API:et

1. Skapa tabellerna i `user10` med `Database/schema.sql` om de saknas (till exempel i DBeaver).
   Om tabellerna skapades före avbrytningsfunktionen saknas kolumnen `cancelled_at`. Kör då
   `Database/migrations/001-add-cancelled-at.sql` en gång. Samma skript måste köras i `user10_prod`
   innan en version med avbrytning driftsätts, annars ger alla auktionsanrop 500.
2. Sätt anslutningen från projektmappen och starta:

```bash
dotnet user-secrets set "ConnectionStrings:AuctionDatabase" "Server=77.42.0.155;Port=3366;Database=user10;User ID=user10;Password=DITT_LOSENORD;"
dotnet run
```

API:et kör på `http://localhost:5000`. Konfigurationen kan också ges med miljövariabeln `ConnectionStrings__AuctionDatabase`.

Det finns ingen endpoint för att göra någon till administratör. Registrera en användare och sätt
flaggan i databasen:

```sql
UPDATE users SET is_admin = 1 WHERE email = 'admin@example.test';
```

### Kör testerna

Enhetstesterna kräver ingen databas. Integrationstesterna läser testdatabasen från en miljövariabel.
Lägg raden i `~/.bashrc` (Git Bash) så finns den i varje ny terminal:

```bash
export ConnectionStrings__AuctionDatabase="Server=77.42.0.155;Port=3366;Database=user10_tests;User ID=user10;Password=DITT_LOSENORD;"
```

Kör sedan alla tester från projektmappen:

```bash
dotnet test SimpleAuctions.slnx
```

Före integrationstesterna tar `TestDatabase.ResetAsync()` bort tabellerna i testdatabasen, skapar dem
från `Database/schema.sql` och laddar känd testdata från `Database/seed-test.sql`. Varje körning startar
därmed från samma läge.

Som skydd vägrar testerna att köra om databasnamnet inte slutar på `_tests`, så att utvecklingsdatabasen
aldrig töms av misstag. Saknas miljövariabeln misslyckas integrationstesterna med ett tydligt felmeddelande.

## Struktur

| Del | Ansvar |
| --- | --- |
| `Program.cs` | Konfiguration, DI, session och registrering av endpoints |
| `Models/` | User, Auction och Bid som records |
| `DTOs/` | Data in till API:et och användarsvar utan lösenordshash |
| `Endpoints/` | HTTP, session, grundvalidering och svar |
| `Repositories/` | Parameteriserad SQL och mappning från MySQL |
| `Rules/BidRules.cs` | Budregler som kan testas utan databas |
| `Rules/UserRules.cs` | Validering av e-post och lösenord vid registrering |
| `Database/schema.sql` | Tabellerna, körs mot utvecklings- och testdatabasen |
| `Database/seed-test.sql` | Känd testdata för integrationstesterna |
| `Database/migrations/` | Ändringar för databaser som skapades före en schemaändring |
| `SimpleAuctions.Tests/` | xUnit-tester: enhetstester, integrationstester (Integration/) och API-tester (Api/) |
| `SimpleAuctions.slnx` | Solution med API och tester |
| `docs/` | Testplan, testmanus, arbetsfördelning, samstämmighet och AI-stöd, skärmbilder (`bilder/`) |

En budläggning går från endpoint till BidRepository, som kontrollerar att auktionen finns, anropar `BidRules.Validate(amount)` och sparar budet.

## Databas och regler

| Tabell | Kolumner |
| --- | --- |
| users | id, email (unik), password_hash, is_admin |
| auctions | id, name, description, start_price, end_time, seller_id, cancelled_at |
| bids | id, amount, time, buyer_id, auction_id |

- Auktionsreglerna (engelsk auktion) beskrivs i `Rules/AuctionRules.md`.
- Inloggning krävs för att skapa auktioner och bud.
- En auktion måste ha namn (1–200 tecken), beskrivning (1–1000 tecken), startpris (större än 0, högst två decimaler) och en framtida sluttid. Valideringen finns i `Rules/AuctionRules.cs`.
- Ett bud måste vara större än 0, ha högst två decimaler och vara minst 1 kr högre än nuvarande högsta bud.
- Bud godtas inte vid eller efter sluttiden.
- Alla tider lagras i UTC. Skicka `endTime` som ISO 8601 med `Z` eller explicit offset.
- Säljare och köpare tas från sessionen. Budets tid sätts av servern.
- Auktionens status beräknas från sluttiden och avbrytningsdatumet.
- Första budet måste vara minst startpriset och minst 1 kr.
- Bud på avbrutna auktioner avvisas.
- Endast administratörer kan avbryta en auktion, och bara medan den pågår. Buden finns kvar i historiken men ingen vinner.
- Det finns inga reservationspriser, dolda bud, ändrings-/raderingsfunktioner eller alternativa auktionstyper.

`GET /api/auctions/{id}` visar även `ended`, `status`, `cancelledAt`,
`currentPrice`, `winnerId` och `bids`.

`currentPrice` är `null` om inga bud finns.
`winnerId` är `null` om auktionen fortfarande pågår, har avbrutits
eller saknar bud. En avbruten auktion har alltid status `cancelled`.

## Endpoints

| Metod | URL | Funktion |
| --- | --- | --- |
| POST | /api/users | Registrera användare |
| GET | /api/users/{id} | Visa egen användare (inloggning krävs) |
| POST | /api/auth/login | Logga in |
| GET | /api/auth/login | Kontrollera inloggning |
| DELETE | /api/auth/login | Logga ut |
| GET | /api/auctions | Lista, filtrera och sortera auktioner |
| GET | /api/auctions/mine | Lista mina egna auktioner, även avslutade och avbrutna (inloggning krävs) |
| GET | /api/auctions/my-bids | Lista auktioner jag har budat på (inloggning krävs) |
| GET | /api/auctions/{id} | Visa auktion, bud och resultat |
| POST | /api/auctions | Skapa auktion |
| POST | /api/auctions/{id}/cancel | Avbryt pågående auktion (admin krävs) |
| GET | /api/auctions/{id}/bids | Visa öppna bud |
| POST | /api/auctions/{id}/bids | Lägg bud |

### Avbryta auktion

`POST /api/auctions/{id}/cancel` kräver en inloggad administratör.

| Svar | När |
|---|---|
| 200 | Auktionen avbröts. Svaret innehåller `id`, `status` och `cancelledAt` |
| 401 | Inte inloggad |
| 403 | Inloggad men inte administratör |
| 404 | Auktionen finns inte |
| 409 | Auktionen är redan avbruten eller har passerat sluttiden |

### Lista, filtrera och sortera auktioner

`GET /api/auctions` visar alla auktioner som standard. Varje auktionsrad innehåller
`ended` och `status`.

Status kan vara `active`, `ended` eller `cancelled`.
En auktion med ett avbrytningsdatum får status `cancelled`.
Annars beräknas status från sluttiden i UTC.

| Parameter | Tillåtna värden | Standard | Beskrivning |
|---|---|---|---|
| `status` | `active`, `ended`, `cancelled` | Alla auktioner | Filtrerar listan på status |
| `sortBy` | `endTime`, `startPrice`, `currentPrice`, `name` | `endTime` | Väljer sorteringsfält |
| `sortDirection` | `asc`, `desc` | `asc` | Väljer sorteringsriktning |

Exempel:

```text
GET /api/auctions
GET /api/auctions?status=active
GET /api/auctions?status=ended
GET /api/auctions?sortBy=startPrice&sortDirection=desc
GET /api/auctions?sortBy=currentPrice&sortDirection=asc
GET /api/auctions?status=cancelled

```

Om en auktion saknar bud är `currentPrice` `null`. När listan sorteras på
`currentPrice` används startpriset som sorteringsvärde för auktioner utan bud.
Om två auktioner får samma sorteringsvärde kommer den med lägst ID först.
Ogiltiga parametervärden ger `400 Bad Request`.

Exempel på request bodies:

```json
{ "email": "seller@example.test", "password": "DemoPassword123!" }
```

Samma format används för registrering och inloggning.

```json
{ "name": "En gammal synt", "description": "Fungerar fint", "startPrice": 500, "endTime": "2030-01-01T12:00:00Z" }
```

## Avgränsning

Sessionsinloggningen följer kursens pedagogiska exempel med `HttpContext.Session`. Lösenord hashas med ASP.NET Cores `PasswordHasher`, och hash returneras aldrig till klienten. Sessioner finns i processens minne, försvinner vid omstart och delas inte mellan instanser. Produktionsläge kräver HTTPS för cookien. Produktionsautentisering, sessionsrotation, CSRF-skydd och inloggningsbegränsning behöver behandlas före verklig användning. 


