using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace ModularBlazor.Module.ERP.Reporting.Infrastructure.Data.Migrations.MySql
{
    /// <inheritdoc />
    public partial class SalesReport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "erp_reporting_delivery_cost_rows",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    TenantId = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    DocumentNumber = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false),
                    Line = table.Column<int>(type: "int", nullable: false),
                    OrderNumber = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false),
                    ItemCode = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(19,6)", precision: 19, scale: 6, nullable: false),
                    Reverses = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_delivery_cost_rows", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "erp_reporting_items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    TenantId = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    Code = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false),
                    NameEn = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    SourceVersion = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_items", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "erp_reporting_order_customers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    TenantId = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    OrderNumber = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false),
                    CustomerCode = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false),
                    SourceVersion = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_order_customers", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "erp_reporting_sale_rows",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    TenantId = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    Kind = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false),
                    Number = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false),
                    Line = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    PartyCode = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false),
                    PartyNameEn = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    PartyNameAr = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    Currency = table.Column<string>(type: "varchar(3)", maxLength: 3, nullable: false),
                    ItemCode = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    Net = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_sale_rows", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "erp_reporting_stock_documents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    TenantId = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    Number = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false),
                    Kind = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_reporting_stock_documents", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_delivery_cost_rows_TenantId",
                table: "erp_reporting_delivery_cost_rows",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_delivery_cost_rows_TenantId_CompanyCode_Docume~",
                table: "erp_reporting_delivery_cost_rows",
                columns: new[] { "TenantId", "CompanyCode", "DocumentNumber", "Line" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_items_TenantId",
                table: "erp_reporting_items",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_items_TenantId_Code",
                table: "erp_reporting_items",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_order_customers_TenantId",
                table: "erp_reporting_order_customers",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_order_customers_TenantId_CompanyCode_OrderNumb~",
                table: "erp_reporting_order_customers",
                columns: new[] { "TenantId", "CompanyCode", "OrderNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_sale_rows_TenantId",
                table: "erp_reporting_sale_rows",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_sale_rows_TenantId_CompanyCode_Date",
                table: "erp_reporting_sale_rows",
                columns: new[] { "TenantId", "CompanyCode", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_sale_rows_TenantId_CompanyCode_Kind_Number_Line",
                table: "erp_reporting_sale_rows",
                columns: new[] { "TenantId", "CompanyCode", "Kind", "Number", "Line" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_stock_documents_TenantId",
                table: "erp_reporting_stock_documents",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_reporting_stock_documents_TenantId_CompanyCode_Number",
                table: "erp_reporting_stock_documents",
                columns: new[] { "TenantId", "CompanyCode", "Number" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "erp_reporting_delivery_cost_rows");

            migrationBuilder.DropTable(
                name: "erp_reporting_items");

            migrationBuilder.DropTable(
                name: "erp_reporting_order_customers");

            migrationBuilder.DropTable(
                name: "erp_reporting_sale_rows");

            migrationBuilder.DropTable(
                name: "erp_reporting_stock_documents");
        }
    }
}
