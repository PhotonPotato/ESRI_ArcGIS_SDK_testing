// COPYRIGHT 1995-2026 ESRI
// TRADE SECRETS: ESRI PROPRIETARY AND CONFIDENTIAL
// Unpublished material - all rights reserved under the
// Copyright Laws of the United States and applicable international
// laws, treaties, and conventions.
//
// For additional information, contact:
// Attn: Contracts and Legal Department
// Environmental Systems Research Institute, Inc.
// 380 New York Street
// Redlands, California 92373
// USA
//
// email: legal@esri.com
using Esri.ArcGISMapsSDK.Samples.Components;
using UnityEditor;

namespace Esri.ArcGISMapsSDK.Samples.Editor.Components
{
	[CustomEditor(typeof(ArcGISTabletopInputControllerComponent))]
	public class ArcGISTabletopInputControllerComponentEditor : UnityEditor.Editor
	{
		public override void OnInspectorGUI()
		{
#if !(ENABLE_INPUT_SYSTEM && USE_INPUT_SYSTEM)
			EditorGUILayout.HelpBox("ArcGIS Tabletop Input Controller requires the Input System package.", MessageType.Warning);
#endif
			DrawDefaultInspector();
		}
	}
}
