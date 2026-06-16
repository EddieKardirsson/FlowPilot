namespace FlowPilot.Core.Rules;

/// <summary>
/// Definierar vilka Pipedrive-fält AI:n får föreslå ändringar i,
/// och vilka fältnycklar som kräver explicit bekräftelse oavsett konfidens.
/// </summary>
public static class FieldWhitelist
{
    /// <summary>
    /// Fält som AI:n tillåts föreslå. Fält utanför denna lista blockeras alltid.
    /// </summary>
    public static readonly IReadOnlySet<string> AllowedFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "stage_id",
        "next_activity_note",
        "next_activity_date",
        "deal_value",
        "label",
        "expected_close_date",
        "probability"
    };

    /// <summary>
    /// Fält vars ändring alltid kräver explicit bekräftelse av säljaren,
    /// oavsett konfidensnivå – säljaren kan inte "godkänn allt" för dessa.
    /// </summary>
    public static readonly IReadOnlySet<string> RequireExplicitConfirmationFields =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "owner_id"   // Byta deal-ägare är alltid förbjudet utan explicit bekräftelse
        };

    /// <summary>Kontrollerar om ett fält finns på vitlistan.</summary>
    public static bool IsAllowed(string fieldKey) =>
        AllowedFields.Contains(fieldKey);

    /// <summary>Kontrollerar om ett fält kräver explicit bekräftelse.</summary>
    public static bool RequiresExplicitConfirmation(string fieldKey) =>
        RequireExplicitConfirmationFields.Contains(fieldKey);
}
