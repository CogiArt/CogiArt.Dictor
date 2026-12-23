using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CogiArt.Dictor.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SharedSignIn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "app_sign_in_link_mark",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    revoked_link_id = table.Column<Guid>(type: "uuid", nullable: true),
                    asked_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_app_sign_in_link_mark", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "app_sign_in_session",
                columns: table => new
                {
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    link_id = table.Column<Guid>(type: "uuid", nullable: false),
                    attempt_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    verifier_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    protected_reference = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    confirmed_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    source_ends_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    asked_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_app_sign_in_session", x => x.session_id);
                    table.ForeignKey(
                        name: "fk_app_sign_in_session_owner_session_session_id",
                        column: x => x.session_id,
                        principalTable: "owner_session",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "app_sign_in_sign_off",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    link_id = table.Column<Guid>(type: "uuid", nullable: false),
                    attempt_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    protected_reference = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    created_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_app_sign_in_sign_off", x => x.id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "app_sign_in_link_mark");

            migrationBuilder.DropTable(
                name: "app_sign_in_session");

            migrationBuilder.DropTable(
                name: "app_sign_in_sign_off");
        }
    }
}
