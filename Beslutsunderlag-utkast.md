# Beslutsunderlag: AI-stöd för säljteamets efterarbete

**Till:** Camilla Eriksson, Head of Sales, FlowPilot
**Från:** [Konsult]
**Datum:** 7 juni 2026
**Ärende:** Underlag för beslut om att bygga ett eget AI-stöd som tar bort admin efter säljsamtal

---

## Sammanfattning

Du beskrev problemet rakt: säljarna lägger 30–40 % av tiden på admin, och ibland tappar ni deals för att en uppföljning kom för sent eller en anteckning aldrig blev gjord. Min bedömning efter att ha gått igenom er situation är att det verkliga problemet inte är *mängden* admin, utan **att viktig information om en affär faller bort i glappet mellan samtalet och nästa steg**. Det är där deals tappas — inte på produkten.

Jag rekommenderar att ni bygger ett eget, avgränsat AI-stöd som gör grovjobbet efter varje säljsamtal: lyssnar på inspelningen, skriver ett utkast till CRM-anteckning, föreslår fältuppdateringar i Pipedrive och skriver ett utkast till uppföljningsmejl. **Säljaren godkänner — AI:n bestämmer ingenting själv.** Vi börjar smalt (efterarbetet), bevisar att det fungerar, och bygger sedan vidare mot offertutkast och proaktiva påminnelser.

Det här dokumentet är vårt kompletta lösningsförslag. Det går igenom sju områden, med våra val gjorda och motiverade, så att du kan ta ställning till erbjudandet i sin helhet.

**Vi bygger i tre faser:**

- **Fas 1 (MVP):** Samtal → CRM-anteckning + fältförslag + utkast till uppföljningsmejl. Säljaren godkänner.
- **Fas 2:** Offertutkast på minuter istället för timmar, byggt på godkända prismallar.
- **Fas 3:** Proaktiva förslag på deals som riskerar att tappas (störst nytta men högst risk — byggs sist).

---

## 1. AI-tekniker och alternativ

Lösningen består av två AI-steg som hänger ihop:

1. **Tal till text (transkribering):** samtalsinspelningen blir en textversion.
2. **Text till struktur (språkmodell):** texten omvandlas till en kort anteckning, förslag på fältändringar och ett mejlutkast.

**Vi har vägt tre möjliga arkitekturer mot varandra** — valet styr både kostnad och risk:

- **Direkt API-anrop** — vi skickar samtalstexten direkt till en språkmodell tillsammans med tydliga instruktioner och får tillbaka ett resultat. Enkelt, billigt, förutsägbart.
- **RAG (modellen slår upp i er egen kunskapsbank först)** — bra när svaret kräver information som modellen inte har, t.ex. er prislista eller tidigare deals. Behövs inte i Fas 1, eftersom allt vi behöver redan finns i själva samtalet. Blir relevant i Fas 2 (priser) och Fas 3 (deal-historik).
- **Agentic (AI:n tar flera steg själv och utför handlingar)** — kraftfullt men svårare att kontrollera, och olämpligt när AI:n inte får agera på egen hand.

**Vårt val: direkt API-anrop i ett styrt flöde.** AI:n körs i ett bestämt, kontrollerat flöde (transkribera → analysera → skapa utkast) där den aldrig agerar utan att en säljare godkänner. Det ger er snabbast nytta med lägst risk, och det är så vi bygger Fas 1. RAG kopplas på i Fas 2–3 (prislista och deal-historik) när grunden är bevisad.

**Modellval (med EU-datakrav som filter):**

- **Transkribering:** vi använder **Whisper i egen drift inom EU** (open source, vilket också ger er full kontroll och fri flytträtt), med *speaker diarization* (skiljer på vem som säger vad) eftersom det är samtal mellan säljare och kund. Azure AI Speech (EU) är ett likvärdigt alternativ vi övervägt; vi väljer Whisper för dataresidens och avsaknad av inlåsning.
- **Språkmodell:** vi använder **Azure OpenAI i EU-region (GPT-4o-klass)**. Er data stannar inom EU och **används inte för att träna leverantörens modeller**. Som dokumenterad reservleverantör (om priser eller villkor ändras) använder vi Mistral, som är europeisk — bytet är förberett i arkitekturen (se kategori 7).

**Jämfört med att köpa färdigt (Gong/Chorus):** snabbare att komma igång, men dyrare och inte anpassat efter just er pipeline. Ni har redan testat och förkastat det på pris och passform. **Vi bygger därför en egen lösning** — den blir billigare i drift och gör exakt det ni behöver. Priset är ett förvaltningsansvar som vi adresserar i kategori 6.

---

## 2. Implementering och utvärdering

**MVP — det minsta som måste fungera för att ni ska ha nytta:**

> En säljare laddar upp en samtalsinspelning → samtalet transkriberas → en språkmodell skapar utkast till CRM-anteckning, förslag på fältuppdateringar och ett uppföljningsmejl → säljaren granskar och godkänner i ett enkelt gränssnitt → godkänd information skrivs till Pipedrive.

Allt annat bygger på att den här loopen sitter. Vi börjar medvetet med **manuell uppladdning av ljudfil** istället för automatisk hämtning från Teams, eftersom Teams-integrationen är den krångligaste biten — då kan kärnan byggas och testas direkt, och Teams-automatiken kopplas på när resten är bevisad.

**Tekniska komponenter:**

- **Backend/API:** .NET (ASP.NET Core) — navet som håller ihop flödet.
- **Flödesmotor:** n8n — orkestrerar stegen (transkribera → analysera → skapa utkast → skriva till CRM).
- **AI-tjänster:** Whisper i egen EU-drift (transkribering) + Azure OpenAI i EU (analys och textutkast).
- **Databas:** PostgreSQL — lagrar transkript, utkast, godkännandestatus och en spårningslogg.
- **Godkännande-gränssnitt:** en lättviktig webbapp där säljaren ser och godkänner utkast.
- **Integrationer:** Pipedrive (CRM), senare Microsoft Graph (Teams), Gmail och PandaDoc.

**Hur ni vet att det fungerar — mät detta (och fånga ett nuläge *innan* lansering):**

- **Tid sparad per samtal:** admin-tid idag vs. efter. Mål: från ~40 min till ~10 min per deal-interaktion.
- **Uppföljningshastighet:** tid från avslutat samtal till skickat uppföljningsmejl. Mål: inom 24 timmar.
- **CRM-datakvalitet:** stickprov på hur många kritiska fält som är korrekt ifyllda, före vs. efter.
- **Godkännande-/redigeringsgrad:** hur ofta säljaren ändrar i utkasten — visar om kvaliteten håller.

Win-rate är intressant men påverkas av för många andra faktorer för att vara ett rättvist mått i tidig fas — det är ett mål på sikt, inte en startmätare.

---

## 3. Risker och säkerhet

**Om AI:n har fel.** Den allvarligaste risken är att AI:n "hittar på" — t.ex. ett felaktigt nästa steg, ett pris som aldrig nämndes, eller ett kundlöfte som inte gavs — och att en stressad säljare klickar godkänt utan att läsa. Konsekvensen är förstörd pipeline-data eller en pinsam felaktighet i ett kundmejl. Så här begränsar vi det:

- **Inget skrivs automatiskt.** Allt går via godkännande; AI:n föreslår, människan beslutar.
- **AI:n får bara röra utvalda fält** och får aldrig stänga en deal (won/lost), byta dealägare eller ändra stora värden utan uttrycklig bekräftelse.
- **Osäkerhet flaggas i stället för att gissas** — är modellen osäker lämnas fältet tomt och markeras "behöver verifieras".
- **Spårningslogg:** allt AI:n skrivit märks med "AI-genererat, godkänt av [säljare], [tidpunkt]", så det går att följa upp och vid behov rensa.
- **Testas i en avskild Pipedrive-miljö** innan det får röra skarp data.

**Säkerhetsrisker:**

- **Manipulerade instruktioner (prompt injection):** om någon medvetet säger saker i ett samtal för att lura systemet. Hanteras genom att AI:n bara får föreslå utkast, aldrig utföra handlingar, samt tydliga systeminstruktioner.
- **Dataläckage:** känsliga kunduppgifter hanteras inom EU, med leverantörsavtal som förbjuder träning på er data (se kategori 4).
- **Obehörig åtkomst:** inloggning via ert Google Workspace (SSO), och **varje säljare ser bara sina egna deals och utkast**.

---

## 4. GDPR och persondata

**Ja, lösningen hanterar personuppgifter** — kundernas namn, kontaktuppgifter, deras inspelade röst och vad de sagt i samtalet. Syftet är att effektivisera säljarnas efterarbete och hålla CRM:et aktuellt.

**Rättslig grund:** för den interna bearbetningen är *berättigat intresse* sannolikt grunden, men **själva inspelningen och att skicka materialet till en AI-tjänst kräver att kunderna informerats och att laglig grund/samtycke finns registrerat**. Ett samtycke till att *spela in* täcker inte automatiskt att materialet *AI-bearbetas*. Det här bör er DPO eller jurist bekräfta.

**Tredjepartstjänst:** ja, data skickas till en AI-leverantör (Azure OpenAI eller Mistral). Det innebär att ni är personuppgiftsansvariga och leverantören personuppgiftsbiträde. Det löses genom att:

- köra all bearbetning i **EU-region** med **DPA (biträdesavtal)** som **förbjuder träning på er data**,
- **minimera data** — radera originalljudet snabbt efter transkribering och spara transkript/utkast bara en bestämd period,
- uppdatera samtalsbriefingen ("Vi spelar in och kan använda AI-verktyg för intern sammanfattning") och er integritetsinformation.

**Detta är en grind som måste lösas innan bygget tas i produktion** — det kan annars blockera hela projektet. Externa länkar för fördjupning: [Integritetsskyddsmyndigheten (IMY)](https://www.imy.se/) och [Azure OpenAI – data, privacy och EU Data Boundary](https://learn.microsoft.com/azure/ai-services/openai/concepts/data-privacy).

---

## 5. Etiska aspekter

- **Transparens mot kunden:** gränsen går inte vid om kunden "vet", utan vid att en människa läser och tar ansvar för det som skickas. Ett mejl som säljaren godkänt och skickar från sin egen adress är inte annorlunda än att använda en mall. Sätt ändå en intern policy för vad som alltid kräver mänskligt öga.
- **Rättvisa/orättvisa utfall:** taligenkänning kan bli sämre för vissa dialekter, brytningar eller dålig ljudkvalitet, vilket kan ge sämre anteckningar för vissa kunder eller säljare. Det fångas genom att verifiera transkriberingen mot riktiga egna samtal och flagga låg kvalitet för manuell granskning.
- **Var människan måste besluta:** säljaren godkänner **alltid** innan något lämnar systemet. AI:n får aldrig på egen hand skicka ett mejl, stänga en deal eller ändra pipeline. Att låta AI:n skriva ett mejl som låtsas om en personlig relation som säljaren inte har är över gränsen — utkasten ska vara ärliga mot vad som faktiskt sades.

---

## 6. Kompetens och utbildning

**För att använda lösningen i vardagen** behöver säljarna inte vara tekniska. De behöver förstå tre saker:

1. AI:ns utkast kan vara fel — att godkänna innebär att man tar personligt ansvar.
2. Hur man flaggar en felaktig anteckning (så systemet kan förbättras).
3. Att snabba genomklick utan att läsa förstör värdet och datakvaliteten.

Det svåra här är **beteendeförändring, inte teknik**. Min rekommendation är att starta med ett litet pilotteam — gärna ett par av de säljare som är *minst* förtjusta i nya verktyg. Fungerar det för dem fungerar det för alla.

**För att underhålla lösningen över tid** krävs en teknisk ägare som hanterar uppdateringar, eventuella modellbyten, Pipedrives fältschema och datakvalitet. I början kan en extern konsult bygga och förvalta, men när ni växer mot 15 säljare bör ni ha en intern ägare (t.ex. RevOps) eller ett tydligt förvaltningsavtal. **Att bygga något ingen internt förstår är en risk i sig.**

---

## 7. Beroende och kostnad

**Grov månadskostnad i drift (Fas 1).** Antaganden: ~100 samtal/vecka ≈ 433 samtal/månad, snittsamtal ~30 min.

- **Transkribering:** 433 samtal × 30 min ≈ 13 000 minuter (~217 timmar) ljud/månad.
  - Egen Whisper-drift i EU (serverkostnad, inte per minut): i storleksordningen **~700–1 000 kr/mån**.
- **Språkmodell (analys + mejlutkast):** per samtal ca 7 000 tokens in (transkript + instruktion) och ~800 tokens ut. 433 samtal ≈ **~3,0 miljoner tokens in** och **~0,35 miljoner ut/månad**. Med GPT-4o-klass i EU (~$2,5/milj in, ~$10/milj ut): 3,0 × 2,5 + 0,35 × 10 ≈ **~12 USD ≈ ~150 kr/mån**. Med marginal för omkörningar: **~300–500 kr/mån**.
- **Drift/hosting (.NET-app, n8n, databas i EU):** **~1 000 kr/mån**.

**Summa löpande: ~2 000–2 500 kr/mån.** Engångskostnad för utveckling av Fas 1: i storleksordningen **80 000–150 000 kr** (konsultbygge), som sedan amorteras över tid.

**Jämfört med att köpa Gong/Chorus** för ert team: typiskt **~15 000–25 000 kr/mån**. Även med utvecklingskostnaden inräknad blir eget bygge betydligt billigare över ett år — och anpassat efter er pipeline.

**Externa beroenden och vad som händer om de slutar fungera:**

- **AI-leverantör (Azure OpenAI, med Mistral som förberett alternativ)** — om den ligger nere pausas utkasten; säljarna kan jobba manuellt under tiden. Inget skarpt fel uppstår eftersom inget sker automatiskt.
- **Pipedrive, Teams, Gmail, PandaDoc** — befintliga verktyg ni redan är beroende av; lösningen lägger inte till nytt kritiskt beroende där.

**Inlåsning och leverantörsbyte:** vi bygger med ett **abstraktionslager** mellan vår kod och AI-leverantören, så att vi kan byta från Azure OpenAI till Mistral (eller annan) utan att bygga om flödet. Whisper är dessutom öppen källkod och kan flyttas fritt. Inlåsningsrisken är därmed **låg** så länge vi undviker leverantörsspecifika funktioner utan reservplan.

---

## Rekommendation och leveransupplägg

Vår rekommendation är tydlig: **bygg Fas 1 som beskriven MVP**, med säljaren som beslutsfattare och AI:n som assistent. Det är ett realistiskt och kostnadseffektivt bygge som angriper det verkliga problemet — att deal-kritisk information faller bort mellan samtal och uppföljning. Så här lägger vi upp leveransen:

1. **Fas 0 – GDPR och grund (vecka 1):** vi tar fram uppdaterat samtyckes-/informationsspråk, säkerställer DPA och EU-residens med leverantörerna och stämmer av med er DPO. Detta är klart innan något tas i skarp drift.
2. **Fas 1 – bygge av MVP:** vi bygger och driftar lösningen som extern leverantör. CRM-/dataägaren hos er (förslagsvis en person i säljledningen eller RevOps) utses som intern kontaktpunkt och tar successivt över förvaltningen i takt med att teamet växer mot 15 säljare.
3. **Pilot:** vi rullar ut till **två säljare som idag är mest skeptiska till nya verktyg** — fungerar det för dem fungerar det för hela teamet — och mäter mot nuläget innan bred lansering.

Med detta upplägg får ni en lösning som tar bort efterarbetet, håller pipelinen aktuell och betalar igen sig snabbt jämfört med en färdig produkt. Vi är redo att starta Fas 0 så snart ni ger klartecken.
