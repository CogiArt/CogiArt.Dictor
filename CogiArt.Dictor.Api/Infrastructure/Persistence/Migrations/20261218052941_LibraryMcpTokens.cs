using CogiArt.Common.Api.Core;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CogiArt.Dictor.Api.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Moves Dictor's MCP access tokens to the shape of the MCP area of CogiArt.Common, in place (the table and its hash index already
    /// have the library's names): every token gets the one owner (<see cref="SingleOwnerId.OwnerId"/>) and its former visibility as scope
    /// (0 own orders, 1 all orders), then the visibility column goes. Id, label, hash, suffix and the times stay, so every token keeps
    /// working and every origin marker keeps its token id. Down writes the visibility back from the scope.
    /// </summary>
    public partial class LibraryMcpTokens : Migration
    {
        private const string Table = "mcp_access_token";
        private const string OwnerColumn = "owner_id";
        private const string ScopeColumn = "scope";
        private const string VisibilityColumn = "visibility";
        private const string OwnerIndex = "ix_mcp_access_token_owner_id";
        private const string OwnOrdersScope = "own-orders";
        private const string AllOrdersScope = "all-orders";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: OwnerColumn,
                table: Table,
                type: "integer",
                nullable: false,
                defaultValue: SingleOwnerId.OwnerId);

            migrationBuilder.AddColumn<string>(
                name: ScopeColumn,
                table: Table,
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.Sql($"ALTER TABLE {Table} ALTER COLUMN {OwnerColumn} DROP DEFAULT");
            migrationBuilder.Sql(
                $"UPDATE {Table} SET {ScopeColumn} = CASE {VisibilityColumn} WHEN 1 THEN '{AllOrdersScope}' ELSE '{OwnOrdersScope}' END");

            migrationBuilder.DropColumn(
                name: VisibilityColumn,
                table: Table);

            migrationBuilder.CreateIndex(
                name: OwnerIndex,
                table: Table,
                column: OwnerColumn);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<short>(
                name: VisibilityColumn,
                table: Table,
                type: "smallint",
                nullable: false,
                defaultValue: (short)0);

            migrationBuilder.Sql($"UPDATE {Table} SET {VisibilityColumn} = CASE WHEN {ScopeColumn} = '{AllOrdersScope}' THEN 1 ELSE 0 END");
            migrationBuilder.Sql($"ALTER TABLE {Table} ALTER COLUMN {VisibilityColumn} DROP DEFAULT");

            migrationBuilder.DropIndex(
                name: OwnerIndex,
                table: Table);

            migrationBuilder.DropColumn(
                name: OwnerColumn,
                table: Table);

            migrationBuilder.DropColumn(
                name: ScopeColumn,
                table: Table);
        }
    }
}