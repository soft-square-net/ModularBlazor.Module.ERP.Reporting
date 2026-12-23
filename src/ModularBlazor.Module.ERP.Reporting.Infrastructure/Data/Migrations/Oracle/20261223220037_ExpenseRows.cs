using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularBlazor.Module.ERP.Reporting.Infrastructure.Data.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class ExpenseRows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "erp_reporting_expense_rows",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    ClaimId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    CategoryCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Date = table.Column<string>(type: "NVARCHAR2(10)", nullable: false),
                    Currency = table.Column<string>(type: "NVARCHAR2(3)", maxLength: 3, nullable: false),
                    Amount = table.Column<decimal>(type: "DECIMAL(19,4)", precision: 19, scale: 4, nullable: false),
                    EntryNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    SourceVersion = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_expense_rows", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_expense_rows_TenantId",
                table: "erp_reporting_expense_rows",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_expense_rows_TenantId_CompanyCode_ClaimId_CategoryCode",
                table: "erp_reporting_expense_rows",
                columns: new[] { "TenantId", "CompanyCode", "ClaimId", "CategoryCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_expense_rows_TenantId_CompanyCode_Date",
                table: "erp_reporting_expense_rows",
                columns: new[] { "TenantId", "CompanyCode", "Date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "erp_reporting_expense_rows");
        }
    }
}
