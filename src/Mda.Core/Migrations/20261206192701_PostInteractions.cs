using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mda.Core.Migrations
{
    /// <inheritdoc />
    public partial class PostInteractions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CharacterReplies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PostSlug = table.Column<string>(type: "character varying(32)", nullable: false),
                    CharacterId = table.Column<string>(type: "character varying(32)", nullable: false),
                    Text = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    NarrativeAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CharacterReplies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CharacterReplies_CharacterPosts_PostSlug",
                        column: x => x.PostSlug,
                        principalTable: "CharacterPosts",
                        principalColumn: "Slug",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CharacterReplies_Characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "Characters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PostLikes",
                columns: table => new
                {
                    PostSlug = table.Column<string>(type: "character varying(32)", nullable: false),
                    CharacterId = table.Column<string>(type: "character varying(32)", nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PostLikes", x => new { x.PostSlug, x.CharacterId });
                    table.ForeignKey(
                        name: "FK_PostLikes_CharacterPosts_PostSlug",
                        column: x => x.PostSlug,
                        principalTable: "CharacterPosts",
                        principalColumn: "Slug",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PostLikes_Characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "Characters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CharacterReplies_CharacterId",
                table: "CharacterReplies",
                column: "CharacterId");

            migrationBuilder.CreateIndex(
                name: "IX_CharacterReplies_PostSlug",
                table: "CharacterReplies",
                column: "PostSlug");

            migrationBuilder.CreateIndex(
                name: "IX_PostLikes_CharacterId",
                table: "PostLikes",
                column: "CharacterId");

            migrationBuilder.Sql("""
                INSERT INTO "CharacterPosts" ("Slug", "CharacterId", "Text", "NarrativeAt", "PublishedAt")
                SELECT 'biblioteca', 'thomas', "ThreadText", "NarrativeAt", "PublishedAt"
                FROM "Stories" WHERE "Id" = 1;

                INSERT INTO "CharacterReplies" ("Id", "PostSlug", "CharacterId", "Text", "NarrativeAt", "PublishedAt")
                SELECT gen_random_uuid(), 'biblioteca', 'charlotte', "ReplyText", "ReplyNarrativeAt", "ReplyPublishedAt"
                FROM "Stories" WHERE "Id" = 1 AND "ReplyPublishedAt" IS NOT NULL;

                INSERT INTO "PostLikes" ("PostSlug", "CharacterId", "PublishedAt")
                SELECT 'biblioteca', 'charlotte', "LikedAt"
                FROM "Stories" WHERE "Id" = 1 AND "LikedAt" IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CharacterReplies");

            migrationBuilder.DropTable(
                name: "PostLikes");

            migrationBuilder.DeleteData("CharacterPosts", "Slug", "biblioteca");
        }
    }
}
