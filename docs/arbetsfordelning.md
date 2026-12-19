# Arbetsfördelning

Gruppen bestod av Philip Sandberg, Felix Palmén (`PalmenFelix`) och Hamed (`Hamed-nbi`, ägare av
repot). Allt arbete gjordes i feature-grenar och slogs ihop till `dev` via pull request när CI var
grön. Releaser gick från `dev` till `main` (PR #24, #30 och #37). Varje persons bidrag syns i
PR- och commit-historiken.

Ansvaret delades upp efter område: Philip tog test, CI/CD och driftsättning, Felix budreglerna och
Hamed listning, filtrering och admin-funktionen. Alla skrev både kod och tester.

## Philip Sandberg

| Område | Bidrag | PR |
|---|---|---|
| Manuell testning | Utforskande testning, testmanus, testomgång 1, 2, 4 och 5 | #4, #19, #31, #36 |
| Testplan | Risker, strategi, miljöer, resultat och avvikelser | löpande |
| Testinfrastruktur | Eget xUnit-projekt, `TestDatabase` med återställbar testdata, solution-fil | #6, #8, #14 |
| API-tester | `WebApplicationFactory`, registrering, inloggning, utloggning och åtkomst | #22 |
| CI | Bygg och tester mot MySQL-container, dependency gate, CodeQL | #15 |
| Verifiering av CI | Sårbart paket stoppat av dependency gate, avsiktlig feländring | #16, #17 (stängda utan merge) |
| Driftsättning | Docker, Render, deploy hook, `/version` och smoke test | #23, #25 |
| Kod | Schemarättning AV-08, lösenordskrav 8–128 (TDD), mock-test med Moq | #21, #26, #32 |
| Kod | Admin-endpoint för avbrytning, egna auktioner, vinnartester | #35 |
| Dokumentation | README, slutgranskning av dokumenten mot koden, AI-dokumentet | #29, #33 |
| Granskning | Granskning av Felix och Hameds PR:er, konfliktlösning | löpande |

## Felix Palmén

| Område | Bidrag | PR |
|---|---|---|
| Regler | `Rules/AuctionRules.md`, regel 1–7 | commit 2026-12-01 |
| Budregler | `BidRules` och enhetstesterna i `BidTests` | #2, #13 |
| Rättningar | AV-04 (bud på egen auktion), AV-05 (maxbelopp), AV-07 (dubblerade budregler), första bud minst startpriset | #28 |
| Integrationstester | `BidRepositoryTests` mot testdatabasen | #28 |
| Funktion | `GET /api/auctions/my-bids`: auktioner man budat på, även avslutade | #28 |
| Manuell testning | Postman-tester för budgivning (BP-01–BP-08 i testomgång 3) | #28 |
| Dokumentation | Egna AI-erfarenheter i `samstammighet-och-ai.md` | #29 |

## Hamed

| Område | Bidrag | PR |
|---|---|---|
| Repo | Repot, skyddade grenar för `dev` och `main` | – |
| Integrationstester | `AuctionTests` för att skapa och läsa auktioner | #12 |
| Funktion | Listning med filtrering på status och sortering (`GET /api/auctions`), testomgång 3 (L-01–L-05) | #27 |
| Funktion | Status för avbruten auktion, kolumnen `cancelled_at`, avvisning av bud på avbruten auktion | #34 |
| Rättning | Transaktion med radlås i `BidRepository.Create` som rättade samtidiga bud (AV-09), samtidighetstest | #34 |

## Kommentarer

- Philip har flest commits, ungefär två tredjedelar. Det beror på att testinfrastruktur, CI,
  driftsättning och det mesta av dokumentationen låg på honom och består av många små commits.
- Admin-funktionen gjordes i två steg. Hamed byggde databasdelen, statusen och samtidighetsfixen
  (PR #34). Philip lade till endpointen med behörighetskontroll, testerna och dokumentationen inför
  inlämningen (PR #35).
- AI-stöd har använts av alla tre. Hur det användes och granskades beskrivs i
  `samstammighet-och-ai.md`.
