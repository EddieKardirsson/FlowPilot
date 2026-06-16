using FlowPilot.Core.Domain.Entities;
using FlowPilot.Core.Domain.Enums;

namespace FlowPilot.Core.Rules;

/// <summary>
/// Ren, tillståndslös affärslogik för att klassificera FieldSuggestions.
/// Inga externa beroenden – fullt enhetstestbar.
/// </summary>
public static class DraftValidator
{
    /// <summary>
    /// Standardtröskel för konfidens. Förslag under denna gräns markeras
    /// NeedsVerification istället för Proposed.
    /// Konfigurerbar via applikationsinställningar.
    /// </summary>
    public const double DefaultConfidenceThreshold = 0.6;

    /// <summary>
    /// Tröskel för deal-värde (SEK) ovanför vilket en värdeändring kräver
    /// explicit bekräftelse, oavsett konfidens.
    /// </summary>
    public const decimal DefaultValueChangeThreshold = 50_000m;

    /// <summary>
    /// Klassificerar ett FieldSuggestion och sätter korrekt Status.
    /// Ordning: vitlista → förbjudna regler → konfidens.
    /// </summary>
    public static FieldSuggestionStatus Classify(
        FieldSuggestion suggestion,
        int? currentStageOrder = null,
        int? proposedStageOrder = null,
        double confidenceThreshold = DefaultConfidenceThreshold,
        decimal valueChangeThreshold = DefaultValueChangeThreshold)
    {
        // 1. Fältet måste finnas på vitlistan
        if (!FieldWhitelist.IsAllowed(suggestion.FieldKey))
            return FieldSuggestionStatus.RequiresExplicitConfirmation;

        // 2. Fält som alltid kräver explicit bekräftelse (t.ex. owner_id)
        if (FieldWhitelist.RequiresExplicitConfirmation(suggestion.FieldKey))
            return FieldSuggestionStatus.RequiresExplicitConfirmation;

        // 3. Stadieändring bakåt kräver explicit bekräftelse
        if (IsBackwardsStageChange(suggestion.FieldKey, currentStageOrder, proposedStageOrder))
            return FieldSuggestionStatus.RequiresExplicitConfirmation;

        // 4. Won/Lost-värden är förbjudna via AI
        if (IsWonOrLostStage(suggestion))
            return FieldSuggestionStatus.RequiresExplicitConfirmation;

        // 5. Stor värdeändring kräver explicit bekräftelse
        if (IsLargeDealValueChange(suggestion, valueChangeThreshold))
            return FieldSuggestionStatus.RequiresExplicitConfirmation;

        // 6. Låg konfidens – lämna fält tomt/flaggat, gissa inte
        if (suggestion.ConfidenceScore < confidenceThreshold)
            return FieldSuggestionStatus.NeedsVerification;

        return FieldSuggestionStatus.Proposed;
    }

    /// <summary>
    /// Tillämpar Classify på alla förslag i ett Draft och sätter Status på dem.
    /// </summary>
    public static void ApplyRules(
        Draft draft,
        int? currentStageOrder = null,
        int? proposedStageOrder = null,
        double confidenceThreshold = DefaultConfidenceThreshold,
        decimal valueChangeThreshold = DefaultValueChangeThreshold)
    {
        foreach (var suggestion in draft.FieldSuggestions)
        {
            suggestion.Status = Classify(
                suggestion,
                currentStageOrder,
                proposedStageOrder,
                confidenceThreshold,
                valueChangeThreshold);
        }
    }

    // --- Privata hjälpmetoder ---

    private static bool IsBackwardsStageChange(
        string fieldKey,
        int? currentOrder,
        int? proposedOrder) =>
        fieldKey.Equals("stage_id", StringComparison.OrdinalIgnoreCase)
        && currentOrder.HasValue
        && proposedOrder.HasValue
        && proposedOrder.Value < currentOrder.Value;

    private static readonly IReadOnlySet<string> WonLostValues =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "won", "lost" };

    private static bool IsWonOrLostStage(FieldSuggestion suggestion) =>
        suggestion.FieldKey.Equals("stage_id", StringComparison.OrdinalIgnoreCase)
        && WonLostValues.Contains(suggestion.ProposedValue);

    private static bool IsLargeDealValueChange(FieldSuggestion suggestion, decimal threshold) =>
        suggestion.FieldKey.Equals("deal_value", StringComparison.OrdinalIgnoreCase)
        && decimal.TryParse(suggestion.ProposedValue, out var proposed)
        && proposed > threshold;
}
