
import {
  Component,
  CUSTOM_ELEMENTS_SCHEMA,
  OnInit,
  AfterViewInit,
  ElementRef,
  ViewChild,
  inject,
  ChangeDetectorRef
} from '@angular/core';

import '@arcgis/map-components/components/arcgis-map';
import '@arcgis/map-components/components/arcgis-zoom';
import { DatePipe } from '@angular/common';
import MapView from '@arcgis/core/views/MapView';
import Graphic from '@arcgis/core/Graphic';
import Point from '@arcgis/core/geometry/Point';
import GraphicsLayer from '@arcgis/core/layers/GraphicsLayer';
import SimpleMarkerSymbol from '@arcgis/core/symbols/SimpleMarkerSymbol';
import EsriMap from '@arcgis/core/Map';

import { GISAssetsService } from '../../services/gis-assets.service';
import { GISAsset, 
         GISAssetListResponse,
         CreateGISAssetRequest, 
         GeoJSONGeometry
        } from '../../models/gis-asset';
import { FormsModule } from '@angular/forms';
 
  
interface ArcGISMapElement extends HTMLElement {
  viewOnReady(): Promise<void>;
  map: EsriMap;
  view: MapView;
}

@Component({
  selector: 'app-gis-map',
  standalone: true,
  imports:[DatePipe, FormsModule],
  templateUrl: './gis-map.html',
  styleUrl: './gis-map.scss',
  schemas: [CUSTOM_ELEMENTS_SCHEMA]
})
export class GisMap implements OnInit, AfterViewInit {

  @ViewChild('mapElement')
  mapElement!: ElementRef<ArcGISMapElement>;

  private readonly gisAssetsService = inject(GISAssetsService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly graphicsLayer = new GraphicsLayer({
    title: 'GIS Assets'
  });

  private mapReady = false;

  assets: GISAsset[] = [];
  selectedAsset: GISAsset | null = null;
  assetCount = 0;
  isLoading = true;
  errorMessage = '';
// Create Asset form
isCreateFormVisible = false;
isSelectingLocation = false;
isSaving = false;

createErrorMessage = '';

newAsset = {
  assetName: '',
  assetType: '',
  description: '',
  status: 'Active'
};

// Selected geographic location
selectedLocation: GeoJSONGeometry | null = null;
  ngOnInit(): void {
    this.loadAssets();
  }

  ngAfterViewInit(): void {
    void this.initializeMap();
  }

  private async initializeMap(): Promise<void> {
  try {
    const mapComponent = this.mapElement.nativeElement;

    await mapComponent.viewOnReady();
    // Disable default ArcGIS popups.
// Asset details will appear in our Angular right-side panel.
 

    mapComponent.map.add(this.graphicsLayer);

    this.mapReady = true;

    // Listen for map clicks.
    mapComponent.view.on('click', (event) => {
      void this.handleMapClick(event);
    });

    this.displayAssets();

    console.log('ArcGIS map is ready.');

  } catch (error) {
    console.error('ArcGIS map initialization failed:', error);

    this.errorMessage = 'Unable to initialize the GIS map.';
  }
}

  loadAssets(): void {
    this.isLoading = true;
    this.errorMessage = '';

    this.gisAssetsService.getAssets(1, 200).subscribe({

      next: (response) => {

        this.assets = response.items;
        this.assetCount = response.totalCount;
        this.isLoading = false;

        console.log('GIS assets loaded:', this.assets);

        this.displayAssets();
      },

      error: (error) => {

        console.error('GIS API error:', error);

        this.errorMessage =
          'Unable to load GIS assets. Check the API connection.';

        this.isLoading = false;
      }
    });
  }

    
  private displayAssets(): void {
     

    if (!this.mapReady) {
      return;
    }

    this.graphicsLayer.removeAll();

    // Track whether we have zoomed to the first valid point asset.
    let hasZoomedToFirstAsset = false;

    for (const asset of this.assets) {

      // Currently display Point geometries only.
      if (asset.geometry?.type !== 'Point') {
        continue;
      }

      const coordinates = asset.geometry.coordinates;

      // Ensure coordinates are an array with at least two values.
      if (
        !Array.isArray(coordinates) ||
        coordinates.length < 2
      ) {
        continue;
      }

      const longitude = coordinates[0];
      const latitude = coordinates[1];

      // Ensure Point coordinates are numbers.
      if (
        typeof longitude !== 'number' ||
        typeof latitude !== 'number' ||
        !Number.isFinite(longitude) ||
        !Number.isFinite(latitude)
      ) {
        continue;
      }

      // Validate WGS84 coordinate ranges.
      if (
        longitude < -180 || longitude > 180 ||
        latitude < -90 || latitude > 90
      ) {
        continue;
      }

      // Zoom to the first valid point asset only.
      if (!hasZoomedToFirstAsset) {

        const mapView = this.mapElement.nativeElement.view;

        void mapView.goTo({
          center: [longitude, latitude],
          zoom: 15
        });

        hasZoomedToFirstAsset = true;
      }

      // Create ArcGIS Point geometry.
      const point = new Point({
        longitude,
        latitude,
        spatialReference: { wkid: 4326 }
      });

      // Create point symbol.
      const symbol = new SimpleMarkerSymbol({
        style: 'circle',
        color: [220, 38, 38, 0.9],
        size: 12,
        outline: {
          color: [255, 255, 255, 1],
          width: 2
        }
      });

      // Create map graphic with asset information.
      const graphic = new Graphic({
        geometry: point,
        symbol,

        attributes: {
          id: asset.id,
          assetName: asset.assetName,
          assetType: asset.assetType,
          status: asset.status,
          description: asset.description
        },

       
      });

      // Add graphic to the map layer.
      this.graphicsLayer.add(graphic);
      // handle asset marker seection.
      
    }

    

    console.log(
      'Assets displayed on map:',
      this.graphicsLayer.graphics.length
    );
  }


public selectAsset(assetId: number): void {

  console.log('Retrieving asset:', assetId);

  this.gisAssetsService.getAssetById(assetId).subscribe({

    next: (asset) => {

      console.log('API returned asset:', asset);

      this.selectedAsset = asset;

      this.cdr.detectChanges();

      console.log('Selected asset state:', this.selectedAsset);

    },

    error: (error) => {

      console.error('Unable to retrieve selected asset:', error);

    }

  });
}


private async handleMapClick(
  event: { x: number; y: number }
): Promise<void> {

  const mapView = this.mapElement.nativeElement.view;

  // LOCATION SELECTION MODE
  // Capture a new geographic location instead of selecting an asset.
  if (this.isSelectingLocation) {

    const mapPoint = mapView.toMap(event);

    if (!mapPoint) {
      this.createErrorMessage =
        'Unable to determine the selected map location.';
      return;
    }

   const longitude = mapPoint.longitude;
const latitude = mapPoint.latitude;

if (
  longitude == null ||
  latitude == null ||
  !Number.isFinite(longitude) ||
  !Number.isFinite(latitude)
) {
  this.createErrorMessage =
    'Unable to determine valid longitude and latitude. Please select another location.';
  return;
}

if (
  longitude < -180 || longitude > 180 ||
  latitude < -90 || latitude > 90
) {
  this.createErrorMessage =
    'Selected coordinates are outside the valid geographic range.';
  return;
}
    this.selectedLocation = {
      type: 'Point',
      coordinates: [longitude, latitude]
    };

    this.isSelectingLocation = false;
    this.createErrorMessage = '';

    console.log('Selected location:', {
      longitude,
      latitude
    });

    this.cdr.detectChanges();

    return;
  }

  // NORMAL MODE
  // Preserve existing GIS marker selection behavior.
  const response = await mapView.hitTest(event);

  const result = response.results.find(
    (item) =>
      item.type === 'graphic' &&
      item.graphic.layer === this.graphicsLayer
  );

  if (result && result.type === 'graphic') {

    const rawAssetId = result.graphic.attributes['id'];
    const assetId = Number(rawAssetId);

    if (Number.isInteger(assetId) && assetId > 0) {
      this.selectAsset(assetId);
    }
  }
}

public openCreateForm(): void {
  this.isCreateFormVisible = true;
  this.createErrorMessage = '';
  this.selectedLocation = null;
  this.isSelectingLocation = false;
}

public cancelCreateAsset(): void {
  this.isCreateFormVisible = false;
  this.isSelectingLocation = false;
  this.createErrorMessage = '';
  this.selectedLocation = null;

  this.newAsset = {
    assetName: '',
    assetType: '',
    description: '',
    status: 'Active'
  };
}

public startLocationSelection(): void {
  this.isSelectingLocation = true;
  this.selectedLocation = null;
  this.createErrorMessage = '';
}

public saveAsset(): void {

  this.createErrorMessage = '';

  if (!this.newAsset.assetName.trim()) {
    this.createErrorMessage = 'Asset name is required.';
    return;
  }

  if (!this.newAsset.assetType.trim()) {
    this.createErrorMessage = 'Asset type is required.';
    return;
  }

  if (!this.selectedLocation) {
    this.createErrorMessage =
      'Please select a location on the map.';
    return;
  }

  const request: CreateGISAssetRequest = {
    assetName: this.newAsset.assetName.trim(),
    assetType: this.newAsset.assetType.trim(),
    description: this.newAsset.description.trim() || null,
    status: this.newAsset.status,
    geometry: this.selectedLocation
  };

  this.isSaving = true;

  this.gisAssetsService.createAsset(request).subscribe({

    next: (createdAsset) => {

      console.log('GIS asset created:', createdAsset);

      this.isSaving = false;
      this.isCreateFormVisible = false;
      this.isSelectingLocation = false;

      this.newAsset = {
        assetName: '',
        assetType: '',
        description: '',
        status: 'Active'
      };

      this.selectedLocation = null;

      // Display the newly created asset in the details panel.
      this.selectedAsset = createdAsset;

      // Refresh the asset list and map markers.
      this.loadAssets();

      this.cdr.detectChanges();
    },

    error: (error) => {

      console.error('Unable to create GIS asset:', error);

      this.isSaving = false;

      this.createErrorMessage =
        error.error?.message ||
        'Unable to create asset. Please check the API connection.';

      this.cdr.detectChanges();
    }

  });
}


}
