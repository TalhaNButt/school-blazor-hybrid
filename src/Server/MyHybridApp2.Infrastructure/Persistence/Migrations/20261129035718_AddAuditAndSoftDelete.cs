using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyHybridApp2.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditAndSoftDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_student_diary_entries_SchoolId_SectionId_StudentId_RecordDa~",
                table: "student_diary_entries");

            migrationBuilder.DropIndex(
                name: "IX_student_attendance_SchoolId_SectionId_StudentId_RecordDate",
                table: "student_attendance");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreatedAt",
                table: "student_diary_entries",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                table: "student_diary_entries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeletedAt",
                table: "student_diary_entries",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DeletedByUserId",
                table: "student_diary_entries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "UpdatedByUserId",
                table: "student_diary_entries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreatedAt",
                table: "student_attendance",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                table: "student_attendance",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeletedAt",
                table: "student_attendance",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DeletedByUserId",
                table: "student_attendance",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "UpdatedByUserId",
                table: "student_attendance",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                table: "posts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeletedAt",
                table: "posts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DeletedByUserId",
                table: "posts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "UpdatedAt",
                table: "posts",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<Guid>(
                name: "UpdatedByUserId",
                table: "posts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                table: "post_comments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeletedAt",
                table: "post_comments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DeletedByUserId",
                table: "post_comments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "UpdatedAt",
                table: "post_comments",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<Guid>(
                name: "UpdatedByUserId",
                table: "post_comments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreatedAt",
                table: "calendar_events",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                table: "calendar_events",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeletedAt",
                table: "calendar_events",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DeletedByUserId",
                table: "calendar_events",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "UpdatedAt",
                table: "calendar_events",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<Guid>(
                name: "UpdatedByUserId",
                table: "calendar_events",
                type: "uuid",
                nullable: true);

            // Backfill new timestamps from the closest existing value; rows with no history get the migration time.
            // The temporary now() defaults are then dropped so the interceptor is the only writer.
            migrationBuilder.Sql("""
                UPDATE student_diary_entries SET "CreatedAt" = "UpdatedAt";
                UPDATE student_attendance SET "CreatedAt" = "UpdatedAt";
                UPDATE posts SET "UpdatedAt" = "CreatedAt";
                UPDATE post_comments SET "UpdatedAt" = "CreatedAt";
                ALTER TABLE student_diary_entries ALTER COLUMN "CreatedAt" DROP DEFAULT;
                ALTER TABLE student_attendance ALTER COLUMN "CreatedAt" DROP DEFAULT;
                ALTER TABLE posts ALTER COLUMN "UpdatedAt" DROP DEFAULT;
                ALTER TABLE post_comments ALTER COLUMN "UpdatedAt" DROP DEFAULT;
                ALTER TABLE calendar_events ALTER COLUMN "CreatedAt" DROP DEFAULT;
                ALTER TABLE calendar_events ALTER COLUMN "UpdatedAt" DROP DEFAULT;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_student_diary_entries_SchoolId_SectionId_StudentId_RecordDa~",
                table: "student_diary_entries",
                columns: new[] { "SchoolId", "SectionId", "StudentId", "RecordDate" },
                unique: true,
                filter: "\"DeletedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_student_attendance_SchoolId_SectionId_StudentId_RecordDate",
                table: "student_attendance",
                columns: new[] { "SchoolId", "SectionId", "StudentId", "RecordDate" },
                unique: true,
                filter: "\"DeletedAt\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_student_diary_entries_SchoolId_SectionId_StudentId_RecordDa~",
                table: "student_diary_entries");

            migrationBuilder.DropIndex(
                name: "IX_student_attendance_SchoolId_SectionId_StudentId_RecordDate",
                table: "student_attendance");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "student_diary_entries");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "student_diary_entries");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "student_diary_entries");

            migrationBuilder.DropColumn(
                name: "DeletedByUserId",
                table: "student_diary_entries");

            migrationBuilder.DropColumn(
                name: "UpdatedByUserId",
                table: "student_diary_entries");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "student_attendance");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "student_attendance");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "student_attendance");

            migrationBuilder.DropColumn(
                name: "DeletedByUserId",
                table: "student_attendance");

            migrationBuilder.DropColumn(
                name: "UpdatedByUserId",
                table: "student_attendance");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "posts");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "posts");

            migrationBuilder.DropColumn(
                name: "DeletedByUserId",
                table: "posts");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "posts");

            migrationBuilder.DropColumn(
                name: "UpdatedByUserId",
                table: "posts");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "post_comments");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "post_comments");

            migrationBuilder.DropColumn(
                name: "DeletedByUserId",
                table: "post_comments");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "post_comments");

            migrationBuilder.DropColumn(
                name: "UpdatedByUserId",
                table: "post_comments");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "calendar_events");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "calendar_events");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "calendar_events");

            migrationBuilder.DropColumn(
                name: "DeletedByUserId",
                table: "calendar_events");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "calendar_events");

            migrationBuilder.DropColumn(
                name: "UpdatedByUserId",
                table: "calendar_events");

            migrationBuilder.CreateIndex(
                name: "IX_student_diary_entries_SchoolId_SectionId_StudentId_RecordDa~",
                table: "student_diary_entries",
                columns: new[] { "SchoolId", "SectionId", "StudentId", "RecordDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_student_attendance_SchoolId_SectionId_StudentId_RecordDate",
                table: "student_attendance",
                columns: new[] { "SchoolId", "SectionId", "StudentId", "RecordDate" },
                unique: true);
        }
    }
}
