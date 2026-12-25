
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';

import {
  GISAsset,
  GISAssetListResponse,
  CreateGISAssetRequest
} from '../models/gis-asset';

 

@Injectable({
  providedIn: 'root'
})
export class GISAssetsService {

  private readonly http = inject(HttpClient);

  private readonly apiUrl = 'https://localhost:7078/api/GISAssets';

  getAssets(
    page: number = 1,
    pageSize: number = 200
  ): Observable<GISAssetListResponse> {

    const params = new HttpParams()
      .set('page', page)
      .set('pageSize', pageSize);

    return this.http.get<GISAssetListResponse>(
      this.apiUrl,
      { params }
    );
  }

  getAssetById(id: number): Observable<GISAsset> {
    return this.http.get<GISAsset>(
      `${this.apiUrl}/${id}`
    );
  }

  createAsset(
  asset: CreateGISAssetRequest
): Observable<GISAsset> {

  return this.http.post<GISAsset>(
    this.apiUrl,
    asset
  );
}
}

