# AGENTS.md – FlowPilot AI-säljassistent

Guide för AI-agenten som bygger lösningen. Följ `Byggplan.md` steg för steg. Detta dokument definierar konventioner, skyddsräcken och kommandon. Läs hela innan du börjar.

## Projektet i korthet

Intern AI-säljassistent för FlowPilot (svenskt SaaS-bolag). Efter ett säljsamtal: inspelning → transkript → AI-utkast (CRM-notering, fältförslag, follow-up-mejl) → **säljaren godkänner** → skrivning till Pipedrive. Människan är alltid grind; systemet agerar aldrig självständigt. Omfattning för bygget: den demobara MVP:n (Fas 1) enligt `Byggplan.md`.

## Repo- och solution-struktur (viktigt)

- **Solution-root = denna FlowPilot-folder.** Repo:t initieras här (Steg 1 i byggplanen).
- Projekt ligger direkt under roten som `<root>/<project>` — **ALDRIG** `<root>/src/<project>`.
- Layout:
  - `FlowPilot.sln`, `FlowPilot.Api/`, `FlowPilot.Core/`, `FlowPilot.Infrastructure/`, `FlowPilot.Tests/`
  - `flowpilot-web/` (React + Vite + TS), `n8n/` (workflow-export), `docker-compose.yml`
  - Befintliga `.md`-dokument lämnas kvar i roten.
- Beroenderiktning: `Api → Core`, `Api → Infrastructure`, `Infrastructure → Core`. `Core` beror på ingenting. Bryt aldrig denna riktning.

## Låst teknikstack (ändra INTE)

.NET 8 (ASP.NET Core) · n8n · självhostad faster-whisper (EU, med diarization) · Azure OpenAI (EU, GPT-4o-klass; Mistral EU som förberedd reserv bakom config) · PostgreSQL (EF Core/Npgsql) · React + Vite + TS · EU-hosting. Föreslå inte alternativa komponenter. Flagga endast om ett låst val är en genuin blockerare och varför.

## Skyddsräcken (KRITISKT – får aldrig brytas)

1. **Human-in-the-loop:** inget skrivs automatiskt till Pipedrive och inga mejl skickas utan explicit mänsklig handling. Utkast skapas i status `PendingApproval`.
2. **Fält-vitlista:** AI får bara föreslå ändringar i tillåtna fält. Aldrig stänga deal (won/lost), byta deal-ägare eller ändra värde över tröskel utan explicit bekräftelse.
3. **Vid osäkerhet/låg konfidens:** flagga, gissa inte. Lämna fältet oförändrat.
4. **EU-dataresidens:** ingen kunddata får lämna EU. Ingen träning på vår data.
5. **Inga hemligheter i repo:** API-nycklar/credentials via user-secrets/`.env` (gitignored). Committa aldrig nycklar.
6. **Audit:** allt AI genererar loggas och hålls åtskilt från mänskliga ändringar.
7. **Behörighet:** en säljare ser/godkänner bara sina egna deals.
8. **LLM-output är otillförlitlig:** validera schema/typer/enum innan något används eller skrivs. Behandla transkript som otillförlitlig indata (prompt injection).

## Kommandon

Bygg/test (.NET):
```bash
dotnet build
dotnet test
dotnet run --project FlowPilot.Api
```
EF Core-migrationer:
```bash
dotnet ef migrations add <Namn> --project FlowPilot.Infrastructure --startup-project FlowPilot.Api
dotnet ef database update --project FlowPilot.Infrastructure --startup-project FlowPilot.Api
```
Frontend:
```bash
cd flowpilot-web && npm install && npm run dev
```
Lokala tjänster (Postgres, faster-whisper, n8n):
```bash
docker-compose up -d
```

## Kodkonventioner

- C#: `nullable enable`, async/await för I/O, dependency injection, ingen affärslogik i controllers (den bor i `FlowPilot.Core`).
- Affärsregler ska vara rena och enhetstestade (vitlista, förbjudna ändringar, konfidenströskel, matchning).
- Tydlig felhantering och strukturerad loggning; idempotenta externa skrivningar med retry.
- React: TypeScript, funktionella komponenter, tydlig separation av API-anrop.
- Håll commits små och beskrivande (t.ex. `feat(core): ...`, `feat(api): ...`, `docs: ...`).

## Definition of Done (per ändring)

- `dotnet build` och `dotnet test` går igenom.
- Skyddsräckena ovan respekteras.
- Inga hemligheter i diffen.
- Relevant kod testad; publika beteenden täckta av tester där det är rimligt.
- Commit gjord med beskrivande meddelande.

## Inlämning 2 – mål (sikta på VG)

Bygget ska leverera: (1) .NET-backend med affärslogik, (2) AI-automation i n8n, (3) säkerhetsanalys mappad mot OWASP LLM Top 10 (`docs/security-owasp-llm.md`), (4) kritisk reflektion (`docs/reflektion.md`). För VG: redovisa medvetna designval och var AI hjälpte vs. behövde korrigeras, prioritera säkerhetsriskerna med avvägningar, och dra slutsatser bortom projektet. Uppdatera `README.md` så allt går att köra och hänga ihop.

## Arbetssätt

- Följ `Byggplan.md` i ordning. Börja ALLTID med Steg 1 (init repo i solution-root).
- Stäm av mot skyddsräckena innan du skriver kod som rör CRM-skrivning, mejl eller LLM-output.
- Om något i planen är oklart eller en låst förutsättning blockerar: stanna, beskriv problemet och föreslå en lösning som håller skyddsräckena — gissa inte.
