using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyHybridApp2.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSchoolAndUserAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "schools",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    Code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ImageUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_schools", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "sections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    SchoolId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ImageUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sections_schools_SchoolId",
                        column: x => x.SchoolId,
                        principalTable: "schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_school_assignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    IdentitySubject = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SchoolId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_school_assignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_user_school_assignments_schools_SchoolId",
                        column: x => x.SchoolId,
                        principalTable: "schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_section_assignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    IdentitySubject = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SectionId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_section_assignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_user_section_assignments_sections_SectionId",
                        column: x => x.SectionId,
                        principalTable: "sections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_schools_Code",
                table: "schools",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sections_SchoolId_Code",
                table: "sections",
                columns: new[] { "SchoolId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_school_assignments_IdentitySubject_SchoolId",
                table: "user_school_assignments",
                columns: new[] { "IdentitySubject", "SchoolId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_school_assignments_SchoolId",
                table: "user_school_assignments",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_user_section_assignments_IdentitySubject_SectionId",
                table: "user_section_assignments",
                columns: new[] { "IdentitySubject", "SectionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_section_assignments_SectionId",
                table: "user_section_assignments",
                column: "SectionId");

            var greenwoodId = new Guid("10000000-0000-7000-8000-000000000001");
            var riversideId = new Guid("10000000-0000-7000-8000-000000000002");
            var oakridgeId = new Guid("10000000-0000-7000-8000-000000000003");

            migrationBuilder.InsertData(
                table: "schools",
                columns: new[] { "Id", "Code", "Name", "ImageUrl" },
                values: new object[,]
                {
                    { greenwoodId, "greenwood-high", "Greenwood High School", "https://images.unsplash.com/photo-1562774053-701939374585?auto=format&fit=crop&w=900&q=80" },
                    { riversideId, "riverside-academy", "Riverside Academy", "https://images.unsplash.com/photo-1580582932707-520aed937b7b?auto=format&fit=crop&w=900&q=80" },
                    { oakridgeId, "oakridge-school", "Oakridge Public School", "https://images.unsplash.com/photo-1509062522246-3755977927d7?auto=format&fit=crop&w=900&q=80" }
                });

            migrationBuilder.InsertData(
                table: "sections",
                columns: new[] { "Id", "SchoolId", "Code", "Name", "ImageUrl" },
                values: new object[,]
                {
                    { new Guid("20000000-0000-7000-8000-000000000001"), greenwoodId, "grade-9-a", "Grade 9 · Section A", "https://images.unsplash.com/photo-1580582932707-520aed937b7b?auto=format&fit=crop&w=900&q=80" },
                    { new Guid("20000000-0000-7000-8000-000000000002"), greenwoodId, "grade-9-b", "Grade 9 · Section B", "https://images.unsplash.com/photo-1509062522246-3755977927d7?auto=format&fit=crop&w=900&q=80" },
                    { new Guid("20000000-0000-7000-8000-000000000003"), greenwoodId, "grade-10-a", "Grade 10 · Section A", "https://images.unsplash.com/photo-1503676260728-1c00da094a0b?auto=format&fit=crop&w=900&q=80" },
                    { new Guid("20000000-0000-7000-8000-000000000004"), riversideId, "grade-7-a", "Grade 7 · Section A", "https://images.unsplash.com/photo-1580582932707-520aed937b7b?auto=format&fit=crop&w=900&q=80" },
                    { new Guid("20000000-0000-7000-8000-000000000005"), riversideId, "grade-7-b", "Grade 7 · Section B", "https://images.unsplash.com/photo-1509062522246-3755977927d7?auto=format&fit=crop&w=900&q=80" },
                    { new Guid("20000000-0000-7000-8000-000000000006"), riversideId, "grade-8-a", "Grade 8 · Section A", "https://images.unsplash.com/photo-1503676260728-1c00da094a0b?auto=format&fit=crop&w=900&q=80" },
                    { new Guid("20000000-0000-7000-8000-000000000007"), oakridgeId, "grade-10-a", "Grade 10 · Section A", "https://images.unsplash.com/photo-1580582932707-520aed937b7b?auto=format&fit=crop&w=900&q=80" },
                    { new Guid("20000000-0000-7000-8000-000000000008"), oakridgeId, "grade-10-b", "Grade 10 · Section B", "https://images.unsplash.com/photo-1509062522246-3755977927d7?auto=format&fit=crop&w=900&q=80" },
                    { new Guid("20000000-0000-7000-8000-000000000009"), oakridgeId, "grade-11-a", "Grade 11 · Section A", "https://images.unsplash.com/photo-1503676260728-1c00da094a0b?auto=format&fit=crop&w=900&q=80" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "user_school_assignments");

            migrationBuilder.DropTable(
                name: "user_section_assignments");

            migrationBuilder.DropTable(
                name: "sections");

            migrationBuilder.DropTable(
                name: "schools");
        }
    }
}
