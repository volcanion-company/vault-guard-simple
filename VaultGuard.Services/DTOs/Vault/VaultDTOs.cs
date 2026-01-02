using VaultGuard.Domain.Enums;

namespace VaultGuard.Services.DTOs.Vault;

/// <summary>
/// Response containing full vault data for sync.
/// </summary>
public record VaultSyncResponse
{
    public required Guid VaultId { get; init; }
    public required string Name { get; init; }
    public required long Version { get; init; }
    public required DateTime LastModified { get; init; }
    public required IReadOnlyList<VaultItemDto> Items { get; init; }
    public required IReadOnlyList<VaultFolderDto> Folders { get; init; }
}

/// <summary>
/// DTO for vault items.
/// </summary>
public record VaultItemDto
{
    public required Guid Id { get; init; }
    public Guid? FolderId { get; init; }
    public required VaultItemType ItemType { get; init; }
    public required string EncryptedName { get; init; }
    public required string NameNonce { get; init; }
    public required string EncryptedData { get; init; }
    public required string DataNonce { get; init; }
    public required string AuthTag { get; init; }
    public required bool IsFavorite { get; init; }
    public required int SortOrder { get; init; }
    public required long Version { get; init; }
    public string? EncryptedCustomFields { get; init; }
    public string? CustomFieldsNonce { get; init; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
}

/// <summary>
/// DTO for vault folders.
/// </summary>
public record VaultFolderDto
{
    public required Guid Id { get; init; }
    public Guid? ParentFolderId { get; init; }
    public required string EncryptedName { get; init; }
    public required string NameNonce { get; init; }
    public required int SortOrder { get; init; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
}

/// <summary>
/// Request to create a new vault item.
/// </summary>
public record CreateVaultItemRequest
{
    public Guid? FolderId { get; init; }
    public required VaultItemType ItemType { get; init; }
    public required string EncryptedName { get; init; }
    public required string NameNonce { get; init; }
    public required string EncryptedData { get; init; }
    public required string DataNonce { get; init; }
    public required string AuthTag { get; init; }
    public bool IsFavorite { get; init; }
    public int SortOrder { get; init; }
    public string? EncryptedCustomFields { get; init; }
    public string? CustomFieldsNonce { get; init; }
}

/// <summary>
/// Request to update a vault item.
/// </summary>
public record UpdateVaultItemRequest
{
    public Guid? FolderId { get; init; }
    public required string EncryptedName { get; init; }
    public required string NameNonce { get; init; }
    public required string EncryptedData { get; init; }
    public required string DataNonce { get; init; }
    public required string AuthTag { get; init; }
    public bool IsFavorite { get; init; }
    public int SortOrder { get; init; }
    public string? EncryptedCustomFields { get; init; }
    public string? CustomFieldsNonce { get; init; }
    
    /// <summary>
    /// Expected version for optimistic concurrency.
    /// </summary>
    public required long ExpectedVersion { get; init; }
}

/// <summary>
/// Request to create a new folder.
/// </summary>
public record CreateFolderRequest
{
    public Guid? ParentFolderId { get; init; }
    public required string EncryptedName { get; init; }
    public required string NameNonce { get; init; }
    public int SortOrder { get; init; }
}

/// <summary>
/// Request to update a folder.
/// </summary>
public record UpdateFolderRequest
{
    public Guid? ParentFolderId { get; init; }
    public required string EncryptedName { get; init; }
    public required string NameNonce { get; init; }
    public int SortOrder { get; init; }
}

/// <summary>
/// Response for item history.
/// </summary>
public record VaultItemHistoryDto
{
    public required Guid Id { get; init; }
    public required string EncryptedData { get; init; }
    public required string DataNonce { get; init; }
    public required string AuthTag { get; init; }
    public required DateTime ArchivedAt { get; init; }
}
