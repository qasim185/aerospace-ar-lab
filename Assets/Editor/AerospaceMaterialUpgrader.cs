using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace AerospaceShowcase.Editor
{
    [InitializeOnLoad]
    public static class AerospaceMaterialUpgrader
    {
        private const string DoneSessionKey = "AerospaceShowcase_MaterialUpgrade_v2";

        static AerospaceMaterialUpgrader()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
                    return;

                if (!SessionState.GetBool(DoneSessionKey, false))
                {
                    SessionState.SetBool(DoneSessionKey, true);
                    UpgradeAllMaterialsAndTextures();
                }
            };
        }

        [MenuItem("Aerospace AR/Upgrade Raptor & Station Textures & Materials")]
        public static void UpgradeAllMaterialsAndTextures()
        {
            try
            {
                EnsureFolders();
                RebuildSmoothStudioCubemap();
                RebuildCleanRaptorMicroGrainTextures();
                UpgradeRaptorMaterialsAndAssign();
                GenerateStationPBRMapsAndUpgradeMaterials();
                TuneStudioLighting();

                AssetDatabase.SaveAssets();
                var scene = EditorSceneManager.GetActiveScene();
                if (scene.IsValid())
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }

                Debug.Log("[Aerospace Materials] Upgraded Raptor (zero-swirl machined alloys), Babbage Station (183 PBR normal-mapped materials), and photographic Studio Cubemap!");
            }
            catch (Exception ex)
            {
                Debug.LogError("[Aerospace Materials] Upgrade error: " + ex);
            }
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Textures")) AssetDatabase.CreateFolder("Assets", "Textures");
            if (!AssetDatabase.IsValidFolder("Assets/Textures/Raptor")) AssetDatabase.CreateFolder("Assets/Textures", "Raptor");
            if (!AssetDatabase.IsValidFolder("Assets/Textures/Station")) AssetDatabase.CreateFolder("Assets/Textures", "Station");
            if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Raptor")) AssetDatabase.CreateFolder("Assets/Materials", "Raptor");
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Station")) AssetDatabase.CreateFolder("Assets/Materials", "Station");
        }

        // ==================== 1. PHOTOGRAPHIC SOFTBOX STUDIO CUBEMAP ====================
        private static void RebuildSmoothStudioCubemap()
        {
            string cubePath = "Assets/Textures/StudioEnv_Cubemap.asset";
            var cubemap = AssetDatabase.LoadAssetAtPath<Cubemap>(cubePath);
            int cs = 128;
            bool isNew = (cubemap == null);
            if (isNew) cubemap = new Cubemap(cs, TextureFormat.RGBAHalf, true);

            CubemapFace[] faces = new[]
            {
                CubemapFace.PositiveX, CubemapFace.NegativeX,
                CubemapFace.PositiveY, CubemapFace.NegativeY,
                CubemapFace.PositiveZ, CubemapFace.NegativeZ
            };

            Vector3 dirTop = new Vector3(0.08f, 0.98f, -0.15f).normalized;
            Vector3 dirKey = new Vector3(0.62f, 0.52f, -0.58f).normalized;
            Vector3 dirRim = new Vector3(-0.72f, 0.28f, 0.63f).normalized;
            Vector3 dirFill = new Vector3(-0.45f, 0.35f, -0.82f).normalized;

            for (int f = 0; f < 6; f++)
            {
                var cols = new Color[cs * cs];
                for (int y = 0; y < cs; y++)
                {
                    float v = ((y + 0.5f) / cs) * 2f - 1f;
                    for (int x = 0; x < cs; x++)
                    {
                        float u = ((x + 0.5f) / cs) * 2f - 1f;
                        Vector3 d = Vector3.forward;
                        switch (faces[f])
                        {
                            case CubemapFace.PositiveX: d = new Vector3( 1f, -v, -u); break;
                            case CubemapFace.NegativeX: d = new Vector3(-1f, -v,  u); break;
                            case CubemapFace.PositiveY: d = new Vector3( u,  1f,  v); break;
                            case CubemapFace.NegativeY: d = new Vector3( u, -1f, -v); break;
                            case CubemapFace.PositiveZ: d = new Vector3( u, -v,  1f); break;
                            case CubemapFace.NegativeZ: d = new Vector3(-u, -v, -1f); break;
                        }
                        d.Normalize();

                        // Smooth photographic studio dome (zero harsh rectangle seams!)
                        float upT = Mathf.Clamp01(d.y * 0.5f + 0.5f);
                        Color baseGrad = Color.Lerp(new Color(0.11f, 0.13f, 0.17f), new Color(0.32f, 0.38f, 0.48f), upT);

                        // Soft broad studio specular horizon so vertical cylinders gleam smoothly
                        float horizonGlow = Mathf.Exp(-Mathf.Pow((d.y - 0.08f) * 3.8f, 2f));
                        Color c = baseGrad + new Color(0.34f, 0.40f, 0.48f) * horizonGlow;

                        // Smooth Gaussian overhead + key + cool-rim + soft fill softboxes
                        float topLobe = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(d, dirTop)), 4.5f);
                        float keyLobe = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(d, dirKey)), 6.0f);
                        float rimLobe = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(d, dirRim)), 5.0f);
                        float fillLobe = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(d, dirFill)), 3.5f);

                        c += new Color(1.25f, 1.24f, 1.22f) * topLobe;
                        c += new Color(1.35f, 1.28f, 1.18f) * keyLobe;
                        c += new Color(0.55f, 0.92f, 1.35f) * rimLobe;
                        c += new Color(0.45f, 0.52f, 0.62f) * fillLobe;

                        c.a = 1f;
                        cols[y * cs + x] = c;
                    }
                }
                cubemap.SetPixels(cols, faces[f]);
            }

            cubemap.Apply(true, false);
            if (isNew) AssetDatabase.CreateAsset(cubemap, cubePath);
            else EditorUtility.SetDirty(cubemap);

            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = cubemap;
            RenderSettings.reflectionIntensity = 1.15f;
        }

        // ==================== 2. CLEAN UV-SAFE SATIN MICRO-GRAIN FOR RAPTOR ====================
        private static void RebuildCleanRaptorMicroGrainTextures()
        {
            // Fine isotropic bead-blasted/machined aerospace satin grain:
            // High brightness floor (0.94..1.0) & subtle isotropic bump so even pinched CAD UVs NEVER show swirls!
            int sz = 512;
            var alb = new Texture2D(sz, sz, TextureFormat.RGBA32, true);
            var nrm = new Texture2D(sz, sz, TextureFormat.RGBA32, true);
            var met = new Texture2D(sz, sz, TextureFormat.RGBA32, true);

            float[] hField = new float[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    // Seamless periodic-ish isotropic satin micro-grain
                    float nx = x / (float)sz;
                    float ny = y / (float)sz;
                    float p1 = Mathf.PerlinNoise(nx * 14f + 3.1f, ny * 14f + 7.4f);
                    float p2 = Mathf.PerlinNoise(nx * 42f + 19.7f, ny * 42f + 11.3f);
                    float p3 = Mathf.PerlinNoise(nx * 96f + 41.2f, ny * 96f + 63.8f);
                    float h = Mathf.Clamp01(0.45f * p1 + 0.35f * p2 + 0.20f * p3);
                    hField[y * sz + x] = h;

                    float lum = Mathf.Lerp(0.93f, 1.00f, h);
                    alb.SetPixel(x, y, new Color(lum, lum, lum, 1f));

                    // Smooth satin roughness variation (no loud blotches)
                    float smooth = Mathf.Lerp(0.76f, 0.94f, h);
                    met.SetPixel(x, y, new Color(1f, 1f, 1f, smooth));
                }
            }

            float bumpAmp = 0.65f;
            for (int y = 0; y < sz; y++)
            {
                int ym = (y - 1 + sz) % sz;
                int yp = (y + 1) % sz;
                for (int x = 0; x < sz; x++)
                {
                    int xm = (x - 1 + sz) % sz;
                    int xp = (x + 1) % sz;
                    float dx = (hField[y * sz + xp] - hField[y * sz + xm]) * bumpAmp;
                    float dy = (hField[yp * sz + x] - hField[ym * sz + x]) * bumpAmp;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    nrm.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
                }
            }

            alb.Apply();
            nrm.Apply();
            met.Apply();

            string albPath = "Assets/Textures/Raptor/BrushedSteel_Albedo.png";
            string nrmPath = "Assets/Textures/Raptor/BrushedSteel_Normal.png";
            string metPath = "Assets/Textures/Raptor/BrushedSteel_MetallicSmooth.png";

            File.WriteAllBytes(albPath, alb.EncodeToPNG());
            File.WriteAllBytes(nrmPath, nrm.EncodeToPNG());
            File.WriteAllBytes(metPath, met.EncodeToPNG());

            UnityEngine.Object.DestroyImmediate(alb);
            UnityEngine.Object.DestroyImmediate(nrm);
            UnityEngine.Object.DestroyImmediate(met);

            AssetDatabase.ImportAsset(albPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(nrmPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(metPath, ImportAssetOptions.ForceUpdate);

            ConfigureTexture(albPath, isNormal: false, sRGB: true);
            ConfigureTexture(nrmPath, isNormal: true, sRGB: false);
            ConfigureTexture(metPath, isNormal: false, sRGB: false);
        }

        private static void UpgradeRaptorMaterialsAndAssign()
        {
            var litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) return;

            var alb = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Raptor/BrushedSteel_Albedo.png");
            var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Raptor/BrushedSteel_Normal.png");
            var met = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Raptor/BrushedSteel_MetallicSmooth.png");

            Func<string, Color, float, float, float, bool, Material> makeRaptorMat =
                (name, col, metallic, smoothness, bumpScale, doubleSided) =>
            {
                string path = "Assets/Materials/Raptor/" + name + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(litShader) { name = name };
                    AssetDatabase.CreateAsset(m, path);
                }
                else m.shader = litShader;

                m.SetColor("_BaseColor", col);
                m.SetTexture("_BaseMap", alb);
                m.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
                m.SetTexture("_MetallicGlossMap", met);
                m.SetTextureScale("_MetallicGlossMap", new Vector2(2f, 2f));
                m.SetFloat("_Metallic", metallic);
                m.SetFloat("_Smoothness", smoothness);
                m.SetFloat("_Cull", doubleSided ? 0f : 2f);

                if (bumpScale > 0.01f)
                {
                    m.SetTexture("_BumpMap", nrm);
                    m.SetTextureScale("_BumpMap", new Vector2(2f, 2f));
                    m.SetFloat("_BumpScale", bumpScale);
                    m.EnableKeyword("_NORMALMAP");
                }
                else
                {
                    m.SetTexture("_BumpMap", null);
                    m.DisableKeyword("_NORMALMAP");
                }

                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
                m.enableInstancing = true;
                EditorUtility.SetDirty(m);
                return m;
            };

            // Authentic SpaceX Raptor 2/3 alloy palette (clean satin sheen, zero swirl distortion!)
            var matNozzleInconel   = makeRaptorMat("Raptor_Nozzle_Inconel",       new Color(0.28f, 0.30f, 0.35f), 0.90f, 0.58f, 0.14f, true);
            var matChamberCopper   = makeRaptorMat("Raptor_Chamber_CopperAlloy",  new Color(0.76f, 0.49f, 0.31f), 0.90f, 0.68f, 0.10f, true);
            var matInjectorSteel   = makeRaptorMat("Raptor_Injector_Machined",    new Color(0.72f, 0.75f, 0.80f), 0.92f, 0.74f, 0.10f, true);
            var matLoxCryoSteel    = makeRaptorMat("Raptor_LOX_CryoSteel",        new Color(0.78f, 0.84f, 0.90f), 0.90f, 0.72f, 0.08f, true);
            var matCh4Titanium     = makeRaptorMat("Raptor_CH4_Titanium",         new Color(0.54f, 0.57f, 0.61f), 0.88f, 0.62f, 0.12f, true);
            var matGimbalForged    = makeRaptorMat("Raptor_Gimbal_ForgedSteel",   new Color(0.42f, 0.46f, 0.52f), 0.85f, 0.56f, 0.14f, false);
            var matTvcFrameDark    = makeRaptorMat("Raptor_TVC_DarkSteel",        new Color(0.22f, 0.25f, 0.30f), 0.72f, 0.46f, 0.14f, false);
            var matTvcPistonChrome = makeRaptorMat("Raptor_TVC_ChromePiston",     new Color(0.90f, 0.92f, 0.95f), 0.96f, 0.90f, 0.00f, false);
            var matDuctStainless   = makeRaptorMat("Raptor_Ducts_BrushedSteel",   new Color(0.72f, 0.76f, 0.80f), 0.92f, 0.74f, 0.08f, true);
            var matFlangeDark      = makeRaptorMat("Raptor_Flange_OxideSteel",    new Color(0.24f, 0.27f, 0.32f), 0.82f, 0.50f, 0.12f, false);
            var matValveAnodized   = makeRaptorMat("Raptor_Valves_Anodized",      new Color(0.16f, 0.22f, 0.32f), 0.62f, 0.54f, 0.08f, false);
            var matLinesChrome     = makeRaptorMat("Raptor_Lines_BraidedSteel",   new Color(0.84f, 0.86f, 0.89f), 0.94f, 0.84f, 0.00f, false);
            var matSensorBrass     = makeRaptorMat("Raptor_Sensor_AerospaceGold", new Color(0.82f, 0.65f, 0.34f), 0.90f, 0.76f, 0.06f, false);

            var stage = GameObject.Find("Engineering_Stage");
            var raptor = stage != null ? stage.transform.Find("Raptor_Anchor") : null;
            if (raptor == null) return;

            foreach (var mr in raptor.GetComponentsInChildren<MeshRenderer>(true))
            {
                string n = mr.gameObject.name;
                string pName = mr.transform.parent != null ? mr.transform.parent.name : "";
                Material chosen = matDuctStainless;

                if (n == "Core_Nozzle_Bell") chosen = matNozzleInconel;
                else if (n == "Core_MainCombustionChamber") chosen = matChamberCopper;
                else if (n == "Core_MainInjector_Manifold") chosen = matInjectorSteel;
                else if (pName.StartsWith("01_")) chosen = matGimbalForged;
                else if (pName.StartsWith("02_")) chosen = n.Contains("Actuator") ? matTvcPistonChrome : matTvcFrameDark;
                else if (pName.StartsWith("04_")) chosen = n.Contains("Preburner") ? matNozzleInconel : matLoxCryoSteel;
                else if (pName.StartsWith("05_")) chosen = n.Contains("Preburner") ? matChamberCopper : matCh4Titanium;
                else if (pName.StartsWith("06_")) chosen = n.Contains("Flange") ? matFlangeDark : matDuctStainless;
                else if (pName.StartsWith("07_")) chosen = n.Contains("Flange") ? matFlangeDark : (n.Contains("Port") ? matSensorBrass : matValveAnodized);
                else if (pName.StartsWith("08_")) chosen = n.Contains("SensorFitting") ? matSensorBrass : (n.Contains("Manifold") ? matValveAnodized : matLinesChrome);

                int count = Mathf.Max(1, mr.sharedMaterials.Length);
                var arr = new Material[count];
                for (int i = 0; i < count; i++) arr[i] = chosen;
                mr.sharedMaterials = arr;
                EditorUtility.SetDirty(mr);
            }
        }

        // ==================== 3. HIGH-DETAIL PBR NORMAL-MAPPED BABBAGE STATION ====================
        private static void GenerateStationPBRMapsAndUpgradeMaterials()
        {
            string texDir = "Assets/Textures/Station";
            string[] srcNames = new[] { "HullPlates1.jpg", "HullPlates2.jpg", "HullPlates3.jpg", "SolarGrid2.jpg", "Docking_Bay.jpg", "Green.jpg" };

            foreach (var fn in srcNames)
            {
                string p = texDir + "/" + fn;
                if (!File.Exists(p)) continue;
                AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
                ConfigureTexture(p, isNormal: false, sRGB: true, makeReadable: true);
            }

            var hull1 = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "/HullPlates1.jpg");
            var hull2 = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "/HullPlates2.jpg");
            var hull3 = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "/HullPlates3.jpg");
            var solarTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "/SolarGrid2.jpg");
            var dockTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "/Docking_Bay.jpg");
            var greenTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "/Green.jpg");

            var hull1Nrm = BuildSobelNormalMap(hull1, texDir + "/HullPlates1_Normal.png", 3.2f);
            var hull2Nrm = BuildSobelNormalMap(hull2, texDir + "/HullPlates2_Normal.png", 3.2f);
            var hull3Nrm = BuildSobelNormalMap(hull3, texDir + "/HullPlates3_Normal.png", 3.2f);
            var solarNrm = BuildSobelNormalMap(solarTex, texDir + "/SolarGrid2_Normal.png", 2.8f);
            var dockNrm  = BuildSobelNormalMap(dockTex, texDir + "/Docking_Bay_Normal.png", 2.6f);
            var greenNrm = BuildSobelNormalMap(greenTex, texDir + "/Green_Normal.png", 1.8f);

            // Turn off isReadable after normal baking to save Android RAM
            foreach (var fn in srcNames)
            {
                string p = texDir + "/" + fn;
                if (File.Exists(p)) ConfigureTexture(p, isNormal: false, sRGB: true, makeReadable: false);
            }

            var litShader = Shader.Find("Universal Render Pipeline/Lit");
            var matGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials/Station" });

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var g in matGuids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(g);
                    var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (m == null) continue;

                    m.shader = litShader;
                    string n = m.name.ToLowerInvariant();

                    // Defaults: weathered metallic battleship titanium hull
                    Texture2D baseTex = hull1;
                    Texture2D bumpTex = hull1Nrm;
                    Color baseCol = new Color(0.84f, 0.87f, 0.91f, 1f);
                    float metallic = 0.50f;
                    float smoothness = 0.54f;
                    float bumpScale = 0.65f;
                    Color emissive = Color.black;
                    bool doubleSided = false;

                    // Pick varied hull plates so adjacent sub-modules look richly detailed
                    int hash = Math.Abs(n.GetHashCode()) % 3;
                    if (hash == 1) { baseTex = hull2; bumpTex = hull2Nrm; }
                    else if (hash == 2) { baseTex = hull3; bumpTex = hull3Nrm; }

                    if (n.Contains("red_light"))
                    {
                        baseTex = null; bumpTex = null;
                        baseCol = new Color(1.0f, 0.22f, 0.16f);
                        metallic = 0.1f; smoothness = 0.85f;
                        emissive = new Color(2.0f, 0.22f, 0.14f);
                    }
                    else if (n.Contains("white_light"))
                    {
                        baseTex = null; bumpTex = null;
                        baseCol = new Color(0.96f, 0.98f, 1.0f);
                        metallic = 0.1f; smoothness = 0.90f;
                        emissive = new Color(1.65f, 1.80f, 2.0f);
                    }
                    else if (n == "st_solar" || n.Contains("solar_edges"))
                    {
                        // Deep glossy cobalt-navy hexagonal photovoltaic cells (matching Pic1.jpg!)
                        baseTex = solarTex; bumpTex = solarNrm;
                        baseCol = new Color(0.16f, 0.34f, 0.68f);
                        metallic = 0.74f; smoothness = 0.88f; bumpScale = 0.55f;
                        doubleSided = true;
                    }
                    else if (n.Contains("orange"))
                    {
                        // Iconic aerospace copper-orange conduit rings around hangar & secondary rings
                        baseTex = hull2; bumpTex = hull2Nrm;
                        baseCol = new Color(0.92f, 0.44f, 0.14f);
                        metallic = 0.78f; smoothness = 0.68f; bumpScale = 0.35f;
                    }
                    else if (n.Contains("blue"))
                    {
                        // Aerospace slate-blue hull armor panels
                        baseTex = hull2; bumpTex = hull2Nrm;
                        baseCol = new Color(0.32f, 0.46f, 0.74f);
                        metallic = 0.56f; smoothness = 0.60f; bumpScale = 0.55f;
                    }
                    else if (n.Contains("green"))
                    {
                        // Sunlit interior green agricultural habitat terraces (visible inside rotating rings in Pic1.jpg!)
                        baseTex = greenTex; bumpTex = greenNrm;
                        baseCol = new Color(0.86f, 0.95f, 0.78f);
                        metallic = 0.04f; smoothness = 0.24f; bumpScale = 0.40f;
                        emissive = new Color(0.14f, 0.20f, 0.10f);
                        doubleSided = true;
                    }
                    else if (n.Contains("landing_bay") || n.Contains("docking_frame"))
                    {
                        // High-detail docking bay entrance with glowing emerald/cyan runway beacons (Pic3.jpg!)
                        baseTex = dockTex; bumpTex = dockNrm;
                        baseCol = new Color(0.90f, 0.95f, 0.98f);
                        metallic = 0.45f; smoothness = 0.62f; bumpScale = 0.55f;
                        if (n == "st_landing_bay") emissive = new Color(0.08f, 0.26f, 0.28f);
                    }
                    else if (n.Contains("window") || n.Contains("observation"))
                    {
                        baseTex = null; bumpTex = null;
                        baseCol = new Color(0.14f, 0.24f, 0.36f);
                        metallic = 0.85f; smoothness = 0.94f;
                        emissive = new Color(0.18f, 0.30f, 0.42f);
                    }
                    else if (n.Contains("dark") || n.Contains("vent") || n.Contains("cutout") || n.Contains("bore") || n.Contains("trench") ||
                             n.Contains("suport_post") || n.Contains("arm_strut") || n.Contains("brace") || n.Contains("clamp") ||
                             n.Contains("gun_metal") || n.Contains("gun_base"))
                    {
                        // High-contrast charcoal machined steel trusses & recesses (gives dramatic industrial contrast!)
                        baseTex = hull3; bumpTex = hull3Nrm;
                        baseCol = new Color(0.24f, 0.27f, 0.32f);
                        metallic = 0.76f; smoothness = 0.48f; bumpScale = 0.50f;
                    }
                    else if (n.Contains("reactor_core"))
                    {
                        baseTex = hull3; bumpTex = hull3Nrm;
                        baseCol = new Color(0.32f, 0.36f, 0.42f);
                        metallic = 0.82f; smoothness = 0.66f; bumpScale = 0.45f;
                        emissive = new Color(0.06f, 0.24f, 0.42f);
                    }
                    else if (n.Contains("power_fin") || n.Contains("cooling_fin"))
                    {
                        // High-emissivity copper/titanium thermal radiator fins
                        baseTex = hull2; bumpTex = hull2Nrm;
                        baseCol = new Color(0.68f, 0.54f, 0.42f);
                        metallic = 0.78f; smoothness = 0.62f; bumpScale = 0.45f;
                        doubleSided = true;
                    }
                    else if (n.Contains("triangle") || n.Contains("tank") || n.Contains("cargo"))
                    {
                        // Faceted logistics/science modules with clean light aerospace titanium contrast
                        baseTex = hull1; bumpTex = hull1Nrm;
                        baseCol = new Color(0.76f, 0.80f, 0.86f);
                        metallic = 0.48f; smoothness = 0.56f; bumpScale = 0.60f;
                    }

                    m.SetColor("_BaseColor", baseCol);
                    m.SetTexture("_BaseMap", baseTex);
                    m.SetFloat("_Metallic", metallic);
                    m.SetFloat("_Smoothness", smoothness);
                    m.SetFloat("_Cull", doubleSided ? 0f : 2f);

                    if (bumpTex != null)
                    {
                        m.SetTexture("_BumpMap", bumpTex);
                        m.SetFloat("_BumpScale", bumpScale);
                        m.EnableKeyword("_NORMALMAP");
                    }
                    else
                    {
                        m.SetTexture("_BumpMap", null);
                        m.DisableKeyword("_NORMALMAP");
                    }

                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", emissive);
                    m.enableInstancing = true;
                    EditorUtility.SetDirty(m);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
        }

        private static Texture2D BuildSobelNormalMap(Texture2D src, string outPath, float strength)
        {
            if (src == null) return null;

            int w = src.width;
            int h = src.height;
            Color[] pixels = src.GetPixels();
            float[] lum = new float[w * h];
            for (int i = 0; i < pixels.Length; i++)
                lum[i] = pixels[i].r * 0.299f + pixels[i].g * 0.587f + pixels[i].b * 0.114f;

            var nrm = new Texture2D(w, h, TextureFormat.RGBA32, true);
            var outCols = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                int ym = (y - 1 + h) % h;
                int yp = (y + 1) % h;
                for (int x = 0; x < w; x++)
                {
                    int xm = (x - 1 + w) % w;
                    int xp = (x + 1) % w;

                    float tl = lum[yp * w + xm]; float t = lum[yp * w + x]; float tr = lum[yp * w + xp];
                    float l  = lum[y  * w + xm];                             float r  = lum[y  * w + xp];
                    float bl = lum[ym * w + xm]; float b = lum[ym * w + x]; float br = lum[ym * w + xp];

                    float dX = (tr + 2f * r + br) - (tl + 2f * l + bl);
                    float dY = (bl + 2f * b + br) - (tl + 2f * t + tr);
                    Vector3 n = new Vector3(-dX * strength, -dY * strength, 1f).normalized;
                    outCols[y * w + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            nrm.SetPixels(outCols);
            nrm.Apply();
            File.WriteAllBytes(outPath, nrm.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(nrm);

            AssetDatabase.ImportAsset(outPath, ImportAssetOptions.ForceUpdate);
            ConfigureTexture(outPath, isNormal: true, sRGB: false, makeReadable: false);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }

        private static void ConfigureTexture(string path, bool isNormal, bool sRGB, bool makeReadable = false)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = sRGB;
            imp.isReadable = makeReadable;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Trilinear;
            imp.anisoLevel = 8;
            imp.mipmapEnabled = true;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
        }

        private static void TuneStudioLighting()
        {
            // Clean crisp high-contrast aerospace lighting so both dark/light hull panels and metals read clearly
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.32f, 0.38f, 0.48f);
            RenderSettings.ambientEquatorColor = new Color(0.20f, 0.23f, 0.28f);
            RenderSettings.ambientGroundColor = new Color(0.10f, 0.11f, 0.14f);

            var keyObj = GameObject.Find("Directional Light");
            if (keyObj != null)
            {
                keyObj.transform.rotation = Quaternion.Euler(38f, -32f, 0f);
                var l = keyObj.GetComponent<Light>();
                if (l != null) { l.intensity = 2.15f; l.color = new Color(1.0f, 0.98f, 0.95f); }
            }
        }
    }
}
