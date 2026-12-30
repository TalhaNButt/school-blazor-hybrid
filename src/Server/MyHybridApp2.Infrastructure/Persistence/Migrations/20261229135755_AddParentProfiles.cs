using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyHybridApp2.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddParentProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_parent_student_assignments_StudentId",
                table: "parent_student_assignments");

            migrationBuilder.CreateTable(
                name: "parent_profiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    IdentitySubject = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PhoneNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parent_profiles", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_parent_student_assignments_StudentId_IdentitySubject",
                table: "parent_student_assignments",
                columns: new[] { "StudentId", "IdentitySubject" });

            migrationBuilder.CreateIndex(
                name: "IX_parent_profiles_IdentitySubject",
                table: "parent_profiles",
                column: "IdentitySubject",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "parent_profiles");

            migrationBuilder.DropIndex(
                name: "IX_parent_student_assignments_StudentId_IdentitySubject",
                table: "parent_student_assignments");

            migrationBuilder.CreateIndex(
                name: "IX_parent_student_assignments_StudentId",
                table: "parent_student_assignments",
                column: "StudentId");
        }
    }
}
