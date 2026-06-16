using FlowPilot.Core.Domain.Entities;

namespace FlowPilot.Core.Interfaces;

/// <summary>
/// Abstraherar Pipedrive REST API.
/// Skrivningar sker ALDRIG utan föregående godkännande i API-lagret.
/// </summary>
public interface ICrmClient
{
    /// <summary>Slår upp kontakter på e-post för deal-matchning.</summary>
    Task<IReadOnlyList<CrmContact>> FindContactsByEmailAsync(
        string email,
        CancellationToken cancellationToken = default);

    /// <summary>Hämtar öppna deals för en kontakt.</summary>
    Task<IReadOnlyList<CrmDeal>> GetOpenDealsForContactAsync(
        string contactId,
        CancellationToken cancellationToken = default);

    /// <summary>Skriver en CRM-anteckning på en deal (kräver godkänd Draft).</summary>
    Task AddNoteAsync(string dealId, string noteText, CancellationToken cancellationToken = default);

    /// <summary>Uppdaterar enskilda deal-fält (vitlistade fält, godkänd FieldSuggestion).</summary>
    Task UpdateDealFieldsAsync(
        string dealId,
        IReadOnlyDictionary<string, string> fields,
        CancellationToken cancellationToken = default);
}

public record CrmContact(string Id, string Name, string Email);
public record CrmDeal(string Id, string Title, string StageId, int StageOrder, string OwnerId, decimal Value);
