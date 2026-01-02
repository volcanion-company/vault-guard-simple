using VaultGuard.Services.DTOs.Vault;
using VaultGuard.Services.Results;

namespace VaultGuard.Services.Vault;

/// <summary>
/// Service interface for vault operations.
/// </summary>
public interface IVaultService
{
    /// <summary>
    /// Gets the full vault data for a user (sync).
    /// </summary>
    Task<ServiceResult<VaultSyncResponse>> GetVaultAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets items modified since a specific version (incremental sync).
    /// </summary>
    Task<ServiceResult<IEnumerable<VaultItemDto>>> GetModifiedItemsAsync(
        Guid userId,
        long sinceVersion,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new vault item.
    /// </summary>
    Task<ServiceResult<VaultItemDto>> CreateItemAsync(
        Guid userId,
        CreateVaultItemRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing vault item.
    /// </summary>
    Task<ServiceResult<VaultItemDto>> UpdateItemAsync(
        Guid userId,
        Guid itemId,
        UpdateVaultItemRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a vault item (soft delete).
    /// </summary>
    Task<ServiceResult> DeleteItemAsync(
        Guid userId,
        Guid itemId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Permanently deletes a vault item.
    /// </summary>
    Task<ServiceResult> PermanentlyDeleteItemAsync(
        Guid userId,
        Guid itemId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the password history for an item.
    /// </summary>
    Task<ServiceResult<IEnumerable<VaultItemHistoryDto>>> GetItemHistoryAsync(
        Guid userId,
        Guid itemId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new folder.
    /// </summary>
    Task<ServiceResult<VaultFolderDto>> CreateFolderAsync(
        Guid userId,
        CreateFolderRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing folder.
    /// </summary>
    Task<ServiceResult<VaultFolderDto>> UpdateFolderAsync(
        Guid userId,
        Guid folderId,
        UpdateFolderRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a folder.
    /// </summary>
    Task<ServiceResult> DeleteFolderAsync(
        Guid userId,
        Guid folderId,
        bool moveItemsToRoot = true,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Exports all vault data in encrypted format.
    /// </summary>
    Task<ServiceResult<VaultExportResponse>> ExportVaultAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Imports vault data from encrypted export.
    /// </summary>
    Task<ServiceResult<VaultImportResponse>> ImportVaultAsync(
        Guid userId,
        VaultImportRequest request,
        CancellationToken cancellationToken = default);
}
