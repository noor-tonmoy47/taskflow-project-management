namespace TaskFlow.Identity.Contracts;

/// <summary>What other modules and the web app may know about a user.</summary>
public sealed record UserSummary(Guid Id, string Email);
