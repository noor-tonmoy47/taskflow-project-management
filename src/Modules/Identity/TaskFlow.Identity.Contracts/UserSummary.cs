namespace TaskFlow.Identity.Contracts;

/// <summary>A user as other modules see them. Show the email only where people manage each other.</summary>
public sealed record UserSummary(Guid Id, string DisplayName, string Email);
