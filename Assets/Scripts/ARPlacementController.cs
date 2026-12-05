using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace AerospaceShowcase
{
    /// <summary>
    /// Native AR Foundation + ARCore placement, surface scanning, ARAnchor locking,
    /// two-finger pinch scaling, rotation, and float-in-front controller.
    /// Automatically yields to OrbitCameraController when running in Unity Editor on desktop.
    /// </summary>
    public class ARPlacementController : MonoBehaviour
    {
        public ARRaycastManager RaycastManager;
        public ARPlaneManager PlaneManager;
        public ARSession ARSessionComponent;
        public OrbitCameraController OrbitCamera;
        public ShowcaseManager Showcase;
        public PartInteractionController Interaction;

        [Header("AR Placement Settings")]
        public float DefaultARScale = 0.16f;   // 7.5m Raptor -> ~1.2m tall on table/floor
        public float MinARScale = 0.04f;
        public float MaxARScale = 1.00f;
        public float FloatDistanceMeters = 1.45f;
        public float ARModelHeightOffset = 0.58f; // Lifts model center above surface so nozzle sits cleanly on table

        public bool IsMobileARMode { get; private set; }
        public bool IsPlaced { get; private set; }
        public bool ShowPlanes { get; private set; } = true;
        public float CurrentARScale { get; private set; } = 1.0f;
        public string ARStatusText { get; private set; } = "EDITOR STUDIO PREVIEW";

        public event Action<string> OnStatusChanged;
        public event Action<bool> OnPlacementChanged;

        private Transform _stageTransform;
        private GameObject _pedestalObj;
        private GameObject _reticleObj;
        private Mesh _reticleMesh;
        private Material _reticleMat;

        private GameObject _arAnchorHolder;
        private Transform _arContentPivot;
        private bool _hasValidSurfacePose;
        private Pose _latestSurfacePose;

        // Multi-touch scale/rotate state for placed AR model
        private bool _twoFingerActive;
        private float _lastPinchDist;
        private float _lastTwistAngle;
        private bool _singleFingerRotateActive;
        private Vector2 _lastRotateTouch;

        private static readonly List<ARRaycastHit> RaycastHits = new List<ARRaycastHit>();

        private void Awake()
        {
            IsMobileARMode = Application.isMobilePlatform && !Application.isEditor;

            if (RaycastManager == null) RaycastManager = FindAnyObjectByType<ARRaycastManager>();
            if (PlaneManager == null) PlaneManager = FindAnyObjectByType<ARPlaneManager>();
            if (ARSessionComponent == null) ARSessionComponent = FindAnyObjectByType<ARSession>();
            if (OrbitCamera == null) OrbitCamera = FindAnyObjectByType<OrbitCameraController>();
            if (Showcase == null) Showcase = GetComponent<ShowcaseManager>() ?? FindAnyObjectByType<ShowcaseManager>();
            if (Interaction == null) Interaction = GetComponent<PartInteractionController>() ?? FindAnyObjectByType<PartInteractionController>();

            var stage = GameObject.Find("Engineering_Stage");
            if (stage != null)
            {
                _stageTransform = stage.transform;
                var ped = stage.transform.Find("Inspection_Pedestal");
                if (ped != null) _pedestalObj = ped.gameObject;
            }
        }

        private void Start()
        {
            if (IsMobileARMode)
            {
                // Real ARCore mode on Android device
                if (OrbitCamera != null) OrbitCamera.enabled = false;
                if (_pedestalObj != null) _pedestalObj.SetActive(false);

                CreateARContentRig();
                CreatePlacementReticle();
                BeginScanningForPlacement();
            }
            else
            {
                // Desktop Unity Editor preview mode (ARCore not active on Windows desktop)
                CurrentARScale = 1.0f;
                IsPlaced = true;
                if (OrbitCamera != null) OrbitCamera.enabled = true;
                if (_pedestalObj != null) _pedestalObj.SetActive(true);
                SetStatus("EDITOR STUDIO MODE · BUILD TO ANDROID FOR ARCORE");
            }
        }

        private void CreateARContentRig()
        {
            _arAnchorHolder = new GameObject("AR_Placed_Anchor");
            _arContentPivot = new GameObject("AR_Model_Pivot").transform;
            _arContentPivot.SetParent(_arAnchorHolder.transform, false);
            CurrentARScale = DefaultARScale;
            _arContentPivot.localScale = Vector3.one * CurrentARScale;

            // Reparent Raptor & Station anchors under the AR content pivot so both share the exact anchored real-world pose!
            if (Showcase != null)
            {
                if (Showcase.RaptorModel != null)
                {
                    Showcase.RaptorModel.transform.SetParent(_arContentPivot, false);
                    Showcase.RaptorModel.transform.localPosition = new Vector3(0f, 3.8f, 0f);
                    Showcase.RaptorModel.transform.localRotation = Quaternion.identity;
                }
                if (Showcase.StationModel != null)
                {
                    Showcase.StationModel.transform.SetParent(_arContentPivot, false);
                    Showcase.StationModel.transform.localPosition = new Vector3(0f, 3.2f, 0f);
                    Showcase.StationModel.transform.localRotation = Quaternion.identity;
                }
            }
        }

        private void CreatePlacementReticle()
        {
            _reticleObj = new GameObject("AR_Placement_Reticle");
            _reticleMesh = BuildRingMesh(0.11f, 0.145f, 40);
            var mf = _reticleObj.AddComponent<MeshFilter>();
            mf.sharedMesh = _reticleMesh;

            var mr = _reticleObj.AddComponent<MeshRenderer>();
            var resMat = Resources.Load<Material>("AR/AR_ReticleRing");
            if (resMat != null && resMat.shader != null && resMat.shader.isSupported)
            {
                _reticleMat = new Material(resMat);
            }
            else
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                if (sh != null)
                {
                    _reticleMat = new Material(sh);
                    if (_reticleMat.HasProperty("_BaseColor")) _reticleMat.SetColor("_BaseColor", new Color(0.22f, 0.96f, 1f, 0.88f));
                }
            }
            if (_reticleMat != null) mr.sharedMaterial = _reticleMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _reticleObj.SetActive(false);
        }

        private static Mesh BuildRingMesh(float innerR, float outerR, int segments)
        {
            var mesh = new Mesh { name = "AR_ReticleRing_Mesh" };
            var verts = new Vector3[segments * 2];
            var tris = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * innerR, 0.004f, s * innerR);
                verts[i * 2 + 1] = new Vector3(c * outerR, 0.004f, s * outerR);

                int next = (i + 1) % segments;
                int t = i * 6;
                tris[t + 0] = i * 2;
                tris[t + 1] = next * 2;
                tris[t + 2] = i * 2 + 1;
                tris[t + 3] = next * 2;
                tris[t + 4] = next * 2 + 1;
                tris[t + 5] = i * 2 + 1;
            }
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public void BeginScanningForPlacement()
        {
            if (!IsMobileARMode)
            {
                OrbitCamera?.ResetView();
                return;
            }

            IsPlaced = false;
            RemoveExistingAnchor();
            if (_arAnchorHolder != null) _arAnchorHolder.SetActive(false);
            SetPlanesVisible(true);
            SetStatus("MOVE PHONE TO SCAN TABLE OR FLOOR · TAP TO PLACE");
            OnPlacementChanged?.Invoke(false);
        }

        public void PlaceAtDetectedSurface()
        {
            if (!IsMobileARMode) return;
            if (_hasValidSurfacePose)
            {
                PlaceAtPose(_latestSurfacePose, faceCamera: true);
            }
            else
            {
                FloatInFrontOfCamera();
            }
        }

        public void FloatInFrontOfCamera()
        {
            if (!IsMobileARMode)
            {
                OrbitCamera?.ResetView();
                return;
            }

            var cam = Camera.main;
            if (cam == null) return;

            Vector3 forwardFlat = cam.transform.forward;
            forwardFlat.y = 0f;
            if (forwardFlat.sqrMagnitude < 0.001f) forwardFlat = cam.transform.forward;
            forwardFlat.Normalize();

            Vector3 targetPos = cam.transform.position + forwardFlat * FloatDistanceMeters - new Vector3(0f, ARModelHeightOffset, 0f);
            Quaternion rot = Quaternion.LookRotation(-forwardFlat, Vector3.up);
            PlaceAtPose(new Pose(targetPos, rot), faceCamera: false);
            SetStatus("AR FLOATING · WALK AROUND · PINCH TO SCALE · TAP PARTS");
        }

        private void PlaceAtPose(Pose pose, bool faceCamera)
        {
            if (_arAnchorHolder == null) return;

            RemoveExistingAnchor();

            _arAnchorHolder.transform.position = pose.position;
            if (faceCamera && Camera.main != null)
            {
                Vector3 toCam = Camera.main.transform.position - pose.position;
                toCam.y = 0f;
                if (toCam.sqrMagnitude > 0.001f)
                    _arAnchorHolder.transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);
                else
                    _arAnchorHolder.transform.rotation = pose.rotation;
            }
            else
            {
                _arAnchorHolder.transform.rotation = pose.rotation;
            }

            // Lock to real-world space via ARCore ARAnchor
            _arAnchorHolder.AddComponent<ARAnchor>();
            _arAnchorHolder.SetActive(true);
            _arContentPivot.localScale = Vector3.one * CurrentARScale;

            IsPlaced = true;
            if (_reticleObj != null) _reticleObj.SetActive(false);
            SetPlanesVisible(false);
            SetStatus("AR ANCHORED · WALK 360° · PINCH SCALE · DRAG PARTS");
            OnPlacementChanged?.Invoke(true);
        }

        private void RemoveExistingAnchor()
        {
            if (_arAnchorHolder == null) return;
            var existingAnchor = _arAnchorHolder.GetComponent<ARAnchor>();
            if (existingAnchor != null) Destroy(existingAnchor);
        }

        public void TogglePlanesVisible()
        {
            SetPlanesVisible(!ShowPlanes);
        }

        public void SetPlanesVisible(bool visible)
        {
            ShowPlanes = visible;
            if (PlaneManager == null) return;
            foreach (var plane in PlaneManager.trackables)
            {
                if (plane != null) plane.gameObject.SetActive(visible);
            }
        }

        public void ResetARScaleAndRotation()
        {
            if (!IsMobileARMode)
            {
                OrbitCamera?.ResetView();
                return;
            }
            CurrentARScale = DefaultARScale;
            if (_arContentPivot != null)
            {
                _arContentPivot.localScale = Vector3.one * CurrentARScale;
                _arContentPivot.localRotation = Quaternion.identity;
            }
        }

        public void ApplySideBySideOffsets(bool sideBySide)
        {
            if (!IsMobileARMode || Showcase == null) return;
            if (sideBySide)
            {
                if (Showcase.RaptorModel != null) Showcase.RaptorModel.transform.localPosition = new Vector3(-4.5f, 3.8f, 0f);
                if (Showcase.StationModel != null) Showcase.StationModel.transform.localPosition = new Vector3(4.5f, 3.2f, 0f);
            }
            else
            {
                if (Showcase.RaptorModel != null) Showcase.RaptorModel.transform.localPosition = new Vector3(0f, 3.8f, 0f);
                if (Showcase.StationModel != null) Showcase.StationModel.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            }
        }

        private void Update()
        {
            if (!IsMobileARMode) return;

            // Keep newly discovered planes matching ShowPlanes visibility
            if (!ShowPlanes && PlaneManager != null)
            {
                foreach (var p in PlaneManager.trackables)
                    if (p != null && p.gameObject.activeSelf) p.gameObject.SetActive(false);
            }

            if (!IsPlaced)
            {
                UpdateSurfaceReticle();
                HandleTapToPlace();
            }
            else
            {
                HandlePlacedARTouchGestures();
            }
        }

        private void UpdateSurfaceReticle()
        {
            if (RaycastManager == null)
            {
                SetStatus("AR RAYCAST UNAVAILABLE · TAP 'FLOAT HERE'");
                return;
            }

            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            RaycastHits.Clear();
            if (RaycastManager.Raycast(center, RaycastHits, TrackableType.PlaneWithinPolygon))
            {
                _hasValidSurfacePose = true;
                _latestSurfacePose = RaycastHits[0].pose;
                if (_reticleObj != null)
                {
                    _reticleObj.SetActive(true);
                    _reticleObj.transform.SetPositionAndRotation(_latestSurfacePose.position, _latestSurfacePose.rotation);
                    float pulse = 1.0f + Mathf.Sin(Time.time * 4f) * 0.06f;
                    _reticleObj.transform.localScale = Vector3.one * pulse;
                }
                SetStatus("SURFACE DETECTED · TAP SCREEN TO PLACE MODEL");
            }
            else
            {
                _hasValidSurfacePose = false;
                if (_reticleObj != null) _reticleObj.SetActive(false);
                string stateHint = ARSession.state == ARSessionState.SessionTracking
                    ? "SCANNING SURFACE... MOVE PHONE SLOWLY (OR TAP 'FLOAT HERE')"
                    : "INITIALIZING ARCORE (" + ARSession.state + ")...";
                SetStatus(stateHint);
            }
        }

        private void HandleTapToPlace()
        {
            var ts = Touchscreen.current;
            if (ts == null) return;

            var primary = ts.primaryTouch;
            if (!primary.press.wasPressedThisFrame) return;

            int touchId = primary.touchId.ReadValue();
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touchId))
                return;

            Vector2 tapPos = primary.position.ReadValue();
            RaycastHits.Clear();
            if (RaycastManager != null && RaycastManager.Raycast(tapPos, RaycastHits, TrackableType.PlaneWithinPolygon))
            {
                PlaceAtPose(RaycastHits[0].pose, faceCamera: true);
            }
            else if (_hasValidSurfacePose)
            {
                PlaceAtPose(_latestSurfacePose, faceCamera: true);
            }
        }

        private void HandlePlacedARTouchGestures()
        {
            if (_arContentPivot == null) return;
            var ts = Touchscreen.current;
            if (ts == null) return;

            // Don't rotate/scale while user is actively dragging a 3D part out of the assembly
            if (Interaction != null && Interaction.DraggingPart != null)
            {
                _twoFingerActive = false;
                _singleFingerRotateActive = false;
                return;
            }

            Vector2 t0 = Vector2.zero, t1 = Vector2.zero;
            int id0 = -1;
            int count = 0;
            foreach (var touch in ts.touches)
            {
                if (!touch.press.isPressed) continue;
                if (count == 0) { t0 = touch.position.ReadValue(); id0 = touch.touchId.ReadValue(); }
                else if (count == 1) { t1 = touch.position.ReadValue(); }
                count++;
                if (count >= 2) break;
            }

            // 2-Finger Pinch to Scale + Twist to Rotate placed AR model in real space
            if (count >= 2)
            {
                _singleFingerRotateActive = false;
                float dist = Vector2.Distance(t0, t1);
                float angle = Mathf.Atan2(t1.y - t0.y, t1.x - t0.x) * Mathf.Rad2Deg;
                if (!_twoFingerActive)
                {
                    _twoFingerActive = true;
                    _lastPinchDist = Mathf.Max(1f, dist);
                    _lastTwistAngle = angle;
                }
                else
                {
                    float ratio = dist / Mathf.Max(1f, _lastPinchDist);
                    CurrentARScale = Mathf.Clamp(CurrentARScale * ratio, MinARScale, MaxARScale);
                    _arContentPivot.localScale = Vector3.one * CurrentARScale;
                    _lastPinchDist = Mathf.Max(1f, dist);

                    float dAngle = Mathf.DeltaAngle(_lastTwistAngle, angle);
                    _lastTwistAngle = angle;
                    _arContentPivot.Rotate(Vector3.up, -dAngle * 1.15f, Space.Self);
                }
                return;
            }
            _twoFingerActive = false;

            // 1-Finger Drag on empty space rotates the placed AR model smoothly on its anchor
            bool suppress = Interaction != null && Interaction.SuppressBackgroundRotate;
            if (count == 1 && !suppress)
            {
                bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(id0);
                if (overUI)
                {
                    _singleFingerRotateActive = false;
                    return;
                }

                if (!_singleFingerRotateActive)
                {
                    _singleFingerRotateActive = true;
                    _lastRotateTouch = t0;
                }
                else
                {
                    Vector2 delta = t0 - _lastRotateTouch;
                    _lastRotateTouch = t0;
                    if (Mathf.Abs(delta.x) > 0.2f)
                        _arContentPivot.Rotate(Vector3.up, -delta.x * 0.32f, Space.Self);
                }
            }
            else
            {
                _singleFingerRotateActive = false;
            }
        }

        private void SetStatus(string msg)
        {
            if (ARStatusText == msg) return;
            ARStatusText = msg;
            OnStatusChanged?.Invoke(msg);
        }

        private void OnDestroy()
        {
            if (_reticleMat != null) Destroy(_reticleMat);
            if (_reticleMesh != null) Destroy(_reticleMesh);
            if (_reticleObj != null) Destroy(_reticleObj);
        }
    }
}
