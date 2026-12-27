using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularBlazor.Module.ERP.Reporting.Infrastructure.Data.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class GroupRunRows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "erp_reporting_group_run_rows",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    GroupCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Year = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Month = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Currency = table.Column<string>(type: "NVARCHAR2(3)", maxLength: 3, nullable: false),
                    Revenue = table.Column<decimal>(type: "DECIMAL(18,2)", precision: 18, scale: 2, nullable: false),
                    Expenses = table.Column<decimal>(type: "DECIMAL(18,2)", precision: 18, scale: 2, nullable: false),
                    Profit = table.Column<decimal>(type: "DECIMAL(18,2)", precision: 18, scale: 2, nullable: false),
                    SourceVersion = table.Column<long>(type: "NUMBER(19)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_group_run_rows", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_group_run_rows_TenantId",
                table: "erp_reporting_group_run_rows",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_group_run_rows_TenantId_CompanyCode_GroupCode_Year_Month",
                table: "erp_reporting_group_run_rows",
                columns: new[] { "TenantId", "CompanyCode", "GroupCode", "Year", "Month" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "erp_reporting_group_run_rows");
        }
    }
}
