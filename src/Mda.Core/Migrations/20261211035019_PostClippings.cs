using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mda.Core.Migrations
{
    /// <inheritdoc />
    public partial class PostClippings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PostClippings",
                columns: table => new
                {
                    PostSlug = table.Column<string>(type: "character varying(32)", nullable: false),
                    Slug = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Text = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false),
                    RevealedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PostClippings", x => x.PostSlug);
                    table.ForeignKey(
                        name: "FK_PostClippings_CharacterPosts_PostSlug",
                        column: x => x.PostSlug,
                        principalTable: "CharacterPosts",
                        principalColumn: "Slug",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PostClippings_Slug",
                table: "PostClippings",
                column: "Slug",
                unique: true);

            migrationBuilder.Sql("""
                INSERT INTO "PostClippings" ("PostSlug", "Slug", "Title", "Text", "RevealedAt")
                SELECT 'biblioteca', 'recorte-del-jueves', 'Recorte del jueves', "ClippingText", "RevealedAt"
                FROM "Stories"
                WHERE "Id" = 1 AND "ClippingText" IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "ClippingText",
                table: "Stories");

            migrationBuilder.DropColumn(
                name: "RevealedAt",
                table: "Stories");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ClippingText",
                table: "Stories",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RevealedAt",
                table: "Stories",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "Stories" AS story
                SET "ClippingText" = clipping."Text", "RevealedAt" = clipping."RevealedAt"
                FROM "PostClippings" AS clipping
                WHERE story."Id" = 1 AND clipping."PostSlug" = 'biblioteca';
                """);

            migrationBuilder.DropTable(
                name: "PostClippings");
        }
    }
}
