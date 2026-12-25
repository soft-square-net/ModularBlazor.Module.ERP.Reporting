using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularBlazor.Module.ERP.Reporting.Infrastructure.Data.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class BudgetTile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "account_types",
                schema: "erp_reporting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Removed = table.Column<bool>(type: "bit", nullable: false),
                    SourceVersion = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_account_types", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "actual_entry_marks",
                schema: "erp_reporting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Number = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_actual_entry_marks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "actual_months",
                schema: "erp_reporting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Account = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    Debit = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    Credit = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_actual_months", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "budget_plan_rows",
                schema: "erp_reporting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    BudgetId = table.Column<int>(type: "int", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Revenue = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    Expense = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    SourceVersion = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_budget_plan_rows", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_account_types_TenantId",
                schema: "erp_reporting",
                table: "account_types",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_account_types_TenantId_CompanyCode_Code",
                schema: "erp_reporting",
                table: "account_types",
                columns: new[] { "TenantId", "CompanyCode", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_actual_entry_marks_TenantId",
                schema: "erp_reporting",
                table: "actual_entry_marks",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_actual_entry_marks_TenantId_CompanyCode_Number",
                schema: "erp_reporting",
                table: "actual_entry_marks",
                columns: new[] { "TenantId", "CompanyCode", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_actual_months_TenantId",
                schema: "erp_reporting",
                table: "actual_months",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_actual_months_TenantId_CompanyCode_Year_Month_Account",
                schema: "erp_reporting",
                table: "actual_months",
                columns: new[] { "TenantId", "CompanyCode", "Year", "Month", "Account" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_budget_plan_rows_TenantId",
                schema: "erp_reporting",
                table: "budget_plan_rows",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_budget_plan_rows_TenantId_CompanyCode_BudgetId_Month",
                schema: "erp_reporting",
                table: "budget_plan_rows",
                columns: new[] { "TenantId", "CompanyCode", "BudgetId", "Month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_budget_plan_rows_TenantId_CompanyCode_Year",
                schema: "erp_reporting",
                table: "budget_plan_rows",
                columns: new[] { "TenantId", "CompanyCode", "Year" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "account_types",
                schema: "erp_reporting");

            migrationBuilder.DropTable(
                name: "actual_entry_marks",
                schema: "erp_reporting");

            migrationBuilder.DropTable(
                name: "actual_months",
                schema: "erp_reporting");

            migrationBuilder.DropTable(
                name: "budget_plan_rows",
                schema: "erp_reporting");
        }
    }
}
