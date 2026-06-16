# Planeringsprompt – AI-säljassistent för FlowPilot

> Detta är en planeringsprompt. Beslutsunderlaget är redan framtaget och kundens val är **LÅSTA** (se "Låsta val (från beslutsunderlaget)" nedan). Prompten ska få en AI att producera en **teknisk byggplan som är konsistent med beslutsunderlaget** – inte färdig kod. Föreslå inte alternativa teknikval; planera inom de låsta valen och flagga bara genuina blockerare.

---

Du är teknisk lösningsarkitekt. Jag bygger en intern AI-lösning för ett svenskt SaaS-bolag (FlowPilot, säljer workflow-automation, 6 säljare + 1 SDR, ~300 aktiva deals, snittdeal 200k SEK ARR). Jag är i planeringsfasen inför bygget och vill ha en genomtänkt teknisk byggplan som följer de låsta valen, inte färdig kod.

## Rotproblem
Säljarna lägger 30–40 % av tiden på admin (CRM-notering, follow-up-mejl, mötesförberedelse, offerter), hinner inte med i tid, och tappar deals på sen eller utebliven uppföljning — inte på produkten. Checklistor/påminnelser i CRM fungerar dåligt; säljarna vill ha arbetet borttaget, inte mer tjat.

## Tre delmål och faser (i prioritetsordning)
- **Fas 1 – Efterarbete:** inspelat samtal → CRM-notering + fältuppdateringar + utkast till follow-up-mejl. Säljaren GODKÄNNER, skriver inte själv. *(Detta är MVP och den delade tekniska kärnan.)*
- **Fas 2 – Offertutkast:** samtal → komplett offertutkast på ~15 min (idag 2–3 tim), mall-baserat men anpassat.
- **Fas 3 – Proaktiva förslag:** pipeline-medvetna påminnelser/förslag (påminna, inte ersätta omdöme). Högst risk – byggs sist.

## Nuvarande stack
- CRM: Pipedrive (REST-API finns)
- Samtal: spelas in i Teams (ingen Pipedrive-integration idag)
- Mejl: Google Workspace
- Offert: PandaDoc (mallar finns, görs manuellt)
- Marketing: HubSpot (ej integrerat med Pipedrive)
- Volym: ~100 samtal/vecka (anta ~30 min snittsamtal om inget annat anges – sälj-/discovery-samtal är sällan så korta som 10–15 min; verifiera mot riktiga samtal). Integrationer idag: Pipedrive ↔ Google.

## Låsta val (från beslutsunderlaget – planera inom dessa, föreslå inte alternativ)
Bygget sker i .NET-miljö med AI-stöd i Cursor. Följande är beslutat i beslutsunderlaget och ska INTE ifrågasättas eller bytas ut i planen:
- **Arkitektur:** direkt API-anrop i ett styrt flöde (transkribera → analysera → skapa utkast → mänskligt godkännande). Ingen självgående agent. RAG tillkommer först i Fas 2–3 (prislista, deal-historik).
- **Backend/API:** .NET (ASP.NET Core Web API).
- **Orkestrering/workflow:** n8n för batch-flödet (transkription → AI-bearbetning → utkast → godkännande → CRM-skrivning).
- **Transkription:** självhostad Whisper (faster-whisper) i EU-region, batch, med **speaker diarization** (vem säger vad). Måste hålla för svenskt säljljud. (Azure AI Speech bortvalt till förmån för dataresidens och fri flytträtt.)
- **Språkmodell:** Azure OpenAI i EU-region (GPT-4o-klass). Mistral (EU) är förberedd reservleverantör via ett abstraktionslager – inget aktivt val nu. Modeller utan EU-residens är uteslutna.
- **Databas:** PostgreSQL (transkript, utkast, godkännandestatus, audit-logg).
- **Godkännande-UI:** lättviktig webb-app (React).
- **Integrationer:** Pipedrive REST, Microsoft Graph (Teams-inspelningar – se "Kända tekniska svårigheter" nedan), Gmail API, PandaDoc API.
- **Hosting:** EU-region. **Auth:** Google Workspace-SSO.
- **EU-residens är ett hårt krav:** ingen kunddata lämnar EU, ingen träning på vår data.

## Kända tekniska svårigheter att adressera i planen
- **Samtal → rätt deal-matchning:** En Teams-inspelning måste kopplas till exakt en deal/kontakt i Pipedrive. Beskriv *mekanismen* (t.ex. mötesdeltagares e-post → Pipedrive-kontakt → öppen deal), inte bara affärsregeln att den ska matchas. Vad händer vid flera öppna deals på samma kontakt, eller okänd deltagare?
- **Hämtning av Teams-inspelningar via Microsoft Graph är icke-trivialt** (mötesinspelningar vs compliance recordings, retention, behörigheter/admin-consent). Detta är sannolikt den svåraste integrationen i Fas 1. Föreslå en **MVP-fallback med manuell filuppladdning** av ljud så att kärnpipelinen kan byggas och demas oberoende av Graph-integrationen.
- **Svensk transkription + diarization** måste verifieras mot riktiga egna samtal (jargong, produktnamn, kundnamn), inte bara publika benchmarks.

## Roller
- **Sponsor / Product Owner:** Head of Sales – äger prioritering, definitioner ("deal tappad pga admin") och framgångsmått.
- **Tech lead / byggare:** utvecklare/konsult som bygger och driftar (minst deltid).
- **Säljare (slutanvändare):** godkänner alla utkast, pilottestare.
- **GDPR-ansvarig (DPO eller extern jurist):** äger DPA:er, samtycke, integritetsinformation.
- **Pilot-champion:** en säljare som testar först och ger feedback.
- **CRM-/dataägare (kan vara samma som tech lead):** äger Pipedrives fältschema och datakvalitetsregler.

## Områden som planen måste täcka
Ingestion & transkription · AI-bearbetning & strukturerad extraktion · Human-in-the-loop-godkännande · CRM-skrivning & dataintegritet · Mejlgenerering & utskick · Offertgenerering (fas 2) · Pipeline-intelligens (fas 3) · GDPR & dataresidens · Säkerhet & behörighet · Säkerhet mappad mot OWASP LLM Top 10 · Audit & spårbarhet · Mätning & framgångsmått · Felhantering & låg konfidens · Kostnad & skalning · Utbildning & adoption.

---

## Användarberättelser (user stories) med affärsregler

För varje story gäller att de listade affärsreglerna MÅSTE hålla i lösningen.

### Fas 1 – Efterarbete

**US-1.** Som säljare vill jag att ett inspelat samtal automatiskt transkriberas och blir ett utkast till CRM-notering, så att jag slipper skriva den manuellt.
- Transkribering sker bara om samtalet har giltig laglig grund/samtycke flaggat (GDPR-grind).
- Inget skrivs automatiskt till Pipedrive – ett utkast skapas i status "väntar på godkännande".
- Varje utkast kopplas till exakt en befintlig deal/kontakt i Pipedrive, annars flaggas det "omatchat" för manuell koppling.
- Vid transkriptionskonfidens under tröskel X flaggas samtalet för manuell granskning istället för autoutkast.
- Transkript och utkast sparas bara under en definierad period (dataminimering).

**US-2.** Som säljare vill jag att AI:n föreslår fältuppdateringar (stadie, nästa steg, värde) från samtalet, så att pipelinen hålls aktuell.
- AI:n får bara föreslå ändringar i en vitlistad uppsättning fält.
- AI:n får ALDRIG ändra deal-ägare, stänga en deal (won/lost) eller ändra värde över tröskel utan explicit mänsklig bekräftelse.
- Stadieändring bakåt eller till won/lost kräver explicit bekräftelse (inte "godkänn allt").
- Föreslagna värden måste följa Pipedrives fältregler (giltiga picklist-/enum-värden).
- Är AI:n osäker lämnas fältet oförändrat istället för att gissa.

**US-3.** Som säljare vill jag få ett utkast till follow-up-mejl genererat från samtalet, så att jag kan följa upp snabbt.
- Mejlet skickas ALDRIG automatiskt – endast efter explicit mänsklig "skicka".
- Mejlet skrivs på kundens språk (svenska om inget annat anges) och från säljarens egen identitet/adress.
- AI:n får inte hitta på åtaganden (pris, datum, villkor) som inte finns i samtalet/CRM.
- Utkastet måste vara redigerbart innan utskick.
- Eventuell AI-transparens följer bolagets policy (etik-grind).

**US-4.** Som säljare vill jag granska, redigera och godkänna/avvisa varje AI-utkast på ett ställe, så att jag behåller kontrollen.
- Varje skrivning till Pipedrive/mejl kräver en loggad mänsklig handling (vem godkände, när).
- Mänskliga redigeringar loggas separat från AI:ns ursprungsutkast (audit-spår: AI vs människa).
- En säljare ser och godkänner bara utkast för sina egna deals (behörighet).
- Avvisat utkast slängs utan att röra CRM.

**US-5.** Som säljchef vill jag se tid sparad, uppföljningssnabbhet och godkännandegrad, så att jag kan bevisa ROI.
- Mått presenteras aggregerat och respekterar integritet/arbetsrätt på individnivå.
- "Uppföljning inom 24h" mäts från samtalets slut till godkänt mejl skickat.
- Baslinje fångas FÖRE utrullning för jämförelse.

### Tvärgående – GDPR

**US-6.** Som GDPR-ansvarig vill jag att allt kundljud/transkript behandlas enbart inom EU utan modellträning på vår data, så att vi är GDPR-kompatibla.
- All behandling (transkription + språkmodell) sker i EU-datacenter.
- Leverantörsavtal (DPA) förbjuder träning på vår data och definierar lagringstid.
- Kunder informeras om inspelning + AI-behandling; laglig grund/samtycke registreras.
- Registrerades rättigheter stöds – transkript kan raderas på begäran.

### Fas 2 – Offert

**US-7.** Som säljare vill jag att ett offertutkast genereras från samtalet + produkt-/priskontext, så att offerttiden går från timmar till minuter.
- Priser i offerten kommer alltid från en godkänd priskälla (source of truth), aldrig påhittade av AI:n.
- Rabatt över tröskel kräver chefsgodkännande innan offerten kan skickas.
- Offerten använder godkänd PandaDoc-mall med obligatoriska juridiska klausuler.
- Slutlig offert kräver mänskligt godkännande innan den går till kund.

### Fas 3 – Proaktiva förslag

**US-8.** Som säljare vill jag få proaktiva förslag på orörda/riskdeals, så att jag agerar innan de tappas.
- Förslag är ENBART förslag – systemet agerar aldrig på en deal automatiskt.
- Antal förslag per säljare och dag har ett tak (undvik alert-trötthet).
- Säljaren kan snooza/avfärda; systemet respekterar avfärdade förslag.
- Förslag baseras på objektiva signaler (dagar inaktiv, stadie-ålder) med ev. AI-motivering ovanpå.

---

## Globala affärsregler (gäller hela systemet)
- Människan godkänner alltid innan något lämnar systemet (CRM-skrivning, mejl, offert).
- Allt AI:n genererar är spårbart och åtskilt från mänskliga ändringar i en audit-logg.
- Vid osäkerhet/låg konfidens: flagga, gissa inte.
- All persondatabehandling sker i EU; ingen träning på vår data.
- Behörighet: en användare når bara sina egna deals/utkast.

## Hårda krav / grindar att lösa innan produktion
- GDPR: EU-residens, DPA:er, kundinformation och laglig grund på plats.
- Datakvalitet: inga felaktiga autoskrivningar i pipelinen.
- Svenska: transkription verifierad mot riktiga egna samtal, inte bara benchmarks.

## Koppling till byggleveransen (Inlämning 2 – sikta på VG)
Planen ska göra det enkelt att leverera följande i byggfasen, så håll den konkret och byggbar:
- **.NET-backend med affärslogik** som löser något konkret i caset (t.ex. utkast- och godkännandelogik, fältvalidering mot Pipedrive, audit-skrivning).
- **En AI-automation (n8n)** som hänger ihop med backend/databas (t.ex. transkript → strukturerad extraktion → utkast → CRM-skrivning efter godkännande).
- **Säkerhetsanalys mappad mot OWASP LLM Top 10** med prioritering, motiverade bedömningar och konkreta åtgärder + avvägningar (se leverabel 10).
- **Underlag för kritisk reflektion:** notera under planeringen var AI-stöd är starkt och var det sannolikt behöver korrigeras manuellt, samt designval där alternativ valdes bort – råmaterial för reflektionen om när AI är rätt verktyg och inte.
VG-nivå innebär: medvetna och redovisade designval, prioriterad säkerhetsanalys med avvägningar, och slutsatser som håller utöver detta enskilda projekt.

## Leverera följande
1. Problemanalys: bekräfta eller utmana rotorsak, faser och prioritering.
2. Arkitektur: rita dataflödet för den delade kärnan + hur fas 2 och 3 återanvänder den. Inkludera explicit hur en Teams-inspelning matchas till rätt deal/kontakt i Pipedrive.
3. Tech stack: bekräfta att planen håller sig till de **låsta valen** och beskriv hur komponenterna kopplas ihop (.NET ↔ n8n ↔ Whisper ↔ Azure OpenAI ↔ PostgreSQL ↔ Pipedrive). Föreslå inte alternativa komponenter; flagga endast om ett låst val är en genuin blockerare och varför.
4. Faseplan med MVP-avgränsning: vad ingår i fas 1, vad gör det inte, och varför. Definiera dessutom en **demobar MVP för kursens byggfas (2 veckor)** – manuellt uppladdad ljudfil → transkript → AI-utkast → mänskligt godkännande → skrivning till en Pipedrive-sandbox – avgränsad från det fulla produktionsmålet (Graph-ingestion, SSO, full audit). MVP:n ska tydligt omfatta **(a) en .NET-backend med affärslogik** och **(b) en AI-automation i n8n**, eftersom det är de två obligatoriska byggdelarna i Inlämning 2.
5. Affärsregler: granska reglerna per user story, flagga luckor och konflikter.
6. Risk, datakvalitet och felhantering (inkl. låg konfidens).
7. Mätning: vilka mått bevisar värde och hur de mäts.
8. Grov budget: löpande drift vs utvecklingskostnad, jämfört mot att köpa Gong. Var tydlig med kostnadsbasen: **självhostad Whisper (compute)** är det låsta valet; ange serverkostnad, inte per minut. Visa känslighet för samtalslängd (t.ex. 12 vs 30 min snitt) eftersom transkriptionsvolymen drivs av den.
9. Kompetens/roller som krävs för bygge och drift.
10. **Säkerhetsanalys mappad mot OWASP LLM Top 10:** gå igenom varje relevant risk (t.ex. LLM01 Prompt Injection, LLM02 Insecure Output Handling, LLM06 Sensitive Information Disclosure), ange var i flödet den uppstår, **prioritera** riskerna och föreslå **konkreta åtgärder med avvägningar**. Markera vilka som inte är relevanta och varför.

Ställ följdfrågor om något är oklart innan du levererar planen.
