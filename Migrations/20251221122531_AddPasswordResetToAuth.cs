using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BBB.Migrations
{
    /// <inheritdoc />
    public partial class AddPasswordResetToAuth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ResetToken",
                table: "Auths",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ResetTokenExpiry",
                table: "Auths",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ResetToken",
                table: "Auths");

            migrationBuilder.DropColumn(
                name: "ResetTokenExpiry",
                table: "Auths");
        }
    }
}
