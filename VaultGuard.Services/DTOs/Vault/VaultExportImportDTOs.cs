namespace VaultGuard.Services.DTOs.Vault;

/// <summary>
/// Response containing encrypted vault export data.
/// </summary>
public record VaultExportResponse
{
    public required string ExportVersion { get; init; } = "1.0";
    public required DateTime ExportedAt { get; init; }
    public required int ItemCount { get; init; }
    public required int FolderCount { get; init; }
    public required IReadOnlyList<VaultItemDto> Items { get; init; }
    public required IReadOnlyList<VaultFolderDto> Folders { get; init; }
}

/// <summary>
/// Request to import vault data from encrypted export.
/// </summary>
public record VaultImportRequest
{
    public required string ExportVersion { get; init; }
    public required IReadOnlyList<VaultItemDto> Items { get; init; }
    public required IReadOnlyList<VaultFolderDto> Folders { get; init; }
    
    /// <summary>
    /// Whether to merge with existing items or replace all.
    /// </summary>
    public bool MergeWithExisting { get; init; } = true;
}

/// <summary>
/// Response after importing vault data.
/// </summary>
public record VaultImportResponse
{
    public required int ItemsImported { get; init; }
    public required int FoldersImported { get; init; }
    public required int ItemsSkipped { get; init; }
    public required int FoldersSkipped { get; init; }
    public required IReadOnlyList<string> Errors { get; init; }
}
