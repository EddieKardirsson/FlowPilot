# Byggplan – FlowPilot AI-säljassistent (MVP, Inlämning 2)

> Denna byggplan är resultatet av planeringsprompten i `flowpilot_planeringsprompt.md` och är konsistent med de **låsta valen** i `Beslutsunderlag-utkast.md`. Den är skriven för att en AI-agent ska kunna följa den steg för steg. Agenten ska även läsa `AGENTS.md` för konventioner och skyddsräcken.

Omfattning: den **demobara MVP:n** för kursens byggfas (2 veckor), dvs. Fas 1 (efterarbete). Fas 2 (offert) och Fas 3 (proaktiva förslag) ingår inte i bygget men kärnan ska byggas så att de kan återanvändas.

---

## 1. Problemanalys (kort)

Rotproblem: deal-kritisk information faller bort mellan samtal och uppföljning. Lösningen tar bort efterarbetet efter säljsamtal: inspelning → transkript → AI-utkast (CRM-notering, fältförslag, follow-up-mejl) → **säljaren godkänner** → skrivning till Pipedrive. Människan är alltid grind; systemet agerar aldrig självständigt.

---

## 2. Arkitektur (MVP-dataflöde)

```mermaid
flowchart TD
    seller["Säljare (React-UI)"] -->|"laddar upp ljudfil"| api["FlowPilot.Api (.NET)"]
    api -->|"sparar Recording + trigger"| n8n["n8n-workflow (AI-automation)"]
    n8n -->|"ljud"| whisper["faster-whisper (självhostad, EU)"]
    whisper -->|"transkript + diarization"| n8n
    n8n -->|"transkript + prompt"| llm["Azure OpenAI (EU)"]
    llm -->|"strukturerad JSON"| n8n
    n8n -->|"POST strukturerat utkast"| api
    api -->|"affärsregler: matchning, vitlista, konfidens"| db[("PostgreSQL")]
    seller -->|"granska/redigera/godkänn"| api
    api -->|"vid godkännande: skrivning + audit"| pipedrive["Pipedrive REST"]
    api -->|"vid skicka: mejlutkast"| gmail["Gmail API"]
```

Ansvarsfördelning (viktig för Inlämning 2 – två obligatoriska byggdelar):
- **n8n = AI-automationen:** orkestrerar ingestion → transkription (faster-whisper) → LLM-extraktion (Azure OpenAI) → postar strukturerad data till .NET-API:t.
- **FlowPilot.Api (.NET) = affärslogiken:** deal-matchning, fält-vitlista, konfidenströsklar, persistens, godkännandeflöde, audit-logg och Pipedrive-/Gmail-skrivning.

Återanvändning: samma kärna (transkript → strukturerad extraktion → godkännande → skrivning) återanvänds i Fas 2 (offertutkast via PandaDoc) och Fas 3 (proaktiva förslag).

**Deal-matchning (mekanism, inte bara regel):** koppla samtalet via uppladdarens/deltagarens e-post → Pipedrive-kontakt (`/persons/search`) → öppen deal på kontakten. Vid 0 eller >1 öppna deals sätts `MatchStatus = Unmatched` och utkastet kräver manuell koppling i UI:t innan godkännande.

---

## 3. Teknikstack (låst – ändras inte i bygget)

- **Backend/API:** .NET 8 (ASP.NET Core Web API), C#.
- **Orkestrering:** n8n (workflow exporteras som JSON i repo).
- **Transkription:** självhostad faster-whisper i container (EU), HTTP-endpoint, med speaker diarization.
- **Språkmodell:** Azure OpenAI (EU-region, GPT-4o-klass). Mistral (EU) som förberedd reserv – isolera anropet bakom konfiguration så leverantörsbyte inte rör affärslogiken.
- **Databas:** PostgreSQL (EF Core / Npgsql).
- **Godkännande-UI:** React + Vite + TypeScript.
- **Auth (mål):** Google Workspace-SSO. För MVP/demo: enkel säljaridentitet via konfig/inloggningsstub, men behörighetsregeln "egna deals" ska finnas i koden.
- **Hosting (mål):** EU-region. Lokalt körs allt via `docker-compose` (Postgres, faster-whisper, n8n).

---

## 4. Repo- och solution-struktur

**Solution-root = denna FlowPilot-folder.** Git-repo initieras här. Projekten ligger direkt under roten som `<root>/<project>` (INTE `<root>/src/<project>`). Befintliga `.md`-dokument blir kvar i roten.

```
FlowPilot/                      (solution-root, git-repo)
├── FlowPilot.sln
├── FlowPilot.Api/             (ASP.NET Core Web API – endpoints, DI, config)
├── FlowPilot.Core/            (domänmodeller, affärsregler, interfaces – beror på inget)
├── FlowPilot.Infrastructure/  (EF Core/Postgres, Pipedrive-, LLM-, e-post-, fillagring)
├── FlowPilot.Tests/           (xUnit – enhet + affärsregeltester)
├── flowpilot-web/             (React + Vite + TS – godkännande-UI)
├── n8n/                       (exporterad workflow-JSON + README)
├── docker-compose.yml         (Postgres + faster-whisper + n8n för lokal körning)
├── .gitignore
├── README.md
├── AGENTS.md
├── Byggplan.md
└── (befintliga .md-dokument)
```

Beroenderiktning: `Api → Core`, `Api → Infrastructure`, `Infrastructure → Core`. `Core` beror på ingenting.

---

## 5. Faseplan / MVP-avgränsning

**Ingår i MVP (bygg detta):**
- Manuell uppladdning av ljudfil (ingen Microsoft Graph/Teams-integration).
- Transkription via faster-whisper, LLM-extraktion via Azure OpenAI (i n8n).
- .NET-backend med affärslogik (matchning, vitlista, konfidens, audit).
- Persistens i PostgreSQL.
- Godkännande-UI (lista, granska, redigera, godkänn/avvisa).
- Skrivning till Pipedrive (sandbox/testkonto) vid godkännande.
- Follow-up-mejl som **redigerbart utkast** (skickas bara på explicit handling; Gmail-utskick får stubbas i MVP).
- Säkerhetsanalys mappad mot OWASP LLM Top 10 (PDF).

**Ingår INTE (medvetet avgränsat):**
- Teams/Graph-ingestion, full Google-SSO, Fas 2 (offert), Fas 3 (proaktiva förslag), produktionshosting.

---

## 6. Byggsteg för agenten (i ordning)

### Steg 1 – Initiera repo som solution-root (FÖRST)
- Kör `git init` i FlowPilot-foldern (solution-root).
- Skapa `.gitignore` (.NET: `bin/`, `obj/`; Node: `node_modules/`, `dist/`; hemligheter: `.env`, `*.user`, `appsettings.*.local.json`; n8n-lokala data).
- Skapa tom `README.md` (fylls i senare) och säkerställ att `AGENTS.md` och `Byggplan.md` ligger i roten.
- Skapa solution: `dotnet new sln -n FlowPilot`.
- **Första commit:** "chore: init solution-root repo med byggplan och agents-guide".
- Klar när: `git log` visar första commit och `FlowPilot.sln` finns i roten.

### Steg 2 – Skapa projekt under roten (`<root>/<project>`)
- `dotnet new webapi -n FlowPilot.Api -o FlowPilot.Api`
- `dotnet new classlib -n FlowPilot.Core -o FlowPilot.Core`
- `dotnet new classlib -n FlowPilot.Infrastructure -o FlowPilot.Infrastructure`
- `dotnet new xunit -n FlowPilot.Tests -o FlowPilot.Tests`
- Lägg till alla i solution (`dotnet sln add ...`) och sätt projektreferenser enligt beroenderiktningen.
- Klar när: `dotnet build` går igenom och `dotnet test` kör (tomt).
- Commit: "chore: scaffolda .NET-projekt (Api, Core, Infrastructure, Tests)".

### Steg 3 – Domänmodell och affärsregler (FlowPilot.Core)
Entiteter: `Recording`, `Transcript`, `Draft`, `FieldSuggestion`, `AuditLogEntry`.
Interfaces: `ILlmClient`, `ITranscriptionClient`, `ICrmClient` (Pipedrive), `IEmailClient`, `IFileStore`, `IDraftRepository`, `IAuditLog`.
Affärsregler som ren, testbar logik:
- **Fält-vitlista:** endast tillåtna Pipedrive-fält får föreslås (stadie, nästa steg, värde).
- **Förbjudet utan explicit bekräftelse:** byta deal-ägare, stänga deal (won/lost), ändra värde över tröskel, stadieändring bakåt.
- **Konfidens:** under tröskel (konfigurerbar, default 0.6) → fält lämnas oförändrat / flaggas "behöver verifieras".
- **Matchning:** 0 eller >1 öppna deals → `Unmatched`.
- Klar när: enhetstester täcker vitlista, förbjudna ändringar och konfidenströskel.
- Commit: "feat(core): domänmodell och affärsregler med tester".

### Steg 4 – Infrastructure (persistens + integrationer)
- EF Core + Npgsql, `DbContext`, migrationer, repositories.
- `PipedriveClient` (HttpClient, sandbox), `AzureOpenAiLlmClient` (bakom `ILlmClient`, leverantör via config), `FasterWhisperClient` (HTTP), `GmailEmailClient` (stub i MVP), `LocalFileStore`.
- Konfiguration via `appsettings.json` + user-secrets (INGA nycklar i repo).
- Klar när: migrering skapar schemat mot lokal Postgres (docker-compose).
- Commit: "feat(infra): EF Core/Postgres + Pipedrive-, LLM- och transkriberingsklienter".

### Steg 5 – API och godkännandeflöde (FlowPilot.Api)
Endpoints:
- `POST /api/recordings` – ladda upp ljud, skapa `Recording`, trigga n8n.
- `POST /api/drafts/ingest` – tar emot strukturerad JSON från n8n, kör affärsregler, sparar `Draft` (status `PendingApproval`).
- `GET /api/drafts?sellerId=` – endast egna deals (behörighet).
- `GET /api/drafts/{id}` / `PUT /api/drafts/{id}` (redigera).
- `POST /api/drafts/{id}/approve` – validera, skriv till Pipedrive, logga audit (AI-utkast vs mänsklig ändring separat).
- `POST /api/drafts/{id}/reject` – släng utan att röra CRM.
- `POST /api/drafts/{id}/send-email` – skicka follow-up (explicit handling).
- DI, validering, felhantering, strukturerad loggning.
- Klar när: hela loopen fungerar end-to-end mot mock/sandbox i integrationstest.
- Commit: "feat(api): utkasts-, godkännande- och Pipedrive-skrivflöde med audit".

### Steg 6 – n8n-workflow (AI-automationen)
- Workflow: trigger (webhook från API vid ny `Recording`) → faster-whisper (transkribering) → Azure OpenAI (strukturerad extraktion enligt fast JSON-schema) → `POST /api/drafts/ingest`.
- Prompten instruerar modellen att **bara extrahera det som faktiskt sägs** (inga påhittade åtaganden) och returnera giltig JSON.
- Exportera workflow till `n8n/flowpilot-efterarbete.json` + `n8n/README.md` (hur man importerar/kör).
- Klar när: en uppladdad fil ger ett utkast i UI:t utan manuella steg.
- Commit: "feat(n8n): automation för transkribering och AI-extraktion".

### Steg 7 – Godkännande-UI (flowpilot-web)
- React + Vite + TS. Vyer: lista över egna väntande utkast, detaljvy (transkript, CRM-notering, fältförslag med konfidens, mejlutkast), redigera, godkänn/avvisa, koppla omatchad deal.
- Tydlig markering av AI-genererat innehåll och "behöver verifieras"-flaggor.
- Klar när: säljaren kan gå från lista → granska → godkänna och se resultatet i Pipedrive.
- Commit: "feat(web): godkännande-UI för AI-utkast".

### Steg 8 – Säkerhetsanalys (OWASP LLM Top 10)
- Skriv `docs/security-owasp-llm.md` (underlag till PDF) enligt mappningen i avsnitt 11.
- Klar när: relevanta risker är prioriterade med var de uppstår, konkreta åtgärder och avvägningar.
- Commit: "docs: säkerhetsanalys mappad mot OWASP LLM Top 10".

### Steg 9 – README, reflektion och demo
- `README.md`: vad lösningen gör, arkitektur, hur man kör (`docker-compose up`, `dotnet run`, `npm run dev`), var koden/automationen finns.
- `docs/reflektion.md`: vad fungerade, vad inte, vad du skulle gjort annorlunda; **var AI-stödet hjälpte och var du fick korrigera det**; slutsatser om när AI är rätt verktyg i systemutveckling och inte (VG).
- Förbered ~5 min demo mot kunden.
- Commit: "docs: README, kritisk reflektion och demo-underlag".

---

## 7. Affärsregler som MÅSTE hålla (från user stories)

- Människan godkänner alltid innan något lämnar systemet (CRM-skrivning, mejl).
- Inget auto-skrivs till Pipedrive; utkast skapas i `PendingApproval`.
- AI får bara röra vitlistade fält; aldrig stänga deal, byta ägare eller ändra stora värden utan explicit bekräftelse.
- Vid osäkerhet/låg konfidens: flagga, gissa inte.
- All AI-output är spårbar och åtskild från mänskliga ändringar i audit-loggen.
- En säljare ser/godkänner bara sina egna deals.
- All persondatabehandling inom EU; ingen träning på vår data.

---

## 8. Risk, datakvalitet och felhantering

- Hallucination i CRM/mejl → mänskligt godkännande, vitlista, konfidensflaggor, audit + möjlighet att rensa AI-skrivna fält.
- Omatchade samtal → blockeras från godkännande tills deal kopplats.
- Trasig transkribering/låg ljudkvalitet → flaggas för manuell granskning.
- Integrationsfel (Pipedrive/LLM nere) → utkast pausas, säljaren kan jobba manuellt; idempotenta skrivningar och retry.

---

## 9. Mätning

- Tid sparad per samtal (baslinje före lansering).
- Uppföljningshastighet: samtalsslut → godkänt mejl skickat (mål <24h).
- CRM-datakvalitet (stickprov).
- Godkännande-/redigeringsgrad (visar AI-kvalitet).

---

## 10. Budget (referens)

Se `Beslutsunderlag-utkast.md` kategori 7. Drift ~2 000–2 500 kr/mån (självhostad Whisper som serverkostnad + Azure OpenAI-tokens + hosting), jämfört med Gong ~15 000–25 000 kr/mån.

---

## 11. Säkerhet – OWASP LLM Top 10 (startmappning, utöka i PDF)

| Risk | Relevant? | Var uppstår den | Åtgärd (med avvägning) | Prio |
|---|---|---|---|---|
| LLM01 Prompt Injection | Ja | Kunden kan säga manipulativa saker i samtalet som hamnar i transkriptet | Behandla transkript som otillförlitlig indata; systemprompt med tydliga gränser; AI får bara föreslå, aldrig agera; mänskligt godkännande. Avvägning: kan inte helt elimineras, därför defense-in-depth | Hög |
| LLM02 Insecure Output Handling | Ja | LLM-JSON skrivs mot Pipedrive-fält | Strikt schema-/typvalidering, fält-vitlista, enum-kontroll innan skrivning | Hög |
| LLM06 Sensitive Information Disclosure | Ja | Kundpersonuppgifter skickas till Azure OpenAI | EU-region + DPA, ingen träning på data, dataminimering, radering av råljud | Hög |
| LLM08 Excessive Agency | Ja | Risk att systemet ges för mycket självständighet | Ingen auto-skrivning/utskick; människan är grind; förbjudna fältoperationer | Hög |
| LLM04 Model DoS | Medel | Många/långa samtal driver kostnad och last | Batch, köhantering i n8n, längd-/storlekstak | Medel |
| LLM03 Training Data Poisoning | Låg | Vi tränar ingen egen modell | Ej relevant – dokumentera varför | Låg |

(Agenten ska gå igenom samtliga tio, motivera relevans och prioritera.)

---

## 12. Kompetens och roller

Bygge/drift: en tech lead/utvecklare (deltid). Förvaltning på sikt: intern CRM-/dataägare (RevOps). GDPR: DPO/jurist äger DPA, samtycke, information. Säljare: godkänner utkast, pilottestare.

---

## 13. Koppling till Inlämning 2 (sikta på VG)

- **Backend (.NET):** Steg 3–5. **AI-automation (n8n):** Steg 6. **Säkerhetsanalys (OWASP LLM Top 10):** Steg 8/avsnitt 11. **Kritisk reflektion:** Steg 9.
- VG: redovisa medvetna designval (t.ex. ansvarsdelning n8n vs .NET, leverantörsabstraktion), prioritera säkerhetsriskerna med avvägningar, och dra slutsatser om när AI är rätt verktyg — bortom detta projekt.
