using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AerospaceShowcase
{
    public enum PickGranularity
    {
        IndividualPart,
        WholeSubsystem
    }

    public class PartInteractionController : MonoBehaviour
    {
        public Camera TargetCamera;
        public OrbitCameraController OrbitCamera;
        public ShowcaseManager Showcase;
        public ARPlacementController ARPlacement;

        public float DragThresholdPixels = 10f;
        public float SnapToSocketDistance = 0.85f;
        public PickGranularity Granularity = PickGranularity.IndividualPart;

        public InteractablePart HoveredPart { get; private set; }
        public InteractablePart SelectedPart { get; private set; }
        public InteractablePart DraggingPart { get; private set; }
        public bool IsIsolated { get; private set; }
        public bool SuppressBackgroundRotate { get; private set; }

        public event Action<InteractablePart> OnSelectionChanged;
        public event Action<InteractablePart> OnHoverChanged;
        public event Action<string> OnToastMessage;

        private bool _mousePressed;
        private Vector2 _mousePressStart;
        private InteractablePart _mousePressCandidate;
        private GhostSocketTag _mousePressGhost;
        private Plane _dragPlane;

        private bool _touchPressed;
        private Vector2 _touchPressStart;
        private InteractablePart _touchPressCandidate;
        private GhostSocketTag _touchPressGhost;

        private float EffectiveSnapDistance
        {
            get
            {
                float scale = (ARPlacement != null && ARPlacement.IsMobileARMode)
                    ? ARPlacement.CurrentARScale
                    : 1.0f;
                return Mathf.Max(0.10f, SnapToSocketDistance * scale);
            }
        }

        private void Awake()
        {
            if (TargetCamera == null) TargetCamera = Camera.main;
        }

        public void SelectPart(InteractablePart part, bool focusCamera = false)
        {
            if (SelectedPart != null && SelectedPart != part)
                SelectedPart.SetSelected(false);

            SelectedPart = part;
            if (SelectedPart != null)
            {
                SelectedPart.SetSelected(true);
                bool canFocusOrbit = focusCamera && OrbitCamera != null && OrbitCamera.enabled;
                if (canFocusOrbit)
                {
                    float radius = Mathf.Max(1.2f, SelectedPart.WorldBounds.extents.magnitude * 2.6f);
                    OrbitCamera.FocusOnPoint(SelectedPart.WorldBounds.center, Mathf.Clamp(radius, 3.6f, 11f));
                }
            }

            if (IsIsolated && Showcase != null && Showcase.ActiveModel != null)
            {
                if (SelectedPart != null) Showcase.ActiveModel.IsolatePart(SelectedPart);
                else ClearIsolation();
            }

            OnSelectionChanged?.Invoke(SelectedPart);
        }

        public void ToggleIsolateSelected()
        {
            if (Showcase == null || Showcase.ActiveModel == null) return;
            if (IsIsolated || SelectedPart == null)
            {
                ClearIsolation();
            }
            else
            {
                IsIsolated = true;
                Showcase.ActiveModel.IsolatePart(SelectedPart);
                OnToastMessage?.Invoke("Isolated: " + SelectedPart.Knowledge.DisplayName);
            }
        }

        public void ClearIsolation()
        {
            IsIsolated = false;
            if (Showcase != null)
            {
                if (Showcase.RaptorModel != null) Showcase.RaptorModel.ClearIsolation();
                if (Showcase.StationModel != null) Showcase.StationModel.ClearIsolation();
            }
        }

        public void RemoveSelected()
        {
            if (SelectedPart == null) return;
            if (Granularity == PickGranularity.WholeSubsystem)
            {
                SelectedPart.OwnerModel.RemoveSubsystem(SelectedPart.SubsystemRaw);
                OnToastMessage?.Invoke("Removed Subsystem: " + SelectedPart.Knowledge.Subsystem);
            }
            else
            {
                SelectedPart.OwnerModel.RemovePart(SelectedPart);
                OnToastMessage?.Invoke("Removed: " + SelectedPart.Knowledge.DisplayName + " (tap cyan ghost socket to reinstall)");
            }
            OnSelectionChanged?.Invoke(SelectedPart);
        }

        public void InstallSelected()
        {
            if (SelectedPart == null) return;
            if (Granularity == PickGranularity.WholeSubsystem)
            {
                SelectedPart.OwnerModel.InstallSubsystem(SelectedPart.SubsystemRaw);
                OnToastMessage?.Invoke("Installed Subsystem: " + SelectedPart.Knowledge.Subsystem);
            }
            else
            {
                SelectedPart.OwnerModel.InstallPart(SelectedPart);
                OnToastMessage?.Invoke("Installed: " + SelectedPart.Knowledge.DisplayName);
            }
            OnSelectionChanged?.Invoke(SelectedPart);
        }

        private void Update()
        {
            if (TargetCamera == null) TargetCamera = Camera.main;
            if (TargetCamera == null) return;

            // In AR Mode before model is placed, let ARPlacementController handle surface tap-to-place
            if (ARPlacement != null && ARPlacement.IsMobileARMode && !ARPlacement.IsPlaced)
            {
                SuppressBackgroundRotate = false;
                return;
            }

            bool usingTouch = ProcessTouchInteraction();
            if (!usingTouch)
            {
                SuppressBackgroundRotate = false;
                if (OrbitCamera != null) OrbitCamera.SuppressTouchOrbit = false;
                ProcessMouseInteraction();
            }

            HandleHotkeys();
        }

        private void HandleHotkeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.deleteKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame)
                RemoveSelected();
            else if (kb.eKey.wasPressedThisFrame && Showcase != null && Showcase.ActiveModel != null)
            {
                float target = Showcase.ActiveModel.ExplodeAmount > 0.35f ? 0f : 0.85f;
                Showcase.SetExplodeAmount(target);
                OnToastMessage?.Invoke(target > 0.1f ? "Exploded View: 85%" : "Assembled View");
            }
            else if (kb.iKey.wasPressedThisFrame)
                InstallSelected();
        }

        // ==================== MOUSE INTERACTION (EDITOR) ====================
        private void ProcessMouseInteraction()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 screenPos = mouse.position.ReadValue();
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (!overUI && DraggingPart == null)
            {
                RaycastScene(screenPos, out var hitPart, out var hitGhost, out _);
                SetHover(hitPart != null ? hitPart : (hitGhost != null ? hitGhost.OwnerPart : null));
            }
            else if (overUI && DraggingPart == null)
            {
                SetHover(null);
            }

            if (mouse.leftButton.wasPressedThisFrame && !overUI)
            {
                _mousePressed = true;
                _mousePressStart = screenPos;
                RaycastScene(screenPos, out _mousePressCandidate, out _mousePressGhost, out _);
            }

            if (_mousePressed && mouse.leftButton.isPressed)
            {
                if (DraggingPart == null && _mousePressCandidate != null)
                {
                    if (Vector2.Distance(screenPos, _mousePressStart) >= DragThresholdPixels)
                        BeginPartDrag(_mousePressCandidate, screenPos);
                }
                else if (DraggingPart != null)
                {
                    UpdatePartDrag(screenPos);
                }
            }

            if (_mousePressed && mouse.leftButton.wasReleasedThisFrame)
            {
                if (DraggingPart != null)
                {
                    FinishPartDrag();
                }
                else if (_mousePressGhost != null && _mousePressGhost.OwnerPart != null)
                {
                    var p = _mousePressGhost.OwnerPart;
                    SelectPart(p);
                    if (Granularity == PickGranularity.WholeSubsystem)
                        p.OwnerModel.InstallSubsystem(p.SubsystemRaw);
                    else
                        p.OwnerModel.InstallPart(p);
                    OnToastMessage?.Invoke("Snapped & Installed: " + p.Knowledge.DisplayName);
                    OnSelectionChanged?.Invoke(p);
                }
                else if (_mousePressCandidate != null)
                {
                    SelectPart(_mousePressCandidate);
                }

                _mousePressed = false;
                _mousePressCandidate = null;
                _mousePressGhost = null;
            }
        }

        // ==================== AR TOUCH INTERACTION ====================
        private bool ProcessTouchInteraction()
        {
            var ts = Touchscreen.current;
            if (ts == null) return false;

            int activeCount = 0;
            UnityEngine.InputSystem.Controls.TouchControl primary = null;
            foreach (var t in ts.touches)
            {
                if (t.press.isPressed || t.press.wasReleasedThisFrame || t.press.wasPressedThisFrame)
                {
                    if (primary == null) primary = t;
                    if (t.press.isPressed) activeCount++;
                }
            }

            if (primary == null)
            {
                SuppressBackgroundRotate = false;
                if (OrbitCamera != null) OrbitCamera.SuppressTouchOrbit = false;
                return false;
            }

            // Two+ fingers: hand over cleanly to AR pinch-scale / twist-rotate (or Editor zoom)
            if (activeCount >= 2)
            {
                if (DraggingPart != null) FinishPartDrag();
                _touchPressed = false;
                _touchPressCandidate = null;
                _touchPressGhost = null;
                SuppressBackgroundRotate = false;
                if (OrbitCamera != null) OrbitCamera.SuppressTouchOrbit = false;
                return true;
            }

            Vector2 pos = primary.position.ReadValue();
            int touchId = primary.touchId.ReadValue();
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touchId);

            if (primary.press.wasPressedThisFrame && !overUI)
            {
                _touchPressed = true;
                _touchPressStart = pos;
                RaycastScene(pos, out _touchPressCandidate, out _touchPressGhost, out _);
                bool hit3D = _touchPressCandidate != null || _touchPressGhost != null;
                SuppressBackgroundRotate = hit3D;
                if (OrbitCamera != null) OrbitCamera.SuppressTouchOrbit = hit3D;
            }

            if (_touchPressed && primary.press.isPressed)
            {
                if (DraggingPart == null && _touchPressCandidate != null)
                {
                    if (Vector2.Distance(pos, _touchPressStart) >= DragThresholdPixels * 1.8f)
                    {
                        BeginPartDrag(_touchPressCandidate, pos);
                        SuppressBackgroundRotate = true;
                        if (OrbitCamera != null) OrbitCamera.SuppressTouchOrbit = true;
                    }
                }
                else if (DraggingPart != null)
                {
                    UpdatePartDrag(pos);
                }
            }

            if (_touchPressed && primary.press.wasReleasedThisFrame)
            {
                if (DraggingPart != null)
                {
                    FinishPartDrag();
                }
                else if (_touchPressGhost != null && _touchPressGhost.OwnerPart != null)
                {
                    var p = _touchPressGhost.OwnerPart;
                    SelectPart(p);
                    if (Granularity == PickGranularity.WholeSubsystem)
                        p.OwnerModel.InstallSubsystem(p.SubsystemRaw);
                    else
                        p.OwnerModel.InstallPart(p);
                    OnToastMessage?.Invoke("Snapped & Installed: " + p.Knowledge.DisplayName);
                    OnSelectionChanged?.Invoke(p);
                }
                else if (_touchPressCandidate != null)
                {
                    SelectPart(_touchPressCandidate);
                }

                _touchPressed = false;
                _touchPressCandidate = null;
                _touchPressGhost = null;
                SuppressBackgroundRotate = false;
                if (OrbitCamera != null) OrbitCamera.SuppressTouchOrbit = false;
            }

            return true;
        }

        // ==================== RAYCAST & DRAG ====================
        private void RaycastScene(Vector2 screenPos, out InteractablePart part, out GhostSocketTag ghost, out Vector3 hitPoint)
        {
            part = null;
            ghost = null;
            hitPoint = Vector3.zero;

            Ray ray = TargetCamera.ScreenPointToRay(screenPos);
            var hits = Physics.RaycastAll(ray, 150f);
            if (hits == null || hits.Length == 0) return;

            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var h in hits)
            {
                var p = h.collider.GetComponentInParent<InteractablePart>();
                if (p != null && p.State != PartState.Removed)
                {
                    part = p;
                    hitPoint = h.point;
                    return;
                }
                var g = h.collider.GetComponent<GhostSocketTag>();
                if (g != null && g.OwnerPart != null && ghost == null)
                {
                    ghost = g;
                    hitPoint = h.point;
                }
            }
        }

        private void BeginPartDrag(InteractablePart part, Vector2 screenPos)
        {
            SelectPart(part);
            DraggingPart = part;
            _dragPlane = new Plane(-TargetCamera.transform.forward, part.WorldBounds.center);
            Ray ray = TargetCamera.ScreenPointToRay(screenPos);
            Vector3 grabPoint = _dragPlane.Raycast(ray, out float enter) ? ray.GetPoint(enter) : part.transform.position;
            DraggingPart.BeginDrag(grabPoint);
            OnToastMessage?.Invoke("Dragging " + part.Knowledge.DisplayName + " — drop away to REMOVE, drop on green socket to INSTALL");
        }

        private void UpdatePartDrag(Vector2 screenPos)
        {
            if (DraggingPart == null) return;
            Ray ray = TargetCamera.ScreenPointToRay(screenPos);
            if (_dragPlane.Raycast(ray, out float enter))
            {
                Vector3 pt = ray.GetPoint(enter);
                DraggingPart.UpdateDrag(pt, EffectiveSnapDistance);
            }
        }

        private void FinishPartDrag()
        {
            if (DraggingPart == null) return;
            var p = DraggingPart;
            DraggingPart = null;
            bool installed = p.EndDrag(EffectiveSnapDistance);
            if (installed)
                OnToastMessage?.Invoke("Snapped & Installed: " + p.Knowledge.DisplayName);
            else
                OnToastMessage?.Invoke("Removed: " + p.Knowledge.DisplayName + " (tap cyan ghost socket to reinstall)");
            OnSelectionChanged?.Invoke(p);
        }

        private void SetHover(InteractablePart part)
        {
            if (HoveredPart == part) return;
            if (HoveredPart != null) HoveredPart.SetHovered(false);
            HoveredPart = part;
            if (HoveredPart != null) HoveredPart.SetHovered(true);
            OnHoverChanged?.Invoke(HoveredPart);
        }
    }
}
