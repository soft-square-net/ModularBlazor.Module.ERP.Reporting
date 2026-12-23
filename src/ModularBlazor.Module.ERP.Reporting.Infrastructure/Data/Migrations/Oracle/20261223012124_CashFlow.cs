using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularBlazor.Module.ERP.Reporting.Infrastructure.Data.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class CashFlow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "erp_reporting_bank_accounts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    NameEn = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    LedgerAccount = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    IsActive = table.Column<bool>(type: "BOOLEAN", nullable: false),
                    SourceVersion = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_bank_accounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erp_reporting_journal_entries",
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
                    table.PrimaryKey("PK_erp_reporting_journal_entries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erp_reporting_ledger_balances",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Account = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    Debit = table.Column<decimal>(type: "DECIMAL(19,4)", precision: 19, scale: 4, nullable: false),
                    Credit = table.Column<decimal>(type: "DECIMAL(19,4)", precision: 19, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_ledger_balances", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erp_reporting_open_items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Side = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    Kind = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(60)", maxLength: 60, nullable: false),
                    PartyCode = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    PartyNameEn = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    PartyNameAr = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    DueDate = table.Column<string>(type: "NVARCHAR2(10)", nullable: false),
                    Gross = table.Column<decimal>(type: "DECIMAL(19,4)", precision: 19, scale: 4, nullable: false),
                    Currency = table.Column<string>(type: "NVARCHAR2(3)", maxLength: 3, nullable: false),
                    OriginalNumber = table.Column<string>(type: "NVARCHAR2(60)", maxLength: 60, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_open_items", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erp_reporting_payroll_runs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    DocumentId = table.Column<string>(type: "NVARCHAR2(60)", maxLength: 60, nullable: false),
                    Date = table.Column<string>(type: "NVARCHAR2(10)", nullable: false),
                    NetPay = table.Column<decimal>(type: "DECIMAL(19,4)", precision: 19, scale: 4, nullable: false),
                    Currency = table.Column<string>(type: "NVARCHAR2(3)", maxLength: 3, nullable: false),
                    Attempt = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_payroll_runs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erp_reporting_settlements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    TreasuryNumber = table.Column<string>(type: "NVARCHAR2(60)", maxLength: 60, nullable: false),
                    Side = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    DocumentNumber = table.Column<string>(type: "NVARCHAR2(60)", maxLength: 60, nullable: false),
                    Amount = table.Column<decimal>(type: "DECIMAL(19,4)", precision: 19, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_settlements", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_bank_accounts_TenantId",
                table: "erp_reporting_bank_accounts",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_bank_accounts_TenantId_CompanyCode_Code",
                table: "erp_reporting_bank_accounts",
                columns: new[] { "TenantId", "CompanyCode", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_journal_entries_TenantId",
                table: "erp_reporting_journal_entries",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_journal_entries_TenantId_CompanyCode_Number",
                table: "erp_reporting_journal_entries",
                columns: new[] { "TenantId", "CompanyCode", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_ledger_balances_TenantId",
                table: "erp_reporting_ledger_balances",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_ledger_balances_TenantId_CompanyCode_Account",
                table: "erp_reporting_ledger_balances",
                columns: new[] { "TenantId", "CompanyCode", "Account" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_open_items_TenantId",
                table: "erp_reporting_open_items",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_open_items_TenantId_CompanyCode_Kind_Number",
                table: "erp_reporting_open_items",
                columns: new[] { "TenantId", "CompanyCode", "Kind", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_payroll_runs_TenantId",
                table: "erp_reporting_payroll_runs",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_payroll_runs_TenantId_CompanyCode_DocumentId",
                table: "erp_reporting_payroll_runs",
                columns: new[] { "TenantId", "CompanyCode", "DocumentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_settlements_TenantId",
                table: "erp_reporting_settlements",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_settlements_TenantId_CompanyCode_Side_TreasuryNumber_DocumentNumber",
                table: "erp_reporting_settlements",
                columns: new[] { "TenantId", "CompanyCode", "Side", "TreasuryNumber", "DocumentNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "erp_reporting_bank_accounts");

            migrationBuilder.DropTable(
                name: "erp_reporting_journal_entries");

            migrationBuilder.DropTable(
                name: "erp_reporting_ledger_balances");

            migrationBuilder.DropTable(
                name: "erp_reporting_open_items");

            migrationBuilder.DropTable(
                name: "erp_reporting_payroll_runs");

            migrationBuilder.DropTable(
                name: "erp_reporting_settlements");
        }
    }
}
