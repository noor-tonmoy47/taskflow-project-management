using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskFlow.Identity.Migrations
{
    /// <inheritdoc />
    public partial class AddDisplayName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DisplayName",
                schema: "identity",
                table: "users",
                type: "character varying(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "");

            // Accounts created before names existed. The default stays, so the previous version can still add users.
            migrationBuilder.Sql("""
                UPDATE identity.users SET "DisplayName" = left(split_part("Email", '@', 1), 60);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DisplayName",
                schema: "identity",
                table: "users");
        }
    }
}
