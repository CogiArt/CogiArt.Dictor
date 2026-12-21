using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CogiArt.Dictor.Api.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Owner decision O1 (2026-12-18): dictation cleanup and correction are one task, <c>speech-postprocess</c>. Up moves the owner's
    /// model choice of <c>speech-correction</c> to it (the library's statement as it stood on 2026-12-18, frozen here; only while no <c>speech-postprocess</c> row exists,
    /// so a choice already made there is never overwritten; run again it changes nothing). Down moves it back the same way (names frozen
    /// here, so a later library rename cannot change this history), so the former code finds the choice under its old key. No schema change.
    /// </summary>
    public partial class SpeechPostProcessTask : Migration
    {
        private const string Table = "llm_task_model";
        private const string SpeechCorrectionKey = "speech-correction";
        private const string SpeechPostProcessKey = "speech-postprocess";
        private const string ToSpeechPostProcessSql =
            "UPDATE " + Table + " SET task_key = '" + SpeechPostProcessKey + "' "
            + "WHERE task_key = '" + SpeechCorrectionKey + "' "
            + "AND NOT EXISTS (SELECT 1 FROM " + Table + " WHERE task_key = '" + SpeechPostProcessKey + "')";
        private const string BackToSpeechCorrectionSql =
            "UPDATE " + Table + " SET task_key = '" + SpeechCorrectionKey + "' "
            + "WHERE task_key = '" + SpeechPostProcessKey + "' "
            + "AND NOT EXISTS (SELECT 1 FROM " + Table + " WHERE task_key = '" + SpeechCorrectionKey + "')";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(ToSpeechPostProcessSql);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(BackToSpeechCorrectionSql);
        }
    }
}
