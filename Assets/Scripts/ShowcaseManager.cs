using System;
using UnityEngine;

namespace AerospaceShowcase
{
    public enum ShowcaseDisplayMode
    {
        RaptorOnly,
        StationOnly,
        SideBySide
    }

    public class ShowcaseManager : MonoBehaviour
    {
        public AssemblyModelController RaptorModel;
        public AssemblyModelController StationModel;
        public OrbitCameraController OrbitCamera;
        public PartInteractionController Interaction;
        public ARPlacementController ARPlacement;

        public ShowcaseDisplayMode DisplayMode { get; private set; } = ShowcaseDisplayMode.RaptorOnly;
        public AssemblyModelController ActiveModel =>
            DisplayMode == ShowcaseDisplayMode.StationOnly ? StationModel : RaptorModel;

        public event Action<ShowcaseDisplayMode> OnModeChanged;
        public event Action<float> OnExplodeChanged;

        private void Awake()
        {
            AutoWireReferences();
        }

        private void Start()
        {
            if (RaptorModel != null) RaptorModel.InitializeIfNeeded();
            if (StationModel != null) StationModel.InitializeIfNeeded();
            SetDisplayMode(ShowcaseDisplayMode.RaptorOnly);
        }

        public void AutoWireReferences()
        {
            if (OrbitCamera == null && Camera.main != null)
                OrbitCamera = Camera.main.GetComponent<OrbitCameraController>();

            if (RaptorModel == null)
            {
                var rObj = GameObject.Find("Raptor_Anchor");
                if (rObj != null) RaptorModel = rObj.GetComponent<AssemblyModelController>();
            }
            if (StationModel == null)
            {
                var sObj = GameObject.Find("Station_Anchor");
                if (sObj != null) StationModel = sObj.GetComponent<AssemblyModelController>();
            }
            if (Interaction == null) Interaction = GetComponent<PartInteractionController>();
            if (ARPlacement == null) ARPlacement = GetComponent<ARPlacementController>() ?? gameObject.AddComponent<ARPlacementController>();

            if (ARPlacement != null)
            {
                ARPlacement.Showcase = this;
                ARPlacement.OrbitCamera = OrbitCamera;
                ARPlacement.Interaction = Interaction;
            }

            if (Interaction != null)
            {
                Interaction.Showcase = this;
                Interaction.OrbitCamera = OrbitCamera;
                Interaction.ARPlacement = ARPlacement;
                Interaction.TargetCamera = Camera.main;
            }
        }

        public void SetDisplayMode(ShowcaseDisplayMode mode)
        {
            DisplayMode = mode;
            Interaction?.ClearIsolation();

            bool isAR = ARPlacement != null && ARPlacement.IsMobileARMode;

            if (mode == ShowcaseDisplayMode.RaptorOnly)
            {
                if (RaptorModel != null)
                {
                    RaptorModel.gameObject.SetActive(true);
                    if (!isAR) RaptorModel.transform.position = new Vector3(0f, 3.0f, 0f);
                }
                if (StationModel != null)
                    StationModel.gameObject.SetActive(false);

                if (isAR) ARPlacement.ApplySideBySideOffsets(false);
                else OrbitCamera?.ResetView(new Vector3(0f, 3.0f, 0f), 11.8f);

                if (RaptorModel != null && RaptorModel.Parts.Count > 0)
                    Interaction?.SelectPart(FindHeroPart(RaptorModel, "Core_MainCombustionChamber"));
            }
            else if (mode == ShowcaseDisplayMode.StationOnly)
            {
                if (RaptorModel != null)
                    RaptorModel.gameObject.SetActive(false);
                if (StationModel != null)
                {
                    StationModel.gameObject.SetActive(true);
                    if (!isAR) StationModel.transform.position = new Vector3(0f, 3.0f, 0f);
                }

                if (isAR) ARPlacement.ApplySideBySideOffsets(false);
                else OrbitCamera?.ResetView(new Vector3(0f, 3.0f, 0f), 12.6f);

                if (StationModel != null && StationModel.Parts.Count > 0)
                    Interaction?.SelectPart(FindHeroPart(StationModel, "Station_HabitatRing_Primary"));
            }
            else // SideBySide
            {
                if (RaptorModel != null)
                {
                    RaptorModel.gameObject.SetActive(true);
                    if (!isAR) RaptorModel.transform.position = new Vector3(-5.2f, 3.0f, 0f);
                }
                if (StationModel != null)
                {
                    StationModel.gameObject.SetActive(true);
                    if (!isAR) StationModel.transform.position = new Vector3(4.8f, 3.0f, 0f);
                }

                if (isAR) ARPlacement.ApplySideBySideOffsets(true);
                else OrbitCamera?.ResetView(new Vector3(0f, 3.0f, 0f), 20.5f);
            }

            OnModeChanged?.Invoke(DisplayMode);
            if (ActiveModel != null) OnExplodeChanged?.Invoke(ActiveModel.ExplodeAmount);
        }

        private InteractablePart FindHeroPart(AssemblyModelController model, string preferredName)
        {
            foreach (var p in model.Parts)
                if (p.gameObject.name == preferredName) return p;
            return model.Parts.Count > 0 ? model.Parts[0] : null;
        }

        public void SetExplodeAmount(float amount)
        {
            amount = Mathf.Clamp01(amount);
            if (DisplayMode == ShowcaseDisplayMode.SideBySide)
            {
                RaptorModel?.SetExplodeAmount(amount);
                StationModel?.SetExplodeAmount(amount);
            }
            else
            {
                ActiveModel?.SetExplodeAmount(amount);
            }
            OnExplodeChanged?.Invoke(amount);
        }

        public void SetShowGhosts(bool show)
        {
            RaptorModel?.SetShowGhostSockets(show);
            StationModel?.SetShowGhostSockets(show);
        }
    }
}
