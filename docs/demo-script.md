# Demo-script (~5 minuter)

> Redovisning mot kund (Camilla Eriksson / läraren).
> Håll flödet levande — visa faktisk kod och UI, inte slides.

---

## Del 1 – Produkten (2 min)

**Säg:** "FlowPilot löser ett konkret problem: säljaren lägger idag 30–45 minuter
per samtal på att skriva CRM-anteckningar, mejl och uppdatera fält. Vi automatiserar
det med AI — men låter alltid säljaren ha sista ordet."

**Visa i UI:**
1. Logga in med ett säljare-ID (t.ex. `anna`)
2. Visa listan med väntande utkast
3. Klicka in på ett utkast — visa:
   - `🤖 AI-genererat`-badgerna
   - Fältförslags-tabellen med konfidenspoäng
   - `⚠ Kräver bekräftelse`-rad (t.ex. steg-ändring)
   - Redigerbar CRM-anteckning
4. Klicka "Godkänn" — visa att Pipedrive-skrivningen sker
5. Visa att ett avvisat utkast inte rör CRM

**Poäng att lyfta:** "Ingenting skrivs till Pipedrive automatiskt. Det är ett
medvetet designbeslut — affärsrisken med felaktiga CRM-data är större än
tidsvinsten från helautomatik."

---

## Del 2 – Koden och automationen (1.5 min)

**Visa i IDE:**
1. `FlowPilot.Core/Rules/FieldWhitelist.cs` — "AI:n får bara röra dessa fält"
2. `FlowPilot.Core/Rules/DraftValidator.cs` — "Affärsreglerna är testade och
   isolerade från databas och HTTP"
3. `n8n/flowpilot-efterarbete.json` öppet i n8n — visa de fem noderna:
   Webhook → Transcribe → Extract → ParseAndBuild → Ingest
4. Systemprompten i Extract-noden — "Transkriptet skickas alltid som `user`,
   aldrig som `system` — grundläggande prompt injection-skydd"

---

## Del 3 – Säkerhetsanalys (1 min)

**Visa:** `docs/security-owasp-llm.md` (riskmatristabellen)

**Lyft tre punkter:**
- **LLM08 Excessive Agency** är den viktigaste risken — och den viktigaste
  designbeslutet: n8n skriver aldrig direkt till Pipedrive.
- **LLM01 Prompt Injection** kan inte elimineras i transkriptbaserade flöden —
  defense-in-depth (vitlista + validator + mänskligt godkännande) är svaret.
- **LLM06** — all data stannar i EU (Azure swedencentral), GDPR-samtycke krävs
  vid uppladdning.

---

## Del 4 – Reflektion (30 sek)

**Säg:** "Tre konkreta fel under bygget: raw string literal-syntax i C# 11,
EF Core design-time factory, och PowerShell-kompatibilitet. Alla tre hade
samma mönster: AI-koden såg rätt ut men var fel i en specifik detalj.
Det kräver att man faktiskt kompilerar och förstår felet — inte bara accepterar
AI-output.

Bredare slutsats: AI är en kompetent junior kollega som skriver snabbt men
behöver granskas. Designbesluten fattades av en människa — AI implementerade
dem."

---

## Om något inte hinner med

Om demonstrationen av live-flödet (inspelning → utkast) inte fungerar:

> "Det kompletta flödet kräver Azure OpenAI-credentials och en faster-whisper-
> instans. Jag visar istället koden och workflowen och beskriver vad som händer
> i varje steg."

Visa sedan `n8n/flowpilot-efterarbete.json` nod för nod och `DraftService.cs`
för ingest-logiken.
