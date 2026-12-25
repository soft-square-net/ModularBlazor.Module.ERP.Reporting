using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularBlazor.Module.ERP.Reporting.Infrastructure.Data.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class BudgetTile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "erp_reporting_account_types",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    Type = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Removed = table.Column<bool>(type: "BOOLEAN", nullable: false),
                    SourceVersion = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_account_types", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erp_reporting_actual_entry_marks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_actual_entry_marks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erp_reporting_actual_months",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Account = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    Year = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Month = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Debit = table.Column<decimal>(type: "DECIMAL(19,4)", precision: 19, scale: 4, nullable: false),
                    Credit = table.Column<decimal>(type: "DECIMAL(19,4)", precision: 19, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_actual_months", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erp_reporting_budget_plan_rows",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    BudgetId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Year = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Month = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Currency = table.Column<string>(type: "NVARCHAR2(3)", maxLength: 3, nullable: false),
                    Revenue = table.Column<decimal>(type: "DECIMAL(19,4)", precision: 19, scale: 4, nullable: false),
                    Expense = table.Column<decimal>(type: "DECIMAL(19,4)", precision: 19, scale: 4, nullable: false),
                    SourceVersion = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_budget_plan_rows", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_account_types_TenantId",
                table: "erp_reporting_account_types",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_account_types_TenantId_CompanyCode_Code",
                table: "erp_reporting_account_types",
                columns: new[] { "TenantId", "CompanyCode", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_actual_entry_marks_TenantId",
                table: "erp_reporting_actual_entry_marks",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_actual_entry_marks_TenantId_CompanyCode_Number",
                table: "erp_reporting_actual_entry_marks",
                columns: new[] { "TenantId", "CompanyCode", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_actual_months_TenantId",
                table: "erp_reporting_actual_months",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_actual_months_TenantId_CompanyCode_Year_Month_Account",
                table: "erp_reporting_actual_months",
                columns: new[] { "TenantId", "CompanyCode", "Year", "Month", "Account" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_budget_plan_rows_TenantId",
                table: "erp_reporting_budget_plan_rows",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_budget_plan_rows_TenantId_CompanyCode_BudgetId_Month",
                table: "erp_reporting_budget_plan_rows",
                columns: new[] { "TenantId", "CompanyCode", "BudgetId", "Month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_budget_plan_rows_TenantId_CompanyCode_Year",
                table: "erp_reporting_budget_plan_rows",
                columns: new[] { "TenantId", "CompanyCode", "Year" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "erp_reporting_account_types");

            migrationBuilder.DropTable(
                name: "erp_reporting_actual_entry_marks");

            migrationBuilder.DropTable(
                name: "erp_reporting_actual_months");

            migrationBuilder.DropTable(
                name: "erp_reporting_budget_plan_rows");
        }
    }
}
