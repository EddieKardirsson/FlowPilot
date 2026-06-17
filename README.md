# 🎯 FlowPilot – AI-assisterat säljares efterarbete

FlowPilot automatiserar efterarbetet efter kundsamtal för säljteam.
En säljare laddar upp en inspelning, AI transkriberar och extraherar
strukturerad data, och säljaren granskar och godkänner varje förändring
innan något skrivs till Pipedrive eller skickas som mejl.

> **Kund (fiktiv):** Camilla Eriksson, Head of Sales, SveaTech AB  
> **Case:** Case 3 – Säljaren (Konsultcasen)  
> **Kurs:** Systemutveckling och testning med AI-verktyg (SYS25D)

---

## ⚡ Demo – snabbstart (ingen Azure/n8n krävs)

> Demo-läge är aktivt **by default** i Development-miljön.  
> SQLite används som databas. DemoCrmClient simulerar Pipedrive lokalt.  
> Ingen Docker, inga API-nycklar behövs.

### 1. Starta API:t

```bash
# Från repo-roten – demo-läge aktiveras automatiskt via appsettings.Development.json
dotnet run --project FlowPilot.Api
# API körs på http://localhost:5000 (låst via Properties/launchSettings.json)
```

API:t skapar `flowpilot-demo.db` automatiskt vid start.  
Du ser i terminalen: `⚠  DEMO-LÄGE aktivt – DemoCrmClient används`

### 2. Seeda demo-data

```bash
curl -X POST http://localhost:5000/api/demo/seed
```

Svaret visar tre demo-utkast och inloggnings-ID:n:

```json
{
  "loginInstructions": {
    "sellerIds": ["anna", "björn", "carl"],
    "url": "http://localhost:3000"
  }
}
```

### 3. Starta frontend

```bash
cd flowpilot-web
npm run dev   # → http://localhost:3000
```

### 4. Logga in och utforska

Ange ett av demo-ID:na när inloggningsskärmen visas:

| Säljar-ID | Scenario |
|---|---|
| `anna` | ✅ Matchad deal – normalt godkännandeflöde med konfidensfärger |
| `björn` | ⚠ Flera deals – kräver manuell deal-länkning innan godkännande |
| `carl` | 🔒 Won-ändring – `stage_id: won` kräver explicit bekräftelse per fält |

### Stänga av demo-läge (för riktiga nycklar)

Om du har Azure OpenAI-, n8n- och Pipedrive-nycklar sätter du `DemoMode` till `false`
i `appsettings.Development.json` och konfigurerar övriga tjänster:

```json
{
  "DemoMode": false,
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=flowpilot;..."
  }
}
```

Se avsnittet [Kom igång (fullständig setup)](#kom-igång-fullständig-setup) nedan.

---

## Vad lösningen gör

```
Säljare laddar upp inspelning
        │
        ▼
FlowPilot.Api (.NET) – sparar fil, triggar n8n
        │
        ▼
n8n-workflow
  ├─ faster-whisper  → transkribering + diarisering (EU-hostad)
  └─ Azure OpenAI    → strukturerad extraktion (CRM-notering, mejlutkast, fältförslag)
        │
        ▼
FlowPilot.Api – kör affärsregler, sparar PendingApproval-utkast
        │
        ▼
Säljaren granskar i React-UI
  ├─ Godkänn → skriver till Pipedrive (CRM-notering + fält)
  ├─ Redigera + Godkänn → mänsklig ändring loggas separat
  └─ Avvisa → ingenting skrivs till CRM
```

**Designprincip:** Människan godkänner alltid. AI föreslår, aldrig beslutar.

---

## Arkitektur

```
flowpilot-web (React + Vite + TS)
       │  HTTP (Vite proxy → :5000)
       ▼
FlowPilot.Api (.NET 10, ASP.NET Core)
       │  EF Core
       ▼
PostgreSQL 16
       │
FlowPilot.Api  ←──────────────────────  n8n
       │  POST /api/drafts/ingest         │
       │                                  ├─ POST faster-whisper/transcribe
       ▼                                  └─ POST Azure OpenAI/chat/completions
Pipedrive REST API (skrivs vid godkännande)
```

### Projektstruktur

```
FlowPilot/
├── FlowPilot.Core/          # Domänmodell, interfaces, affärsregler (DraftValidator, FieldWhitelist)
├── FlowPilot.Infrastructure/ # EF Core, repositories, HTTP-klienter (Whisper, Azure OpenAI, Pipedrive)
├── FlowPilot.Api/           # ASP.NET Core controllers, services, DTOs
├── FlowPilot.Tests/         # xUnit-enhetstester (29 tester, affärsregler)
├── flowpilot-web/           # React + Vite + TypeScript UI
├── n8n/                     # Importerbart n8n-workflow + README
├── docs/
│   ├── security-owasp-llm.md   # Säkerhetsanalys
│   └── reflektion.md           # Kritisk reflektion
├── docker-compose.yml       # Postgres + faster-whisper + n8n + API
├── .env.example             # Mallkonfiguration (kopiera till .env)
└── Byggplan.md              # Teknisk byggplan
```

---

## Kom igång (fullständig setup)

> Krävs enbart om du vill köra med riktiga Azure OpenAI-, n8n- och Pipedrive-nycklar.  
> För demo: se avsnittet ovan.

### Förutsättningar

- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 22+](https://nodejs.org/)
- Azure OpenAI-resurs i EU-region (`swedencentral` eller `northeurope`)
- Pipedrive API-token (sandbox räcker för demo)

### 1. Klona och konfigurera miljövariabler

```bash
git clone <repo-url>
cd FlowPilot
cp .env.example .env
# Öppna .env och fyll i AZURE_OPENAI_ENDPOINT, AZURE_OPENAI_API_KEY,
# N8N_INBOUND_SECRET, N8N_OUTBOUND_SECRET
```

Sätt Pipedrive-token via dotnet user-secrets (lagras aldrig i repo):

```bash
cd FlowPilot.Api
dotnet user-secrets set "Pipedrive:ApiToken" "<din-token>"
```

### 2. Starta infrastrukturtjänster

```bash
# Från repo-roten
docker-compose up -d postgres whisper n8n
```

Vänta tills Postgres är healthy:

```bash
docker-compose ps   # postgres ska visa "healthy"
```

### 3. Kör databas-migrationer

```bash
cd FlowPilot.Api
dotnet ef database update
```

### 4. Importera n8n-workflowen

1. Öppna `http://localhost:5678` (login: admin / se `.env`)
2. **Workflows → Import from file** → välj `n8n/flowpilot-efterarbete.json`
3. Sätt miljövariablerna i n8n (**Settings → Environment Variables**):
   - `WHISPER_URL`, `AZURE_OPENAI_ENDPOINT`, `AZURE_OPENAI_DEPLOYMENT`,
     `AZURE_OPENAI_API_KEY`, `FLOWPILOT_API_URL`, `N8N_INBOUND_SECRET`
4. Aktivera workflowen (toggle uppe till höger)

Se `n8n/README.md` för fullständig instruktion.

### 5. Starta API:t

```bash
# Från repo-roten
dotnet run --project FlowPilot.Api
# API körs på http://localhost:5000
# Swagger/OpenAPI: http://localhost:5000/openapi/v1.json
```

### 6. Starta frontend

```bash
cd flowpilot-web
npm install   # kör i pwsh (PowerShell 7+) om npm hänger i Windows PowerShell
npm run dev   # → http://localhost:3000
```

---

## Köra tester

```bash
# Från repo-roten
dotnet test
# 29 enhetstester, alla gröna
```

---

## API-endpoints (översikt)

| Metod | Sökväg | Beskrivning |
|---|---|---|
| `POST` | `/api/recordings` | Ladda upp inspelning (multipart) |
| `POST` | `/api/drafts/ingest` | n8n postar extraherad data (kräver `X-N8n-Secret`) |
| `GET` | `/api/drafts` | Säljarens väntande utkast (`X-Seller-Id`-header) |
| `GET` | `/api/drafts/{id}` | Utkastdetalj |
| `PUT` | `/api/drafts/{id}` | Redigera CRM-notering / mejlutkast |
| `POST` | `/api/drafts/{id}/link-deal` | Koppla deal manuellt |
| `POST` | `/api/drafts/{id}/approve` | Godkänn → skriver till Pipedrive |
| `POST` | `/api/drafts/{id}/reject` | Avvisa utan CRM-skrivning |
| `POST` | `/api/drafts/{id}/send-email` | Explicit mejlavsändning |

---

## Nyckeldesignbeslut

| Beslut | Varför |
|---|---|
| n8n för AI-automation, .NET för affärslogik | Tydlig ansvarsdelning; n8n ändras utan ombyggnad av .NET |
| `ILlmClient`-abstraktion | Byt Azure OpenAI mot Mistral utan Core-ändringar |
| Fält-vitlista i tre lager | Defense-in-depth: n8n-filter + Core-validator + UI-visning |
| `RequiresExplicitConfirmation`-status | Won/lost kräver per-fält-checkbox, inte bara "godkänn allt" |
| Mänsklig granskning som enda CRM-grind | Affärsrisk > tidsvinst från helautomatik |
| EU-dataresidens (Azure swedencentral) | GDPR hårt krav; ingen kunddata lämnar EU |

---

## Dokumentation

| Fil | Innehåll |
|---|---|
| [`Byggplan.md`](Byggplan.md) | Steg-för-steg teknisk byggplan |
| [`AGENTS.md`](AGENTS.md) | AI-agentkonventioner och guardrails |
| [`docs/security-owasp-llm.md`](docs/security-owasp-llm.md) | OWASP LLM Top 10-analys |
| [`docs/reflektion.md`](docs/reflektion.md) | Kritisk reflektion (VG) |
| [`Beslutsunderlag-utkast.md`](Beslutsunderlag-utkast.md) | Kundens beslutsunderlag (Inlämning 1) |
| [`n8n/README.md`](n8n/README.md) | n8n-setup och felsökning |
