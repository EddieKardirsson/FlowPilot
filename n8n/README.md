# n8n – FlowPilot Efterarbete-workflow

## Vad workflowen gör

```
[FlowPilot.Api] ──POST webhook──▶ [n8n]
                                      │
                                      ├─▶ faster-whisper  (transkribering + diarisering)
                                      │
                                      ├─▶ Azure OpenAI    (strukturerad extraktion → JSON)
                                      │
                                      └─▶ [FlowPilot.Api] /api/drafts/ingest
```

Flödet triggas automatiskt när en säljare laddar upp en inspelning via UI:t.
Resultatet är ett **PendingApproval**-utkast i säljarens inkorg.

---

## Förutsättningar

| Tjänst | Url (demo) |
|---|---|
| n8n | `http://localhost:5678` |
| faster-whisper server | `http://localhost:9000` |
| FlowPilot.Api | `http://localhost:5000` |
| PostgreSQL | `localhost:5432` |

Se `docker-compose.yml` i projektroten för hur alla tjänster startas.

### Delad volym för ljudfiler

I `docker-compose.yml` monterar både `.NET`-containern och `faster-whisper`-containern
samma volym på `/recordings`. När `.NET` sparar en fil med `LocalFileStore` hamnar den
på denna sökväg och n8n kan skicka `audio_file_path: /recordings/<fileKey>` till Whisper.

```yaml
# Utdrag ur docker-compose.yml
volumes:
  recordings_data:

services:
  api:
    volumes:
      - recordings_data:/recordings
  whisper:
    volumes:
      - recordings_data:/recordings
```

---

## Importera workflowen

1. Öppna n8n i webbläsaren (`http://localhost:5678`).
2. Klicka **Workflows → Import from file**.
3. Välj `n8n/flowpilot-efterarbete.json`.
4. Klicka **Save**.

---

## Miljövariabler (n8n Settings → Environment variables)

Sätt dessa i n8n-containerns miljö (via `docker-compose.yml` eller `.env`-fil):

| Variabel | Beskrivning | Exempel |
|---|---|---|
| `WHISPER_URL` | Bas-URL till faster-whisper | `http://whisper:9000` |
| `AZURE_OPENAI_ENDPOINT` | Azure OpenAI endpoint | `https://<resource>.openai.azure.com` |
| `AZURE_OPENAI_DEPLOYMENT` | Deployment-namn | `gpt-4o` |
| `AZURE_OPENAI_API_KEY` | API-nyckel (hämtas från Azure Portal) | – |
| `FLOWPILOT_API_URL` | Bas-URL till FlowPilot.Api | `http://api:5000` |
| `N8N_INBOUND_SECRET` | Hemlighet som skickas i `X-N8n-Secret` till API:t | – |

> **Aldrig** checka in nycklar i git. Använd `docker-compose.override.yml` eller
> ett `.env`-fil som är i `.gitignore`.

---

## Aktivera workflowen

1. Öppna workflowen i n8n.
2. Klicka **Activate** (toggle uppe till höger).
3. Webhook-URL:en visas som:
   `http://localhost:5678/webhook/recording-uploaded`
4. Se till att `N8n:RecordingUploadedWebhookUrl` i `FlowPilot.Api/appsettings.json`
   pekar på samma URL (eller via miljövariabel i docker-compose).

---

## faster-whisper server – API-format

Workflowen förutsätter att faster-whisper exponerar ett endpoint:

```
POST /transcribe
Content-Type: application/json

{
  "audio_file_path": "/recordings/<fileKey>",
  "language": "sv",
  "diarize": true,
  "task": "transcribe"
}
```

**Svar:**

```json
{
  "text": "Hej Anders, vi pratade om ...",
  "confidence": 0.91,
  "segments": [
    { "speaker": "SPEAKER_00", "start": 0.0, "end": 5.2, "text": "Hej Anders," },
    { "speaker": "SPEAKER_01", "start": 5.5, "end": 12.1, "text": "Hej! Precis som vi sa..." }
  ]
}
```

Referensimplementation: [`fedirz/faster-whisper-server`](https://github.com/fedirz/faster-whisper-server)
(OpenAI-kompatibelt API – notera att workflowen använder ett anpassat `/transcribe`-endpoint
med `audio_file_path` för delad volym; justera HTTP-noden om du kör ett annat API-format).

---

## Testa workflowen manuellt

1. Klicka på **Webhook**-noden → **Test step**.
2. Skicka ett test-POST med t.ex. curl:

```bash
curl -X POST http://localhost:5678/webhook/recording-uploaded \
  -H "Content-Type: application/json" \
  -H "X-Webhook-Secret: <outbound_secret>" \
  -d '{"recordingId":"00000000-0000-0000-0000-000000000001","fileKey":"test.mp3","uploaderEmail":"anna@example.com"}'
```

3. Följ exekveringen i n8n:s **Executions**-vy.
4. Kontrollera att ett utkast skapats: `GET http://localhost:5000/api/drafts`
   med header `X-Seller-Id: anna`.

---

## Felsökning

| Problem | Orsak | Åtgärd |
|---|---|---|
| `401` från Ingest-noden | `N8N_INBOUND_SECRET` matchar inte API-konfigurationen | Jämför med `N8n:InboundSecret` i `appsettings.json` |
| Whisper svarar `404` på `/transcribe` | Fel endpoint-format för din Whisper-implementation | Justera URL och body i **Transcribe**-noden |
| LLM returnerar ogiltig JSON | `response_format: json_object` kräver att systemprompten nämner JSON | Kontrollera att systemprompten är intakt i **Extract**-noden |
| `KeyNotFoundException` från Ingest | `recordingId` finns inte i databasen | Säkerställ att `.NET`-API:t lyckades spara `Recording` innan n8n triggas |

---

## Säkerhetsnoteringar (OWASP LLM relevans)

- **LLM01 Prompt Injection**: Transkriptet är användardata och skickas som `user`-roll, aldrig inblandat i `system`-prompten.
- **LLM06 Sensitive Information Disclosure**: Azure OpenAI konfigureras med `no-log / no-training`-policy; transkript lämnar inte EU.
- **LLM08 Excessive Agency**: n8n skriver aldrig direkt till Pipedrive. Allt CRM-skrivande sker via `.NET`-API:ts godkännandeflöde.
- Vitlistan i `ParseAndBuild`-kodens filtersteg är en redundant säkerhetskontroll utöver `FieldWhitelist.cs`.
