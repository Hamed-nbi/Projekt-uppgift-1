# Auktionsregler – Engelsk auktion

## 1. Skapa auktion
- Endast inloggade användare får skapa auktioner.
- En auktion ska ha beskrivning, startpris och sluttid.
- Startpriset måste vara större än 0.
- Sluttiden måste ligga i framtiden.
- Namn 1–200 tecken, beskrivning 1–1000 tecken.
- Startpriset får vara högst 9 999 999 999,99 kr.

## 2. Budgivning
- Endast inloggade användare får lägga bud.
- Första budet måste vara minst lika högt som startpriset.
- Varje nytt bud måste vara minst 1 kr högre än det nuvarande högsta budet.
- En användare får inte buda på sin egen auktion.
- Bud kan inte ändras eller tas bort.
- Ett bud får vara högst 9 999 999 999,99 kr och ha högst två decimaler.

## 3. Auktionens sluttid
- Auktionen avslutas när sluttiden nås.
- Inga bud accepteras vid eller efter sluttiden.
- En avslutad auktion kan inte ta emot nya bud.

## 4. Vinnare
- Användaren med det högsta giltiga budet vinner.
- Slutpriset är det högsta budet.
- Om auktionen saknar bud utses ingen vinnare.

## 5. Behörigheter
- Gäster kan se auktioner.
- Inloggade användare kan skapa auktioner och lägga bud.
- Inloggade användare kan se sina egna auktioner: pågående, avslutade och avbrutna, med eller utan bud. En auktion är pågående från att den skapas, så det finns inga ej påbörjade auktioner.
- Inloggade användare kan se auktioner de har budat på, även efter att de avslutats.
- Administratörer kan avbryta auktioner.

## 6. Avbruten auktion
- Endast administratörer får avbryta auktioner.
- Endast pågående auktioner kan avbrytas. En auktion som redan är avbruten eller har passerat sluttiden kan inte avbrytas.
- En avbruten auktion kan inte ta emot nya bud.
- En avbruten auktion får ingen vinnare.
- Bud som lagts före avbrytningen finns kvar i budhistoriken.

## 7. Budhistorik
- Varje auktion ska ha en budhistorik.
- Historiken ska visa budbelopp, budgivare och tidpunkt.
- Historiken ska finnas kvar efter att auktionen avslutats.

## 8. Användare
- E-post måste vara en giltig adress på högst 254 tecken och är unik.
- E-post lagras med små bokstäver och utan inledande eller avslutande mellanslag.
- Lösenord måste vara 8–128 tecken.