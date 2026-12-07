using EquipmentInventory.Application.DTOs;
using EquipmentInventory.Application.Exceptions;
using EquipmentInventory.Application.Interfaces;
using EquipmentInventory.Domain.Entities;

namespace EquipmentInventory.Application.Services;

public class EquipmentService(IEquipmentRepository repository) : IEquipmentService
{
    public async Task<IEnumerable<EquipmentResponse>> GetAllAsync()
    {
        var items = await repository.GetAllAsync();
        return items.Select(MapToResponse);
    }

    public async Task<EquipmentResponse> GetByIdAsync(Guid id)
    {
        var item = await repository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Equipment with ID '{id}' was not found.");
        return MapToResponse(item);
    }

    public async Task<EquipmentResponse> CreateAsync(CreateEquipmentRequest request)
    {
        var (assetTag, name, category, status, assignedTo) =
            ValidateAndNormalize(request.AssetTag, request.Name, request.Category, request.Status, request.AssignedTo);

        var existing = await repository.GetByAssetTagAsync(assetTag);
        if (existing is not null)
            throw new ConflictException($"An equipment item with AssetTag '{assetTag}' already exists.");

        var now = DateTime.UtcNow;
        var equipment = new Equipment
        {
            Id = Guid.NewGuid(),
            AssetTag = assetTag,
            Name = name,
            Category = category,
            Status = status,
            AssignedTo = assignedTo,
            CreatedAt = now,
            UpdatedAt = now
        };

        await repository.CreateAsync(equipment);
        return MapToResponse(equipment);
    }

    public async Task<EquipmentResponse> UpdateAsync(Guid id, UpdateEquipmentRequest request)
    {
        var existing = await repository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Equipment with ID '{id}' was not found.");

        var (assetTag, name, category, status, assignedTo) =
            ValidateAndNormalize(request.AssetTag, request.Name, request.Category, request.Status, request.AssignedTo);

        var duplicate = await repository.GetByAssetTagAsync(assetTag);
        if (duplicate is not null && duplicate.Id != id)
            throw new ConflictException($"Another equipment item already uses AssetTag '{assetTag}'.");

        existing.AssetTag = assetTag;
        existing.Name = name;
        existing.Category = category;
        existing.Status = status;
        existing.AssignedTo = assignedTo;
        existing.UpdatedAt = DateTime.UtcNow;

        await repository.UpdateAsync(existing);
        return MapToResponse(existing);
    }

    public async Task DeleteAsync(Guid id)
    {
        var deleted = await repository.DeleteAsync(id);
        if (!deleted)
            throw new NotFoundException($"Equipment with ID '{id}' was not found.");
    }

    private static (string AssetTag, string Name, string Category, EquipmentStatus Status, string? AssignedTo)
        ValidateAndNormalize(string assetTag, string name, string category, string statusRaw, string? assignedTo)
    {
        if (string.IsNullOrWhiteSpace(assetTag))
            throw new ValidationException("AssetTag is required.");
        if (string.IsNullOrWhiteSpace(name))
            throw new ValidationException("Name is required.");
        if (string.IsNullOrWhiteSpace(category))
            throw new ValidationException("Category is required.");
        if (!Enum.TryParse<EquipmentStatus>(statusRaw, ignoreCase: true, out var status))
            throw new ValidationException($"Invalid status '{statusRaw}'. Allowed: Available, Assigned, Maintenance, Retired.");

        var cleanAssignee = string.IsNullOrWhiteSpace(assignedTo) ? null : assignedTo.Trim();

        if (status == EquipmentStatus.Assigned && cleanAssignee is null)
            throw new ValidationException("AssignedTo is required when status is 'Assigned'.");

        if (status == EquipmentStatus.Available)
            cleanAssignee = null;

        return (assetTag.Trim().ToUpperInvariant(), name.Trim(), category.Trim(), status, cleanAssignee);
    }

    private static EquipmentResponse MapToResponse(Equipment e) =>
        new(e.Id, e.AssetTag, e.Name, e.Category, e.Status.ToString(), e.AssignedTo, e.CreatedAt, e.UpdatedAt);
}