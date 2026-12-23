using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ModularBlazor.Module.ERP.Reporting.Core;
using ModularBlazor.Module.ERP.Reporting.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.SalesAggregate;

namespace ModularBlazor.Module.ERP.Reporting.Infrastructure.Data.Config;

public sealed class CompanyCopyConfiguration : IEntityTypeConfiguration<CompanyCopy>
{
    public void Configure(EntityTypeBuilder<CompanyCopy> company)
    {
        company.ToTable("companies");
        company.Property(c => c.Code).HasMaxLength(Rules.CompanyCodeMaxLength);
        company.Property(c => c.NameEn).HasMaxLength(Rules.NameMaxLength);
        company.Property(c => c.NameAr).HasMaxLength(Rules.NameMaxLength);
        company.Property(c => c.BaseCurrency).HasMaxLength(3);
        company.HasIndex(c => new { c.TenantId, c.Code }).IsUnique();
    }
}

public sealed class SaleRowConfiguration : IEntityTypeConfiguration<SaleRow>
{
    public void Configure(EntityTypeBuilder<SaleRow> row)
    {
        row.ToTable("sale_rows");
        row.Property(r => r.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        row.Property(r => r.Kind).HasMaxLength(Rules.CodeMaxLength);
        row.Property(r => r.Number).HasMaxLength(Rules.NumberMaxLength);
        row.Property(r => r.PartyCode).HasMaxLength(Rules.CodeMaxLength);
        row.Property(r => r.PartyNameEn).HasMaxLength(Rules.NameMaxLength);
        row.Property(r => r.PartyNameAr).HasMaxLength(Rules.NameMaxLength);
        row.Property(r => r.Currency).HasMaxLength(3);
        row.Property(r => r.ItemCode).HasMaxLength(Rules.CodeMaxLength);
        row.Property(r => r.Quantity).HasPrecision(19, 4);
        row.Property(r => r.Net).HasPrecision(19, 4);
        // The same document twice is one set of rows.
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.Kind, r.Number, r.Line }).IsUnique();
        // What the report reads: a company's rows in a period.
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.Date });
    }
}

public sealed class DeliveryCostRowConfiguration : IEntityTypeConfiguration<DeliveryCostRow>
{
    public void Configure(EntityTypeBuilder<DeliveryCostRow> row)
    {
        row.ToTable("delivery_cost_rows");
        row.Property(r => r.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        row.Property(r => r.DocumentNumber).HasMaxLength(Rules.NumberMaxLength);
        row.Property(r => r.OrderNumber).HasMaxLength(Rules.NumberMaxLength);
        row.Property(r => r.ItemCode).HasMaxLength(Rules.CodeMaxLength);
        row.Property(r => r.Reverses).HasMaxLength(Rules.NumberMaxLength);
        row.Property(r => r.Quantity).HasPrecision(19, 4);
        row.Property(r => r.UnitCost).HasPrecision(19, 6);
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.DocumentNumber, r.Line }).IsUnique();
    }
}

public sealed class OrderCustomerCopyConfiguration : IEntityTypeConfiguration<OrderCustomerCopy>
{
    public void Configure(EntityTypeBuilder<OrderCustomerCopy> order)
    {
        order.ToTable("order_customers");
        order.Property(o => o.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        order.Property(o => o.OrderNumber).HasMaxLength(Rules.NumberMaxLength);
        order.Property(o => o.CustomerCode).HasMaxLength(Rules.CodeMaxLength);
        order.HasIndex(o => new { o.TenantId, o.CompanyCode, o.OrderNumber }).IsUnique();
    }
}

public sealed class StockDocumentCopyConfiguration : IEntityTypeConfiguration<StockDocumentCopy>
{
    public void Configure(EntityTypeBuilder<StockDocumentCopy> document)
    {
        document.ToTable("stock_documents");
        document.Property(d => d.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        document.Property(d => d.Number).HasMaxLength(Rules.NumberMaxLength);
        document.Property(d => d.Kind).HasMaxLength(Rules.CodeMaxLength);
        document.HasIndex(d => new { d.TenantId, d.CompanyCode, d.Number }).IsUnique();
    }
}

public sealed class ItemCopyConfiguration : IEntityTypeConfiguration<ItemCopy>
{
    public void Configure(EntityTypeBuilder<ItemCopy> item)
    {
        item.ToTable("items");
        item.Property(i => i.Code).HasMaxLength(Rules.CodeMaxLength);
        item.Property(i => i.NameEn).HasMaxLength(Rules.NameMaxLength);
        item.Property(i => i.NameAr).HasMaxLength(Rules.NameMaxLength);
        item.HasIndex(i => new { i.TenantId, i.Code }).IsUnique();
    }
}
