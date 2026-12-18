using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Klacks.Pennino.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProfileCountry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "country",
                table: "owner_profile",
                type: "character varying(2)",
                maxLength: 2,
                nullable: false,
                defaultValue: "CH");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "country",
                table: "owner_profile");
        }
    }
}
