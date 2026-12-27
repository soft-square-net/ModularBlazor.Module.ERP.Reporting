using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularBlazor.Module.ERP.Reporting.Infrastructure.Data.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class TaxReturnRows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "erp_reporting_tax_return_rows",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Year = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Period = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Frequency = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Start = table.Column<string>(type: "NVARCHAR2(10)", nullable: false),
                    End = table.Column<string>(type: "NVARCHAR2(10)", nullable: false),
                    Revision = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Output = table.Column<decimal>(type: "DECIMAL(18,2)", precision: 18, scale: 2, nullable: false),
                    Input = table.Column<decimal>(type: "DECIMAL(18,2)", precision: 18, scale: 2, nullable: false),
                    Payable = table.Column<decimal>(type: "DECIMAL(18,2)", precision: 18, scale: 2, nullable: false),
                    CarriedOut = table.Column<decimal>(type: "DECIMAL(18,2)", precision: 18, scale: 2, nullable: false),
                    SourceVersion = table.Column<long>(type: "NUMBER(19)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_tax_return_rows", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_tax_return_rows_TenantId",
                table: "erp_reporting_tax_return_rows",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_tax_return_rows_TenantId_CompanyCode_Year_Period",
                table: "erp_reporting_tax_return_rows",
                columns: new[] { "TenantId", "CompanyCode", "Year", "Period" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "erp_reporting_tax_return_rows");
        }
    }
}
