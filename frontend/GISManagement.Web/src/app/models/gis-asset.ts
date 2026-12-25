
export interface GeoJSONGeometry {
  type: string;
  coordinates: number[] | number[][] | number[][][] | number[][][][];
}

export interface GISAsset {
  id: number;
  assetName: string;
  assetType: string;
  description: string | null;
  status: string;
  geometry: GeoJSONGeometry | null;
  createdDate: string;
  modifiedDate: string | null;
}

export interface GISAssetListResponse {
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  items: GISAsset[];
}

export interface CreateGISAssetRequest {
    assetName: string;
    assetType: string;
    description: string | null;
    status: string;
    geometry: GeoJSONGeometry | null;
}
