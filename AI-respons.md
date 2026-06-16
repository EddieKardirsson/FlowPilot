Filen är trunkerad — jag läser den saknade delen med Case 3 nu.Nu har jag allt underlag. Här kommer analysen för **Case 3 — Camilla Eriksson, FlowPilot**.

---

# Behovsanalys: Case 3 — Camilla Eriksson, FlowPilot

## Inledande läsning av kundens ton

Camillas mejl är kortfattad, direkt och hypotesdriven. Hon har redan identifierat ett problem, testat en lösning (fler Pipedrive-påminnelser) och konstaterat att det inte funkar. Hon nämner konkreta siffror — 300 deals, 100 samtal/vecka, 200k ARR/deal, 2–3 timmar per offert. Det är en person som tänker i affärseffekt, inte i teknik. Hon har tittat på marknaden (Gong, Chorus) och förkastade det på pris och fit. **Hon vill ha ett beslutsunderlag för vad som är realistiskt att bygga själv** — inte en produkt-pitch.

---

## Bilaga 2 — Svar: Vad vi har idag (nulägesbild)

| Komponent | Status | Notering |
|---|---|---|
| CRM | Pipedrive | ~300 aktiva deals, ~5 000 kontakter. Pipedrive har API och webhook-stöd — bygger väl på. |
| Samtalsinspelning | Teams-inspelningar | Gong-provet gick ut. Teams sparar MP4/M4A lokalt eller i OneDrive/SharePoint — behöver pipeline för att hämta filerna automatiskt. |
| E-post | Google Workspace | Gmail API tillgänglig. Möjlig kanal för automatiserade follow-up-utkast. |
| Offert-verktyg | PandaDoc | Mallar finns. PandaDoc har API — möjligt att injicera AI-genererat innehåll i befintliga mallar. |
| Marketing | HubSpot | Inte kopplat till Pipedrive — en känd smärtpunkt som kan adresseras parallellt. |
| Integrationer | Pipedrive ↔ Google. Inget mer. | Stor integrationsyta att bygga — Teams, HubSpot och PandaDoc saknar kopplingar. |
| Volymer | ~100 samtal/vecka | Ger ca 20 timmar råljud/vecka om snittsamtal är 12 min. Skalbart men inte trivialt. |

**Teknisk mognadsnivå hos Camilla:** Affärsorienterad, inte teknisk. Hon förstår verktyg och pipeline-logik men är inte en byggarе. Lösningen måste ha ett tydligt godkännandeflöde — säljaren är gate-keeper, inte systemet.

---

## Bilaga 3 — Svar: Frågor Camilla behöver hjälp att förstå

### AI-tekniker och alternativ

**Vilken AI är bäst på att förstå tal? Hur väljer vi rätt verktyg för att transkribera och sammanfatta?**

Det finns två steg: *transkribering* (tal → text) och *sammanfattning* (text → strukturerat innehåll).

- **Transkribering:** OpenAI Whisper är industristandard för tal-till-text och hanterar svenska bra. Den kan köras via API (billig, enkel) eller lokalt (mer kontroll, GDPR-fördelaktig). Alternativ är AssemblyAI och Deepgram som erbjuder speaker-diarization (vem säger vad) som är värdefullt i säljsamtal.
- **Sammanfattning och strukturering:** Här används en LLM (t.ex. GPT-4o eller Claude). Man ger den transkriptet + ett strukturerat promptformat ("extrahera: kundproblem, nästa steg, dealstatus, follow-up-tonläge") och får tillbaka strukturerad data.
- **Rekommendation för FlowPilot:** Whisper för transkribering + GPT-4o eller Claude Sonnet för analys och textutkast. Det är beprövat, kostnadseffektivt och går att byta ut.

**Måste vi köpa en färdig produkt eller kan vi bygga eget? Vad är skillnaden?**

| | Färdig produkt (Gong/Chorus) | Egenutvecklat |
|---|---|---|
| Kostnad | 50–150k SEK/år för 6+ säljare | 30–80k SEK setup + ~3–5k/mån drift |
| Fit | Generisk — ej anpassad till FlowPilot | Exakt enligt er pipeline-logik |
| Tid till värde | Veckor | 2–4 månader för etapp 1 |
| Kontroll | Låg (leverantörsberoende) | Hög |
| Underhåll | Ingår i pris | Kräver teknisk resurs |

För FlowPilots storlek och specifika krav är **egenutvecklat realistiskt** — men kräver att någon äger den tekniska förvaltningen.

---

### Implementering och utvärdering

**Vad är realistiskt att bygga i etapp 1 vs vänta med?**

**Etapp 1 (2–6 veckor):**
- Hämta Teams-inspelning → transkribera med Whisper → skicka till LLM → generera strukturerad CRM-anteckning + follow-up-utkast → säljaren godkänner i ett enkelt UI → data skrivs till Pipedrive.
- Detta är kärnan. Allt annat bygger på att den här loopen fungerar.

**Etapp 2 (efter validering):**
- Proaktiva förslag på nästa steg baserat på dealstatus och samtalets innehåll.
- Automatisk synk HubSpot ↔ Pipedrive för lead-context.

**Etapp 3 (om etapp 1–2 fungerar):**
- Offert-utkast via PandaDoc API med kundanpassat innehåll.
- Analys av win/loss-mönster baserat på transkript.

**Hur mäter vi om det fungerar?**

Tre mätpunkter Camilla bör definiera *innan* lansering:

1. **Tid sparad per samtal** — mät admin-tid manuellt idag, jämför efter. Mål: minska från ~40 min till ~10 min per deal-interaktion.
2. **Follow-up-hastighet** — hur lång är genomsnittstid från avslutat samtal till skickat follow-up-mejl idag vs. efter? Mål: under 2 timmar.
3. **CRM-datakvalitet** — stickprov: hur många kritiska fält är korrekt ifyllda idag vs. efter? Baseline-mätning är nödvändig.

Win-rate är relevant men är en lagging indicator — det tar 3–6 månader att se signifikant skillnad och påverkas av för många andra faktorer för att vara primärt mått i tidig fas.

---

### Risker och säkerhet

**Vad händer om AI:n hittar på saker i en CRM-anteckning som säljaren godkänner utan att läsa?**

Detta är den allvarligaste operationella risken. En säljare som blindgodkänner felaktig data — t.ex. fel nästa steg, fel avtalsstorlek, felciterat kundlöfte — kan förstöra en deal eller skapa en intern missuppfattning som är svår att spåra.

Motåtgärder:
- **Aldrig auto-push till CRM.** Allt går via ett godkännandeflöde med explicit bekräftelse per fält, inte ett blankt "OK".
- **Konfidensmarkering** — om AI:n är osäker på ett fält (t.ex. prisnivå nämndes vagt) ska det flaggas som "behöver verifieras" snarare än gissas.
- **Audit-log** — all data som skrivs till Pipedrive ska märkas med "AI-genererat, godkänt av [säljare] [timestamp]" för spårbarhet.

**Hur garanterar vi att inget hamnar fel i CRM:et och förstör pipeline-datan?**

- Bygg med Pipedrive API:et i **utkast-läge** — skriv aldrig direkt till befintliga deal-fält utan att säljaren sett det.
- Testa på ett isolerat Pipedrive-projekt/pipeline innan live.
- Rollback-plan: alla AI-skrivna fält ska kunna identifieras och rensas om något går systematiskt fel.

---

### GDPR och persondata

**Vi spelar in samtal med kunder. Vad gäller för att skicka dem till en AI-tjänst?**

Detta är det mest juridiskt komplexa området och kräver att FlowPilot involverar sin legala funktion eller ett ombud. Det som kan konstateras ur ett systemperspektiv:

- **Samtycke till inspelning ≠ samtycke till AI-bearbetning.** Om befintliga samtycken bara täcker inspelning för intern uppföljning, täcker de troligtvis *inte* att materialet skickas till en tredjepartstjänst (OpenAI, etc.) för bearbetning.
- **Dataminimering** — ett klokt val är att transkribera och ta bort originalljudet snabbt, och att anonymisera/pseudonymisera kundnamn i transkriptet *innan* det skickas till LLM-tjänsten.
- **DPA (Data Processing Agreement)** — OpenAI, Azure OpenAI och Anthropic erbjuder alla DPA:er. Om FlowPilot använder Azure OpenAI Service finns extra kontroll: data processas inte för modellträning och stannar inom EU-regioner.
- **Rekommendation:** Uppdatera samtalsbriefingen ("Vi spelar in detta samtal och kan använda AI-verktyg för intern sammanfattning") och ta DPA med vald AI-leverantör.

**Behöver vi nytt samtycke från kunderna? Vad säger våra DPA:er med kunderna?**

Ja, troligtvis krävs antingen uppdaterat samtycke eller uppdaterad integritetspolicy med tydligare formulering om AI-bearbetning. Det bör granskas mot existerande kundavtal. Prioritera detta i etapp 0 — det kan blocka hela projektet om det inte löses i tid.

---

### Etiska aspekter

**Är det okej att skicka ett AI-genererat follow-up-mejl utan att kunden vet?**

Det finns en glidande skala här:
- **Säljaren skriver, AI föreslår formulering** → Fullt acceptabelt, inte annorlunda än att använda en e-postmall.
- **AI genererar utkast, säljaren läser och godkänner, skickas från säljarens adress** → Acceptabelt om säljaren faktiskt läser och tar ansvar för innehållet.
- **AI genererar och skickar automatiskt utan mänsklig granskning** → Problematiskt — inte för att kunden "vet" utan för att ingen tar ansvar för innehållet.

Gränsen går vid *mänsklig granskning och ansvar*, inte vid transparens mot kunden. Det är dock klokt att sätta en intern policy: vad godkänner FlowPilot att skicka utan läsning, och vad kräver alltid mänskligt öga?

**Var går gränsen mellan att hjälpa säljaren och att fejka relation?**

Om AI:n genererar ett mejl som låtsas ha personlig kännedom ("Jag tänkte på det du sa om er expansion till Norge") baserat på transkript — utan att säljaren har den kontexten levande i minnet — är det på gränsen till vilseledande. Lösningen är att AI-utkast ska vara *transparenta* för säljaren om varifrån de drar sin kontext, så säljaren kan värdera om det är autentiskt nog att stå bakom.

---

### Kompetens och utbildning

**Vad behöver mina säljare kunna för att använda systemet korrekt?**

Minimiuppsättning:
1. Förstå att AI-output *alltid* kan vara fel och att godkännande innebär personligt ansvar.
2. Veta hur de flaggar en felaktig AI-anteckning i systemet (feedback-loop).
3. Förstå att snabba genomklick utan läsning saboterar systemets värde.

Det är beteendeförändring, inte teknisk utbildning, som är svårt. Camilla behöver sätta normen tidigt — helst med ett pilotteam av de mest teknikvänliga säljarna.

**Behöver vi anställa en teknisk roll för att förvalta lösningen?**

Ja, på sikt. I tidig fas kan en extern konsult bygga och förvalta, men vid ~15 säljare och full pipeline-integration behöver FlowPilot antingen en intern RevOps/systemägare eller ett tydligt konsultavtal. Att bygga något ingen internt förstår är en operationell risk.

---

### Beroende och kostnad

**Vad är total kostnad jämfört med Gong/Chorus?**

Ungefärlig kalkyl för FlowPilots storlek (6 säljare, ~100 samtal/vecka):

| Post | Kostnad |
|---|---|
| Whisper API (transkribering, ~100 samtal/v à 12 min) | ~400–600 kr/mån |
| GPT-4o / Claude API (sammanfattning, follow-ups) | ~800–1 500 kr/mån |
| Hosting/infra (n8n eller cloud functions) | ~500–1 000 kr/mån |
| Setup/development (etapp 1) | 80–150k SEK engång |
| **Total löpande** | **~2 000–3 500 kr/mån** |

Gong för 6 säljare: typiskt 15 000–25 000 kr/mån. **Eget bygge är 5–10x billigare i drift** om setup-kostnaden amorteras över 12 månader.

**Vad händer om vi måste byta AI-leverantör om ett år?**

Om systemet byggs med ett abstraktionslager (API-anrop isolerade i ett adapters-lager) kan man byta från GPT-4o till Claude eller Gemini utan att behöva bygga om hela flödet. Whisper är open source och kan köras lokalt — leverantörsbyte där är fritt. **Bygg aldrig direkt mot en leverantörs proprietära features utan att ha en exit-plan.**

**Hur skalar kostnaderna när vi växer från 6 till 15 säljare?**

API-kostnaderna skalas linjärt med volym — 15 säljare ger ungefär 2,5x fler samtal → API-kostnad ~5 000–8 000 kr/mån. Fortfarande långt under Gong/Chorus-priser. Infrastruktur skalas mer stegvis. Den riktiga skalningskostnaden är förvaltning och vidareutveckling — inte API:erna.

---

## Övergripande analys

### 1. Vad är kundens egentliga problem?

Ytligare sagt: admin tar för lång tid. Det egentliga problemet är djupare — **FlowPilot har ett informationsdisciplin-problem**. Kritisk deal-information faller ur systemet eftersom dokumentationsarbetet är mänskligt och tidspressat. Det leder till förlorade deals, inte för att produkten är fel, utan för att relationen tappas i transitionen mellan samtal och nästa kontakt. AI löser inte admin — AI löser informationsförlust.

### 2. Var hjälper AI — och vilken nivå?

- **Nivå 1 (Generativ AI):** Follow-up-mejl och offert-utkast. Enkelt att implementera, snabb ROI.
- **Nivå 3 (RAG):** Proaktiva nästa-steg-förslag baserade på dealhistorik och transkriptbibliotek — "baserat på liknande deals i er pipeline, typisk nästa åtgärd är X".
- **Nivå 4 (Agentic automation):** Hämta inspelning → transkribera → analysera → skriv till CRM → trigga nästa workflow. Möjligt och klokt att bygga mot, men etapp-vis.

Kärnan är **tal-till-struktur-pipeline** med mänsklig godkännandeloop — det är Nivå 1–3 som ger störst effekt och är realistisk att bygga.

### 3. Vad blir svårt?

- **GDPR och samtycke** — detta måste lösas juridiskt *innan* något byggs. Blockande risk.
- **Beteendeförändring** — säljare som godkänner utan att läsa skapar falsk trygghet och felaktig pipeline-data. Svårare än tekniken.
- **Integrationsdjup** — Teams-inspelningar hämtas inte automatiskt, Pipedrive-skrivningar kräver mappning av deras specifika fält, PandaDoc-integration är icke-trivial. Det är tre separata integrationer som måste fungera i kedja.
- **Qualitetsvalidering** — hur vet man att AI:n gör det rätt? Man behöver ett system för att mäta precision på CRM-anteckningar, vilket kräver manuell stickprovskontroll i tidig fas.

### 4. Tre frågor att ställa kunden först

1. **"Vem i ert team äger den tekniska förvaltningen när jag är klar?"** — Om svaret är "ingen", behöver vi prata om det innan vi börjar. En lösning ingen internt förstår är sårbarare än att inte ha en.
2. **"Vad är ert befintliga samtyckesspråk vid samtalsinspelning, och har ni en legal kontaktperson?"** — GDPR-frågan kan blocka hela projektet och måste upp på bordet dag ett.
3. **"Vilka är de två säljare i teamet som är mest motvilliga mot nya verktyg?"** — De är testgruppen. Om systemet fungerar för dem, fungerar det för alla. Bygg för dem, inte för early adopters.

---

## Pitch (30 sekunder)

> Min kund är Camilla Eriksson, Head of Sales på FlowPilot. Det egentliga problemet är inte admin-volym — det är informationsförlust. Deal-kritisk kunskap faller ur systemet varje gång ett samtal avslutas utan dokumentation. AI hjälper genom att automatiskt transkribera säljsamtal, strukturera CRM-anteckningar och generera follow-up-utkast — med säljaren som godkännare, inte systemet. Innan vi bygger något behöver jag veta: vem äger lösningen internt, är GDPR löst, och vilka säljare ska vi designa för.