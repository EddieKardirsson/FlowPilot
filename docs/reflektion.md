# Kritisk reflektion – FlowPilot

**Projekt:** FlowPilot – AI-assisterat säljares efterarbete  
**Kurs:** Systemutveckling och testning med AI-verktyg (SYS25D)  
**Inlämning:** Inlämning 2

---

## 1. Vad fungerade

### Arkitekturellt ramverk

Det viktigaste beslutet som fattades tidigt — och som höll hela vägen — var
ansvarsdelningen mellan n8n och .NET. n8n äger AI-automationen (transkribering,
LLM-extraktion, webhook-orchestration), medan .NET äger affärslogiken
(validering, vitlista, godkännandeflöde, audit-loggning). Det betyder att en
prompt-ändring i n8n inte kräver en ny deployment av .NET, och att affärsreglerna
inte är distribuerade över två system.

Denna uppdelning är också varför det gick att skriva meningsfulla enhetstester
(`DraftValidatorTests`, `FieldWhitelistTests`) utan att mocka externa tjänster.
Affärsreglerna bor i `FlowPilot.Core` — ett rent .NET-bibliotek utan beroenden
till databas, HTTP eller LLM. Det är en konkret effekt av medveten arkitektur.

### AI-stödet i scaffolding och boilerplate

AI-verktyget (Cursor med Claude) var mest effektivt i de delar av projektet som
är repetitiva men nödvändiga: EF Core-konfigurationer, repository-implementationer,
DTO-klasser, DI-registrering. Kod som följer väldefinierade mönster och som
rimligen ser likadan ut i de flesta .NET-projekt.

Scaffoldingen av `FlowPilot.Infrastructure` (Steg 4) — med sju entiteter, sex
klientimplementationer, fyra inställningsklasser och fullständig DI — tog en
bråkdel av den tid det hade tagit att skriva manuellt, och resulterade i kod som
var strukturellt konsekvent.

### n8n-workflowen

n8n-workflowen (`flowpilot-efterarbete.json`) är ett konkret leveransbart: den
importeras direkt i n8n, konfigureras med miljövariabler, och kopplar ihop
hela AI-flödet utan att en rad kod behöver ändras i .NET-backend:en. Det är
exakt den typ av lågkods-AI-automation som caset efterfrågade.

---

## 2. Vad som inte fungerade — och vad som fick korrigeras

### Fel 1: Raw string literal i C# (LLM-specifik bugg)

`AzureOpenAiLlmClient.cs` byggde inte initialt. AI:n genererade en `$$"""`-sträng
med felaktig escaping av `{}`-tecken i JSON-formatet (`CS9006`, `CS1733`).
Korrekt kod kräver `$$"""` som prefix *och* dubbla `{{` för literala
klammertecken — en distinktion som är lätt att missa men som är dokumenterad i
C# 11-specifikationen.

**Vad detta visar:** AI-verktyg är osäkra på nyare språkfeatures, särskilt när
syntax skiljer sig subtilt från de vanligaste mönstren i träningsdata. Korrekt
användning kräver att utvecklaren känner till funktionen tillräckligt för att
*se* att koden är fel — det räcker inte att bara köra.

### Fel 2: EF Core design-time factory

`dotnet ef migrations add InitialSchema` misslyckades med "Unable to resolve
service for type DbContextOptions". AI:n hade genererat en korrekt `AppDbContext`
men glömt `IDesignTimeDbContextFactory<AppDbContext>` — den fabrik som EF Core
tools behöver för att instansiera kontexten utan en körande applikation.

**Vad detta visar:** AI-verktyg är bra på att generera det man frågar efter, men
sämre på att förutse vad som saknas. EF Core-designtidsflödet är ett känt
mönster men inte det vanligaste sättet att presentera EF Core i tutorials, och
det hölls troligen underrepresenterat.

### Fel 3: PowerShell-kompatibilitet

Kommandon som fungerar i bash/zsh — `cat <<'EOF'`, `&&` som kommandoseparator —
fungerar inte i Windows PowerShell (5.x). Detta orsakade misslyckade git-commits
och hängande npm-installationer (Windows PowerShell vs. PowerShell 7/pwsh).

**Vad detta visar:** AI-verktyg antar ofta en Unix-miljö och behöver explicit
vägledning om Windows-specifika skillnader. Felet är reproducerbart och
systematiskt — inte slumpmässigt.

### Mönster i korrigeringarna

Felen hade ett gemensamt mönster: AI:n producerade kod eller kommandon som var
*nästan* rätt — tillräckligt rätt för att se trovärdiga ut, men felaktiga i en
specifik detalj som bara syntes vid kompilering eller körning. Det kräver att
utvecklaren:

1. Faktiskt kompilerar och kör efter varje AI-genererad sektion.
2. Förstår felmeddelandet tillräckligt för att avgöra om det är ett AI-misstag
   eller en rättmätig designfråga.
3. Kan formulera en korrekt fix — inte bara be AI:n "fixa det" utan att förstå
   grundorsaken.

---

## 3. Vad jag skulle gjort annorlunda

### Börja med ett körande skelett

Nästa gång skulle jag börja med en minsta möjliga körande applikation —
en controller som returnerar 200, en migrering som skapar en tabell, en
test som faktiskt anropar databasen — och sedan bygga ut steg för steg.
Att generera mycket kod på en gång och sedan debugga allt samtidigt är
ineffektivt, även med AI-stöd.

### Testa infrastrukturklienter med integrationstester tidigt

`FasterWhisperClient`, `AzureOpenAiLlmClient` och `PipedriveClient` är
enbart manuellt testbara mot riktiga tjänster i MVP-skick. Nästa steg
hade varit Moq-baserade integrationstester med `WebApplicationFactory`
och stubbar av externa tjänster. Det hade gett snabbare feedback-loopar
under utvecklingen.

### Pinning av Docker-taggar från dag ett

`docker-compose.yml` använder `latest`-taggar för `n8n` och `faster-whisper`.
I ett riktigt projekt är det oacceptabelt — det bryter reproduktionsbarhet och
öppnar för supply chain-attacker (LLM05). Det är ett enkelt åtgärd men lätt
att skjuta upp.

---

## 4. När AI är rätt verktyg i systemutveckling

Erfarenheten från detta projekt pekar mot ett specifikt mönster för när AI-stöd
tillför mest värde:

**AI är effektivt när:**
- Koden följer välkända mönster som är representerade i träningsdatan:
  REST-controllers, repository-klasser, DTO-mappning, DI-konfiguration.
- Det handlar om att *producera* snarare än att *designa* — när besluten
  redan är fattade och det återstår att skriva ut dem.
- Dokumentation och analys ska sättas samman från känd information — som
  OWASP-mappningar eller README-struktur.
- Felsökning av välkända felmeddelanden: `dotnet ef`-fel och TypeScript-fel
  med tydliga felkoder är enkla för AI att rätta.

**AI är ineffektivt — eller kräver noggrann granskning — när:**
- Koden rör plattforms- eller miljöspecifika detaljer (Windows vs. Unix,
  PowerShell 5 vs. 7, .NET-version-specifika features).
- Designbeslut har komplexa avvägningar: vilken gräns drar man mellan n8n och
  .NET? Hur mycket autonomi ska AI:n ha? Dessa beslut kräver domänförståelse
  och affärskännedom som AI saknar.
- Säkerhet: AI kan producera säkerhetsmässigt rimlig kod, men den granskar
  inte det den skriver ur ett angriparperspektiv. Vitlistan, audit-loggen och
  explicit-confirmation-mönstret kom från mänskliga designbeslut, inte från
  AI-förslag.
- Testerna för affärslogik: AI kan skriva testkod, men att definiera vad som
  ska testas — vilka edge cases som representerar verkliga affärsrisker —
  kräver förståelse för domänen.

### En bredare slutsats

AI-stöd i systemutveckling är mest värdefullt när det används som en
*kompetent junior kollega som skriver snabbt men som behöver granskas*. Det
frigör tid från mekaniskt skrivande till att tänka på arkitektur, säkerhet
och vad systemet egentligen ska göra.

Det farliga är att behandla AI som en senior arkitekt: om designbesluten
delegeras till AI utan kritisk granskning riskerar man ett system som ser rätt
ut på ytan men som saknar de medvetna avvägningar som gör det underhållbart,
säkert och anpassningsbart. I FlowPilot:s fall var de viktigaste designbesluten
— human-in-the-loop, vitlistan, ansvarsdelningen n8n vs. .NET — alla fattade
av en människa. AI implementerade dem.

Det är troligen rätt arbetsdelning för komplexa, affärskritiska system: AI
exekverar, människa designar och granskar.

---

## 5. Koppling till VG-kriterierna

| VG-kriterium | Var det syns i projektet |
|---|---|
| Medvetna designval | `AGENTS.md` guardrails, `FieldWhitelist.cs`, `DraftValidator.cs`, ansvarsdelning n8n/NET dokumenterad i `README.md` och `Byggplan.md` |
| Redogöra för var AI hjälpte och var korrigeringar krävdes | Avsnitt 2 ovan: tre konkreta fel med rotorsaksanalys |
| Säkerhetsanalys med prioritering och avvägningar | `docs/security-owasp-llm.md`: riskmatris, avvägningstabell, GDPR-koppling, kvarvarande åtgärder |
| Slutsatser som håller utöver projektet | Avsnitt 4: principbaserade slutsatser om AI i systemutveckling generellt |
