using System.Net;

namespace TaskFlow.IntegrationTests;

/// <summary>Checks rows of the roles table in docs/requirements.md: each action, with the roles that may do it.</summary>
internal static class RolesTable
{
    private static readonly string[] Roles = ["Owner", "Admin", "Member", "Viewer", "Outsider"];

    public static TheoryData<string, string> EveryCell(Dictionary<string, string[]> allowed) =>
        [.. from action in allowed.Keys from role in Roles select (action, role)];

    /// <summary>People outside the workspace always get "not found", so they cannot tell that it exists.</summary>
    public static void AssertAnswer(string role, string[] allowed, HttpResponseMessage response)
    {
        if (role == "Outsider")
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        else if (allowed.Contains(role))
        {
            Assert.True(response.IsSuccessStatusCode, $"Expected success, got {response.StatusCode}");
        }
        else
        {
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
    }
}
