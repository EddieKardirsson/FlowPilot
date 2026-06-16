using FlowPilot.Core.Rules;

namespace FlowPilot.Tests.Rules;

public class FieldWhitelistTests
{
    [Theory]
    [InlineData("stage_id")]
    [InlineData("next_activity_note")]
    [InlineData("next_activity_date")]
    [InlineData("deal_value")]
    [InlineData("label")]
    [InlineData("expected_close_date")]
    [InlineData("probability")]
    public void AllowedField_ShouldBeAllowed(string fieldKey)
    {
        Assert.True(FieldWhitelist.IsAllowed(fieldKey));
    }

    [Theory]
    [InlineData("owner_id")]
    [InlineData("pipeline_id")]
    [InlineData("person_id")]
    [InlineData("org_id")]
    [InlineData("some_unknown_field")]
    public void NonWhitelistedField_ShouldNotBeAllowed(string fieldKey)
    {
        Assert.False(FieldWhitelist.IsAllowed(fieldKey));
    }

    [Fact]
    public void OwnerIdField_RequiresExplicitConfirmation()
    {
        Assert.True(FieldWhitelist.RequiresExplicitConfirmation("owner_id"));
    }

    [Fact]
    public void StageIdField_DoesNotRequireExplicitConfirmationByDefault()
    {
        // stage_id kan godkännas normalt – extra regler hanteras av DraftValidator
        Assert.False(FieldWhitelist.RequiresExplicitConfirmation("stage_id"));
    }

    [Theory]
    [InlineData("STAGE_ID")]
    [InlineData("Stage_Id")]
    [InlineData("DEAL_VALUE")]
    public void FieldKeyCheck_IsCaseInsensitive(string fieldKey)
    {
        Assert.True(FieldWhitelist.IsAllowed(fieldKey));
    }
}
