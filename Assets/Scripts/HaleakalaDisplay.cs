using Esri.ArcGISMapsSDK.Components;
using Esri.ArcGISMapsSDK.Samples.Components;
using Esri.ArcGISMapsSDK.Utils;
using Esri.ArcGISMapsSDK.Utils.GeoCoord;
using Esri.GameEngine.Extent;
using Esri.GameEngine.Geometry;
using Esri.Unity;
using Unity.Mathematics;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using System;
using Unity.VisualScripting;

[ExecuteAlways]

/// Following online tutorial in the docs to get my hometown on the map
/// 
public class HaleakalaDisplay : MonoBehaviour
{
    private string APIKey;

    private ArcGISMapComponent mapComponent;

    // Coordinates of Haleakala national park, one of the most beautiful places on earth
    private ArcGISPoint geographicCoordinates = new(-156.236858, 20.710294, 10000, ArcGISSpatialReference.WGS84());

    void Start()
    {
        APIKey = ArcGISProjectSettingsAsset.Instance?.APIKey;

        if (string.IsNullOrEmpty(APIKey))
        {
            Debug.LogError("Invalid API key");
            return;
        }

        CreateArcGISMapComponent();
        CreateArcGISMap();
    }

    private void CreateArcGISMapComponent()
    {
        mapComponent = FindFirstObjectByType<ArcGISMapComponent>();

        if (!mapComponent)
        {
            var arcGISMapGameObject = new GameObject("ArcGISMap");
            mapComponent = arcGISMapGameObject.AddComponent<ArcGISMapComponent>();
        }

        mapComponent.OriginPosition = geographicCoordinates;
        mapComponent.MapType = Esri.GameEngine.Map.ArcGISMapType.Local;

        mapComponent.MapTypeChanged += new ArcGISMapComponent.MapTypeChangedEventHandler(CreateArcGISMap);
    }

    public void CreateArcGISMap()
    {
        var map = new Esri.GameEngine.Map.ArcGISMap(mapComponent.MapType)
        {
        Basemap = new Esri.GameEngine.Map.ArcGISBasemap(Esri.GameEngine.Map.ArcGISBasemapStyle.ArcGISImagery, APIKey),

        Elevation = new Esri.GameEngine.Map.ArcGISMapElevation(new Esri.GameEngine.Elevation.ArcGISImageElevationSource("https://elevation3d.arcgis.com/arcgis/rest/services/WorldElevation3D/Terrain3D/ImageServer", "Terrain 3D", ""))
        {
            ExaggerationFactor = 1.0f
        }
        };

        mapComponent.EnableExtent = true;

        var extentCenter = new ArcGISPoint(-156.236858, 20.710294, 10000, ArcGISSpatialReference.WGS84());
        var extent = new ArcGISExtentCircle(extentCenter, 10000);

        map.ClippingArea = extent;

        mapComponent.View.Map = map;

        // Enable collisions
        mapComponent.MeshCollidersEnabled = true;
    }
}
