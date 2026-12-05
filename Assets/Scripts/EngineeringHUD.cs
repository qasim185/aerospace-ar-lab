using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace AerospaceShowcase
{
    public class EngineeringHUD : MonoBehaviour
    {
        public ShowcaseManager Showcase;
        public PartInteractionController Interaction;
        public OrbitCameraController OrbitCamera;
        public ARPlacementController ARPlacement;

        private Font _font;
        private Canvas _canvas;

        // Top Bar controls
        private Button _btnRaptor, _btnStation, _btnBoth, _btnGranularity, _btnPlanes, _btnHideUI;
        private Text _txtProgress, _txtGranularity, _txtPlanes, _txtHideUI;

        // AR Status Pill
        private Text _txtARStatus;

        // Panels
        private GameObject _leftPanel;
        private GameObject _rightPanel;
        private Transform _partListContent;
        private readonly List<PartRowUI> _partRows = new List<PartRowUI>();

        // Right Knowledge Panel
        private Text _txtPartTitle, _txtPartSubsystem, _txtPartStatus;
        private Image _imgPartAccent;
        private Button _btnRemoveSelected, _btnInstallSelected, _btnIsolate, _btnFocus;
        private Text _txtIsolateLabel;
        private Text _txtKnowledgeBody;

        // Bottom Dock
        private Slider _explodeSlider;
        private Text _txtExplodePct;
        private Button _btnAutoSpin, _btnGhosts;
        private Text _txtAutoSpin, _txtGhosts;
        private bool _showGhosts = true;
        private bool _suppressSliderCallback;
        private bool _panelsHidden;

        // Toast & Hover Tooltip
        private GameObject _toastObj;
        private Text _txtToast;
        private float _toastTimer;
        private GameObject _hoverTooltipObj;
        private RectTransform _hoverTooltipRect;
        private Text _txtHoverTooltip;

        private class PartRowUI
        {
            public InteractablePart Part;
            public Image StatusDot;
            public Image RowBg;
            public Text Label;
        }

        // Theme palette
        private static readonly Color BgDark = new Color(0.055f, 0.075f, 0.115f, 0.84f);
        private static readonly Color BgCard = new Color(0.085f, 0.115f, 0.175f, 0.88f);
        private static readonly Color BtnNormal = new Color(0.13f, 0.18f, 0.27f, 0.94f);
        private static readonly Color BtnActive = new Color(0.12f, 0.54f, 0.78f, 1.00f);
        private static readonly Color BtnDanger = new Color(0.65f, 0.22f, 0.26f, 0.95f);
        private static readonly Color BtnSuccess = new Color(0.14f, 0.56f, 0.36f, 0.95f);
        private static readonly Color AccentCyan = new Color(0.24f, 0.84f, 1.00f, 1.00f);
        private static readonly Color TextPrimary = new Color(0.94f, 0.97f, 1.00f, 1.00f);
        private static readonly Color TextMuted = new Color(0.66f, 0.76f, 0.88f, 1.00f);

        private void Start()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (Showcase == null) Showcase = FindAnyObjectByType<ShowcaseManager>();
            if (Interaction == null) Interaction = FindAnyObjectByType<PartInteractionController>();
            if (OrbitCamera == null) OrbitCamera = FindAnyObjectByType<OrbitCameraController>();
            if (ARPlacement == null) ARPlacement = FindAnyObjectByType<ARPlacementController>();

            EnsureEventSystem();
            BuildCanvas();

            if (Showcase != null)
            {
                Showcase.OnModeChanged += HandleModeChanged;
                Showcase.OnExplodeChanged += HandleExplodeChanged;
                if (Showcase.RaptorModel != null) Showcase.RaptorModel.OnAssemblyChanged += HandleAssemblyChanged;
                if (Showcase.StationModel != null) Showcase.StationModel.OnAssemblyChanged += HandleAssemblyChanged;
            }
            if (Interaction != null)
            {
                Interaction.OnSelectionChanged += HandleSelectionChanged;
                Interaction.OnHoverChanged += HandleHoverChanged;
                Interaction.OnToastMessage += ShowToast;
            }
            if (ARPlacement != null)
            {
                ARPlacement.OnStatusChanged += HandleARStatusChanged;
                HandleARStatusChanged(ARPlacement.ARStatusText);
            }

            RefreshAllUI();
        }

        private void OnDestroy()
        {
            if (Showcase != null)
            {
                Showcase.OnModeChanged -= HandleModeChanged;
                Showcase.OnExplodeChanged -= HandleExplodeChanged;
                if (Showcase.RaptorModel != null) Showcase.RaptorModel.OnAssemblyChanged -= HandleAssemblyChanged;
                if (Showcase.StationModel != null) Showcase.StationModel.OnAssemblyChanged -= HandleAssemblyChanged;
            }
            if (Interaction != null)
            {
                Interaction.OnSelectionChanged -= HandleSelectionChanged;
                Interaction.OnHoverChanged -= HandleHoverChanged;
                Interaction.OnToastMessage -= ShowToast;
            }
            if (ARPlacement != null)
            {
                ARPlacement.OnStatusChanged -= HandleARStatusChanged;
            }
        }

        private void EnsureEventSystem()
        {
            var es = FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                var esObj = new GameObject("EventSystem");
                es = esObj.AddComponent<EventSystem>();
                esObj.AddComponent<InputSystemUIInputModule>();
            }
            else if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                var legacy = es.GetComponent<StandaloneInputModule>();
                if (legacy != null) Destroy(legacy);
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private void BuildCanvas()
        {
            var canvasObj = new GameObject("Aerospace_HUD_Canvas");
            canvasObj.transform.SetParent(transform, false);
            _canvas = canvasObj.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            BuildTopBar(canvasObj.transform);
            BuildARStatusPill(canvasObj.transform);
            BuildLeftPartsPanel(canvasObj.transform);
            BuildRightKnowledgePanel(canvasObj.transform);
            BuildBottomControlDock(canvasObj.transform);
            BuildHoverTooltip(canvasObj.transform);
            BuildToastBanner(canvasObj.transform);
        }

        private void BuildTopBar(Transform parent)
        {
            var bar = CreatePanel("TopBar", parent, BgDark);
            var rt = bar.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, 58f);
            rt.anchoredPosition = Vector2.zero;

            var hlg = bar.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(16, 16, 8, 8);
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            var title = CreateText("Title", bar.transform, "AEROSPACE AR LAB", 18, FontStyle.Bold, AccentCyan);
            AddLayoutElement(title.gameObject, 205f, 40f);

            _btnRaptor = CreateButton("BtnRaptor", bar.transform, "RAPTOR ENGINE", 148f, 38f, BtnActive,
                () => Showcase?.SetDisplayMode(ShowcaseDisplayMode.RaptorOnly));
            _btnStation = CreateButton("BtnStation", bar.transform, "BABBAGE STATION", 162f, 38f, BtnNormal,
                () => Showcase?.SetDisplayMode(ShowcaseDisplayMode.StationOnly));
            _btnBoth = CreateButton("BtnBoth", bar.transform, "SIDE BY SIDE", 125f, 38f, BtnNormal,
                () => Showcase?.SetDisplayMode(ShowcaseDisplayMode.SideBySide));

            // Spacer
            var spacer = new GameObject("Spacer");
            spacer.transform.SetParent(bar.transform, false);
            var spLe = spacer.AddComponent<LayoutElement>();
            spLe.flexibleWidth = 1f;

            _txtProgress = CreateText("Progress", bar.transform, "INSTALLED: -- / --", 14, FontStyle.Bold, TextPrimary);
            _txtProgress.alignment = TextAnchor.MiddleCenter;
            AddLayoutElement(_txtProgress.gameObject, 175f, 38f);

            _btnGranularity = CreateButton("BtnGranularity", bar.transform, "PICK: PART", 125f, 38f, BtnNormal, ToggleGranularity);
            _txtGranularity = _btnGranularity.GetComponentInChildren<Text>();

            CreateButton("BtnRePlace", bar.transform, "RE-PLACE AR", 125f, 38f, BtnActive, () =>
            {
                ARPlacement?.BeginScanningForPlacement();
                ShowToast("Move phone to scan surface, then tap to place");
            });

            CreateButton("BtnFloatHere", bar.transform, "FLOAT HERE", 120f, 38f, BtnSuccess, () =>
            {
                ARPlacement?.FloatInFrontOfCamera();
                ShowToast("Placed model in front of camera");
            });

            _btnPlanes = CreateButton("BtnPlanes", bar.transform, "PLANES: ON", 115f, 38f, BtnNormal, () =>
            {
                if (ARPlacement == null) return;
                ARPlacement.TogglePlanesVisible();
                _txtPlanes.text = ARPlacement.ShowPlanes ? "PLANES: ON" : "PLANES: OFF";
                _btnPlanes.GetComponent<Image>().color = ARPlacement.ShowPlanes ? BtnActive : BtnNormal;
            });
            _txtPlanes = _btnPlanes.GetComponentInChildren<Text>();

            _btnHideUI = CreateButton("BtnHideUI", bar.transform, "HIDE PANELS", 118f, 38f, BtnNormal, ToggleSidePanels);
            _txtHideUI = _btnHideUI.GetComponentInChildren<Text>();
        }

        private void BuildARStatusPill(Transform parent)
        {
            var pill = CreatePanel("ARStatusPill", parent, new Color(0.05f, 0.12f, 0.20f, 0.85f));
            var rt = pill.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(640f, 30f);
            rt.anchoredPosition = new Vector2(0f, -64f);
            pill.GetComponent<Image>().raycastTarget = false;

            _txtARStatus = CreateText("ARStatusTxt", pill.transform, "INITIALIZING AR...", 12, FontStyle.Bold, AccentCyan);
            _txtARStatus.alignment = TextAnchor.MiddleCenter;
            _txtARStatus.raycastTarget = false;
            var trt = _txtARStatus.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(10f, 2f);
            trt.offsetMax = new Vector2(-10f, -2f);
        }

        private void BuildLeftPartsPanel(Transform parent)
        {
            _leftPanel = CreatePanel("LeftPartsPanel", parent, BgDark);
            var rt = _leftPanel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.offsetMin = new Vector2(14f, 102f);
            rt.offsetMax = new Vector2(334f, -72f);

            var vlg = _leftPanel.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 12, 12);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            var hdr = CreateText("PartsHeader", _leftPanel.transform, "PARTS & ASSEMBLY ORDER", 15, FontStyle.Bold, AccentCyan);
            AddLayoutElement(hdr.gameObject, 0f, 24f);

            var stepRow = CreateRow("StepRow", _leftPanel.transform, 34f, 6f);
            CreateButton("BtnRemStep", stepRow.transform, "- REMOVE STEP", 0f, 32f, BtnDanger, () =>
            {
                var p = Showcase?.ActiveModel?.RemoveNextStep();
                if (p != null) { Interaction?.SelectPart(p); ShowToast("Removed Step: " + p.Knowledge.DisplayName); }
            }, flexWidth: 1f);
            CreateButton("BtnInstStep", stepRow.transform, "+ INSTALL STEP", 0f, 32f, BtnSuccess, () =>
            {
                var p = Showcase?.ActiveModel?.InstallNextStep();
                if (p != null) { Interaction?.SelectPart(p); ShowToast("Installed Step: " + p.Knowledge.DisplayName); }
            }, flexWidth: 1f);

            var bulkRow = CreateRow("BulkRow", _leftPanel.transform, 32f, 6f);
            CreateButton("BtnInstAll", bulkRow.transform, "INSTALL ALL", 0f, 30f, BtnNormal, () =>
            {
                Showcase?.ActiveModel?.InstallAll();
                ShowToast("All parts installed");
            }, flexWidth: 1f);
            CreateButton("BtnDisAll", bulkRow.transform, "DISASSEMBLE", 0f, 30f, BtnNormal, () =>
            {
                Showcase?.ActiveModel?.DisassembleAll();
                ShowToast("Disassembled — tap cyan ghost sockets or + Install Step");
            }, flexWidth: 1f);

            var scroll = CreateScrollView("PartsScroll", _leftPanel.transform, out _partListContent);
            var scrollLe = scroll.AddComponent<LayoutElement>();
            scrollLe.flexibleHeight = 1f;
        }

        private void BuildRightKnowledgePanel(Transform parent)
        {
            _rightPanel = CreatePanel("RightKnowledgePanel", parent, BgDark);
            var rt = _rightPanel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.offsetMin = new Vector2(-374f, 102f);
            rt.offsetMax = new Vector2(-14f, -72f);

            var vlg = _rightPanel.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 12, 12);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            var hdr = CreateText("KnowHeader", _rightPanel.transform, "ENGINEERING KNOWLEDGE INSPECTOR", 14, FontStyle.Bold, AccentCyan);
            AddLayoutElement(hdr.gameObject, 0f, 22f);

            var accentObj = new GameObject("AccentBar");
            accentObj.transform.SetParent(_rightPanel.transform, false);
            _imgPartAccent = accentObj.AddComponent<Image>();
            _imgPartAccent.color = AccentCyan;
            AddLayoutElement(accentObj, 0f, 4f);

            _txtPartTitle = CreateText("PartTitle", _rightPanel.transform, "Tap any part to inspect", 18, FontStyle.Bold, TextPrimary);
            _txtPartTitle.horizontalOverflow = HorizontalWrapMode.Wrap;
            _txtPartTitle.verticalOverflow = VerticalWrapMode.Overflow;
            AddLayoutElement(_txtPartTitle.gameObject, 0f, 46f);

            _txtPartSubsystem = CreateText("PartSub", _rightPanel.transform, "Subsystem · Category", 13, FontStyle.Bold, AccentCyan);
            _txtPartSubsystem.resizeTextForBestFit = true;
            _txtPartSubsystem.resizeTextMinSize = 10;
            _txtPartSubsystem.resizeTextMaxSize = 13;
            AddLayoutElement(_txtPartSubsystem.gameObject, 0f, 20f);

            _txtPartStatus = CreateText("PartStatus", _rightPanel.transform, "STATUS: INSTALLED", 13, FontStyle.Bold, new Color(0.32f, 0.95f, 0.55f));
            AddLayoutElement(_txtPartStatus.gameObject, 0f, 20f);

            var actRow1 = CreateRow("ActRow1", _rightPanel.transform, 34f, 6f);
            _btnRemoveSelected = CreateButton("BtnRemoveSel", actRow1.transform, "REMOVE PART", 0f, 32f, BtnDanger,
                () => Interaction?.RemoveSelected(), flexWidth: 1f);
            _btnInstallSelected = CreateButton("BtnInstallSel", actRow1.transform, "INSTALL PART", 0f, 32f, BtnSuccess,
                () => Interaction?.InstallSelected(), flexWidth: 1f);

            var actRow2 = CreateRow("ActRow2", _rightPanel.transform, 32f, 6f);
            _btnIsolate = CreateButton("BtnIsolate", actRow2.transform, "ISOLATE PART", 0f, 30f, BtnNormal, () =>
            {
                Interaction?.ToggleIsolateSelected();
                RefreshSelectionPanel();
            }, flexWidth: 1f);
            _txtIsolateLabel = _btnIsolate.GetComponentInChildren<Text>();
            _btnFocus = CreateButton("BtnFocus", actRow2.transform, "RESET SCALE", 0f, 30f, BtnNormal, () =>
            {
                ARPlacement?.ResetARScaleAndRotation();
            }, flexWidth: 1f);

            var scroll = CreateScrollView("KnowledgeScroll", _rightPanel.transform, out var content);
            var scrollLe = scroll.AddComponent<LayoutElement>();
            scrollLe.flexibleHeight = 1f;

            _txtKnowledgeBody = CreateText("KnowledgeText", content, "Tap any 3D component in AR to inspect its engineering role, specifications, operating limits, and assembly sequence.", 14, FontStyle.Normal, TextPrimary);
            _txtKnowledgeBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            _txtKnowledgeBody.verticalOverflow = VerticalWrapMode.Overflow;
            _txtKnowledgeBody.lineSpacing = 1.2f;
            var csf = _txtKnowledgeBody.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        private void BuildBottomControlDock(Transform parent)
        {
            var dock = CreatePanel("BottomDock", parent, BgDark);
            var rt = dock.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(880f, 84f);
            rt.anchoredPosition = new Vector2(0f, 12f);

            var vlg = dock.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 8, 6);
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            var topRow = CreateRow("DockTopRow", dock.transform, 38f, 8f);

            var expLbl = CreateText("ExpLbl", topRow.transform, "EXPLODED VIEW", 13, FontStyle.Bold, AccentCyan);
            AddLayoutElement(expLbl.gameObject, 122f, 34f);

            _explodeSlider = CreateSlider("ExplodeSlider", topRow.transform);
            AddLayoutElement(_explodeSlider.gameObject, 195f, 26f);
            _explodeSlider.onValueChanged.AddListener(val =>
            {
                if (_suppressSliderCallback) return;
                Showcase?.SetExplodeAmount(val);
            });

            _txtExplodePct = CreateText("ExpPct", topRow.transform, "0%", 14, FontStyle.Bold, TextPrimary);
            _txtExplodePct.alignment = TextAnchor.MiddleCenter;
            AddLayoutElement(_txtExplodePct.gameObject, 46f, 34f);

            CreateButton("Btn0", topRow.transform, "0%", 48f, 32f, BtnNormal, () => Showcase?.SetExplodeAmount(0f));
            CreateButton("Btn50", topRow.transform, "50%", 52f, 32f, BtnNormal, () => Showcase?.SetExplodeAmount(0.5f));
            CreateButton("Btn100", topRow.transform, "100%", 58f, 32f, BtnNormal, () => Showcase?.SetExplodeAmount(1.0f));

            CreateButton("BtnReset", topRow.transform, "RESET VIEW", 104f, 32f, BtnNormal, () =>
            {
                if (ARPlacement != null && ARPlacement.IsMobileARMode) ARPlacement.ResetARScaleAndRotation();
                else OrbitCamera?.ResetView();
            });

            _btnAutoSpin = CreateButton("BtnSpin", topRow.transform, "SPIN: OFF", 92f, 32f, BtnNormal, () =>
            {
                if (OrbitCamera == null) return;
                OrbitCamera.AutoSpin = !OrbitCamera.AutoSpin;
                _txtAutoSpin.text = OrbitCamera.AutoSpin ? "SPIN: ON" : "SPIN: OFF";
                _btnAutoSpin.GetComponent<Image>().color = OrbitCamera.AutoSpin ? BtnActive : BtnNormal;
            });
            _txtAutoSpin = _btnAutoSpin.GetComponentInChildren<Text>();

            _btnGhosts = CreateButton("BtnGhosts", topRow.transform, "GHOSTS: ON", 102f, 32f, BtnActive, () =>
            {
                _showGhosts = !_showGhosts;
                Showcase?.SetShowGhosts(_showGhosts);
                _txtGhosts.text = _showGhosts ? "GHOSTS: ON" : "GHOSTS: OFF";
                _btnGhosts.GetComponent<Image>().color = _showGhosts ? BtnActive : BtnNormal;
            });
            _txtGhosts = _btnGhosts.GetComponentInChildren<Text>();

            var hint = CreateText(
                "ControlsHint", dock.transform,
                "AR CONTROLS: Scan Table/Floor & Tap to Place · Walk 360° Around Model · Tap Part=Inspect · Drag Part=Remove/Snap-Install · 2-Finger Pinch=Scale · Drag Empty=Rotate",
                11, FontStyle.Normal, TextMuted);
            hint.alignment = TextAnchor.MiddleCenter;
            AddLayoutElement(hint.gameObject, 0f, 20f);
        }

        private void BuildHoverTooltip(Transform parent)
        {
            _hoverTooltipObj = CreatePanel("HoverTooltip", parent, new Color(0.05f, 0.09f, 0.15f, 0.92f));
            _hoverTooltipRect = _hoverTooltipObj.GetComponent<RectTransform>();
            _hoverTooltipRect.anchorMin = Vector2.zero;
            _hoverTooltipRect.anchorMax = Vector2.zero;
            _hoverTooltipRect.pivot = new Vector2(0f, 0f);
            _hoverTooltipRect.sizeDelta = new Vector2(290f, 44f);
            _hoverTooltipObj.GetComponent<Image>().raycastTarget = false;

            _txtHoverTooltip = CreateText("TooltipTxt", _hoverTooltipObj.transform, "", 13, FontStyle.Bold, TextPrimary);
            _txtHoverTooltip.raycastTarget = false;
            var trt = _txtHoverTooltip.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(10f, 4f);
            trt.offsetMax = new Vector2(-10f, -4f);

            _hoverTooltipObj.SetActive(false);
        }

        private void BuildToastBanner(Transform parent)
        {
            _toastObj = CreatePanel("ToastBanner", parent, new Color(0.08f, 0.24f, 0.36f, 0.94f));
            var rt = _toastObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(640f, 36f);
            rt.anchoredPosition = new Vector2(0f, -100f);
            _toastObj.GetComponent<Image>().raycastTarget = false;

            _txtToast = CreateText("ToastTxt", _toastObj.transform, "", 13, FontStyle.Bold, TextPrimary);
            _txtToast.alignment = TextAnchor.MiddleCenter;
            _txtToast.raycastTarget = false;
            var trt = _txtToast.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(12f, 2f);
            trt.offsetMax = new Vector2(-12f, -2f);

            _toastObj.SetActive(false);
        }

        private void Update()
        {
            if (Interaction != null && _hoverTooltipObj != null && _hoverTooltipObj.activeSelf && Interaction.HoveredPart != null)
            {
                Vector2 pos = UnityEngine.InputSystem.Mouse.current != null
                    ? UnityEngine.InputSystem.Mouse.current.position.ReadValue()
                    : Vector2.zero;
                _hoverTooltipRect.position = pos + new Vector2(18f, 16f);
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f && _toastObj != null) _toastObj.SetActive(false);
            }
        }

        private void ToggleSidePanels()
        {
            _panelsHidden = !_panelsHidden;
            if (_leftPanel != null) _leftPanel.SetActive(!_panelsHidden);
            if (_rightPanel != null) _rightPanel.SetActive(!_panelsHidden);
            if (_txtHideUI != null) _txtHideUI.text = _panelsHidden ? "SHOW PANELS" : "HIDE PANELS";
            if (_btnHideUI != null) _btnHideUI.GetComponent<Image>().color = _panelsHidden ? BtnActive : BtnNormal;
        }

        private void ToggleGranularity()
        {
            if (Interaction == null) return;
            Interaction.Granularity = Interaction.Granularity == PickGranularity.IndividualPart
                ? PickGranularity.WholeSubsystem
                : PickGranularity.IndividualPart;
            _txtGranularity.text = Interaction.Granularity == PickGranularity.IndividualPart
                ? "PICK: PART"
                : "PICK: SUBSYSTEM";
            ShowToast("Pick Mode: " + (Interaction.Granularity == PickGranularity.IndividualPart
                ? "Individual Parts"
                : "Whole Subsystems"));
        }

        private void HandleARStatusChanged(string msg)
        {
            if (_txtARStatus != null) _txtARStatus.text = msg;
        }

        private void HandleModeChanged(ShowcaseDisplayMode mode)
        {
            if (_btnRaptor != null) _btnRaptor.GetComponent<Image>().color = mode == ShowcaseDisplayMode.RaptorOnly ? BtnActive : BtnNormal;
            if (_btnStation != null) _btnStation.GetComponent<Image>().color = mode == ShowcaseDisplayMode.StationOnly ? BtnActive : BtnNormal;
            if (_btnBoth != null) _btnBoth.GetComponent<Image>().color = mode == ShowcaseDisplayMode.SideBySide ? BtnActive : BtnNormal;
            RebuildPartsList();
            RefreshProgress();
            RefreshSelectionPanel();
        }

        private void HandleExplodeChanged(float val)
        {
            _suppressSliderCallback = true;
            if (_explodeSlider != null) _explodeSlider.value = val;
            if (_txtExplodePct != null) _txtExplodePct.text = Mathf.RoundToInt(val * 100f) + "%";
            _suppressSliderCallback = false;
        }

        private void HandleAssemblyChanged(AssemblyModelController model)
        {
            RefreshProgress();
            RefreshPartRowStatuses();
            RefreshSelectionPanel();
        }

        private void HandleSelectionChanged(InteractablePart part)
        {
            RefreshPartRowStatuses();
            RefreshSelectionPanel();
        }

        private void HandleHoverChanged(InteractablePart part)
        {
            if (_hoverTooltipObj == null) return;
            if (part == null)
            {
                _hoverTooltipObj.SetActive(false);
            }
            else
            {
                _hoverTooltipObj.SetActive(true);
                string status = part.State == PartState.Removed ? " [REMOVED — TAP TO INSTALL]" : "";
                _txtHoverTooltip.text = part.Knowledge.DisplayName + status;
            }
        }

        private void ShowToast(string msg)
        {
            if (_toastObj == null || _txtToast == null) return;
            _txtToast.text = msg;
            _toastObj.SetActive(true);
            _toastTimer = 3.2f;
        }

        private void RefreshAllUI()
        {
            if (Showcase != null) HandleModeChanged(Showcase.DisplayMode);
            if (Showcase != null && Showcase.ActiveModel != null) HandleExplodeChanged(Showcase.ActiveModel.ExplodeAmount);
        }

        private void RefreshProgress()
        {
            if (_txtProgress == null || Showcase == null || Showcase.ActiveModel == null) return;
            var m = Showcase.ActiveModel;
            _txtProgress.text = string.Format("INSTALLED: {0} / {1}", m.InstalledCount, m.TotalCount);
        }

        private void RebuildPartsList()
        {
            if (_partListContent == null || Showcase == null || Showcase.ActiveModel == null) return;

            for (int i = _partListContent.childCount - 1; i >= 0; i--)
                Destroy(_partListContent.GetChild(i).gameObject);
            _partRows.Clear();

            var model = Showcase.ActiveModel;
            foreach (var sub in model.Subsystems)
            {
                string subNice = PartKnowledgeDatabase.FormatSubsystem(sub);
                Color subCol = PartKnowledgeDatabase.GetSubsystemColor(sub);

                var subHeader = CreateRow("Sub_" + sub, _partListContent, 28f, 4f);
                var subBg = subHeader.AddComponent<Image>();
                subBg.color = new Color(subCol.r * 0.22f, subCol.g * 0.22f, subCol.b * 0.22f, 0.92f);

                var subLbl = CreateText("SubLbl", subHeader.transform, " " + subNice, 12, FontStyle.Bold, subCol);
                AddLayoutElement(subLbl.gameObject, 0f, 24f, flexWidth: 1f);

                string capturedSub = sub;
                CreateButton("SubRmv", subHeader.transform, "RMV", 42f, 22f, BtnDanger, () =>
                {
                    model.RemoveSubsystem(capturedSub);
                    ShowToast("Removed Subsystem: " + subNice);
                }, fontSize: 10);
                CreateButton("SubInst", subHeader.transform, "INS", 40f, 22f, BtnSuccess, () =>
                {
                    model.InstallSubsystem(capturedSub);
                    ShowToast("Installed Subsystem: " + subNice);
                }, fontSize: 10);

                foreach (var part in model.Parts)
                {
                    if (part.SubsystemRaw != sub) continue;
                    CreatePartRow(part);
                }
            }

            RefreshPartRowStatuses();
        }

        private void CreatePartRow(InteractablePart part)
        {
            var rowObj = new GameObject("Row_" + part.gameObject.name);
            rowObj.transform.SetParent(_partListContent, false);
            var bg = rowObj.AddComponent<Image>();
            bg.color = BgCard;

            var hlg = rowObj.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(8, 6, 4, 4);
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            AddLayoutElement(rowObj, 0f, 28f);

            var dotObj = new GameObject("Dot");
            dotObj.transform.SetParent(rowObj.transform, false);
            var dotImg = dotObj.AddComponent<Image>();
            dotImg.color = new Color(0.25f, 0.92f, 0.55f);
            AddLayoutElement(dotObj, 10f, 10f);

            var lbl = CreateText("Lbl", rowObj.transform, part.Knowledge.DisplayName, 12, FontStyle.Normal, TextPrimary);
            AddLayoutElement(lbl.gameObject, 0f, 22f, flexWidth: 1f);

            var btn = rowObj.AddComponent<Button>();
            btn.targetGraphic = bg;
            InteractablePart captured = part;
            btn.onClick.AddListener(() => Interaction?.SelectPart(captured, focusCamera: true));

            _partRows.Add(new PartRowUI
            {
                Part = part,
                StatusDot = dotImg,
                RowBg = bg,
                Label = lbl
            });
        }

        private void RefreshPartRowStatuses()
        {
            var sel = Interaction != null ? Interaction.SelectedPart : null;
            foreach (var r in _partRows)
            {
                if (r.Part == null) continue;
                bool installed = r.Part.State == PartState.Installed;
                r.StatusDot.color = installed
                    ? new Color(0.24f, 0.92f, 0.55f)
                    : new Color(0.24f, 0.80f, 1.00f, 0.45f);
                r.RowBg.color = (r.Part == sel)
                    ? new Color(0.14f, 0.42f, 0.62f, 0.95f)
                    : BgCard;
                r.Label.color = installed ? TextPrimary : TextMuted;
            }
        }

        private void RefreshSelectionPanel()
        {
            var p = Interaction != null ? Interaction.SelectedPart : null;
            if (p == null || p.Knowledge == null)
            {
                if (_txtPartTitle != null) _txtPartTitle.text = "Tap any part to inspect";
                if (_txtPartSubsystem != null) _txtPartSubsystem.text = "Tap a 3D Component in AR";
                if (_txtPartStatus != null) _txtPartStatus.text = "";
                if (_txtKnowledgeBody != null)
                    _txtKnowledgeBody.text = "Tap any module on the SpaceX Raptor Engine or Babbage Space Station to inspect its engineering role, specifications, and assembly steps.";
                return;
            }

            var k = p.Knowledge;
            _txtPartTitle.text = k.DisplayName;
            _txtPartSubsystem.text = k.Subsystem + "  ·  " + k.Category;
            _imgPartAccent.color = k.AccentColor;

            bool installed = p.State == PartState.Installed;
            _txtPartStatus.text = installed
                ? "● STATUS: INSTALLED IN ASSEMBLY"
                : "◌ STATUS: REMOVED (TAP CYAN GHOST SOCKET OR INSTALL)";
            _txtPartStatus.color = installed
                ? new Color(0.28f, 0.95f, 0.55f)
                : AccentCyan;

            if (_txtIsolateLabel != null)
                _txtIsolateLabel.text = (Interaction != null && Interaction.IsIsolated) ? "SHOW ALL" : "ISOLATE PART";

            _txtKnowledgeBody.text =
                "<b>FUNCTION & OVERVIEW</b>\n" + k.RoleSummary + "\n\n" +
                "<b>TECHNICAL SPECIFICATIONS</b>\n" + k.TechnicalSpecs + "\n\n" +
                "<b>OPERATING CONDITIONS</b>\n" + k.OperatingConditions + "\n\n" +
                "<b>ASSEMBLY SEQUENCE (STEP #" + k.AssemblyOrder + ")</b>\n" + k.AssemblyNotes;
        }

        // ==================== UI FACTORY HELPERS ====================
        private GameObject CreatePanel(string name, Transform parent, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var img = go.AddComponent<Image>();
            img.color = col;
            return go;
        }

        private GameObject CreateRow(string name, Transform parent, float height, float spacing)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var hlg = go.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            AddLayoutElement(go, 0f, height);
            return go;
        }

        private Text CreateText(string name, Transform parent, string text, int size, FontStyle style, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = col;
            t.supportRichText = true;
            t.alignment = TextAnchor.MiddleLeft;
            return t;
        }

        private Button CreateButton(string name, Transform parent, string label, float width, float height, Color bgColor,
            UnityEngine.Events.UnityAction onClick, float flexWidth = 0f, int fontSize = 12)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var img = go.AddComponent<Image>();
            img.color = bgColor;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            AddLayoutElement(go, width, height, flexWidth);

            var txt = CreateText("Text", go.transform, label, fontSize, FontStyle.Bold, TextPrimary);
            txt.alignment = TextAnchor.MiddleCenter;
            var trt = txt.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(4f, 2f);
            trt.offsetMax = new Vector2(-4f, -2f);
            return btn;
        }

        private Slider CreateSlider(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var slider = go.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0f;

            var bg = CreatePanel("Background", go.transform, new Color(0.16f, 0.22f, 0.32f, 1f));
            var bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.32f);
            bgRt.anchorMax = new Vector2(1f, 0.68f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            var fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(go.transform, false);
            var faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.32f);
            faRt.anchorMax = new Vector2(1f, 0.68f);
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;

            var fill = CreatePanel("Fill", fillArea.transform, AccentCyan);
            var fillRt = fill.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            var handleArea = new GameObject("HandleSlideArea");
            handleArea.transform.SetParent(go.transform, false);
            var haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(8f, 0f);
            haRt.offsetMax = new Vector2(-8f, 0f);

            var handle = CreatePanel("Handle", handleArea.transform, TextPrimary);
            var hRt = handle.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.5f, 0.5f);
            hRt.anchorMax = new Vector2(0.5f, 0.5f);
            hRt.sizeDelta = new Vector2(14f, 22f);

            slider.fillRect = fillRt;
            slider.handleRect = hRt;
            slider.targetGraphic = handle.GetComponent<Image>();
            return slider;
        }

        private GameObject CreateScrollView(string name, Transform parent, out Transform contentTransform)
        {
            var scrollObj = CreatePanel(name, parent, new Color(0.035f, 0.05f, 0.08f, 0.82f));
            var sr = scrollObj.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 28f;

            var viewport = new GameObject("Viewport");
            viewport.transform.SetParent(scrollObj.transform, false);
            var vpRt = viewport.AddComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(4f, 4f);
            vpRt.offsetMax = new Vector2(-4f, -4f);
            viewport.AddComponent<RectMask2D>();

            var content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            var cRt = content.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            var vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(4, 4, 4, 4);
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            var csf = content.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = vpRt;
            sr.content = cRt;
            contentTransform = content.transform;
            return scrollObj;
        }

        private static LayoutElement AddLayoutElement(GameObject go, float minWidth, float minHeight, float flexWidth = 0f)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            if (minWidth > 0f) { le.minWidth = minWidth; le.preferredWidth = minWidth; }
            if (minHeight > 0f) { le.minHeight = minHeight; le.preferredHeight = minHeight; le.flexibleHeight = 0f; }
            if (flexWidth > 0f) le.flexibleWidth = flexWidth;
            else if (minWidth > 0f) le.flexibleWidth = 0f;
            return le;
        }
    }
}
