namespace DFS.Domain.Entities.System;

/// <summary>
/// JSON veritabanı şema versiyonu ve uygulanan migration kaydı.
/// </summary>
public class SchemaVersion
{
    public int Version { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime AppliedAtUtc { get; set; } = DateTime.UtcNow;
}
