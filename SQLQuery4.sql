CREATE DATABASE GISManagementDB;
GO

/* 02_CreateTables.sql */

USE GISManagementDB;
GO

IF OBJECT_ID(N'dbo.GISAssets', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GISAssets
    (
        Id INT IDENTITY(1,1) NOT NULL,

        AssetName NVARCHAR(150) NOT NULL,
        AssetType NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500) NULL,

        Status NVARCHAR(50) NOT NULL
            CONSTRAINT DF_GISAssets_Status DEFAULT ('Active'),

        -- Nationwide spatial storage (WGS84)
        Location GEOGRAPHY NULL,

        CreatedDate DATETIME2(0) NOT NULL
            CONSTRAINT DF_GISAssets_CreatedDate
            DEFAULT (SYSUTCDATETIME()),

        ModifiedDate DATETIME2(0) NULL,

        CONSTRAINT PK_GISAssets
            PRIMARY KEY CLUSTERED (Id),

        CONSTRAINT CK_GISAssets_Location_SRID
            CHECK (Location IS NULL OR Location.STSrid = 4326)
    );
END;
GO

/* 03_SpatialIndexes.sql */

USE GISManagementDB;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'SIX_GISAssets_Location'
      AND object_id = OBJECT_ID(N'dbo.GISAssets')
)
BEGIN
    CREATE SPATIAL INDEX SIX_GISAssets_Location
    ON dbo.GISAssets(Location)
    USING GEOGRAPHY_AUTO_GRID;
END;
GO

/* 04_AdditionalIndexes.sql */

USE GISManagementDB;
GO

CREATE NONCLUSTERED INDEX IX_GISAssets_AssetName
ON dbo.GISAssets(AssetName);
GO

CREATE NONCLUSTERED INDEX IX_GISAssets_AssetType
ON dbo.GISAssets(AssetType);
GO

CREATE NONCLUSTERED INDEX IX_GISAssets_Status
ON dbo.GISAssets(Status);
GO

USE GISManagementDB;
GO

-- Check table columns
SELECT
    COLUMN_NAME,
    DATA_TYPE,
    IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'GISAssets'
ORDER BY ORDINAL_POSITION;

-- Check spatial column type
SELECT
    c.name AS ColumnName,
    TYPE_NAME(c.system_type_id) AS DataType
FROM sys.columns c
WHERE c.object_id = OBJECT_ID(N'dbo.GISAssets')
  AND c.name = N'Location';

-- Check indexes
SELECT
    name,
    type_desc
FROM sys.indexes
WHERE object_id = OBJECT_ID(N'dbo.GISAssets');
GO