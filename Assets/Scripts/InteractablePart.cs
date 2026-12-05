using UnityEngine;

namespace AerospaceShowcase
{
    public enum PartState
    {
        Installed,
        Dragging,
        Removed
    }

    public class GhostSocketTag : MonoBehaviour
    {
        public InteractablePart OwnerPart;
    }

    public class InteractablePart : MonoBehaviour
    {
        public AssemblyModelController OwnerModel { get; private set; }
        public PartKnowledge Knowledge { get; private set; }
        public string SubsystemRaw { get; private set; }
        public PartState State { get; private set; } = PartState.Installed;

        // Original assembled local transform (relative to direct parent)
        public Vector3 AssembledLocalPos { get; private set; }
        public Quaternion AssembledLocalRot { get; private set; }
        public Vector3 AssembledLocalScale { get; private set; }

        // Explosion offset in OwnerModel root local space, converted to parent local delta
        public Vector3 ExplodeLocalDelta { get; set; }

        // Staging park offset when removed
        public Vector3 RemovedParkLocalOffset { get; set; }

        // Visual & collider references
        private Renderer _renderer;
        private MeshFilter _meshFilter;
        private MaterialPropertyBlock _mpb;
        private GameObject _ghostObject;
        private Renderer _ghostRenderer;
        private Collider _partCollider;
        private Collider _ghostCollider;

        private bool _isHovered;
        private bool _isSelected;
        private bool _isIsolatedHidden;
        private bool _nearSocket;
        private float _installPulseTimer;

        private Vector3 _dragWorldTarget;
        private Vector3 _dragGrabOffset;
        private float _currentExplode;

        private static Material _ghostCyanMat;
        private static Material _ghostGreenMat;
        private static readonly int EmissiveFactorId = Shader.PropertyToID("emissiveFactor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public Bounds WorldBounds => _renderer != null ? _renderer.bounds : new Bounds(transform.position, Vector3.one * 0.2f);
        public Vector3 HomeWorldPosition => transform.parent != null
            ? transform.parent.TransformPoint(AssembledLocalPos + ExplodeLocalDelta * _currentExplode)
            : (AssembledLocalPos + ExplodeLocalDelta * _currentExplode);

        public void Initialize(AssemblyModelController owner, string subsystemRaw, PartKnowledge knowledge)
        {
            OwnerModel = owner;
            SubsystemRaw = subsystemRaw;
            Knowledge = knowledge;

            AssembledLocalPos = transform.localPosition;
            AssembledLocalRot = transform.localRotation;
            AssembledLocalScale = transform.localScale;

            _renderer = GetComponent<Renderer>();
            _meshFilter = GetComponent<MeshFilter>();
            _mpb = new MaterialPropertyBlock();

            EnsureSharedGhostMaterials();
            EnsureCollider();
            CreateGhostSocket();
            SetGhostVisible(false);
        }

        private static void EnsureSharedGhostMaterials()
        {
            if (_ghostCyanMat != null && _ghostGreenMat != null) return;

            var resCyan = Resources.Load<Material>("AR/HoloGhost_Cyan");
            var resGreen = Resources.Load<Material>("AR/HoloGhost_Green");
            if (resCyan != null && resCyan.shader != null && resCyan.shader.isSupported)
                _ghostCyanMat = resCyan;
            if (resGreen != null && resGreen.shader != null && resGreen.shader.isSupported)
                _ghostGreenMat = resGreen;

            if (_ghostCyanMat != null && _ghostGreenMat != null) return;

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) unlit = Shader.Find("Sprites/Default");
            if (unlit == null) unlit = Shader.Find("UI/Default");
            if (unlit == null) unlit = Shader.Find("Universal Render Pipeline/Lit");
            if (unlit == null) return;

            if (_ghostCyanMat == null)
                _ghostCyanMat = CreateTransparentHoloMaterial(unlit, new Color(0.15f, 0.85f, 1.0f, 0.24f), "HoloGhost_Cyan");
            if (_ghostGreenMat == null)
                _ghostGreenMat = CreateTransparentHoloMaterial(unlit, new Color(0.20f, 1.00f, 0.45f, 0.42f), "HoloGhost_Green");
        }

        private static Material CreateTransparentHoloMaterial(Shader shader, Color col, string matName)
        {
            var mat = new Material(shader) { name = matName };
            // Configure URP Unlit transparent rendering
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);   // Alpha
            mat.SetFloat("_ZWrite", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_Cull", 0f); // Double-sided so hollow interiors read clearly
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            mat.SetColor("_BaseColor", col);
            mat.color = col;
            return mat;
        }

        private void EnsureCollider()
        {
            _partCollider = GetComponent<Collider>();
            if (_partCollider != null) return;

            Transform targetTransform = transform;
            Vector3 ls = transform.lossyScale;
            bool hasNegScale = ls.x < 0f || ls.y < 0f || ls.z < 0f;
            Vector3 signFlip = new Vector3(
                ls.x < 0f ? -1f : 1f,
                ls.y < 0f ? -1f : 1f,
                ls.z < 0f ? -1f : 1f);

            if (hasNegScale)
            {
                var proxy = new GameObject("_ColliderProxy");
                proxy.transform.SetParent(transform, false);
                proxy.transform.localPosition = Vector3.zero;
                proxy.transform.localRotation = Quaternion.identity;
                proxy.transform.localScale = signFlip;
                targetTransform = proxy.transform;
            }

            var box = targetTransform.gameObject.AddComponent<BoxCollider>();
            if (_meshFilter != null && _meshFilter.sharedMesh != null)
            {
                var mb = _meshFilter.sharedMesh.bounds;
                box.center = Vector3.Scale(mb.center, signFlip);
                Vector3 sz = mb.size;
                float minLocalX = 0.06f / Mathf.Max(0.01f, Mathf.Abs(ls.x));
                float minLocalY = 0.06f / Mathf.Max(0.01f, Mathf.Abs(ls.y));
                float minLocalZ = 0.06f / Mathf.Max(0.01f, Mathf.Abs(ls.z));
                box.size = new Vector3(
                    Mathf.Max(Mathf.Abs(sz.x), minLocalX),
                    Mathf.Max(Mathf.Abs(sz.y), minLocalY),
                    Mathf.Max(Mathf.Abs(sz.z), minLocalZ));
            }
            _partCollider = box;
        }

        private void CreateGhostSocket()
        {
            if (_meshFilter == null || _meshFilter.sharedMesh == null) return;

            _ghostObject = new GameObject(gameObject.name + "_GhostSocket");
            _ghostObject.transform.SetParent(transform.parent, false);
            _ghostObject.transform.localPosition = AssembledLocalPos;
            _ghostObject.transform.localRotation = AssembledLocalRot;
            _ghostObject.transform.localScale = AssembledLocalScale;

            var gmf = _ghostObject.AddComponent<MeshFilter>();
            gmf.sharedMesh = _meshFilter.sharedMesh;

            _ghostRenderer = _ghostObject.AddComponent<MeshRenderer>();
            int subMeshCount = Mathf.Max(1, _meshFilter.sharedMesh.subMeshCount);
            var mats = new Material[subMeshCount];
            for (int i = 0; i < subMeshCount; i++) mats[i] = _ghostCyanMat;
            _ghostRenderer.sharedMaterials = mats;
            _ghostRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _ghostRenderer.receiveShadows = false;

            Vector3 gls = _ghostObject.transform.lossyScale;
            bool gHasNeg = gls.x < 0f || gls.y < 0f || gls.z < 0f;
            Vector3 gFlip = new Vector3(
                gls.x < 0f ? -1f : 1f,
                gls.y < 0f ? -1f : 1f,
                gls.z < 0f ? -1f : 1f);

            GameObject colHost = _ghostObject;
            if (gHasNeg)
            {
                colHost = new GameObject("_GhostColProxy");
                colHost.transform.SetParent(_ghostObject.transform, false);
                colHost.transform.localPosition = Vector3.zero;
                colHost.transform.localRotation = Quaternion.identity;
                colHost.transform.localScale = gFlip;
            }

            var gbox = colHost.AddComponent<BoxCollider>();
            var mb = _meshFilter.sharedMesh.bounds;
            gbox.center = Vector3.Scale(mb.center, gFlip);
            gbox.size = new Vector3(Mathf.Abs(mb.size.x), Mathf.Abs(mb.size.y), Mathf.Abs(mb.size.z));
            _ghostCollider = gbox;

            var tag = colHost.AddComponent<GhostSocketTag>();
            tag.OwnerPart = this;
        }

        private void SetGhostVisible(bool visible, bool snapGreen = false)
        {
            if (_ghostObject == null) return;
            _ghostObject.SetActive(visible);
            if (visible && _ghostRenderer != null)
            {
                EnsureSharedGhostMaterials();
                Material targetMat = snapGreen ? _ghostGreenMat : _ghostCyanMat;
                var mats = _ghostRenderer.sharedMaterials;
                bool needsUpdate = mats.Length == 0 || mats[0] != targetMat;
                if (needsUpdate)
                {
                    for (int i = 0; i < mats.Length; i++) mats[i] = targetMat;
                    _ghostRenderer.sharedMaterials = mats;
                }
            }
        }

        public void SetExplodeProgress(float t)
        {
            _currentExplode = Mathf.Clamp01(t);
        }

        public void SetHovered(bool hovered)
        {
            if (_isHovered == hovered) return;
            _isHovered = hovered;
            RefreshHighlight();
        }

        public void SetSelected(bool selected)
        {
            if (_isSelected == selected) return;
            _isSelected = selected;
            RefreshHighlight();
        }

        public void SetIsolatedHidden(bool hidden)
        {
            _isIsolatedHidden = hidden;
            if (_renderer != null)
                _renderer.enabled = !hidden && (State != PartState.Removed || OwnerModel.ShowRemovedPartsInTray);
            if (_partCollider != null)
                _partCollider.enabled = !hidden && (State != PartState.Removed || OwnerModel.ShowRemovedPartsInTray);
            if (_ghostObject != null && hidden)
                _ghostObject.SetActive(false);
            else if (!hidden && State == PartState.Removed)
                SetGhostVisible(OwnerModel.ShowGhostSockets, false);
        }

        public void BeginDrag(Vector3 grabWorldPoint)
        {
            State = PartState.Dragging;
            _dragGrabOffset = transform.position - grabWorldPoint;
            _dragWorldTarget = transform.position;
            _nearSocket = true;
            if (_renderer != null) _renderer.enabled = true;
            if (_partCollider != null) _partCollider.enabled = true;
            SetGhostVisible(true, true);
            RefreshHighlight();
        }

        public void UpdateDrag(Vector3 cursorWorldPoint, float snapDistance)
        {
            if (State != PartState.Dragging) return;
            _dragWorldTarget = cursorWorldPoint + _dragGrabOffset;
            float dist = Vector3.Distance(_dragWorldTarget, HomeWorldPosition);
            _nearSocket = dist <= snapDistance;
            SetGhostVisible(true, _nearSocket);
            RefreshHighlight();
        }

        public bool EndDrag(float snapDistance)
        {
            if (State != PartState.Dragging) return false;
            float dist = Vector3.Distance(transform.position, HomeWorldPosition);
            if (dist <= snapDistance)
            {
                Install();
                return true; // Installed
            }
            else
            {
                Remove();
                return false; // Removed
            }
        }

        public void Remove()
        {
            State = PartState.Removed;
            _nearSocket = false;
            if (!_isIsolatedHidden)
                SetGhostVisible(OwnerModel != null && OwnerModel.ShowGhostSockets, false);
            UpdateRemovedVisibility();
            RefreshHighlight();
            OwnerModel?.NotifyPartStateChanged(this);
        }

        public void Install()
        {
            State = PartState.Installed;
            _nearSocket = false;
            _installPulseTimer = 0.65f;
            SetGhostVisible(false);
            if (!_isIsolatedHidden)
            {
                if (_renderer != null) _renderer.enabled = true;
                if (_partCollider != null) _partCollider.enabled = true;
            }
            RefreshHighlight();
            OwnerModel?.NotifyPartStateChanged(this);
        }

        public void RefreshGhostVisibility()
        {
            if (_isIsolatedHidden) return;
            if (State == PartState.Removed)
                SetGhostVisible(OwnerModel != null && OwnerModel.ShowGhostSockets, false);
            else if (State == PartState.Installed)
                SetGhostVisible(false);
            UpdateRemovedVisibility();
        }

        private void UpdateRemovedVisibility()
        {
            if (_isIsolatedHidden) return;
            bool showRemoved = OwnerModel != null && OwnerModel.ShowRemovedPartsInTray;
            if (State == PartState.Removed)
            {
                if (_renderer != null) _renderer.enabled = showRemoved;
                if (_partCollider != null) _partCollider.enabled = showRemoved;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Vector3 targetExplodedLocal = AssembledLocalPos + ExplodeLocalDelta * _currentExplode;

            if (_ghostObject != null && _ghostObject.activeSelf)
            {
                _ghostObject.transform.localPosition = Vector3.Lerp(
                    _ghostObject.transform.localPosition, targetExplodedLocal, dt * 12f);
            }

            if (State == PartState.Installed)
            {
                transform.localPosition = Vector3.Lerp(transform.localPosition, targetExplodedLocal, dt * 10f);
                transform.localRotation = Quaternion.Slerp(transform.localRotation, AssembledLocalRot, dt * 10f);
                transform.localScale = Vector3.Lerp(transform.localScale, AssembledLocalScale, dt * 10f);
            }
            else if (State == PartState.Dragging)
            {
                transform.position = Vector3.Lerp(transform.position, _dragWorldTarget, dt * 18f);
                // Slight visual magnetic pull hint when close to socket
                if (_nearSocket)
                {
                    transform.position = Vector3.Lerp(transform.position, HomeWorldPosition, dt * 4f);
                }
            }
            else if (State == PartState.Removed)
            {
                Vector3 parkLocal = AssembledLocalPos + RemovedParkLocalOffset;
                transform.localPosition = Vector3.Lerp(transform.localPosition, parkLocal, dt * 8f);
                transform.localRotation = Quaternion.Slerp(transform.localRotation, AssembledLocalRot, dt * 8f);
            }

            if (_installPulseTimer > 0f)
            {
                _installPulseTimer -= dt;
                RefreshHighlight();
            }
        }

        private void RefreshHighlight()
        {
            if (_renderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(_mpb);

            Color emissive = Color.black;
            if (_installPulseTimer > 0f)
            {
                float k = Mathf.Sin((_installPulseTimer / 0.65f) * Mathf.PI);
                emissive = new Color(0.15f, 1.0f, 0.45f) * (k * 0.25f);
            }
            else if (State == PartState.Dragging)
            {
                emissive = _nearSocket
                    ? new Color(0.15f, 0.95f, 0.40f) * 0.18f
                    : new Color(0.15f, 0.72f, 1.0f) * 0.14f;
            }
            else if (_isSelected)
            {
                Color accent = Knowledge != null ? Knowledge.AccentColor : new Color(1f, 0.72f, 0.2f);
                emissive = accent * 0.08f;
            }
            else if (_isHovered)
            {
                emissive = new Color(0.22f, 0.82f, 1.0f) * 0.05f;
            }

            _mpb.SetColor(EmissiveFactorId, emissive);
            _mpb.SetColor(EmissionColorId, emissive);
            _renderer.SetPropertyBlock(_mpb);
        }

        private void OnDestroy()
        {
            if (_ghostObject != null) Destroy(_ghostObject);
        }
    }
}
