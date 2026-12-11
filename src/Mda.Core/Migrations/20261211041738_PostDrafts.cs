using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mda.Core.Migrations
{
    /// <inheritdoc />
    public partial class PostDrafts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "PublishedAt",
                table: "CharacterPosts",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone");

            // PostgreSQL already provides xmin on every row.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Reject rollback while drafts exist so they cannot become public.
            migrationBuilder.Sql("""
                ALTER TABLE "CharacterPosts" ALTER COLUMN "PublishedAt" SET NOT NULL;
                """);
        }
    }
}
