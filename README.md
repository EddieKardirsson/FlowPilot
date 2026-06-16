# FlowPilot AI-säljassistent

> README fylls i under bygget (Steg 9). Se `Byggplan.md` för arkitektur och `AGENTS.md` för konventioner.

## Snabbstart

```bash
# Lokala tjänster (Postgres, faster-whisper, n8n)
docker-compose up -d

# Backend
dotnet run --project FlowPilot.Api

# Frontend
cd flowpilot-web && npm install && npm run dev
```

## Dokumentation

- [`Byggplan.md`](Byggplan.md) – teknisk byggplan
- [`AGENTS.md`](AGENTS.md) – konventioner och skyddsräcken
- [`Beslutsunderlag-utkast.md`](Beslutsunderlag-utkast.md) – kundens beslutsunderlag
