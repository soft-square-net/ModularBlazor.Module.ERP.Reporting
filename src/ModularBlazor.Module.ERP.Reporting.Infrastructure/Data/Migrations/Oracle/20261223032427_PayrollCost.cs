using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularBlazor.Module.ERP.Reporting.Infrastructure.Data.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class PayrollCost : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "erp_reporting_payroll_cost_rows",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Year = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Month = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    DepartmentKey = table.Column<string>(type: "NVARCHAR2(36)", maxLength: 36, nullable: false),
                    DepartmentPath = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Currency = table.Column<string>(type: "NVARCHAR2(3)", maxLength: 3, nullable: false),
                    Headcount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Gross = table.Column<decimal>(type: "DECIMAL(19,4)", precision: 19, scale: 4, nullable: false),
                    EmployerInsurance = table.Column<decimal>(type: "DECIMAL(19,4)", precision: 19, scale: 4, nullable: false),
                    EmployeeInsurance = table.Column<decimal>(type: "DECIMAL(19,4)", precision: 19, scale: 4, nullable: false),
                    IncomeTax = table.Column<decimal>(type: "DECIMAL(19,4)", precision: 19, scale: 4, nullable: false),
                    Deductions = table.Column<decimal>(type: "DECIMAL(19,4)", precision: 19, scale: 4, nullable: false),
                    NetPay = table.Column<decimal>(type: "DECIMAL(19,4)", precision: 19, scale: 4, nullable: false),
                    SourceVersion = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_payroll_cost_rows", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_payroll_cost_rows_TenantId",
                table: "erp_reporting_payroll_cost_rows",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_payroll_cost_rows_TenantId_CompanyCode_Year_Month_DepartmentKey",
                table: "erp_reporting_payroll_cost_rows",
                columns: new[] { "TenantId", "CompanyCode", "Year", "Month", "DepartmentKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "erp_reporting_payroll_cost_rows");
        }
    }
}
