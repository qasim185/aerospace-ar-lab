using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARCore;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;

namespace AerospaceShowcase.Editor
{
    [InitializeOnLoad]
    public static class ARFoundationAutoSetup
    {
        private const string DoneSessionKey = "AerospaceShowcase_ARFoundationSetup_v1";

        static ARFoundationAutoSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
                    return;

                if (!SessionState.GetBool(DoneSessionKey, false))
                {
                    SessionState.SetBool(DoneSessionKey, true);
                    // Only auto-run if AR Session isn't in SampleScene yet
                    if (UnityEngine.Object.FindAnyObjectByType<ARSession>() == null)
                    {
                        SetupAll();
                    }
                }
            };
        }

        [MenuItem("Aerospace AR/Setup AR Foundation & ARCore Scene")]
        public static void SetupAll()
        {
            try
            {
                ConfigureURPBackgroundFeature("Assets/Settings/Mobile_Renderer.asset");
                ConfigureURPBackgroundFeature("Assets/Settings/PC_Renderer.asset");
                ConfigureAndroidPlayerSettingsForARCore();
                ConfigureXRPlugInManagementForARCore();
                var planePrefab = CreateOrUpdatePlanePrefab();
                UpgradeSampleSceneToARFoundation(planePrefab);
                AssetDatabase.SaveAssets();
                Debug.Log("[Aerospace AR] AR Foundation + ARCore setup complete! Ready to Build & Run to Android.");
            }
            catch (Exception ex)
            {
                Debug.LogError("[Aerospace AR] Setup error: " + ex);
            }
        }

        private static void ConfigureURPBackgroundFeature(string rendererPath)
        {
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (rendererData == null) return;

            bool hasFeature = rendererData.rendererFeatures != null &&
                              rendererData.rendererFeatures.Any(f => f is ARBackgroundRendererFeature);
            if (hasFeature)
            {
                Debug.Log("[Aerospace AR] ARBackgroundRendererFeature already present on " + rendererPath);
                return;
            }

            var feature = ScriptableObject.CreateInstance<ARBackgroundRendererFeature>();
            feature.name = "ARBackgroundRendererFeature";
            AssetDatabase.AddObjectToAsset(feature, rendererData);

            var so = new SerializedObject(rendererData);
            var listProp = so.FindProperty("m_RendererFeatures");
            var mapProp = so.FindProperty("m_RendererFeatureMap");
            if (listProp != null)
            {
                int idx = listProp.arraySize;
                listProp.InsertArrayElementAtIndex(idx);
                listProp.GetArrayElementAtIndex(idx).objectReferenceValue = feature;

                if (mapProp != null)
                {
                    mapProp.InsertArrayElementAtIndex(idx);
                    if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId))
                        mapProp.GetArrayElementAtIndex(idx).longValue = localId;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            rendererData.SetDirty();
            EditorUtility.SetDirty(rendererData);
            EditorUtility.SetDirty(feature);
            Debug.Log("[Aerospace AR] Added ARBackgroundRendererFeature to " + rendererPath);
        }

        private static void ConfigureAndroidPlayerSettingsForARCore()
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;

            // OpenGLES3 is the rock-solid gold standard for URP + ARCore ARCameraBackground on all Android devices
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            Debug.Log("[Aerospace AR] Configured Android PlayerSettings (IL2CPP, ARM64, MinSDK 26, OpenGLES3).");
        }

        private static void ConfigureXRPlugInManagementForARCore()
        {
            if (!AssetDatabase.IsValidFolder("Assets/XR"))
                AssetDatabase.CreateFolder("Assets", "XR");

            XRGeneralSettingsPerBuildTarget buildTargetSettings = null;
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out buildTargetSettings);
            if (buildTargetSettings == null)
            {
                string path = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";
                buildTargetSettings = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(path);
                if (buildTargetSettings == null)
                {
                    buildTargetSettings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                    AssetDatabase.CreateAsset(buildTargetSettings, path);
                }
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, buildTargetSettings, true);
            }

            var androidGeneral = buildTargetSettings.SettingsForBuildTarget(BuildTargetGroup.Android);
            if (androidGeneral == null)
            {
                androidGeneral = ScriptableObject.CreateInstance<XRGeneralSettings>();
                androidGeneral.name = "Android XR General Settings";
                AssetDatabase.AddObjectToAsset(androidGeneral, buildTargetSettings);
                buildTargetSettings.SetSettingsForBuildTarget(BuildTargetGroup.Android, androidGeneral);
            }

            if (androidGeneral.Manager == null)
            {
                var mgr = ScriptableObject.CreateInstance<XRManagerSettings>();
                mgr.name = "Android XR Manager Settings";
                AssetDatabase.AddObjectToAsset(mgr, androidGeneral);
                androidGeneral.Manager = mgr;
            }

            androidGeneral.InitManagerOnStart = true;

            bool hasARCore = androidGeneral.Manager.activeLoaders != null &&
                             androidGeneral.Manager.activeLoaders.Any(l => l is ARCoreLoader);

            if (!hasARCore)
            {
                // Try official XRPackageMetadataStore.AssignLoader first
                bool assigned = false;
                try
                {
                    var storeType = Type.GetType("UnityEditor.XR.Management.Metadata.XRPackageMetadataStore, Unity.XR.Management.Editor");
                    var assignMethod = storeType?.GetMethod("AssignLoader", BindingFlags.Public | BindingFlags.Static);
                    if (assignMethod != null)
                    {
                        object res = assignMethod.Invoke(null, new object[]
                        {
                            androidGeneral.Manager,
                            typeof(ARCoreLoader).FullName,
                            BuildTargetGroup.Android
                        });
                        assigned = res is bool b && b;
                    }
                }
                catch { }

                if (!assigned)
                {
                    if (!AssetDatabase.IsValidFolder("Assets/XR/Loaders"))
                        AssetDatabase.CreateFolder("Assets/XR", "Loaders");
                    string loaderPath = "Assets/XR/Loaders/ARCoreLoader.asset";
                    var loader = AssetDatabase.LoadAssetAtPath<ARCoreLoader>(loaderPath);
                    if (loader == null)
                    {
                        loader = ScriptableObject.CreateInstance<ARCoreLoader>();
                        AssetDatabase.CreateAsset(loader, loaderPath);
                    }
                    androidGeneral.Manager.TryAddLoader(loader);
                }
            }

            EditorUtility.SetDirty(androidGeneral.Manager);
            EditorUtility.SetDirty(androidGeneral);
            EditorUtility.SetDirty(buildTargetSettings);
            Debug.Log("[Aerospace AR] Enabled ARCoreLoader in XR Plug-in Management (Android, InitOnStart=true).");
        }

        private static GameObject CreateOrUpdatePlanePrefab()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");

            string prefabPath = "Assets/Prefabs/AR_HologramPlane.prefab";
            var temp = new GameObject("AR_HologramPlane");
            temp.AddComponent<ARPlane>();
            temp.AddComponent<ARPlaneMeshVisualizer>();
            temp.AddComponent<MeshFilter>();
            var mr = temp.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            var planeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/AR/AR_PlaneSurface.mat");
            if (planeMat != null) mr.sharedMaterial = planeMat;

            var prefab = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
            UnityEngine.Object.DestroyImmediate(temp);
            return prefab;
        }

        private static void UpgradeSampleSceneToARFoundation(GameObject planePrefab)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.name != "SampleScene")
            {
                scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            }

            // 1. Clean any leftover missing scripts (from deleted MediaPipeHandReceiver / ARCameraBackdrop)
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            }

            // 2. Ensure AR Session exists
            var arSession = UnityEngine.Object.FindAnyObjectByType<ARSession>();
            if (arSession == null)
            {
                var sessObj = new GameObject("AR Session");
                arSession = sessObj.AddComponent<ARSession>();
                sessObj.AddComponent<ARInputManager>();
            }
            else if (arSession.GetComponent<ARInputManager>() == null)
            {
                arSession.gameObject.AddComponent<ARInputManager>();
            }

            // 3. Ensure XR Origin (Mobile AR) exists and wraps Main Camera cleanly
            var xrOrigin = UnityEngine.Object.FindAnyObjectByType<XROrigin>();
            if (xrOrigin == null)
            {
                var originObj = new GameObject("XR Origin (Mobile AR)");
                xrOrigin = originObj.AddComponent<XROrigin>();
            }
            xrOrigin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;

            Transform camOffset = xrOrigin.transform.Find("Camera Offset");
            if (camOffset == null)
            {
                var offObj = new GameObject("Camera Offset");
                offObj.transform.SetParent(xrOrigin.transform, false);
                camOffset = offObj.transform;
            }
            xrOrigin.CameraFloorOffsetObject = camOffset.gameObject;

            var mainCam = Camera.main;
            if (mainCam == null)
            {
                var camObj = new GameObject("Main Camera") { tag = "MainCamera" };
                mainCam = camObj.AddComponent<Camera>();
            }
            mainCam.transform.SetParent(camOffset, false);
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(0.04f, 0.055f, 0.09f, 1f);
            mainCam.nearClipPlane = 0.08f;
            mainCam.farClipPlane = 80f;
            xrOrigin.Camera = mainCam;

            // Attach AR Camera components
            var arCamMgr = mainCam.GetComponent<ARCameraManager>() ?? mainCam.gameObject.AddComponent<ARCameraManager>();
            arCamMgr.requestedFacingDirection = CameraFacingDirection.World;

            if (mainCam.GetComponent<ARCameraBackground>() == null)
                mainCam.gameObject.AddComponent<ARCameraBackground>();

            var tpd = mainCam.GetComponent<TrackedPoseDriver>() ?? mainCam.gameObject.AddComponent<TrackedPoseDriver>();
            var posAction = new InputAction("Position", InputActionType.Value, expectedControlType: "Vector3");
            posAction.AddBinding("<XRHMD>/centerEyePosition");
            posAction.AddBinding("<HandheldARInputDevice>/devicePosition");
            tpd.positionInput = new InputActionProperty(posAction);

            var rotAction = new InputAction("Rotation", InputActionType.Value, expectedControlType: "Quaternion");
            rotAction.AddBinding("<XRHMD>/centerEyeRotation");
            rotAction.AddBinding("<HandheldARInputDevice>/deviceRotation");
            tpd.rotationInput = new InputActionProperty(rotAction);

            var stateAction = new InputAction("TrackingState", InputActionType.Value, expectedControlType: "Integer");
            stateAction.AddBinding("<XRHMD>/trackingState");
            stateAction.AddBinding("<HandheldARInputDevice>/trackingState");
            tpd.trackingStateInput = new InputActionProperty(stateAction);

            // Attach AR managers onto XR Origin
            var planeMgr = xrOrigin.GetComponent<ARPlaneManager>() ?? xrOrigin.gameObject.AddComponent<ARPlaneManager>();
            planeMgr.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            if (planePrefab != null) planeMgr.planePrefab = planePrefab;

            var rayMgr = xrOrigin.GetComponent<ARRaycastManager>() ?? xrOrigin.gameObject.AddComponent<ARRaycastManager>();
            if (xrOrigin.GetComponent<ARAnchorManager>() == null)
                xrOrigin.gameObject.AddComponent<ARAnchorManager>();

            // 4. Wire Aerospace_Showcase_System cleanly
            var sys = GameObject.Find("Aerospace_Showcase_System");
            if (sys == null) sys = new GameObject("Aerospace_Showcase_System");

            var placement = sys.GetComponent<ARPlacementController>() ?? sys.AddComponent<ARPlacementController>();
            var interaction = sys.GetComponent<PartInteractionController>() ?? sys.AddComponent<PartInteractionController>();
            var manager = sys.GetComponent<ShowcaseManager>() ?? sys.AddComponent<ShowcaseManager>();
            var hud = sys.GetComponent<EngineeringHUD>() ?? sys.AddComponent<EngineeringHUD>();
            var orbit = mainCam.GetComponent<OrbitCameraController>() ?? mainCam.gameObject.AddComponent<OrbitCameraController>();

            placement.ARSessionComponent = arSession;
            placement.PlaneManager = planeMgr;
            placement.RaycastManager = rayMgr;
            placement.OrbitCamera = orbit;
            placement.Showcase = manager;
            placement.Interaction = interaction;

            manager.OrbitCamera = orbit;
            manager.Interaction = interaction;
            manager.ARPlacement = placement;

            interaction.TargetCamera = mainCam;
            interaction.OrbitCamera = orbit;
            interaction.Showcase = manager;
            interaction.ARPlacement = placement;

            hud.Showcase = manager;
            hud.Interaction = interaction;
            hud.OrbitCamera = orbit;
            hud.ARPlacement = placement;

            var stage = GameObject.Find("Engineering_Stage");
            if (stage != null)
            {
                var rA = stage.transform.Find("Raptor_Anchor");
                var sA = stage.transform.Find("Station_Anchor");
                if (rA != null) manager.RaptorModel = rA.GetComponent<AssemblyModelController>();
                if (sA != null) manager.StationModel = sA.GetComponent<AssemblyModelController>();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Aerospace AR] SampleScene upgraded to XR Origin + AR Session + ARCore Placement and saved.");
        }
    }
}
