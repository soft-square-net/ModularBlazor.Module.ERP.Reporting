using soft.square.net.ModularBlazor.Abstractions;
using soft.square.net.ModularBlazor.Abstractions.Shell;

// Default settings of this client module: read by the WebApi's client-modules core module when the file is uploaded.
// Open to every signed-in user: what each one may do is decided by the API (erp-reporting.* permissions in the user's
// tenant), and the page shows its answer.
[assembly: ClientModule(Name = "Reporting", Layout = "default", RoutePrefixes = new[] { "erp-reporting" },
    Dependencies = new[] { "ModularBlazor.Module.ERP.Reporting.Client" }, Styles = new[] { "erp-reporting.css" })]

// Its group in the main menu. The title is English; i18n/ar.json translates it.
[assembly: MenuGroup("reporting", "Reporting", Icon = "chart-bar", Order = 60)]
[assembly: MenuLink("erp-reporting-dashboard", "Dashboard", "erp-reporting/dashboard", Parent = "reporting", Order = 0)]
[assembly: MenuLink("erp-reporting-sales", "Sales by customer and item", "erp-reporting/sales", Parent = "reporting", Order = 1)]
[assembly: MenuLink("erp-reporting-cash-flow", "Cash flow forecast", "erp-reporting/cash-flow", Parent = "reporting", Order = 2)]
[assembly: MenuLink("erp-reporting-payroll-cost", "Payroll cost", "erp-reporting/payroll-cost", Parent = "reporting", Order = 3)]
