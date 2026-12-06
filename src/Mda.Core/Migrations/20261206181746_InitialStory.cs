using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mda.Core.Migrations
{
    /// <inheritdoc />
    public partial class InitialStory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Stories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    ThreadText = table.Column<string>(type: "text", nullable: false),
                    NarrativeAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ReplyText = table.Column<string>(type: "text", nullable: true),
                    ReplyNarrativeAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ReplyPublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LikedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ClippingText = table.Column<string>(type: "text", nullable: true),
                    RevealedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Stories", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Stories");
        }
    }
}
