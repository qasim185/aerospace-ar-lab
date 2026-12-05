using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AerospaceShowcase
{
    public enum AerospaceModelKind
    {
        RaptorEngine,
        BabbageStation
    }

    public class AssemblyModelController : MonoBehaviour
    {
        public string ModelDisplayName = "Aerospace Model";
        public AerospaceModelKind ModelKind = AerospaceModelKind.RaptorEngine;
        public float ExplodeScale = 1.0f;

        [Range(0f, 1f)]
        [SerializeField] private float _explodeAmount;
        public float ExplodeAmount => _explodeAmount;

        public bool ShowGhostSockets { get; private set; } = true;
        public bool ShowRemovedPartsInTray { get; private set; } = false;

        public List<InteractablePart> Parts { get; private set; } = new List<InteractablePart>();
        public List<string> Subsystems { get; private set; } = new List<string>();

        public event Action<AssemblyModelController> OnAssemblyChanged;

        private bool _initialized;

        public int InstalledCount => Parts.Count(p => p.State == PartState.Installed);
        public int RemovedCount => Parts.Count(p => p.State == PartState.Removed);
        public int TotalCount => Parts.Count;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        public void InitializeIfNeeded()
        {
            if (_initialized) return;
            _initialized = true;

            PartKnowledgeDatabase.EnsureInitialized();
            Parts.Clear();
            Subsystems.Clear();

            var meshFilters = GetComponentsInChildren<MeshFilter>(true);
            if (meshFilters.Length == 0) return;

            // Compute model bounding center in this anchor's local space
            Bounds modelLocalBounds = new Bounds();
            bool hasBounds = false;
            foreach (var mf in meshFilters)
            {
                var r = mf.GetComponent<Renderer>();
                if (r == null || mf.sharedMesh == null) continue;
                Vector3 localCenter = transform.InverseTransformPoint(r.bounds.center);
                if (!hasBounds) { modelLocalBounds = new Bounds(localCenter, Vector3.zero); hasBounds = true; }
                else modelLocalBounds.Encapsulate(localCenter);
            }

            // Group parts by their immediate subsystem folder (child of model root)
            var subsystemSet = new HashSet<string>();
            var subsystemCenters = new Dictionary<string, Vector3>();
            var subsystemCounts = new Dictionary<string, int>();

            foreach (var mf in meshFilters)
            {
                if (mf.sharedMesh == null || mf.GetComponent<Renderer>() == null) continue;
                string sub = ResolveSubsystemName(mf.transform);
                subsystemSet.Add(sub);

                Vector3 c = transform.InverseTransformPoint(mf.GetComponent<Renderer>().bounds.center);
                if (!subsystemCenters.ContainsKey(sub))
                {
                    subsystemCenters[sub] = c;
                    subsystemCounts[sub] = 1;
                }
                else
                {
                    subsystemCenters[sub] += c;
                    subsystemCounts[sub]++;
                }
            }

            foreach (var key in subsystemCenters.Keys.ToList())
                subsystemCenters[key] /= Mathf.Max(1, subsystemCounts[key]);

            Subsystems = subsystemSet.OrderBy(s => s).ToList();

            // Attach InteractablePart and compute intelligent explosion vectors
            int idx = 0;
            foreach (var mf in meshFilters)
            {
                var r = mf.GetComponent<Renderer>();
                if (r == null || mf.sharedMesh == null) continue;

                string sub = ResolveSubsystemName(mf.transform);
                var knowledge = PartKnowledgeDatabase.GetKnowledge(mf.gameObject.name, sub, ModelDisplayName);

                var part = mf.gameObject.GetComponent<InteractablePart>();
                if (part == null) part = mf.gameObject.AddComponent<InteractablePart>();
                part.Initialize(this, sub, knowledge);

                Vector3 partCenterInAnchor = transform.InverseTransformPoint(r.bounds.center);
                Vector3 subCenterInAnchor = subsystemCenters[sub];
                Vector3 anchorExplodeVec = ComputeAnchorExplosionVector(
                    mf.gameObject.name, sub, partCenterInAnchor, subCenterInAnchor, modelLocalBounds.center, idx);

                // Convert explosion displacement from Anchor local space into the part's parent local space
                Vector3 worldDelta = transform.TransformVector(anchorExplodeVec * ExplodeScale);
                Vector3 parentLocalDelta = mf.transform.parent != null
                    ? mf.transform.parent.InverseTransformVector(worldDelta)
                    : worldDelta;
                part.ExplodeLocalDelta = parentLocalDelta;

                // Staging park offset off to the side
                Vector3 parkWorld = transform.TransformVector(
                    (anchorExplodeVec.normalized * 4.5f) + new Vector3(0f, 1.0f, 0f));
                part.RemovedParkLocalOffset = mf.transform.parent != null
                    ? mf.transform.parent.InverseTransformVector(parkWorld)
                    : parkWorld;

                Parts.Add(part);
                idx++;
            }

            // Sort parts cleanly by AssemblyOrder then Subsystem then DisplayName
            Parts = Parts
                .OrderBy(p => p.Knowledge.AssemblyOrder)
                .ThenBy(p => p.SubsystemRaw)
                .ThenBy(p => p.Knowledge.DisplayName)
                .ToList();
        }

        private string ResolveSubsystemName(Transform meshTransform)
        {
            // Hierarchy: Anchor (transform) -> ModelRoot (raptor/station) -> SubsystemFolder (01_...) -> PartMesh
            Transform cur = meshTransform;
            while (cur != null && cur.parent != null && cur.parent.parent != null && cur.parent.parent != transform)
            {
                cur = cur.parent;
            }
            if (cur != null && cur.parent != null && cur.parent.parent == transform)
                return cur.name;
            return "00_Core";
        }

        private Vector3 ComputeAnchorExplosionVector(
            string partName, string sub, Vector3 partCenter, Vector3 subCenter, Vector3 modelCenter, int idx)
        {
            if (ModelKind == AerospaceModelKind.BabbageStation)
            {
                // Station spine runs along Anchor X (because Station_Model is rotated 90 deg around Y, mapping local Z -> Anchor X)
                Vector3 rel = partCenter - modelCenter;

                // Custom tailored engineering cutaway offsets for all 11 Babbage Station modules
                switch (partName)
                {
                    case "Station_HabitatRing_Primary":        return new Vector3(-3.6f,  0.0f,  0.0f);
                    case "Station_Forward_HangarHub":          return new Vector3(-2.4f,  0.0f,  0.0f);
                    case "Station_SolarArray_Panels":          return new Vector3(-1.2f,  2.3f,  0.0f);
                    case "Station_HabitatRing_Secondary_01":   return new Vector3(-1.3f,  0.0f,  1.2f);
                    case "Station_SecondaryRing_SupportArms":  return new Vector3(-0.4f, -1.9f,  0.0f);
                    case "Station_HabitatRing_Secondary_02":   return new Vector3( 0.3f,  0.0f, -1.2f);
                    case "Station_CentralSpine_PrimaryArms":   return new Vector3( 0.0f,  0.0f,  0.0f); // Anchored core spine!
                    case "Station_StructuralFrames_Conduits":  return new Vector3( 0.0f,  2.1f, -0.8f);
                    case "Station_CargoModules_Triangular":    return new Vector3( 1.6f, -1.8f,  0.9f);
                    case "Station_ThermalRadiator_Fins":       return new Vector3( 2.8f,  1.6f,  0.0f);
                    case "Station_Aft_ReactorCore":            return new Vector3( 4.0f,  0.0f,  0.0f);
                    default:
                        return rel.normalized * 2.5f;
                }
            }
            else
            {
                // Raptor Engine: vertical thrust axis along Y, turbopump & actuators wrapped radially in XZ
                Vector3 relPart = partCenter - modelCenter;
                Vector3 relSub = subCenter - modelCenter;
                Vector3 radialPart = new Vector3(relPart.x, 0f, relPart.z);
                Vector3 radialSub = new Vector3(relSub.x, 0f, relSub.z);

                // Core vertical stack explodes cleanly along Y
                if (partName == "Core_Nozzle_Bell")           return new Vector3(0f, -2.4f, 0f);
                if (partName == "Core_MainCombustionChamber") return new Vector3(0f, -0.6f, 0f);
                if (partName == "Core_MainInjector_Manifold") return new Vector3(0f,  0.4f, 0f);
                if (partName == "LOX_Preburner")              return new Vector3(0f,  1.4f, 0f);
                if (partName == "LOX_Turbopump_Housing")      return new Vector3(0f,  2.4f, 0f);
                if (partName == "LOX_MainInlet_Duct")         return new Vector3(0f,  3.3f, 0f);

                if (sub.StartsWith("01_")) // Gimbal Thrust Mount -> lift straight up + tiny radial fan
                {
                    Vector3 r = radialPart.sqrMagnitude > 0.01f ? radialPart.normalized * 0.9f : Vector3.zero;
                    return new Vector3(r.x, 3.8f + relPart.y * 0.25f, r.z);
                }
                if (sub.StartsWith("02_")) // TVC Actuators -> push cleanly outward along +X/+Z
                {
                    Vector3 dir = radialPart.sqrMagnitude > 0.01f ? radialPart.normalized : Vector3.right;
                    return dir * 2.8f + new Vector3(0f, relPart.y * 0.18f, 0f);
                }
                if (sub.StartsWith("05_")) // CH4 Turbopump Assembly -> cohesive left shift (-X) + subtle vertical spread
                {
                    float ySpread = (partCenter.y - subCenter.y) * 0.65f;
                    return new Vector3(-2.6f, ySpread, (partCenter.z - subCenter.z) * 0.7f);
                }
                if (sub.StartsWith("06_")) // Propellant Main Ducts -> medium radial shell
                {
                    Vector3 dir = radialPart.sqrMagnitude > 0.01f ? radialPart.normalized : new Vector3(0.7f, 0f, 0.7f);
                    return dir * 2.1f + new Vector3(0f, relPart.y * 0.25f, 0f);
                }
                if (sub.StartsWith("07_")) // Valves & Actuators -> outer radial ring
                {
                    Vector3 dir = radialPart.sqrMagnitude > 0.01f ? radialPart.normalized : Vector3.forward;
                    return dir * 3.1f + new Vector3(0f, relPart.y * 0.28f, 0f);
                }
                // 08_Pneumatic_And_Instrumentation -> outermost crisp halo
                {
                    Vector3 dir = radialPart.sqrMagnitude > 0.01f ? radialPart.normalized : Vector3.back;
                    return dir * 3.8f + new Vector3(0f, relPart.y * 0.35f, 0f);
                }
            }
        }

        public void SetExplodeAmount(float amount)
        {
            _explodeAmount = Mathf.Clamp01(amount);
            for (int i = 0; i < Parts.Count; i++)
                Parts[i].SetExplodeProgress(_explodeAmount);
        }

        public void SetShowGhostSockets(bool show)
        {
            ShowGhostSockets = show;
            for (int i = 0; i < Parts.Count; i++)
                Parts[i].RefreshGhostVisibility();
        }

        public void SetShowRemovedInTray(bool show)
        {
            ShowRemovedPartsInTray = show;
            for (int i = 0; i < Parts.Count; i++)
                Parts[i].RefreshGhostVisibility();
        }

        public void RemovePart(InteractablePart part)
        {
            if (part != null && part.State != PartState.Removed)
                part.Remove();
        }

        public void InstallPart(InteractablePart part)
        {
            if (part != null && part.State != PartState.Installed)
                part.Install();
        }

        public void RemoveSubsystem(string subsystemRaw)
        {
            foreach (var p in Parts)
                if (p.SubsystemRaw == subsystemRaw && p.State != PartState.Removed)
                    p.Remove();
        }

        public void InstallSubsystem(string subsystemRaw)
        {
            foreach (var p in Parts)
                if (p.SubsystemRaw == subsystemRaw && p.State != PartState.Installed)
                    p.Install();
        }

        public void DisassembleAll()
        {
            foreach (var p in Parts) p.Remove();
        }

        public void InstallAll()
        {
            foreach (var p in Parts) p.Install();
        }

        public InteractablePart RemoveNextStep()
        {
            // Remove in reverse assembly order (outermost / highest AssemblyOrder first)
            var candidate = Parts.LastOrDefault(p => p.State == PartState.Installed);
            if (candidate != null) candidate.Remove();
            return candidate;
        }

        public InteractablePart InstallNextStep()
        {
            // Install in forward assembly order (lowest AssemblyOrder first)
            var candidate = Parts.FirstOrDefault(p => p.State == PartState.Removed);
            if (candidate != null) candidate.Install();
            return candidate;
        }

        public void IsolatePart(InteractablePart target)
        {
            foreach (var p in Parts)
                p.SetIsolatedHidden(target != null && p != target);
        }

        public void ClearIsolation()
        {
            foreach (var p in Parts)
                p.SetIsolatedHidden(false);
        }

        public void NotifyPartStateChanged(InteractablePart part)
        {
            OnAssemblyChanged?.Invoke(this);
        }
    }
}
