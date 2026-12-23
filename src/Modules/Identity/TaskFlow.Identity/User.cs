using Microsoft.AspNetCore.Identity;
using TaskFlow.Identity.Contracts;

namespace TaskFlow.Identity;

internal sealed class User : IdentityUser<Guid>
{
    public const int MaxDisplayNameLength = 60;

    public string DisplayName { get; set; } = "";

    public UserSummary ToSummary() => new(Id, DisplayName, Email!);
}
