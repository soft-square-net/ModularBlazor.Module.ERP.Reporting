namespace ModularBlazor.Module.ERP.Reporting.Core;

/// <summary>The checks the aggregates share.</summary>
public static class Rules
{
    public const int NameMaxLength = 200;
    public const int CompanyCodeMaxLength = 20;
    public const int CodeMaxLength = 40;
    public const int NumberMaxLength = 60;

    /// <summary>Codes are kept trimmed and in capitals, so the same code from two events is the same code.</summary>
    public static string Code(string? value) => (value ?? "").Trim().ToUpperInvariant();

    public static string? Text(string? value, int max)
    {
        var text = value?.Trim();
        return string.IsNullOrEmpty(text) ? null : text.Length > max ? text[..max] : text;
    }
}
