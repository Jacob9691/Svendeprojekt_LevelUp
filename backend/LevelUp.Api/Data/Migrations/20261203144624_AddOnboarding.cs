using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LevelUp.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOnboarding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "onboarding_completed_at",
                table: "app_user",
                type: "datetime2",
                nullable: true);

            // Eksisterende brugere har allerede deres ugeplan og skal ikke sendes til onboarding
            migrationBuilder.Sql("UPDATE app_user SET onboarding_completed_at = created_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "onboarding_completed_at",
                table: "app_user");
        }
    }
}
