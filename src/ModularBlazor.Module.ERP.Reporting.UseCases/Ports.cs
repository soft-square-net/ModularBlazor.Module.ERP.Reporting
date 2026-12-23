namespace ModularBlazor.Module.ERP.Reporting.UseCases;

public sealed record CompanyInfo(string Code, string NameEn, string NameAr, string BaseCurrency, bool IsActive, int Version);

public interface ICompanyLookup
{
    /// <summary>Null: MasterData has no such company, or the caller may not see it.</summary>
    /// <exception cref="MasterDataUnavailableException">MasterData could not be asked.</exception>
    Task<CompanyInfo?> FindAsync(string code, CancellationToken ct);
}

public sealed class MasterDataUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>A department's names as Organization holds them.</summary>
public sealed record UnitName(string NameEn, string NameAr);

public interface IUnitNames
{
    /// <summary>
    /// The names of the units the caller may see, by unit id ("D" format), asked of Organization as the caller. Empty when Organization is not there,
    /// cannot be reached or the caller sees none: a report then shows the unit's path, as it did before.
    /// </summary>
    Task<IReadOnlyDictionary<string, UnitName>> NamesAsync(CancellationToken ct);
}

