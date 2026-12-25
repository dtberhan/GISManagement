CREATE DATABASE GISManagementDB;
GO

USE GISManagementDB;
GO

CREATE TABLE GISAssets
(
Id INT IDENTITY(1,1) PRIMARY KEY,
AssetName NVARCHAR(150) NOT NULL,
AssetType NVARCHAR(100) NOT NULL,
Description NVARCHAR(500) NULL,
Status NVARCHAR(50) NOT NULL DEFAULT 'Active',
Location GEOMETRY NULL,
CreatedDate DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
ModifiedDate DATETIME2 NULL
);

GO
USE GISManagementDB;
GO

-- Spatial index for projected geometry
USE GISManagementDB;
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'SIX_GISAssets_Location'
      AND object_id = OBJECT_ID(N'dbo.GISAssets')
)
BEGIN
    CREATE SPATIAL INDEX SIX_GISAssets_Location
    ON dbo.GISAssets(Location)
    USING GEOMETRY_AUTO_GRID
    WITH (
        BOUNDING_BOX = (0, 0, 1000000, 1000000)
    );
END;
GO