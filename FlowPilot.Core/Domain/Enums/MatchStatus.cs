namespace FlowPilot.Core.Domain.Enums;

public enum MatchStatus
{
    /// <summary>Exakt en öppen deal hittades för uppladdarens e-post.</summary>
    Matched,
    /// <summary>Ingen deal hittades – kräver manuell koppling i UI:t.</summary>
    Unmatched,
    /// <summary>Fler än en öppen deal hittades – kräver manuell koppling.</summary>
    MultipleDeals
}
