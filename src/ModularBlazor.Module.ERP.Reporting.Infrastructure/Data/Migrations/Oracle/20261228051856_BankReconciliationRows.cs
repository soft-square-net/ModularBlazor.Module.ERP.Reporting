using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularBlazor.Module.ERP.Reporting.Infrastructure.Data.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class BankReconciliationRows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "erp_reporting_bank_reconciliation_rows",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    StatementId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    BankAccountCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    FromDate = table.Column<string>(type: "NVARCHAR2(10)", nullable: false),
                    ToDate = table.Column<string>(type: "NVARCHAR2(10)", nullable: false),
                    ClosingBalance = table.Column<decimal>(type: "DECIMAL(18,2)", precision: 18, scale: 2, nullable: false),
                    Difference = table.Column<decimal>(type: "DECIMAL(18,2)", precision: 18, scale: 2, nullable: false),
                    Signed = table.Column<bool>(type: "BOOLEAN", nullable: false),
                    SourceVersion = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_bank_reconciliation_rows", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_bank_reconciliation_rows_TenantId",
                table: "erp_reporting_bank_reconciliation_rows",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_bank_reconciliation_rows_TenantId_CompanyCode_StatementId",
                table: "erp_reporting_bank_reconciliation_rows",
                columns: new[] { "TenantId", "CompanyCode", "StatementId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "erp_reporting_bank_reconciliation_rows");
        }
    }
}
