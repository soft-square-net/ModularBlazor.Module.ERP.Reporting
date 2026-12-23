using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ModularBlazor.Module.ERP.Reporting.Infrastructure.Data.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class DepreciationRows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "depreciation_rows",
                schema: "erp_reporting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Month = table.Column<int>(type: "integer", nullable: false),
                    ClassCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Assets = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false),
                    EntryNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceVersion = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_depreciation_rows", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_depreciation_rows_TenantId",
                schema: "erp_reporting",
                table: "depreciation_rows",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_depreciation_rows_TenantId_CompanyCode_Year_Month_ClassCode",
                schema: "erp_reporting",
                table: "depreciation_rows",
                columns: new[] { "TenantId", "CompanyCode", "Year", "Month", "ClassCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "depreciation_rows",
                schema: "erp_reporting");
        }
    }
}
