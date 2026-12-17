using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Klacks.Pennino.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LlmArea : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "llm_model_sync_log",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    provider_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    provider_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    synced_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    new_models_count = table.Column<int>(type: "integer", nullable: false),
                    failed_models_count = table.Column<int>(type: "integer", nullable: false),
                    deactivated_models_count = table.Column<int>(type: "integer", nullable: false),
                    new_model_names = table.Column<List<string>>(type: "text[]", nullable: false),
                    failed_model_names = table.Column<List<string>>(type: "text[]", nullable: false),
                    deactivated_model_names = table.Column<List<string>>(type: "text[]", nullable: false),
                    model_test_results = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_llm_model_sync_log", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "llm_provider_setting",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    provider_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    provider_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    protected_api_key = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    base_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    api_version = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    requires_api_key = table.Column<bool>(type: "boolean", nullable: false),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    priority = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_llm_provider_setting", x => x.id);
                    table.UniqueConstraint("ak_llm_provider_setting_provider_id", x => x.provider_id);
                });

            migrationBuilder.CreateTable(
                name: "llm_model_setting",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    model_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    model_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    api_model_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    provider_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    is_default = table.Column<bool>(type: "boolean", nullable: false),
                    added_by_sync = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_llm_model_setting", x => x.id);
                    table.ForeignKey(
                        name: "fk_llm_model_setting_llm_provider_setting_provider_id",
                        column: x => x.provider_id,
                        principalTable: "llm_provider_setting",
                        principalColumn: "provider_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "llm_task_model",
                columns: table => new
                {
                    task_key = table.Column<string>(type: "text", nullable: false),
                    model_setting_id = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_llm_task_model", x => x.task_key);
                    table.ForeignKey(
                        name: "fk_llm_task_model_llm_model_setting_model_setting_id",
                        column: x => x.model_setting_id,
                        principalTable: "llm_model_setting",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_llm_model_setting_is_default",
                table: "llm_model_setting",
                column: "is_default",
                unique: true,
                filter: "\"is_default\" = true");

            migrationBuilder.CreateIndex(
                name: "ix_llm_model_setting_model_id",
                table: "llm_model_setting",
                column: "model_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_llm_model_setting_provider_id",
                table: "llm_model_setting",
                column: "provider_id");

            migrationBuilder.CreateIndex(
                name: "ix_llm_model_sync_log_synced_utc",
                table: "llm_model_sync_log",
                column: "synced_utc");

            migrationBuilder.CreateIndex(
                name: "ix_llm_provider_setting_provider_id",
                table: "llm_provider_setting",
                column: "provider_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_llm_task_model_model_setting_id",
                table: "llm_task_model",
                column: "model_setting_id");

            migrationBuilder.Sql(MoveSettingUp);

            migrationBuilder.DropTable(
                name: "llm_setting");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "llm_setting",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    base_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    model_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    preset = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    protected_api_key = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    updated_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_llm_setting", x => x.id);
                    table.CheckConstraint("ck_llm_setting_single_row", "id = 1");
                });

            migrationBuilder.Sql(MoveSettingDown);

            migrationBuilder.DropTable(
                name: "llm_model_sync_log");

            migrationBuilder.DropTable(
                name: "llm_task_model");

            migrationBuilder.DropTable(
                name: "llm_model_setting");

            migrationBuilder.DropTable(
                name: "llm_provider_setting");
        }

        private const string MoveSettingUp = """
            INSERT INTO llm_provider_setting (id, provider_id, provider_name, protected_api_key, base_url, api_version, requires_api_key, is_enabled, priority)
            SELECT gen_random_uuid(),
                   mapped.provider_id,
                   mapped.provider_name,
                   NULLIF(s.protected_api_key, ''),
                   CASE WHEN right(s.base_url, 1) = '/' THEN s.base_url ELSE s.base_url || '/' END,
                   'v1',
                   s.preset IN ('deepseek', 'openai') OR COALESCE(s.protected_api_key, '') <> '',
                   true,
                   50
            FROM llm_setting s
            CROSS JOIN LATERAL (
                SELECT CASE s.preset WHEN 'deepseek' THEN 'deepseek' WHEN 'openai' THEN 'openai' WHEN 'local' THEN 'ollama' ELSE 'custom' END AS provider_id,
                       CASE s.preset WHEN 'deepseek' THEN 'DeepSeek' WHEN 'openai' THEN 'OpenAI' WHEN 'local' THEN 'Ollama (local)' ELSE 'Custom' END AS provider_name
            ) mapped
            WHERE s.id = 1;

            INSERT INTO llm_provider_setting (id, provider_id, provider_name, protected_api_key, base_url, api_version, requires_api_key, is_enabled, priority)
            SELECT gen_random_uuid(), preset.provider_id, preset.provider_name, NULL, preset.base_url, preset.api_version, preset.requires_api_key, false, 50
            FROM (VALUES
                ('openai', 'OpenAI', 'https://api.openai.com/v1/', 'v1', true),
                ('anthropic', 'Anthropic', 'https://api.anthropic.com/v1/', '2023-06-01', true),
                ('google', 'Google Gemini', 'https://generativelanguage.googleapis.com/v1/', 'v1', true),
                ('mistral', 'Mistral AI', 'https://api.mistral.ai/v1/', 'v1', true),
                ('deepseek', 'DeepSeek', 'https://api.deepseek.com/v1/', 'v1', true),
                ('qwen', 'Qwen Cloud', 'https://ap-southeast-1.maas.qwencloudapi.com/compatible-mode/v1/', 'v1', true),
                ('ollama', 'Ollama (local)', 'http://localhost:11434/v1/', 'v1', false)
            ) AS preset (provider_id, provider_name, base_url, api_version, requires_api_key)
            WHERE EXISTS (SELECT 1 FROM llm_setting)
              AND NOT EXISTS (SELECT 1 FROM llm_provider_setting p WHERE p.provider_id = preset.provider_id);

            INSERT INTO llm_model_setting (id, model_id, model_name, api_model_id, provider_id, is_enabled, is_default, added_by_sync)
            SELECT gen_random_uuid(),
                   rtrim(left(p.provider_id || '-' || COALESCE(NULLIF(trim(BOTH '-' FROM regexp_replace(lower(s.model_name), '[^a-z0-9]+', '-', 'g')), ''), 'model'), 100), '-'),
                   s.model_name,
                   s.model_name,
                   p.provider_id,
                   true,
                   true,
                   false
            FROM llm_setting s
            JOIN llm_provider_setting p ON p.is_enabled
            WHERE s.id = 1 AND length(s.model_name) BETWEEN 1 AND 100;

            INSERT INTO llm_task_model (task_key, model_setting_id, updated_utc)
            SELECT 'writing', m.id, now()
            FROM llm_model_setting m
            WHERE m.is_default;
            """;

        private const string MoveSettingDown = """
            INSERT INTO llm_setting (id, preset, base_url, model_name, protected_api_key, updated_utc)
            SELECT 1,
                   CASE p.provider_id WHEN 'deepseek' THEN 'deepseek' WHEN 'openai' THEN 'openai' WHEN 'ollama' THEN 'local' ELSE 'custom' END,
                   COALESCE(p.base_url, ''),
                   m.api_model_id,
                   p.protected_api_key,
                   now()
            FROM llm_model_setting m
            JOIN llm_provider_setting p ON p.provider_id = m.provider_id
            WHERE m.id = COALESCE(
                (SELECT t.model_setting_id FROM llm_task_model t WHERE t.task_key = 'writing'),
                (SELECT d.id FROM llm_model_setting d WHERE d.is_default))
            LIMIT 1;
            """;
    }
}
