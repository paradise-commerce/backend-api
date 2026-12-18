namespace Api.Shared.Domain;

/// <summary>
/// Bilingual text value stored as JSONB for Ukrainian and English localization.
/// </summary>
public sealed class LocalizedText
{
    public string En { get; set; } = string.Empty;

    public string Uk { get; set; } = string.Empty;
}
