using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Asp.Versioning;
using VaultGuard.Api.Middleware;
using VaultGuard.Services.DTOs.Vault;
using VaultGuard.Services.Vault;

namespace VaultGuard.Api.Controllers;

/// <summary>
/// Controller for vault operations.
/// All vault data is encrypted client-side - the server only stores ciphertext.
/// </summary>
[Authorize]
[ApiVersion("1.0")]
public class VaultController : BaseController
{
    private readonly IVaultService _vaultService;
    private readonly ILogger<VaultController> _logger;

    public VaultController(IVaultService vaultService, ILogger<VaultController> logger)
    {
        _vaultService = vaultService;
        _logger = logger;
    }

    /// <summary>
    /// Get the full vault for sync.
    /// </summary>
    /// <remarks>
    /// Returns all vault items and folders. The data is encrypted -
    /// the client must decrypt using the derived encryption key.
    /// </remarks>
    [HttpGet]
    [ResponseCache(Duration = 10, VaryByHeader = "Authorization")]
    [ProducesResponseType(typeof(VaultSyncResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetVault(CancellationToken cancellationToken)
    {
        var result = await _vaultService.GetVaultAsync(UserId, cancellationToken);

        if (!result.IsSuccess)
        {
            return NotFound(new ErrorResponse 
            { 
                ErrorCode = result.ErrorCode ?? "NOT_FOUND", 
                Message = result.ErrorMessage ?? "Vault not found." 
            });
        }

        return Ok(result.Data);
    }

    /// <summary>
    /// Get items modified since a specific version (incremental sync).
    /// </summary>
    [HttpGet("sync")]
    [ResponseCache(Duration = 10, VaryByQueryKeys = new[] { "sinceVersion" }, VaryByHeader = "Authorization")]
    [ProducesResponseType(typeof(IEnumerable<VaultItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetModifiedItems(
        [FromQuery] long sinceVersion,
        CancellationToken cancellationToken)
    {
        var result = await _vaultService.GetModifiedItemsAsync(UserId, sinceVersion, cancellationToken);

        if (!result.IsSuccess)
        {
            return NotFound(new ErrorResponse 
            { 
                ErrorCode = result.ErrorCode ?? "NOT_FOUND", 
                Message = result.ErrorMessage ?? "Vault not found." 
            });
        }

        return Ok(result.Data);
    }

    /// <summary>
    /// Create a new vault item.
    /// </summary>
    /// <remarks>
    /// All data fields should be encrypted client-side before submission.
    /// The server stores only ciphertext and cannot decrypt the data.
    /// </remarks>
    [HttpPost("items")]
    [ProducesResponseType(typeof(VaultItemDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateItem(
        [FromBody] CreateVaultItemRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _vaultService.CreateItemAsync(UserId, request, cancellationToken);

        if (!result.IsSuccess)
        {
            return result.ErrorCode switch
            {
                "NOT_FOUND" => NotFound(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage! 
                }),
                _ => BadRequest(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode ?? "ERROR", 
                    Message = result.ErrorMessage ?? "An error occurred." 
                })
            };
        }

        return CreatedAtAction(
            nameof(GetVault), 
            new { }, 
            result.Data);
    }

    /// <summary>
    /// Update an existing vault item.
    /// </summary>
    /// <remarks>
    /// Uses optimistic concurrency - include the expected version.
    /// Previous data is automatically saved to history.
    /// </remarks>
    [HttpPut("items/{itemId:guid}")]
    [ProducesResponseType(typeof(VaultItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateItem(
        Guid itemId,
        [FromBody] UpdateVaultItemRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _vaultService.UpdateItemAsync(UserId, itemId, request, cancellationToken);

        if (!result.IsSuccess)
        {
            return result.ErrorCode switch
            {
                "NOT_FOUND" => NotFound(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage! 
                }),
                "CONFLICT" => Conflict(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage! 
                }),
                _ => BadRequest(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode ?? "ERROR", 
                    Message = result.ErrorMessage ?? "An error occurred." 
                })
            };
        }

        return Ok(result.Data);
    }

    /// <summary>
    /// Delete a vault item (soft delete).
    /// </summary>
    /// <remarks>
    /// The item is soft-deleted and can be recovered.
    /// Use permanent delete to remove data completely.
    /// </remarks>
    [HttpDelete("items/{itemId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteItem(
        Guid itemId,
        CancellationToken cancellationToken)
    {
        var result = await _vaultService.DeleteItemAsync(UserId, itemId, cancellationToken);

        if (!result.IsSuccess)
        {
            return NotFound(new ErrorResponse 
            { 
                ErrorCode = result.ErrorCode ?? "NOT_FOUND", 
                Message = result.ErrorMessage ?? "Item not found." 
            });
        }

        return NoContent();
    }

    /// <summary>
    /// Permanently delete a vault item.
    /// </summary>
    /// <remarks>
    /// WARNING: This action is irreversible. The item and its history will be permanently removed.
    /// </remarks>
    [HttpDelete("items/{itemId:guid}/permanent")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PermanentlyDeleteItem(
        Guid itemId,
        CancellationToken cancellationToken)
    {
        var result = await _vaultService.PermanentlyDeleteItemAsync(UserId, itemId, cancellationToken);

        if (!result.IsSuccess)
        {
            return NotFound(new ErrorResponse 
            { 
                ErrorCode = result.ErrorCode ?? "NOT_FOUND", 
                Message = result.ErrorMessage ?? "Item not found." 
            });
        }

        return NoContent();
    }

    /// <summary>
    /// Get password history for an item.
    /// </summary>
    [HttpGet("items/{itemId:guid}/history")]
    [ProducesResponseType(typeof(IEnumerable<VaultItemHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetItemHistory(
        Guid itemId,
        CancellationToken cancellationToken)
    {
        var result = await _vaultService.GetItemHistoryAsync(UserId, itemId, cancellationToken);

        if (!result.IsSuccess)
        {
            return NotFound(new ErrorResponse 
            { 
                ErrorCode = result.ErrorCode ?? "NOT_FOUND", 
                Message = result.ErrorMessage ?? "Item not found." 
            });
        }

        return Ok(result.Data);
    }

    /// <summary>
    /// Create a new folder.
    /// </summary>
    [HttpPost("folders")]
    [ProducesResponseType(typeof(VaultFolderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateFolder(
        [FromBody] CreateFolderRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _vaultService.CreateFolderAsync(UserId, request, cancellationToken);

        if (!result.IsSuccess)
        {
            return result.ErrorCode switch
            {
                "NOT_FOUND" => NotFound(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage! 
                }),
                _ => BadRequest(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode ?? "ERROR", 
                    Message = result.ErrorMessage ?? "An error occurred." 
                })
            };
        }

        return CreatedAtAction(nameof(GetVault), new { }, result.Data);
    }

    /// <summary>
    /// Update an existing folder.
    /// </summary>
    [HttpPut("folders/{folderId:guid}")]
    [ProducesResponseType(typeof(VaultFolderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateFolder(
        Guid folderId,
        [FromBody] UpdateFolderRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _vaultService.UpdateFolderAsync(UserId, folderId, request, cancellationToken);

        if (!result.IsSuccess)
        {
            return result.ErrorCode switch
            {
                "NOT_FOUND" => NotFound(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage! 
                }),
                "CONFLICT" => Conflict(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage! 
                }),
                _ => BadRequest(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode ?? "ERROR", 
                    Message = result.ErrorMessage ?? "An error occurred." 
                })
            };
        }

        return Ok(result.Data);
    }

    /// <summary>
    /// Delete a folder.
    /// </summary>
    /// <param name="folderId">The folder ID to delete.</param>
    /// <param name="moveItemsToRoot">If true, items in the folder are moved to root. If false, items are deleted with the folder.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpDelete("folders/{folderId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteFolder(
        Guid folderId,
        [FromQuery] bool moveItemsToRoot = true,
        CancellationToken cancellationToken = default)
    {
        var result = await _vaultService.DeleteFolderAsync(UserId, folderId, moveItemsToRoot, cancellationToken);

        if (!result.IsSuccess)
        {
            return NotFound(new ErrorResponse 
            { 
                ErrorCode = result.ErrorCode ?? "NOT_FOUND", 
                Message = result.ErrorMessage ?? "Folder not found." 
            });
        }

        return NoContent();
    }

    /// <summary>
    /// Exports all vault items and folders in encrypted format.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("export")]
    [ProducesResponseType(typeof(VaultExportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExportVault(CancellationToken cancellationToken = default)
    {
        var result = await _vaultService.ExportVaultAsync(UserId, cancellationToken);

        if (!result.IsSuccess)
        {
            return NotFound(new ErrorResponse 
            { 
                ErrorCode = result.ErrorCode ?? "NOT_FOUND", 
                Message = result.ErrorMessage ?? "Vault not found." 
            });
        }

        return Ok(result.Data);
    }

    /// <summary>
    /// Imports vault items and folders from encrypted export.
    /// </summary>
    /// <param name="request">The import request containing encrypted vault data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost("import")]
    [ProducesResponseType(typeof(VaultImportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ImportVault(
        [FromBody] VaultImportRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _vaultService.ImportVaultAsync(UserId, request, cancellationToken);

        if (!result.IsSuccess)
        {
            var statusCode = result.ErrorCode switch
            {
                "NOT_FOUND" => StatusCodes.Status404NotFound,
                _ => StatusCodes.Status400BadRequest
            };

            return StatusCode(statusCode, new ErrorResponse 
            { 
                ErrorCode = result.ErrorCode ?? "IMPORT_FAILED", 
                Message = result.ErrorMessage ?? "Failed to import vault data." 
            });
        }

        return Ok(result.Data);
    }}