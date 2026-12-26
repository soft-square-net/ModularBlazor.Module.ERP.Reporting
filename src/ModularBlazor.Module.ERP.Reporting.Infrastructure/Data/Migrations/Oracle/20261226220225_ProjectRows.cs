using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularBlazor.Module.ERP.Reporting.Infrastructure.Data.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class ProjectRows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "erp_reporting_project_rows",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    ProjectCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    BillingType = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Currency = table.Column<string>(type: "NVARCHAR2(3)", maxLength: 3, nullable: false),
                    MonthsJson = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    SourceVersion = table.Column<long>(type: "NUMBER(19)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_project_rows", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_project_rows_TenantId",
                table: "erp_reporting_project_rows",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_project_rows_TenantId_CompanyCode_ProjectCode",
                table: "erp_reporting_project_rows",
                columns: new[] { "TenantId", "CompanyCode", "ProjectCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "erp_reporting_project_rows");
        }
    }
}
