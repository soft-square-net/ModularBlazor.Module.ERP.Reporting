using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ModularBlazor.Module.ERP.Reporting.Infrastructure.Data.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class SalesReport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "delivery_cost_rows",
                schema: "erp_reporting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DocumentNumber = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Line = table.Column<int>(type: "integer", nullable: false),
                    OrderNumber = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    ItemCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false),
                    UnitCost = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: false),
                    Reverses = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_delivery_cost_rows", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "items",
                schema: "erp_reporting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    NameEn = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SourceVersion = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_items", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "order_customers",
                schema: "erp_reporting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    OrderNumber = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    CustomerCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    SourceVersion = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_customers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "sale_rows",
                schema: "erp_reporting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Kind = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Number = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Line = table.Column<int>(type: "integer", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    PartyCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    PartyNameEn = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    PartyNameAr = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    ItemCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Quantity = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false),
                    Net = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sale_rows", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "stock_documents",
                schema: "erp_reporting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Number = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Kind = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_documents", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_delivery_cost_rows_TenantId",
                schema: "erp_reporting",
                table: "delivery_cost_rows",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_delivery_cost_rows_TenantId_CompanyCode_DocumentNumber_Line",
                schema: "erp_reporting",
                table: "delivery_cost_rows",
                columns: new[] { "TenantId", "CompanyCode", "DocumentNumber", "Line" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_items_TenantId",
                schema: "erp_reporting",
                table: "items",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_items_TenantId_Code",
                schema: "erp_reporting",
                table: "items",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_order_customers_TenantId",
                schema: "erp_reporting",
                table: "order_customers",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_order_customers_TenantId_CompanyCode_OrderNumber",
                schema: "erp_reporting",
                table: "order_customers",
                columns: new[] { "TenantId", "CompanyCode", "OrderNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sale_rows_TenantId",
                schema: "erp_reporting",
                table: "sale_rows",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_sale_rows_TenantId_CompanyCode_Date",
                schema: "erp_reporting",
                table: "sale_rows",
                columns: new[] { "TenantId", "CompanyCode", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_sale_rows_TenantId_CompanyCode_Kind_Number_Line",
                schema: "erp_reporting",
                table: "sale_rows",
                columns: new[] { "TenantId", "CompanyCode", "Kind", "Number", "Line" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_stock_documents_TenantId",
                schema: "erp_reporting",
                table: "stock_documents",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_stock_documents_TenantId_CompanyCode_Number",
                schema: "erp_reporting",
                table: "stock_documents",
                columns: new[] { "TenantId", "CompanyCode", "Number" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "delivery_cost_rows",
                schema: "erp_reporting");

            migrationBuilder.DropTable(
                name: "items",
                schema: "erp_reporting");

            migrationBuilder.DropTable(
                name: "order_customers",
                schema: "erp_reporting");

            migrationBuilder.DropTable(
                name: "sale_rows",
                schema: "erp_reporting");

            migrationBuilder.DropTable(
                name: "stock_documents",
                schema: "erp_reporting");
        }
    }
}
