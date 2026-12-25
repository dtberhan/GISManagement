
using System.Text.Json;

namespace GISManagement.Api.DTOs;

public class GISAssetResponseDto
{
    public int Id { get; set; }

    public string AssetName { get; set; } = string.Empty;

    public string AssetType { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Status { get; set; } = string.Empty;

    public JsonElement? Geometry { get; set; }

    public DateTime CreatedDate { get; set; }

    public DateTime? ModifiedDate { get; set; }
}
