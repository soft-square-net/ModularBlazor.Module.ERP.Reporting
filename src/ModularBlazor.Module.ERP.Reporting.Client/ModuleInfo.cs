using soft.square.net.ModularBlazor.Abstractions;

// The Reporting API client as a hidden client module (catalog id "ModularBlazor.Module.ERP.Reporting.Client"): no pages, no menu
// entry; it is loaded when a module that lists it in Dependencies is, and those modules resolve its types from it.
[assembly: ClientModule(Name = "Reporting API client", Hidden = true)]
