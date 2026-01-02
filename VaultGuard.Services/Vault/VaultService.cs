using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VaultGuard.Domain.Constants;
using VaultGuard.Domain.Entities;
using VaultGuard.Domain.Enums;
using VaultGuard.Infrastructure.Data;
using VaultGuard.Infrastructure.Repositories;
using VaultGuard.Infrastructure.UnitOfWork;
using VaultGuard.Services.Audit;
using VaultGuard.Services.DTOs.Vault;
using VaultGuard.Services.Results;

namespace VaultGuard.Services.Vault;

/// <summary>
/// Implementation of vault service.
/// </summary>
public class VaultService : IVaultService
{
    private const int AesGcmNonceLength = 12; // 96 bits for AES-GCM
    private const int AesGcmTagLength = 16;   // 128 bits authentication tag

    private readonly IVaultRepository _vaultRepository;
    private readonly IVaultItemRepository _itemRepository;
    private readonly IRepository<VaultFolder> _folderRepository;
    private readonly IRepository<VaultItemHistory> _historyRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditService _auditService;
    private readonly VaultGuardDbContext _dbContext;
    private readonly ILogger<VaultService> _logger;

    public VaultService(
        IVaultRepository vaultRepository,
        IVaultItemRepository itemRepository,
        IRepository<VaultFolder> folderRepository,
        IRepository<VaultItemHistory> historyRepository,
        IUnitOfWork unitOfWork,
        IAuditService auditService,
        VaultGuardDbContext dbContext,
        ILogger<VaultService> logger)
    {
        _vaultRepository = vaultRepository;
        _itemRepository = itemRepository;
        _folderRepository = folderRepository;
        _historyRepository = historyRepository;
        _unitOfWork = unitOfWork;
        _auditService = auditService;
        _dbContext = dbContext;
        _logger = logger;
    }

    /// <summary>
    /// Safely decodes a Base64 string. Returns null if the string is invalid.
    /// </summary>
    private static byte[]? TryDecodeBase64(string? input)
    {
        if (string.IsNullOrEmpty(input))
            return null;

        try
        {
            return Convert.FromBase64String(input);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    /// <summary>
    /// Validates encrypted data nonce and authentication tag lengths for AES-GCM.
    /// </summary>
    private static bool ValidateEncryptedDataLengths(byte[]? nonce, byte[]? authTag)
    {
        if (nonce == null || authTag == null)
            return false;

        return nonce.Length == AesGcmNonceLength && authTag.Length == AesGcmTagLength;
    }

    /// <summary>
    /// Detects if setting a folder's parent would create a circular reference.
    /// </summary>
    private async Task<bool> WouldCreateCircularReference(
        Guid folderId, 
        Guid? newParentId, 
        Guid vaultId, 
        CancellationToken cancellationToken)
    {
        if (!newParentId.HasValue)
            return false;

        // Walk up the parent chain from newParentId to see if we encounter folderId
        var currentParentId = newParentId;
        var visited = new HashSet<Guid>();

        while (currentParentId.HasValue)
        {
            // If we encounter the folder being updated, it's a cycle
            if (currentParentId.Value == folderId)
                return true;

            // Prevent infinite loops from existing circular references
            if (!visited.Add(currentParentId.Value))
                return true;

            // Get the parent's parent
            var parent = await _folderRepository.FindOneAsync(
                f => f.Id == currentParentId.Value && f.VaultId == vaultId,
                cancellationToken);

            currentParentId = parent?.ParentFolderId;
        }

        return false;
    }

    public async Task<ServiceResult<VaultSyncResponse>> GetVaultAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching vault for user {UserId}", userId);

        var vault = await _vaultRepository.GetFullVaultAsync(userId, cancellationToken);

        if (vault == null)
        {
            _logger.LogWarning("Vault not found for user {UserId}", userId);
            return ServiceResult<VaultSyncResponse>.NotFound("Vault not found.");
        }

        // Update last accessed timestamp
        await _vaultRepository.UpdateLastAccessedAsync(vault.Id, cancellationToken);

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = userId,
            EventType = AuditEventType.VaultAccessed,
            EntityType = nameof(Domain.Entities.Vault),
            EntityId = vault.Id,
            Success = true
        }, cancellationToken);

        var response = new VaultSyncResponse
        {
            VaultId = vault.Id,
            Name = vault.Name,
            Version = vault.Version,
            LastModified = vault.UpdatedAt ?? vault.CreatedAt,
            Items = vault.Items.Select(MapToDto).ToList(),
            Folders = vault.Folders.Select(MapToFolderDto).ToList()
        };

        return ServiceResult<VaultSyncResponse>.Success(response);
    }

    public async Task<ServiceResult<IEnumerable<VaultItemDto>>> GetModifiedItemsAsync(
        Guid userId,
        long sinceVersion,
        CancellationToken cancellationToken = default)
    {
        var vault = await _vaultRepository.GetByUserIdAsync(userId, cancellationToken);

        if (vault == null)
        {
            return ServiceResult<IEnumerable<VaultItemDto>>.NotFound("Vault not found.");
        }

        var items = await _itemRepository.GetModifiedSinceVersionAsync(vault.Id, sinceVersion, cancellationToken);

        return ServiceResult<IEnumerable<VaultItemDto>>.Success(items.Select(MapToDto));
    }

    public async Task<ServiceResult<VaultItemDto>> CreateItemAsync(
        Guid userId,
        CreateVaultItemRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating vault item for user {UserId}", userId);

        var vault = await _vaultRepository.GetByUserIdAsync(userId, cancellationToken);

        if (vault == null)
        {
            return ServiceResult<VaultItemDto>.NotFound("Vault not found.");
        }

        // Validate folder if provided
        if (request.FolderId.HasValue)
        {
            var folder = await _folderRepository.FindOneAsync(
                f => f.Id == request.FolderId.Value && f.VaultId == vault.Id, 
                cancellationToken);

            if (folder == null)
            {
                return ServiceResult<VaultItemDto>.NotFound("Folder not found.");
            }
        }

        // Validate and decode Base64 inputs
        var encryptedName = TryDecodeBase64(request.EncryptedName);
        var nameNonce = TryDecodeBase64(request.NameNonce);
        var encryptedData = TryDecodeBase64(request.EncryptedData);
        var dataNonce = TryDecodeBase64(request.DataNonce);
        var authTag = TryDecodeBase64(request.AuthTag);

        if (encryptedName == null || nameNonce == null || encryptedData == null || dataNonce == null || authTag == null)
        {
            return ServiceResult<VaultItemDto>.Failure("INVALID_INPUT", "Invalid Base64 encoding in encrypted fields.");
        }

        // Validate nonce and auth tag lengths for AES-GCM
        if (!ValidateEncryptedDataLengths(nameNonce, authTag) || !ValidateEncryptedDataLengths(dataNonce, authTag))
        {
            return ServiceResult<VaultItemDto>.Failure(
                "INVALID_INPUT", 
                $"Invalid encrypted data format. Nonce must be {AesGcmNonceLength} bytes and auth tag must be {AesGcmTagLength} bytes.");
        }

        var item = new VaultItem
        {
            Id = Guid.NewGuid(),
            VaultId = vault.Id,
            FolderId = request.FolderId,
            ItemType = request.ItemType,
            EncryptedName = encryptedName,
            NameNonce = nameNonce,
            EncryptedData = encryptedData,
            DataNonce = dataNonce,
            AuthTag = authTag,
            IsFavorite = request.IsFavorite,
            SortOrder = request.SortOrder,
            Version = 1,
            EncryptedCustomFields = TryDecodeBase64(request.EncryptedCustomFields),
            CustomFieldsNonce = TryDecodeBase64(request.CustomFieldsNonce)
        };

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _itemRepository.AddAsync(item, ct);
            vault.Version++;
            _vaultRepository.Update(vault);
        }, cancellationToken);

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = userId,
            EventType = AuditEventType.VaultItemCreated,
            EntityType = nameof(VaultItem),
            EntityId = item.Id,
            Success = true,
            Details = new { item.ItemType }
        }, cancellationToken);

        _logger.LogInformation("Created vault item {ItemId} for user {UserId}", item.Id, userId);

        return ServiceResult<VaultItemDto>.Success(MapToDto(item));
    }

    public async Task<ServiceResult<VaultItemDto>> UpdateItemAsync(
        Guid userId,
        Guid itemId,
        UpdateVaultItemRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating vault item {ItemId} for user {UserId}", itemId, userId);

        var vault = await _vaultRepository.GetByUserIdAsync(userId, cancellationToken);

        if (vault == null)
        {
            return ServiceResult<VaultItemDto>.NotFound("Vault not found.");
        }

        var item = await _itemRepository.GetWithHistoryAsync(itemId, cancellationToken);

        if (item == null || item.VaultId != vault.Id)
        {
            return ServiceResult<VaultItemDto>.NotFound("Item not found.");
        }

        // Optimistic concurrency check
        if (item.Version != request.ExpectedVersion)
        {
            return ServiceResult<VaultItemDto>.Conflict(
                $"Item has been modified. Current version: {item.Version}, expected: {request.ExpectedVersion}");
        }

        // Save current data to history (for password history)
        var history = new VaultItemHistory
        {
            Id = Guid.NewGuid(),
            VaultItemId = item.Id,
            EncryptedData = item.EncryptedData,
            DataNonce = item.DataNonce,
            AuthTag = item.AuthTag,
            ArchivedAt = DateTime.UtcNow
        };

        // Trim history if exceeds max entries
        var historyCount = item.History.Count;
        var historiesToRemove = item.History
            .OrderByDescending(h => h.ArchivedAt)
            .Skip(SecurityConstants.MaxPasswordHistoryEntries - 1)
            .ToList();

        // Validate and decode Base64 inputs
        var encryptedName = TryDecodeBase64(request.EncryptedName);
        var nameNonce = TryDecodeBase64(request.NameNonce);
        var encryptedData = TryDecodeBase64(request.EncryptedData);
        var dataNonce = TryDecodeBase64(request.DataNonce);
        var authTag = TryDecodeBase64(request.AuthTag);

        if (encryptedName == null || nameNonce == null || encryptedData == null || dataNonce == null || authTag == null)
        {
            return ServiceResult<VaultItemDto>.Failure("INVALID_INPUT", "Invalid Base64 encoding in encrypted fields.");
        }

        // Validate nonce and auth tag lengths for AES-GCM
        if (!ValidateEncryptedDataLengths(nameNonce, authTag) || !ValidateEncryptedDataLengths(dataNonce, authTag))
        {
            return ServiceResult<VaultItemDto>.Failure(
                "INVALID_INPUT", 
                $"Invalid encrypted data format. Nonce must be {AesGcmNonceLength} bytes and auth tag must be {AesGcmTagLength} bytes.");
        }

        // Update item
        item.FolderId = request.FolderId;
        item.EncryptedName = encryptedName;
        item.NameNonce = nameNonce;
        item.EncryptedData = encryptedData;
        item.DataNonce = dataNonce;
        item.AuthTag = authTag;
        item.IsFavorite = request.IsFavorite;
        item.SortOrder = request.SortOrder;
        item.EncryptedCustomFields = TryDecodeBase64(request.EncryptedCustomFields);
        item.CustomFieldsNonce = TryDecodeBase64(request.CustomFieldsNonce);
        item.Version++;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _historyRepository.AddAsync(history, ct);
            
            foreach (var oldHistory in historiesToRemove)
            {
                _historyRepository.HardDelete(oldHistory);
            }

            _itemRepository.Update(item);
            vault.Version++;
            _vaultRepository.Update(vault);
        }, cancellationToken);

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = userId,
            EventType = AuditEventType.VaultItemUpdated,
            EntityType = nameof(VaultItem),
            EntityId = item.Id,
            Success = true
        }, cancellationToken);

        return ServiceResult<VaultItemDto>.Success(MapToDto(item));
    }

    public async Task<ServiceResult> DeleteItemAsync(
        Guid userId,
        Guid itemId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Deleting vault item {ItemId} for user {UserId}", itemId, userId);

        var vault = await _vaultRepository.GetByUserIdAsync(userId, cancellationToken);

        if (vault == null)
        {
            return ServiceResult.NotFound("Vault not found.");
        }

        var item = await _itemRepository.GetByIdAsync(itemId, cancellationToken);

        if (item == null || item.VaultId != vault.Id)
        {
            return ServiceResult.NotFound("Item not found.");
        }

        await _unitOfWork.ExecuteInTransactionAsync(async _ =>
        {
            _itemRepository.Remove(item); // Soft delete
            vault.Version++;
            _vaultRepository.Update(vault);
        }, cancellationToken);

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = userId,
            EventType = AuditEventType.VaultItemDeleted,
            EntityType = nameof(VaultItem),
            EntityId = itemId,
            Success = true
        }, cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> PermanentlyDeleteItemAsync(
        Guid userId,
        Guid itemId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Permanently deleting vault item {ItemId} for user {UserId}", itemId, userId);

        var vault = await _vaultRepository.GetByUserIdAsync(userId, cancellationToken);

        if (vault == null)
        {
            return ServiceResult.NotFound("Vault not found.");
        }

        // Get item including soft-deleted
        var item = await _dbContext.VaultItems
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(i => i.Id == itemId && i.VaultId == vault.Id, cancellationToken);

        if (item == null)
        {
            return ServiceResult.NotFound("Item not found.");
        }

        _itemRepository.HardDelete(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = userId,
            EventType = AuditEventType.VaultItemPermanentlyDeleted,
            EntityType = nameof(VaultItem),
            EntityId = itemId,
            Success = true
        }, cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult<IEnumerable<VaultItemHistoryDto>>> GetItemHistoryAsync(
        Guid userId,
        Guid itemId,
        CancellationToken cancellationToken = default)
    {
        var vault = await _vaultRepository.GetByUserIdAsync(userId, cancellationToken);

        if (vault == null)
        {
            return ServiceResult<IEnumerable<VaultItemHistoryDto>>.NotFound("Vault not found.");
        }

        var item = await _itemRepository.GetWithHistoryAsync(itemId, cancellationToken);

        if (item == null || item.VaultId != vault.Id)
        {
            return ServiceResult<IEnumerable<VaultItemHistoryDto>>.NotFound("Item not found.");
        }

        var history = item.History.Select(h => new VaultItemHistoryDto
        {
            Id = h.Id,
            EncryptedData = Convert.ToBase64String(h.EncryptedData),
            DataNonce = Convert.ToBase64String(h.DataNonce),
            AuthTag = Convert.ToBase64String(h.AuthTag),
            ArchivedAt = h.ArchivedAt
        });

        return ServiceResult<IEnumerable<VaultItemHistoryDto>>.Success(history);
    }

    public async Task<ServiceResult<VaultFolderDto>> CreateFolderAsync(
        Guid userId,
        CreateFolderRequest request,
        CancellationToken cancellationToken = default)
    {
        var vault = await _vaultRepository.GetByUserIdAsync(userId, cancellationToken);

        if (vault == null)
        {
            return ServiceResult<VaultFolderDto>.NotFound("Vault not found.");
        }

        // Validate parent folder if provided
        if (request.ParentFolderId.HasValue)
        {
            var parentExists = await _folderRepository.ExistsAsync(
                f => f.Id == request.ParentFolderId.Value && f.VaultId == vault.Id,
                cancellationToken);

            if (!parentExists)
            {
                return ServiceResult<VaultFolderDto>.NotFound("Parent folder not found.");
            }
        }

        // Validate and decode Base64 inputs
        var encryptedName = TryDecodeBase64(request.EncryptedName);
        var nameNonce = TryDecodeBase64(request.NameNonce);

        if (encryptedName == null || nameNonce == null)
        {
            return ServiceResult<VaultFolderDto>.Failure("INVALID_INPUT", "Invalid Base64 encoding in encrypted fields.");
        }

        var folder = new VaultFolder
        {
            Id = Guid.NewGuid(),
            VaultId = vault.Id,
            ParentFolderId = request.ParentFolderId,
            EncryptedName = encryptedName,
            NameNonce = nameNonce,
            SortOrder = request.SortOrder
        };

        await _folderRepository.AddAsync(folder, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = userId,
            EventType = AuditEventType.FolderCreated,
            EntityType = nameof(VaultFolder),
            EntityId = folder.Id,
            Success = true
        }, cancellationToken);

        return ServiceResult<VaultFolderDto>.Success(MapToFolderDto(folder));
    }

    public async Task<ServiceResult<VaultFolderDto>> UpdateFolderAsync(
        Guid userId,
        Guid folderId,
        UpdateFolderRequest request,
        CancellationToken cancellationToken = default)
    {
        var vault = await _vaultRepository.GetByUserIdAsync(userId, cancellationToken);

        if (vault == null)
        {
            return ServiceResult<VaultFolderDto>.NotFound("Vault not found.");
        }

        var folder = await _folderRepository.FindOneAsync(
            f => f.Id == folderId && f.VaultId == vault.Id,
            cancellationToken);

        if (folder == null)
        {
            return ServiceResult<VaultFolderDto>.NotFound("Folder not found.");
        }

        // Validate parent folder if changing
        if (request.ParentFolderId.HasValue && request.ParentFolderId != folder.ParentFolderId)
        {
            // Prevent direct self-reference
            if (request.ParentFolderId == folderId)
            {
                return ServiceResult<VaultFolderDto>.Conflict("A folder cannot be its own parent.");
            }

            // Prevent circular reference (A → B → A)
            if (await WouldCreateCircularReference(folderId, request.ParentFolderId, vault.Id, cancellationToken))
            {
                return ServiceResult<VaultFolderDto>.Conflict("This parent assignment would create a circular reference in the folder hierarchy.");
            }

            var parentExists = await _folderRepository.ExistsAsync(
                f => f.Id == request.ParentFolderId.Value && f.VaultId == vault.Id,
                cancellationToken);

            if (!parentExists)
            {
                return ServiceResult<VaultFolderDto>.NotFound("Parent folder not found.");
            }
        }

        // Validate and decode Base64 inputs
        var encryptedName = TryDecodeBase64(request.EncryptedName);
        var nameNonce = TryDecodeBase64(request.NameNonce);

        if (encryptedName == null || nameNonce == null)
        {
            return ServiceResult<VaultFolderDto>.Failure("INVALID_INPUT", "Invalid Base64 encoding in encrypted fields.");
        }

        folder.ParentFolderId = request.ParentFolderId;
        folder.EncryptedName = encryptedName;
        folder.NameNonce = nameNonce;
        folder.SortOrder = request.SortOrder;

        _folderRepository.Update(folder);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = userId,
            EventType = AuditEventType.FolderUpdated,
            EntityType = nameof(VaultFolder),
            EntityId = folder.Id,
            Success = true
        }, cancellationToken);

        return ServiceResult<VaultFolderDto>.Success(MapToFolderDto(folder));
    }

    public async Task<ServiceResult> DeleteFolderAsync(
        Guid userId,
        Guid folderId,
        bool moveItemsToRoot = true,
        CancellationToken cancellationToken = default)
    {
        var vault = await _vaultRepository.GetByUserIdAsync(userId, cancellationToken);

        if (vault == null)
        {
            return ServiceResult.NotFound("Vault not found.");
        }

        var folder = await _folderRepository.FindOneAsync(
            f => f.Id == folderId && f.VaultId == vault.Id,
            cancellationToken);

        if (folder == null)
        {
            return ServiceResult.NotFound("Folder not found.");
        }

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            if (moveItemsToRoot)
            {
                // Move items to root (FolderId = null)
                var items = await _itemRepository.GetByFolderIdAsync(vault.Id, folderId, ct);
                foreach (var item in items)
                {
                    item.FolderId = null;
                    _itemRepository.Update(item);
                }

                // Move child folders to root
                var childFolders = await _folderRepository.FindAsync(
                    f => f.ParentFolderId == folderId, ct);
                foreach (var child in childFolders)
                {
                    child.ParentFolderId = null;
                    _folderRepository.Update(child);
                }
            }

            _folderRepository.Remove(folder);
        }, cancellationToken);

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = userId,
            EventType = AuditEventType.FolderDeleted,
            EntityType = nameof(VaultFolder),
            EntityId = folderId,
            Success = true
        }, cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult<VaultExportResponse>> ExportVaultAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var vault = await _vaultRepository.GetFullVaultAsync(userId, cancellationToken);

        if (vault == null)
        {
            return ServiceResult<VaultExportResponse>.NotFound("Vault not found.");
        }

        var itemDtos = vault.Items
            .Where(i => !i.IsDeleted)
            .Select(MapToDto)
            .ToList();

        var folderDtos = vault.Folders
            .Where(f => !f.IsDeleted)
            .Select(MapToFolderDto)
            .ToList();

        var response = new VaultExportResponse
        {
            ExportVersion = "1.0",
            ExportedAt = DateTime.UtcNow,
            ItemCount = itemDtos.Count,
            FolderCount = folderDtos.Count,
            Items = itemDtos,
            Folders = folderDtos
        };

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = userId,
            EventType = AuditEventType.VaultExported,
            EntityType = nameof(Domain.Entities.Vault),
            EntityId = vault.Id,
            Success = true,
            Details = new { ItemCount = itemDtos.Count, FolderCount = folderDtos.Count }
        }, cancellationToken);

        return ServiceResult<VaultExportResponse>.Success(response);
    }

    public async Task<ServiceResult<VaultImportResponse>> ImportVaultAsync(
        Guid userId,
        VaultImportRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.ExportVersion != "1.0")
        {
            return ServiceResult<VaultImportResponse>.Failure(
                "UNSUPPORTED_VERSION",
                "Unsupported export version. Only version 1.0 is supported.");
        }

        var vault = await _vaultRepository.GetFullVaultAsync(userId, cancellationToken);

        if (vault == null)
        {
            return ServiceResult<VaultImportResponse>.NotFound("Vault not found.");
        }

        var errors = new List<string>();
        var foldersImported = 0;
        var foldersSkipped = 0;
        var itemsImported = 0;
        var itemsSkipped = 0;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            // Import folders first to establish hierarchy
            var folderIdMap = new Dictionary<Guid, Guid>(); // old ID -> new ID

            foreach (var folderDto in request.Folders)
            {
                try
                {
                    // Check if folder already exists (by name if merging)
                    if (request.MergeWithExisting)
                    {
                        var existing = vault.Folders.FirstOrDefault(f => 
                            !f.IsDeleted && 
                            f.EncryptedName.SequenceEqual(Convert.FromBase64String(folderDto.EncryptedName)));

                        if (existing != null)
                        {
                            folderIdMap[folderDto.Id] = existing.Id;
                            foldersSkipped++;
                            continue;
                        }
                    }

                    var newFolder = new VaultFolder
                    {
                        Id = Guid.NewGuid(),
                        VaultId = vault.Id,
                        ParentFolderId = folderDto.ParentFolderId.HasValue && folderIdMap.ContainsKey(folderDto.ParentFolderId.Value)
                            ? folderIdMap[folderDto.ParentFolderId.Value]
                            : null,
                        EncryptedName = Convert.FromBase64String(folderDto.EncryptedName),
                        NameNonce = Convert.FromBase64String(folderDto.NameNonce),
                        SortOrder = folderDto.SortOrder
                    };

                    await _folderRepository.AddAsync(newFolder, ct);
                    folderIdMap[folderDto.Id] = newFolder.Id;
                    foldersImported++;
                }
                catch (Exception ex)
                {
                    errors.Add($"Failed to import folder: {ex.Message}");
                }
            }

            // Import items
            foreach (var itemDto in request.Items)
            {
                try
                {
                    // Validate Base64 data
                    var encryptedName = Convert.FromBase64String(itemDto.EncryptedName);
                    var nameNonce = Convert.FromBase64String(itemDto.NameNonce);
                    var encryptedData = Convert.FromBase64String(itemDto.EncryptedData);
                    var dataNonce = Convert.FromBase64String(itemDto.DataNonce);
                    var authTag = Convert.FromBase64String(itemDto.AuthTag);

                    // Validate nonce and auth tag lengths
                    if (nameNonce.Length != 12 || dataNonce.Length != 12)
                    {
                        errors.Add($"Invalid nonce length for item {itemDto.Id}");
                        itemsSkipped++;
                        continue;
                    }

                    if (authTag.Length != 16)
                    {
                        errors.Add($"Invalid auth tag length for item {itemDto.Id}");
                        itemsSkipped++;
                        continue;
                    }

                    // Check if item already exists (by encrypted name if merging)
                    if (request.MergeWithExisting)
                    {
                        var existing = vault.Items.FirstOrDefault(i => 
                            !i.IsDeleted && 
                            i.EncryptedName.SequenceEqual(encryptedName));

                        if (existing != null)
                        {
                            itemsSkipped++;
                            continue;
                        }
                    }

                    var newItem = new VaultItem
                    {
                        Id = Guid.NewGuid(),
                        VaultId = vault.Id,
                        FolderId = itemDto.FolderId.HasValue && folderIdMap.ContainsKey(itemDto.FolderId.Value)
                            ? folderIdMap[itemDto.FolderId.Value]
                            : null,
                        ItemType = itemDto.ItemType,
                        EncryptedName = encryptedName,
                        NameNonce = nameNonce,
                        EncryptedData = encryptedData,
                        DataNonce = dataNonce,
                        AuthTag = authTag,
                        IsFavorite = itemDto.IsFavorite,
                        SortOrder = itemDto.SortOrder,
                        Version = 1, // Reset version for new item
                        EncryptedCustomFields = itemDto.EncryptedCustomFields != null
                            ? Convert.FromBase64String(itemDto.EncryptedCustomFields)
                            : null,
                        CustomFieldsNonce = itemDto.CustomFieldsNonce != null
                            ? Convert.FromBase64String(itemDto.CustomFieldsNonce)
                            : null
                    };

                    await _itemRepository.AddAsync(newItem, ct);
                    itemsImported++;
                }
                catch (FormatException)
                {
                    errors.Add($"Invalid Base64 encoding for item {itemDto.Id}");
                    itemsSkipped++;
                }
                catch (Exception ex)
                {
                    errors.Add($"Failed to import item {itemDto.Id}: {ex.Message}");
                    itemsSkipped++;
                }
            }

            // Update vault version
            vault.Version++;
            _vaultRepository.Update(vault);
        }, cancellationToken);

        var response = new VaultImportResponse
        {
            ItemsImported = itemsImported,
            FoldersImported = foldersImported,
            ItemsSkipped = itemsSkipped,
            FoldersSkipped = foldersSkipped,
            Errors = errors
        };

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = userId,
            EventType = AuditEventType.VaultImported,
            EntityType = nameof(Domain.Entities.Vault),
            EntityId = vault.Id,
            Success = true,
            Details = new 
            { 
                ItemsImported = itemsImported,
                FoldersImported = foldersImported,
                ItemsSkipped = itemsSkipped,
                FoldersSkipped = foldersSkipped,
                ErrorCount = errors.Count
            }
        }, cancellationToken);

        return ServiceResult<VaultImportResponse>.Success(response);
    }

    private static VaultItemDto MapToDto(VaultItem item)
    {
        return new VaultItemDto
        {
            Id = item.Id,
            FolderId = item.FolderId,
            ItemType = item.ItemType,
            EncryptedName = Convert.ToBase64String(item.EncryptedName),
            NameNonce = Convert.ToBase64String(item.NameNonce),
            EncryptedData = Convert.ToBase64String(item.EncryptedData),
            DataNonce = Convert.ToBase64String(item.DataNonce),
            AuthTag = Convert.ToBase64String(item.AuthTag),
            IsFavorite = item.IsFavorite,
            SortOrder = item.SortOrder,
            Version = item.Version,
            EncryptedCustomFields = item.EncryptedCustomFields != null 
                ? Convert.ToBase64String(item.EncryptedCustomFields) 
                : null,
            CustomFieldsNonce = item.CustomFieldsNonce != null 
                ? Convert.ToBase64String(item.CustomFieldsNonce) 
                : null,
            CreatedAt = item.CreatedAt,
            UpdatedAt = item.UpdatedAt
        };
    }

    private static VaultFolderDto MapToFolderDto(VaultFolder folder)
    {
        return new VaultFolderDto
        {
            Id = folder.Id,
            ParentFolderId = folder.ParentFolderId,
            EncryptedName = Convert.ToBase64String(folder.EncryptedName),
            NameNonce = Convert.ToBase64String(folder.NameNonce),
            SortOrder = folder.SortOrder,
            CreatedAt = folder.CreatedAt,
            UpdatedAt = folder.UpdatedAt
        };
    }
}
