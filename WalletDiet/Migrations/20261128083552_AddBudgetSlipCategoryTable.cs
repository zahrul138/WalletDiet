using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WalletDiet.Migrations
{
    /// <inheritdoc />
    public partial class AddBudgetSlipCategoryTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BudgetSlipCategories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BudgetSlipId = table.Column<int>(type: "int", nullable: false),
                    Category = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BudgetSlipCategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BudgetSlipCategories_BudgetSlips_BudgetSlipId",
                        column: x => x.BudgetSlipId,
                        principalTable: "BudgetSlips",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BudgetSlipCategories_BudgetSlipId",
                table: "BudgetSlipCategories",
                column: "BudgetSlipId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BudgetSlipCategories");
        }
    }
}
