using ModularBlazor.Module.ERP.Reporting.Admin.Pages;

namespace ModularBlazor.Module.ERP.Reporting.Admin.Tests;

/// <summary>Every text a page asks for is in the module's English and Arabic files, and the Arabic is a translation, not the English again.</summary>
public sealed class TextsTests
{
    [Theory]
    [InlineData("Dashboard.razor")]
    [InlineData("SalesReport.razor")]
    [InlineData("CashFlow.razor")]
    [InlineData("PayrollCost.razor")]
    [InlineData("ExportButton.razor")]
    public void EveryTextThePageAsksForHasAnArabicTranslation(string page)
    {
        var assembly = typeof(Dashboard).Assembly;
        var resource = assembly.GetManifestResourceNames().Where(n => n.EndsWith("ar.json", StringComparison.Ordinal)).ShouldHaveSingleItem();
        var ar = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(assembly.GetManifestResourceStream(resource)!)!;
        var en = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(assembly.GetManifestResourceStream(resource.Replace("ar.json", "en.json"))!)!;
        var razor = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, page));

        // L["text"] and L["text {0}", argument]: the key is the first string.
        var keys = System.Text.RegularExpressions.Regex.Matches(razor, "L\\[\"((?:[^\"\\\\]|\\\\.)*)\"").Select(m => m.Groups[1].Value).Distinct().ToList();

        keys.ShouldNotBeEmpty();
        foreach (var key in keys)
        {
            ar.ShouldContainKey(key);
            en.ShouldContainKey(key);
            ar[key].ShouldNotBe(key);
        }
    }

    [Fact]
    public void BothFilesHaveTheSameKeys()
    {
        var assembly = typeof(Dashboard).Assembly;
        var resource = assembly.GetManifestResourceNames().Where(n => n.EndsWith("ar.json", StringComparison.Ordinal)).ShouldHaveSingleItem();
        var ar = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(assembly.GetManifestResourceStream(resource)!)!;
        var en = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(assembly.GetManifestResourceStream(resource.Replace("ar.json", "en.json"))!)!;

        ar.Keys.Order().ShouldBe(en.Keys.Order());
    }
}
