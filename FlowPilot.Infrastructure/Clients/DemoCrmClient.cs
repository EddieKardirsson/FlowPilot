using FlowPilot.Core.Domain.Entities;
using FlowPilot.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace FlowPilot.Infrastructure.Clients;

/// <summary>
/// Demo-implementation av ICrmClient.
/// Returnerar hårdkodad testdata – gör inga riktiga HTTP-anrop.
/// Aktiveras via DEMO_MODE=true i appsettings.Development.json.
/// </summary>
public class DemoCrmClient(ILogger<DemoCrmClient> logger) : ICrmClient
{
    // ── Demo-kontakter kopplade till de tre demo-säljarna ───────────────────

    private static readonly Dictionary<string, (CrmContact Contact, CrmDeal[] Deals)> DemoData = new()
    {
        ["anna@demo.flowpilot"] = (
            new CrmContact("contact-001", "Erik Lindgren", "erik.lindgren@sveaexempel.se"),
            [new CrmDeal("deal-001", "SveaTech Enterprise 2026", "qualified", 2, "owner-anna", 245_000)]
        ),
        ["björn@demo.flowpilot"] = (
            new CrmContact("contact-002", "Maria Johansson", "maria.j@techbolag.se"),
            [
                new CrmDeal("deal-002", "TechBolag Cloud Migration", "proposal", 3, "owner-bjorn", 89_000),
                new CrmDeal("deal-003", "TechBolag Support-avtal", "qualified", 2, "owner-bjorn", 36_000),
            ]
        ),
        ["carl@demo.flowpilot"] = (
            new CrmContact("contact-003", "Jonas Eriksson", "jonas@startupab.se"),
            [new CrmDeal("deal-004", "StartupAB Pilot", "lead", 1, "owner-carl", 15_000)]
        ),
    };

    public Task<IReadOnlyList<CrmContact>> FindContactsByEmailAsync(
        string email, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("[DEMO] Söker kontakt för {Email}", email);
        if (DemoData.TryGetValue(email.ToLowerInvariant(), out var data))
            return Task.FromResult<IReadOnlyList<CrmContact>>([data.Contact]);

        return Task.FromResult<IReadOnlyList<CrmContact>>([]);
    }

    public Task<IReadOnlyList<CrmDeal>> GetOpenDealsForContactAsync(
        string contactId, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("[DEMO] Hämtar deals för kontakt {ContactId}", contactId);
        var deals = DemoData.Values
            .Where(d => d.Contact.Id == contactId)
            .SelectMany(d => d.Deals)
            .ToList();
        return Task.FromResult<IReadOnlyList<CrmDeal>>(deals);
    }

    public Task AddNoteAsync(string dealId, string noteText, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("[DEMO] Skriver CRM-anteckning på deal {DealId}: {Note}",
            dealId, noteText[..Math.Min(80, noteText.Length)]);
        return Task.CompletedTask;
    }

    public Task UpdateDealFieldsAsync(
        string dealId,
        IReadOnlyDictionary<string, string> fields,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("[DEMO] Uppdaterar {Count} fält på deal {DealId}: {Fields}",
            fields.Count, dealId, string.Join(", ", fields.Select(kv => $"{kv.Key}={kv.Value}")));
        return Task.CompletedTask;
    }
}
