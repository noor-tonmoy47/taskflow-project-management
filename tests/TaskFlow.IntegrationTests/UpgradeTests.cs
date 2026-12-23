using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using TaskFlow.Identity;

namespace TaskFlow.IntegrationTests;

/// <summary>Migrations run before the previous version stops, so both versions must work with the new schema.</summary>
public class UpgradeTests(TaskFlowApp app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Adding_display_names_keeps_old_accounts_and_the_previous_version_working()
    {
        var connection = new NpgsqlConnectionStringBuilder(app.ConnectionString) { Database = $"upgrade_{Guid.NewGuid():N}" };
        await using var db = new UserDbContext(new DbContextOptionsBuilder<UserDbContext>()
            .UseNpgsql(connection.ConnectionString, npgsql => npgsql.MigrationsHistoryTable("__migrations", UserDbContext.Schema)).Options);
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("InitialIdentity", Ct);
        await RegisterWithPreviousVersion(db, "grace.hopper@example.com");

        await migrator.MigrateAsync(cancellationToken: Ct);
        await RegisterWithPreviousVersion(db, "during.deploy@example.com");

        var names = await db.Users.OrderBy(u => u.Email).Select(u => u.DisplayName).ToListAsync(Ct);
        Assert.Equal(["", "grace.hopper"], names);
    }

    private static Task<int> RegisterWithPreviousVersion(UserDbContext db, string email) => db.Database.ExecuteSqlAsync(
        $"""
        INSERT INTO identity.users ("Id", "Email", "UserName", "NormalizedUserName", "EmailConfirmed", "PhoneNumberConfirmed",
            "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount")
        VALUES ({Guid.NewGuid()}, {email}, {email}, {email.ToUpperInvariant()}, false, false, false, true, 0)
        """, Ct);
}
