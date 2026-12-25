
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace GISManagement.Api.DTOs;

public class GISAssetUpdateDto
{
    [Required]
    [MaxLength(150)]
    public string AssetName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string AssetType { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = "Active";

    public JsonElement? Geometry { get; set; }
}
