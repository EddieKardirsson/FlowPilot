namespace FlowPilot.Core.Domain.Enums;

public enum FieldSuggestionStatus
{
    /// <summary>AI:n har föreslagit värdet, säljaren har inte agerat ännu.</summary>
    Proposed,
    /// <summary>Säljaren har godkänt fältet.</summary>
    Accepted,
    /// <summary>Säljaren har avvisat fältet.</summary>
    Rejected,
    /// <summary>Konfidensen är under tröskel – säljaren måste verifiera innan godkännande.</summary>
    NeedsVerification,
    /// <summary>Ändringen är förbjuden utan explicit bekräftelse (t.ex. stänga deal, byta ägare).</summary>
    RequiresExplicitConfirmation
}
