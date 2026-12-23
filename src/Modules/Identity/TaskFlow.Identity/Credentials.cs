using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Identity;

public sealed record Credentials(string? Email, string? Password);

public sealed record Registration(string? DisplayName, string? Email, string? Password)
{
    internal const int MinPasswordLength = 12;
    private const int MaxPasswordLength = 128;
    private const int MaxEmailLength = 254;

    internal Dictionary<string, string[]> Validate()
    {
        var errors = new Dictionary<string, string[]>();
        if (DisplayName?.Trim() is not { Length: > 0 and <= User.MaxDisplayNameLength })
        {
            errors["displayName"] = [$"Enter a name between 1 and {User.MaxDisplayNameLength} characters."];
        }

        if (string.IsNullOrWhiteSpace(Email) || Email.Length > MaxEmailLength || !new EmailAddressAttribute().IsValid(Email.Trim()))
        {
            errors["email"] = ["Enter a valid email address."];
        }

        if (Password is null || Password.Length < MinPasswordLength)
        {
            errors["password"] = [$"Use at least {MinPasswordLength} characters."];
        }
        else if (Password.Length > MaxPasswordLength)
        {
            errors["password"] = [$"Use at most {MaxPasswordLength} characters."];
        }

        return errors;
    }
}
