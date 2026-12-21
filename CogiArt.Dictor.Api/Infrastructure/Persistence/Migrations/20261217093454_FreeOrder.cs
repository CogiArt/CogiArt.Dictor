using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CogiArt.Dictor.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FreeOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "owner_profile",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    sender = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    place = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    signature = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    language = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    updated_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_owner_profile", x => x.id);
                    table.CheckConstraint("ck_owner_profile_single_row", "id = 1");
                });

            migrationBuilder.Sql(
                """
                INSERT INTO owner_profile (id, sender, place, signature, language, updated_utc)
                SELECT 1, sender, left(place, 200), signature, 'de', now()
                FROM writing_order
                WHERE sender <> '' OR place <> '' OR signature <> ''
                ORDER BY (sender <> '')::int + (place <> '')::int + (signature <> '')::int DESC, created_utc DESC
                LIMIT 1;
                """);

            migrationBuilder.DropIndex(
                name: "ux_order_message_order_round",
                table: "order_message");

            migrationBuilder.AddColumn<int>(
                name: "author",
                table: "order_message",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "ux_order_message_order_round_author",
                table: "order_message",
                columns: new[] { "order_id", "round", "author" },
                unique: true);

            migrationBuilder.AddColumn<string>(
                name: "fields_json",
                table: "draft",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<string>(
                name: "template_key",
                table: "draft",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "letter");

            migrationBuilder.AddColumn<int>(
                name: "format",
                table: "draft",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(
                """
                UPDATE draft d
                SET fields_json = jsonb_strip_nulls(jsonb_build_object(
                    'subject', nullif(d.subject, ''),
                    'recipient', nullif(o.recipient, ''),
                    'salutation', nullif(d.salutation, ''),
                    'closing', nullif(d.closing, ''),
                    'language', 'de'))::text
                FROM writing_order o
                WHERE o.id = d.order_id;
                """);

            migrationBuilder.AddColumn<bool>(
                name: "verbatim",
                table: "writing_order",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql(
                """
                UPDATE writing_order
                SET verbatim = NOT use_model,
                    template_key = CASE WHEN use_model THEN '' ELSE 'letter' END;

                UPDATE writing_order o
                SET subject = d.subject
                FROM draft d
                WHERE d.order_id = o.id AND d.round = o.current_round AND o.subject = '' AND d.subject <> '';
                """);

            migrationBuilder.DropColumn(name: "use_model", table: "writing_order");
            migrationBuilder.DropColumn(name: "closing", table: "writing_order");
            migrationBuilder.DropColumn(name: "place", table: "writing_order");
            migrationBuilder.DropColumn(name: "recipient", table: "writing_order");
            migrationBuilder.DropColumn(name: "salutation", table: "writing_order");
            migrationBuilder.DropColumn(name: "sender", table: "writing_order");
            migrationBuilder.DropColumn(name: "signature", table: "writing_order");
            migrationBuilder.DropColumn(name: "closing", table: "draft");
            migrationBuilder.DropColumn(name: "salutation", table: "draft");
            migrationBuilder.DropColumn(name: "compose_warning", table: "draft");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var column in new[] { "closing", "place", "recipient", "salutation", "sender", "signature" })
            {
                migrationBuilder.AddColumn<string>(
                    name: column,
                    table: "writing_order",
                    type: "character varying(2000)",
                    maxLength: 2000,
                    nullable: false,
                    defaultValue: "");
            }

            migrationBuilder.AddColumn<bool>(
                name: "use_model",
                table: "writing_order",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "closing",
                table: "draft",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "salutation",
                table: "draft",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "compose_warning",
                table: "draft",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(
                """
                UPDATE writing_order SET use_model = NOT verbatim, template_key = 'letter-de';
                UPDATE draft SET salutation = coalesce(fields_json::jsonb ->> 'salutation', ''),
                                 closing = coalesce(fields_json::jsonb ->> 'closing', '');
                DELETE FROM order_message WHERE author <> 0;
                """);

            migrationBuilder.DropIndex(
                name: "ux_order_message_order_round_author",
                table: "order_message");

            migrationBuilder.CreateIndex(
                name: "ux_order_message_order_round",
                table: "order_message",
                columns: new[] { "order_id", "round" },
                unique: true);

            migrationBuilder.DropColumn(name: "author", table: "order_message");
            migrationBuilder.DropColumn(name: "verbatim", table: "writing_order");
            migrationBuilder.DropColumn(name: "fields_json", table: "draft");
            migrationBuilder.DropColumn(name: "template_key", table: "draft");
            migrationBuilder.DropColumn(name: "format", table: "draft");
            migrationBuilder.DropTable(name: "owner_profile");
        }
    }
}
