namespace EquipmentInventory.Application.DTOs;

public record CreateEquipmentRequest(
    string AssetTag,
    string Name,
    string Category,
    string Status,
    string? AssignedTo);

public record UpdateEquipmentRequest(
    string AssetTag,
    string Name,
    string Category,
    string Status,
    string? AssignedTo);

public record EquipmentResponse(
    Guid Id,
    string AssetTag,
    string Name,
    string Category,
    string Status,
    string? AssignedTo,
    DateTime CreatedAt,
    DateTime UpdatedAt);