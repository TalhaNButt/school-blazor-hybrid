using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyHybridApp2.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPostAuthorSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "AuthorAvatar",
                table: "posts",
                type: "bytea",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AuthorAvatarContentType",
                table: "posts",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AuthorAvatar",
                table: "posts");

            migrationBuilder.DropColumn(
                name: "AuthorAvatarContentType",
                table: "posts");
        }
    }
}
