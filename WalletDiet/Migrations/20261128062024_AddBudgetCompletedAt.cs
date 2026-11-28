using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WalletDiet.Migrations
{
    /// <inheritdoc />
    public partial class AddBudgetCompletedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CompletedAt",
                table: "Budgets",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CompletedAt",
                table: "Budgets");
        }
    }
}
