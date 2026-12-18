using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Klacks.Pennino.Api.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Lead decision 2026-12-18 ("insert names last"): a draft remembers that the owner typed in values for its Distill placeholders
    /// (<c>draft.inserted_values</c>, false for every existing draft, also for drafts filled before this migration).
    /// </summary>
    public partial class DraftInsertedValues : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "inserted_values",
                table: "draft",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "inserted_values",
                table: "draft");
        }
    }
}
