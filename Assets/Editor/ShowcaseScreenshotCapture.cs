#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AerospaceShowcase.Editor
{
    [InitializeOnLoad]
    public static class ShowcaseScreenshotCapture
    {
        private const string PendingKey = "AerospaceShowcase_PendingScreenshotCapture_v2";

        static ShowcaseScreenshotCapture()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [MenuItem("Aerospace AR/Capture Showcase Screenshots")]
        public static void CaptureAllScreenshots()
        {
            if (EditorApplication.isPlaying)
            {
                StartRunnerInPlayMode();
                return;
            }

            var activeScene = EditorSceneManager.GetActiveScene();
            if (!activeScene.IsValid() || activeScene.name != "SampleScene")
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
                else
                    return;
            }

            SessionState.SetBool(PendingKey, true);
            Debug.Log("[ShowcaseCapture] Entering Play Mode to capture 5 showcase screenshots into docs/screenshots/...");
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(PendingKey, false))
            {
                SessionState.SetBool(PendingKey, false);
                StartRunnerInPlayMode();
            }
        }

        private static void StartRunnerInPlayMode()
        {
            var existing = UnityEngine.Object.FindAnyObjectByType<ShowcaseCaptureRunner>();
            if (existing != null)
            {
                Debug.LogWarning("[ShowcaseCapture] Capture is already running.");
                return;
            }

            var host = new GameObject("_ShowcaseCaptureRunner")
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            var runner = host.AddComponent<ShowcaseCaptureRunner>();
            runner.BeginCapture();
        }
    }

    internal class ShowcaseCaptureRunner : MonoBehaviour
    {
        public void BeginCapture()
        {
            StartCoroutine(CaptureSequence());
        }

        private IEnumerator CaptureSequence()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string outDir = Path.Combine(projectRoot, "docs", "screenshots");
            Directory.CreateDirectory(outDir);

            // Wait for ShowcaseManager & EngineeringHUD Start() and initial lerp to settle
            yield return new WaitForSecondsRealtime(1.2f);

            var showcase = FindAnyObjectByType<ShowcaseManager>();
            var interaction = FindAnyObjectByType<PartInteractionController>();
            var orbit = FindAnyObjectByType<OrbitCameraController>();

            if (showcase == null)
            {
                Debug.LogError("[ShowcaseCapture] Could not find ShowcaseManager in active scene.");
                FinishAndExit();
                yield break;
            }

            if (orbit != null) orbit.AutoSpin = false;
            showcase.SetShowGhosts(true);

            // 1. SpaceX Raptor Engine — Assembled View (MCC Selected)
            showcase.SetDisplayMode(ShowcaseDisplayMode.RaptorOnly);
            showcase.RaptorModel?.InstallAll();
            showcase.SetExplodeAmount(0f);
            orbit?.ResetView(new Vector3(0f, 3.0f, 0f), 11.8f);
            SelectByName(showcase.RaptorModel, interaction, "Core_MainCombustionChamber");
            yield return WaitAndCapture(1.3f, Path.Combine(outDir, "01-raptor-assembled.png"));

            // 2. SpaceX Raptor Engine — Exploded Cutaway View (48%)
            showcase.SetExplodeAmount(0.48f);
            orbit?.ResetView(new Vector3(0f, 3.2f, 0f), 14.8f);
            SelectByName(showcase.RaptorModel, interaction, "Core_MainCombustionChamber");
            yield return WaitAndCapture(1.4f, Path.Combine(outDir, "02-raptor-exploded.png"));

            // 3. SpaceX Raptor Engine — Interactive Disassembly & Holographic Cyan Ghost Socket
            showcase.SetExplodeAmount(0.16f);
            orbit?.ResetView(new Vector3(0f, 2.7f, 0f), 11.8f);
            var nozzle = FindPart(showcase.RaptorModel, "Core_Nozzle_Bell");
            if (nozzle != null)
            {
                showcase.RaptorModel.RemovePart(nozzle);
                interaction?.SelectPart(nozzle, focusCamera: false);
            }
            yield return WaitAndCapture(1.3f, Path.Combine(outDir, "03-raptor-ghost-socket.png"));
            if (nozzle != null) showcase.RaptorModel.InstallPart(nozzle);

            // 4. Babbage Space Station — Exploded Cutaway View (38%)
            showcase.SetDisplayMode(ShowcaseDisplayMode.StationOnly);
            showcase.StationModel?.InstallAll();
            showcase.SetExplodeAmount(0.38f);
            orbit?.ResetView(new Vector3(0f, 3.0f, 0f), 13.8f);
            SelectByName(showcase.StationModel, interaction, "Station_HabitatRing_Primary");
            yield return WaitAndCapture(2.5f, Path.Combine(outDir, "04-babbage-station-exploded.png"));

            // 5. Side-by-Side Aerospace Showcase (Clean Full-Viewport Mode)
            showcase.SetDisplayMode(ShowcaseDisplayMode.SideBySide);
            showcase.SetExplodeAmount(0.18f);
            orbit?.ResetView(new Vector3(0f, 3.0f, 0f), 20.2f);
            var btnHide = GameObject.Find("BtnHideUI");
            var hideButton = btnHide != null ? btnHide.GetComponent<Button>() : null;
            if (hideButton != null) hideButton.onClick.Invoke();
            yield return WaitAndCapture(1.4f, Path.Combine(outDir, "05-side-by-side-showcase.png"));
            if (hideButton != null) hideButton.onClick.Invoke();

            // Give ScreenCapture a moment to flush the final PNG to disk before exiting Play Mode
            yield return new WaitForSecondsRealtime(0.5f);
            Debug.Log("[ShowcaseCapture] Done! Saved 5 showcase screenshots to: " + outDir);
            FinishAndExit();
        }

        private static IEnumerator WaitAndCapture(float settleSeconds, string outputPath)
        {
            yield return new WaitForSecondsRealtime(settleSeconds);
            Canvas.ForceUpdateCanvases();
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(outputPath, 1);
            yield return new WaitForSecondsRealtime(0.35f);
            Debug.Log("[ShowcaseCapture] Captured: " + Path.GetFileName(outputPath));
        }

        private static InteractablePart FindPart(AssemblyModelController model, string partName)
        {
            if (model == null) return null;
            return model.Parts.FirstOrDefault(p => p != null && p.gameObject.name == partName);
        }

        private static void SelectByName(AssemblyModelController model, PartInteractionController interaction, string partName)
        {
            var p = FindPart(model, partName);
            if (p != null) interaction?.SelectPart(p, focusCamera: false);
        }

        private void FinishAndExit()
        {
            Destroy(gameObject);
            EditorApplication.isPlaying = false;
        }
    }
}
#endif
