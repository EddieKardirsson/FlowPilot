using FlowPilot.Core.Domain.Entities;
using FlowPilot.Core.Domain.Enums;
using FlowPilot.Core.Rules;

namespace FlowPilot.Tests.Rules;

public class DraftValidatorTests
{
    // --- Vitlista ---

    [Fact]
    public void NonWhitelistedField_ClassifiesAsRequiresExplicitConfirmation()
    {
        var suggestion = MakeSuggestion("pipeline_id", "123", confidence: 0.9);

        var result = DraftValidator.Classify(suggestion);

        Assert.Equal(FieldSuggestionStatus.RequiresExplicitConfirmation, result);
    }

    // --- Förbjudna operationer ---

    [Fact]
    public void OwnerIdChange_AlwaysRequiresExplicitConfirmation()
    {
        var suggestion = MakeSuggestion("owner_id", "seller_42", confidence: 0.99);

        var result = DraftValidator.Classify(suggestion);

        Assert.Equal(FieldSuggestionStatus.RequiresExplicitConfirmation, result);
    }

    [Fact]
    public void WonStageChange_RequiresExplicitConfirmation()
    {
        var suggestion = MakeSuggestion("stage_id", "won", confidence: 0.95);

        var result = DraftValidator.Classify(suggestion);

        Assert.Equal(FieldSuggestionStatus.RequiresExplicitConfirmation, result);
    }

    [Fact]
    public void LostStageChange_RequiresExplicitConfirmation()
    {
        var suggestion = MakeSuggestion("stage_id", "lost", confidence: 0.95);

        var result = DraftValidator.Classify(suggestion);

        Assert.Equal(FieldSuggestionStatus.RequiresExplicitConfirmation, result);
    }

    [Fact]
    public void BackwardsStageChange_RequiresExplicitConfirmation()
    {
        var suggestion = MakeSuggestion("stage_id", "stage_2", confidence: 0.9);

        // Nuvarande steg är 5, förslag är steg 2 – bakåt
        var result = DraftValidator.Classify(suggestion, currentStageOrder: 5, proposedStageOrder: 2);

        Assert.Equal(FieldSuggestionStatus.RequiresExplicitConfirmation, result);
    }

    [Fact]
    public void ForwardStageChange_WithHighConfidence_IsProposed()
    {
        var suggestion = MakeSuggestion("stage_id", "stage_6", confidence: 0.85);

        var result = DraftValidator.Classify(suggestion, currentStageOrder: 3, proposedStageOrder: 6);

        Assert.Equal(FieldSuggestionStatus.Proposed, result);
    }

    [Fact]
    public void DealValueAboveThreshold_RequiresExplicitConfirmation()
    {
        var suggestion = MakeSuggestion("deal_value", "75000", confidence: 0.9);

        var result = DraftValidator.Classify(suggestion, valueChangeThreshold: 50_000m);

        Assert.Equal(FieldSuggestionStatus.RequiresExplicitConfirmation, result);
    }

    [Fact]
    public void DealValueBelowThreshold_WithHighConfidence_IsProposed()
    {
        var suggestion = MakeSuggestion("deal_value", "30000", confidence: 0.9);

        var result = DraftValidator.Classify(suggestion, valueChangeThreshold: 50_000m);

        Assert.Equal(FieldSuggestionStatus.Proposed, result);
    }

    // --- Konfidensregel ---

    [Fact]
    public void LowConfidence_ClassifiesAsNeedsVerification()
    {
        var suggestion = MakeSuggestion("next_activity_note", "Ring kund imorgon", confidence: 0.4);

        var result = DraftValidator.Classify(suggestion, confidenceThreshold: 0.6);

        Assert.Equal(FieldSuggestionStatus.NeedsVerification, result);
    }

    [Fact]
    public void ConfidenceAtThreshold_IsProposed()
    {
        var suggestion = MakeSuggestion("next_activity_note", "Skicka offert", confidence: 0.6);

        var result = DraftValidator.Classify(suggestion, confidenceThreshold: 0.6);

        Assert.Equal(FieldSuggestionStatus.Proposed, result);
    }

    [Fact]
    public void HighConfidenceAllowedField_IsProposed()
    {
        var suggestion = MakeSuggestion("label", "hot", confidence: 0.92);

        var result = DraftValidator.Classify(suggestion);

        Assert.Equal(FieldSuggestionStatus.Proposed, result);
    }

    // --- ApplyRules på Draft ---

    [Fact]
    public void ApplyRules_SetsStatusOnAllSuggestions()
    {
        var draft = new Draft
        {
            RecordingId = Guid.NewGuid(),
            TranscriptId = Guid.NewGuid(),
            SellerId = "seller_1",
            CrmNote = "Test",
            FieldSuggestions =
            [
                MakeSuggestion("label", "warm", confidence: 0.9),          // → Proposed
                MakeSuggestion("owner_id", "seller_2", confidence: 0.99),  // → RequiresExplicitConfirmation
                MakeSuggestion("stage_id", "stage_4", confidence: 0.3),    // → NeedsVerification
            ]
        };

        DraftValidator.ApplyRules(draft);

        Assert.Equal(FieldSuggestionStatus.Proposed, draft.FieldSuggestions[0].Status);
        Assert.Equal(FieldSuggestionStatus.RequiresExplicitConfirmation, draft.FieldSuggestions[1].Status);
        Assert.Equal(FieldSuggestionStatus.NeedsVerification, draft.FieldSuggestions[2].Status);
    }

    // --- Hjälpmetod ---

    private static FieldSuggestion MakeSuggestion(string fieldKey, string proposedValue, double confidence) =>
        new()
        {
            FieldKey = fieldKey,
            ProposedValue = proposedValue,
            ConfidenceScore = confidence
        };
}
