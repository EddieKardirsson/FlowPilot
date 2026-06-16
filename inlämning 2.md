# Inlämning 2 — Lösningen och kritisk reflektion

**Kurs:** Systemutveckling och testning med AI-verktyg (SYS25D) **Bedömning:** IG / G / VG
**Examinerar:** Läranderesultat 5–7 **Deadline:** söndag 21 juni 23:59 **Form:** individuell inlämning

## Vad uppgiften går ut på

Du bygger den lösning du rekommenderade kunden i Inlämning 1. Lösningen ska lösa det problem
ditt case beskrev och bygga vidare på de val du motiverade i beslutsunderlaget. Om något ändras ska
detta också motiveras. Du arbetar individuellt, men du får diskutera, planera, bygga och felsöka
tillsammans med andra som valt samma case.

## Lösningen består av fyra delar

Verktygen är fria. Du väljer själv IDE, AI-verktyg och plattformar. Kravet är att valen är välgrundade
och hänger ihop med kursens dokument och med den lösning du rekommenderade i Inlämning 1.
Verktygen som nämns nedan är exempel från kursen, inte krav.

**1. .NET-backend med affärslogik** En backend i .NET/C# med affärslogik som passar din kund. Den
ska gå att köra och lösa något konkret i caset. Du bygger med AI-stöd i den utvecklingsmiljö du väljer
(t.ex. Cursor).
**2. En automatisering som använder AI** Något konkret för kunden som sköts automatiskt, där AI är
en del av lösningen. Hur du bygger automationen är fritt (t.ex. n8n). Den ska hänga ihop med caset
och med din backend eller databas där det är relevant.
**3. Säkerhetsanalys mappad mot OWASP LLM Top 10** En analys av säkerheten i din lösning. Du
går igenom OWASP LLM Top 10 och bedömer vilka risker som är relevanta för just din lösning, var de
uppstår och hur de hanteras.
**4. Kritisk reflektion** En reflektion över arbetet: vad som fungerade, vad som inte fungerade och vad
du skulle göra annorlunda. Knyt det till när AI var rätt verktyg och när det inte var det.

## Det här lämnar du in

1. **Din kod och din automation** , så att läraren kan öppna och granska dem:
    - källkoden till din .NET-backend


- automationen i ett format som går att öppna (exportfil, skript eller motsvarande)
- en kort README som beskriver vad lösningen gör och hur man kör den
Enklast är en länk till ett kodrepo (t.ex. GitHub eller projekt på n8n), men du väljer själv hur
du levererar så länge allt går att komma åt.
2. **Ett PDF-dokument** som innehåller:
- säkerhetsanalysen (mappad mot OWASP LLM Top 10)
- den kritiska reflektionen
3. Vi avslutar med en redovisning och demo på cirka 5 minuter mot kunden. Du går igenom
produkten, säkerhetsanalysen och reflektionerna lite kort. Om du inte hann med hela så ger du
en statusupdate och förklarar vad nästa steg hade varit om du skulle fortsatt med projektet.
Se till att koden och automationen är åtkomliga för läraren, och hänvisa till dem från PDF:en så att allt
hänger ihop.

## Bedömning

Betyg sätts som IG, G eller VG.

### Godkänt (G)

Du har nått läranderesultat 5–7:

- Backend och workflow fungerar och löser kundens problem.
- Säkerhetsanalysen identifierar de risker i OWASP LLM Top 10 som är relevanta för din lösning
    och beskriver var de uppstår.
- Reflektionen beskriver vad som fungerade, vad som inte fungerade och vad du skulle göra
    annorlunda.

### Väl godkänt (VG)

Utöver kraven för G visar du säkerhet, skicklighet, noggrannhet och analys:

- Lösningen visar medvetna designval. Du kan redogöra för var AI hjälpte dig och var du fick
    korrigera det AI:n föreslog.
- Säkerhetsanalysen prioriterar riskerna, motiverar bedömningen och föreslår konkreta åtgärder
    med resonemang om avvägningar.
- Reflektionen drar slutsatser som håller utöver ditt eget projekt: när AI är rätt verktyg i
    systemutveckling och när det inte är det.
