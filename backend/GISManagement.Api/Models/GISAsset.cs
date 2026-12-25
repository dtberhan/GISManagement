
using NetTopologySuite.Geometries;

namespace GISManagement.Api.Models;

public class GISAsset
{
    public int Id { get; set; }

    public required string AssetName { get; set; }

    public required string AssetType { get; set; }

    public string? Description { get; set; }

    public string Status { get; set; } = "Active";

    public Geometry? Location { get; set; }

    public DateTime CreatedDate { get; set; }

    public DateTime? ModifiedDate { get; set; }
}
