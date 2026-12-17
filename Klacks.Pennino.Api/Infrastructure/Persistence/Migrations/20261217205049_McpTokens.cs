using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Klacks.Pennino.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class McpTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "via_token_id",
                table: "order_message",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "via_token_label",
                table: "order_message",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "via_token_suffix",
                table: "order_message",
                type: "character varying(4)",
                maxLength: 4,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "mcp_access_token",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    label = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    token_hash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    display_suffix = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    visibility = table.Column<short>(type: "smallint", nullable: false),
                    created_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    expires_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_used_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    revoked_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mcp_access_token", x => x.id);
                    table.CheckConstraint("ck_mcp_access_token_token_hash", "token_hash ~ '^[0-9a-f]{64}$'");
                });

            migrationBuilder.CreateIndex(
                name: "ux_mcp_access_token_token_hash",
                table: "mcp_access_token",
                column: "token_hash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "mcp_access_token");

            migrationBuilder.DropColumn(
                name: "via_token_id",
                table: "order_message");

            migrationBuilder.DropColumn(
                name: "via_token_label",
                table: "order_message");

            migrationBuilder.DropColumn(
                name: "via_token_suffix",
                table: "order_message");
        }
    }
}
