using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Mda.Core.Migrations
{
    /// <inheritdoc />
    public partial class EditorialCharacters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Characters",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Biography = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Characters", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CharacterPosts",
                columns: table => new
                {
                    Slug = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CharacterId = table.Column<string>(type: "character varying(32)", nullable: false),
                    Text = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    NarrativeAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CharacterPosts", x => x.Slug);
                    table.ForeignKey(
                        name: "FK_CharacterPosts_Characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "Characters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Characters",
                columns: new[] { "Id", "Biography", "Name" },
                values: new object[,]
                {
                    { "charlotte", "", "Charlotte Collins" },
                    { "thomas", "", "Thomas Thompson" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_CharacterPosts_CharacterId",
                table: "CharacterPosts",
                column: "CharacterId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CharacterPosts");

            migrationBuilder.DropTable(
                name: "Characters");
        }
    }
}
