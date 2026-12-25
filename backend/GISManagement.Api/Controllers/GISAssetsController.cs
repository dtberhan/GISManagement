
using GISManagement.Api.Data;
using GISManagement.Api.DTOs;
using GISManagement.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using NetTopologySuite.IO;
using Newtonsoft.Json;
using System.Text.Json;

namespace GISManagement.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class GISAssetsController : ControllerBase
{
    private readonly GISDbContext _context;

    public GISAssetsController(GISDbContext context)
    {
        _context = context;
    }

    // GET: api/gisassets?page=1&pageSize=50
    // Retrieve GIS assets using pagination.
    [HttpGet]
    public async Task<IActionResult> GetAssets(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        if (page < 1)
        {
            return BadRequest(new
            {
                message = "Page must be greater than zero."
            });
        }

        if (pageSize < 1 || pageSize > 200)
        {
            return BadRequest(new
            {
                message = "Page size must be between 1 and 200."
            });
        }

        var query = _context.GISAssets.AsNoTracking();

        var totalCount = await query.CountAsync();

        var assets = await query
            .OrderBy(a => a.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new
        {
            page,
            pageSize,
            totalCount,
            totalPages = (int)Math.Ceiling(
                totalCount / (double)pageSize),
            items = assets.Select(ToResponseDto)
        });
    }


    // GET: api/gisassets/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<GISAssetResponseDto>> GetAsset(int id)
    {
        var asset = await _context.GISAssets
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asset == null)
            return NotFound();

        return Ok(ToResponseDto(asset));
    }


    // GET: api/gisassets/nearby
    // Find assets within a specified radius of a coordinate.
    [HttpGet("nearby")]
    public async Task<IActionResult> GetNearbyAssets(
        [FromQuery] double longitude,
        [FromQuery] double latitude,
        [FromQuery] double radiusMeters = 5000)
    {
        // Validate geographic coordinates.
        if (!double.IsFinite(longitude) ||
            !double.IsFinite(latitude) ||
            longitude < -180 || longitude > 180 ||
            latitude < -90 || latitude > 90)
        {
            return BadRequest(new
            {
                message = "Invalid coordinates. Longitude must be between -180 and 180, and latitude between -90 and 90."
            });
        }

        // Validate search radius.
        if (!double.IsFinite(radiusMeters) ||
            radiusMeters <= 0 ||
            radiusMeters > 2000000)
        {
            return BadRequest(new
            {
                message = "Radius must be greater than 0 and no more than 2,000,000 meters."
            });
        }

        // Create the search point using WGS84 coordinates.
        var searchPoint = new Point(
            new Coordinate(longitude, latitude))
        {
            SRID = 4326
        };

        // SQL Server geography distance is measured in meters.
        var results = await _context.GISAssets
            .AsNoTracking()
            .Where(a =>
                a.Location != null &&
                a.Location.Distance(searchPoint) <= radiusMeters)
            .Select(a => new
            {
                Asset = a,
                DistanceMeters = a.Location!.Distance(searchPoint)
            })
            .OrderBy(a => a.DistanceMeters)
            .ToListAsync();

        return Ok(results.Select(result => new
        {
            asset = ToResponseDto(result.Asset),
            distanceMeters = Math.Round(result.DistanceMeters, 2)
        }));
    }


    // GET: api/gisassets/bbox
    // Find assets inside a geographic bounding box.
    [HttpGet("bbox")]
    public async Task<IActionResult> GetAssetsInBoundingBox(
        [FromQuery] double minLongitude,
        [FromQuery] double minLatitude,
        [FromQuery] double maxLongitude,
        [FromQuery] double maxLatitude)
    {
        // Validate coordinates.
        if (!double.IsFinite(minLongitude) ||
            !double.IsFinite(minLatitude) ||
            !double.IsFinite(maxLongitude) ||
            !double.IsFinite(maxLatitude) ||
            minLongitude < -180 || minLongitude > 180 ||
            maxLongitude < -180 || maxLongitude > 180 ||
            minLatitude < -90 || minLatitude > 90 ||
            maxLatitude < -90 || maxLatitude > 90)
        {
            return BadRequest(new
            {
                message = "Invalid bounding-box coordinates."
            });
        }

        // Ensure minimum coordinates are below maximum coordinates.
        if (minLongitude >= maxLongitude ||
            minLatitude >= maxLatitude)
        {
            return BadRequest(new
            {
                message = "Minimum coordinates must be less than maximum coordinates."
            });
        }

        // Create a rectangular polygon using longitude, latitude order.
        var coordinates = new[]
        {
            new Coordinate(minLongitude, minLatitude),
            new Coordinate(maxLongitude, minLatitude),
            new Coordinate(maxLongitude, maxLatitude),
            new Coordinate(minLongitude, maxLatitude),
            new Coordinate(minLongitude, minLatitude)
        };

        var factory = NetTopologySuite.NtsGeometryServices.Instance
            .CreateGeometryFactory(srid: 4326);

        var boundingBox = factory.CreatePolygon(coordinates);

        // Convert polygon to SQL Server geography.
        boundingBox.SRID = 4326;

        var results = await _context.GISAssets
            .AsNoTracking()
            .Where(a =>
                a.Location != null &&
                a.Location.Intersects(boundingBox))
            .OrderBy(a => a.Id)
            .ToListAsync();

        return Ok(results.Select(ToResponseDto));
    }


    // POST: api/gisassets/intersect
    // Find assets that intersect a supplied GeoJSON geometry.
    [HttpPost("intersect")]
    public async Task<IActionResult> GetIntersectingAssets(
        [FromBody] JsonElement geoJson)
    {
        var geometryResult = ParseGeometry(geoJson);

        if (!geometryResult.Success ||
            geometryResult.Geometry == null)
        {
            return BadRequest(new
            {
                message = geometryResult.Error ??
                    "A valid GeoJSON geometry is required."
            });
        }

        var searchGeometry = geometryResult.Geometry;

        var results = await _context.GISAssets
            .AsNoTracking()
            .Where(a =>
                a.Location != null &&
                a.Location.Intersects(searchGeometry))
            .OrderBy(a => a.Id)
            .ToListAsync();

        return Ok(results.Select(ToResponseDto));
    }


    // GET: api/gisassets/search
    // Search assets by name, type, status, or ID.
    [HttpGet("search")]
    public async Task<IActionResult> SearchAssets(
        [FromQuery] string? searchTerm,
        [FromQuery] int? id,
        [FromQuery] string? status)
    {
        var query = _context.GISAssets.AsNoTracking();

        if (id.HasValue)
        {
            if (id.Value <= 0)
            {
                return BadRequest(new
                {
                    message = "Asset ID must be greater than zero."
                });
            }

            query = query.Where(a => a.Id == id.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();

            query = query.Where(a =>
                a.AssetName.Contains(term) ||
                a.AssetType.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var assetStatus = status.Trim();

            query = query.Where(a =>
                a.Status == assetStatus);
        }

        var results = await query
            .OrderBy(a => a.Id)
            .ToListAsync();

        return Ok(results.Select(ToResponseDto));
    }


    // POST: api/gisassets
    [HttpPost]
    public async Task<ActionResult<GISAssetResponseDto>> CreateAsset(
        GISAssetCreateDto dto)
    {
        var geometryResult = ParseGeometry(dto.Geometry);

        if (!geometryResult.Success)
            return BadRequest(new { message = geometryResult.Error });

        var asset = new GISAsset
        {
            AssetName = dto.AssetName,
            AssetType = dto.AssetType,
            Description = dto.Description,
            Status = dto.Status,
            Location = geometryResult.Geometry
        };

        _context.GISAssets.Add(asset);

        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetAsset),
            new { id = asset.Id },
            ToResponseDto(asset));
    }

    // PUT: api/gisassets/5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateAsset(
        int id,
        GISAssetUpdateDto dto)
    {
        var asset = await _context.GISAssets
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asset == null)
            return NotFound();

        var geometryResult = ParseGeometry(dto.Geometry);

        if (!geometryResult.Success)
            return BadRequest(new { message = geometryResult.Error });

        asset.AssetName = dto.AssetName;
        asset.AssetType = dto.AssetType;
        asset.Description = dto.Description;
        asset.Status = dto.Status;

        // Geometry is optional. Omitted geometry preserves
        // the existing location.
        if (dto.Geometry.HasValue)
            asset.Location = geometryResult.Geometry;

        asset.ModifiedDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(ToResponseDto(asset));
    }

    // DELETE: api/gisassets/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteAsset(int id)
    {
        var asset = await _context.GISAssets
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asset == null)
            return NotFound();

        _context.GISAssets.Remove(asset);

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // Convert incoming GeoJSON to NetTopologySuite geometry.
    private static (bool Success, Geometry? Geometry, string? Error)
        ParseGeometry(JsonElement? geoJson)
    {
        if (!geoJson.HasValue ||
            geoJson.Value.ValueKind == JsonValueKind.Null)
        {
            return (true, null, null);
        }

        try
        {
            var serializer = GeoJsonSerializer.Create();

            using var stringReader =
                new StringReader(geoJson.Value.GetRawText());

            using var jsonReader =
                new JsonTextReader(stringReader);

            var geometry = serializer.Deserialize<Geometry>(jsonReader);

            if (geometry == null)
                return (false, null, "Invalid GeoJSON geometry.");

            if (geometry.IsEmpty)
                return (false, null, "Empty geometries are not allowed.");

            // GeoJSON uses longitude, latitude coordinate order.
            foreach (var coordinate in geometry.Coordinates)
            {
                if (coordinate.X < -180 || coordinate.X > 180 ||
                    coordinate.Y < -90 || coordinate.Y > 90)
                {
                    return (
                        false,
                        null,
                        "Coordinates must use WGS84 longitude and latitude."
                    );
                }
            }

            if (!geometry.IsValid)
                return (false, null, "Invalid geometry.");

            geometry.SRID = 4326;

            return (true, geometry, null);
        }
        catch (Newtonsoft.Json.JsonException)
        {
            return (false, null, "Invalid GeoJSON format.");
        }
        catch (Exception)
        {
            return (false, null, "Unable to process the supplied geometry.");
        }
    }

    // Convert the database entity to an API response DTO.
    private static GISAssetResponseDto ToResponseDto(GISAsset asset)
    {
        return new GISAssetResponseDto
        {
            Id = asset.Id,
            AssetName = asset.AssetName,
            AssetType = asset.AssetType,
            Description = asset.Description,
            Status = asset.Status,
            Geometry = SerializeGeometry(asset.Location),
            CreatedDate = asset.CreatedDate,
            ModifiedDate = asset.ModifiedDate
        };
    }

    // Convert NetTopologySuite geometry to GeoJSON.
    private static JsonElement? SerializeGeometry(Geometry? geometry)
    {
        if (geometry == null)
            return null;

        var serializer = GeoJsonSerializer.Create();

        using var stringWriter = new StringWriter();
        using var jsonWriter = new JsonTextWriter(stringWriter);

        serializer.Serialize(jsonWriter, geometry);
        jsonWriter.Flush();

        using var document = JsonDocument.Parse(stringWriter.ToString());

        return document.RootElement.Clone();
    }
}
