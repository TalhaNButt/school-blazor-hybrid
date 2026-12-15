using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyHybridApp2.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCommentAuthorSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "AuthorAvatar",
                table: "post_comments",
                type: "bytea",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AuthorAvatarContentType",
                table: "post_comments",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AuthorAvatar",
                table: "post_comments");

            migrationBuilder.DropColumn(
                name: "AuthorAvatarContentType",
                table: "post_comments");
        }
    }
}
