using System;
using System.Collections.Generic;
using System.IO;
using SlotGame.Data;
using SlotGame.Gameplay;
using SlotGame.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlotGame.Editor
{
    /// <summary>
    /// Automates asset import validation, ScriptableObject generation, animation & prefab creation,
    /// MainSlotScene construction, and WebGL build export for deterministic reproducibility.
    /// </summary>
    public static class SlotProjectBuilder
    {
        private const string ScenePath = "Assets/Scenes/MainSlotScene.unity";
        private const string WebGLOutputDir = "Build/WebGL";

        [MenuItem("Slot Game/1. Rebuild Assets, Prefabs & Scene")]
        public static void BuildProjectAssetsAndScene()
        {
            EnsureDirectories();
            EnsureTmpEssentials();
            ConfigureSpriteImporters();

            SymbolData[] symbolAssets = CreateOrUpdateSymbolAssets();
            RuntimeAnimatorController symbolWinController = CreateSymbolWinAnimation();
            RuntimeAnimatorController popupController = CreatePopupAnimation();

            GameObject symbolCellPrefab = CreateSymbolCellPrefab(symbolWinController);
            GameObject reelColumnPrefab = CreateReelColumnPrefab(symbolCellPrefab);
            GameObject winPopupPrefab = CreateWinPopupPrefab(popupController);

            BuildMainScene(symbolAssets, reelColumnPrefab, winPopupPrefab);
            ConfigurePlayerAndBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SlotProjectBuilder] Project assets, prefabs, and MainSlotScene built successfully.");
        }

        [MenuItem("Slot Game/2. Build WebGL Output")]
        public static void BuildWebGL()
        {
            ConfigurePlayerAndBuildSettings();

            if (Directory.Exists(WebGLOutputDir))
            {
                Directory.Delete(WebGLOutputDir, recursive: true);
            }
            Directory.CreateDirectory(WebGLOutputDir);

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = WebGLOutputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"[SlotProjectBuilder] WebGL build failed with result: {summary.result} (errors: {summary.totalErrors})");
            }

            Debug.Log($"[SlotProjectBuilder] WebGL build succeeded at '{WebGLOutputDir}' ({summary.totalSize} bytes).");
        }

        public static void BuildAllAndExportWebGL()
        {
            BuildProjectAssetsAndScene();
            BuildWebGL();
        }

        private static void EnsureDirectories()
        {
            string[] folders =
            {
                "Assets/Animations",
                "Assets/Data",
                "Assets/Data/Symbols",
                "Assets/Prefabs",
                "Assets/Scenes",
                "Assets/Sounds",
                "Assets/Scripts/Editor"
            };

            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }
            }

            AssetDatabase.Refresh();
        }

        private static void EnsureTmpEssentials()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset") != null)
            {
                return;
            }

            string cacheRoot = Path.Combine(Directory.GetCurrentDirectory(), "Library", "PackageCache");
            if (!Directory.Exists(cacheRoot))
            {
                return;
            }

            string[] packages = Directory.GetFiles(cacheRoot, "TMP Essential Resources.unitypackage", SearchOption.AllDirectories);
            if (packages.Length > 0)
            {
                AssetDatabase.ImportPackage(packages[0], interactive: false);
                AssetDatabase.Refresh();
                Debug.Log($"[SlotProjectBuilder] Imported TMP Essential Resources from {packages[0]}");
            }
        }

        private static void ConfigureSpriteImporters()
        {
            // Ensure popup.png and slot-symbol4.png are single sprites without mipmaps
            ConfigureSingleSprite("Assets/UI/Popups/popup.png", 1024);
            ConfigureSingleSprite("Assets/UI/Symbols/slot-symbol4.png", 512);

            // Ensure all PNGs under Assets/UI have mipmaps disabled and Sprite texture type
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/UI" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    dirty = true;
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        private static void ConfigureSingleSprite(string assetPath, int maxSize)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                dirty = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                dirty = true;
            }
            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                dirty = true;
            }
            if (importer.maxTextureSize != maxSize)
            {
                importer.maxTextureSize = maxSize;
                dirty = true;
            }
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                dirty = true;
            }

            if (dirty)
            {
                importer.SaveAndReimport();
            }
        }

        private static SymbolData[] CreateOrUpdateSymbolAssets()
        {
            Sprite cherrySprite = LoadSprite("Assets/UI/Symbols/slot-symbol2.png", "slot-symbol2_0");
            Sprite bellSprite = LoadSprite("Assets/UI/Symbols/slot-symbol3.png", "slot-symbol3_0");
            Sprite barSprite = LoadSprite("Assets/UI/Symbols/slot-symbol4.png");
            Sprite sevenSprite = LoadSprite("Assets/UI/Symbols/slot-symbol1.png", "slot-symbol1_0");

            SymbolData cherry = CreateOrUpdateSymbol(
                "Assets/Data/Symbols/Symbol_Cherry.asset",
                "cherry", "Cherry", cherrySprite, multiplier: 3, weight: 48, freeSpin: false,
                new Color(1f, 0.42f, 0.42f, 1f));

            SymbolData bell = CreateOrUpdateSymbol(
                "Assets/Data/Symbols/Symbol_Bell.asset",
                "bell", "Golden Bell", bellSprite, multiplier: 5, weight: 28, freeSpin: false,
                new Color(1f, 0.84f, 0.25f, 1f));

            SymbolData bar = CreateOrUpdateSymbol(
                "Assets/Data/Symbols/Symbol_Bar.asset",
                "bar", "Triple BAR", barSprite, multiplier: 8, weight: 16, freeSpin: false,
                new Color(0.68f, 0.86f, 1f, 1f));

            SymbolData seven = CreateOrUpdateSymbol(
                "Assets/Data/Symbols/Symbol_Seven.asset",
                "seven", "Lucky 7", sevenSprite, multiplier: 15, weight: 8, freeSpin: true,
                new Color(1f, 0.52f, 0.16f, 1f));

            return new[] { cherry, bell, bar, seven };
        }

        private static SymbolData CreateOrUpdateSymbol(
            string assetPath,
            string id,
            string displayName,
            Sprite sprite,
            int multiplier,
            int weight,
            bool freeSpin,
            Color accent)
        {
            SymbolData asset = AssetDatabase.LoadAssetAtPath<SymbolData>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<SymbolData>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            asset.Configure(id, displayName, sprite, multiplier, weight, freeSpin, accent);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static RuntimeAnimatorController CreateSymbolWinAnimation()
        {
            const string clipPath = "Assets/Animations/SymbolWinPulse.anim";
            const string ctrlPath = "Assets/Animations/SymbolWinAnimator.controller";

            AnimationClip clip = new AnimationClip { name = "SymbolWinPulse" };
            AnimationCurve curve = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.18f, 1.18f),
                new Keyframe(0.36f, 0.96f),
                new Keyframe(0.50f, 1f));

            clip.SetCurve(string.Empty, typeof(Transform), "localScale.x", curve);
            clip.SetCurve(string.Empty, typeof(Transform), "localScale.y", curve);
            clip.SetCurve(string.Empty, typeof(Transform), "localScale.z", AnimationCurve.Constant(0f, 0.5f, 1f));

            SaveAssetReplacing(clip, clipPath);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            controller.AddParameter("WinPulse", AnimatorControllerParameterType.Trigger);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idle = sm.AddState("Idle");
            AnimatorState pulse = sm.AddState("WinPulse");
            pulse.motion = clip;
            sm.defaultState = idle;

            AnimatorStateTransition toPulse = idle.AddTransition(pulse);
            toPulse.AddCondition(AnimatorConditionMode.If, 0f, "WinPulse");
            toPulse.hasExitTime = false;
            toPulse.duration = 0.02f;

            AnimatorStateTransition toIdle = pulse.AddTransition(idle);
            toIdle.hasExitTime = true;
            toIdle.exitTime = 0.98f;
            toIdle.duration = 0.02f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static RuntimeAnimatorController CreatePopupAnimation()
        {
            const string clipPath = "Assets/Animations/PopupScaleIn.anim";
            const string ctrlPath = "Assets/Animations/PopupAnimator.controller";

            AnimationClip clip = new AnimationClip { name = "PopupScaleIn" };
            AnimationCurve curve = new AnimationCurve(
                new Keyframe(0f, 0.72f),
                new Keyframe(0.16f, 1.06f),
                new Keyframe(0.25f, 1f));

            clip.SetCurve(string.Empty, typeof(Transform), "localScale.x", curve);
            clip.SetCurve(string.Empty, typeof(Transform), "localScale.y", curve);
            clip.SetCurve(string.Empty, typeof(Transform), "localScale.z", AnimationCurve.Constant(0f, 0.25f, 1f));

            SaveAssetReplacing(clip, clipPath);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            controller.AddParameter("PopIn", AnimatorControllerParameterType.Trigger);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idle = sm.AddState("Idle");
            AnimatorState popIn = sm.AddState("PopIn");
            popIn.motion = clip;
            sm.defaultState = idle;

            AnimatorStateTransition toPop = idle.AddTransition(popIn);
            toPop.AddCondition(AnimatorConditionMode.If, 0f, "PopIn");
            toPop.hasExitTime = false;
            toPop.duration = 0.01f;

            AnimatorStateTransition toIdle = popIn.AddTransition(idle);
            toIdle.hasExitTime = true;
            toIdle.exitTime = 0.98f;
            toIdle.duration = 0.02f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static GameObject CreateSymbolCellPrefab(RuntimeAnimatorController winController)
        {
            const string prefabPath = "Assets/Prefabs/SymbolCell.prefab";
            GameObject go = new GameObject("SymbolCell", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Animator));

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(88f, 88f);

            Image img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;

            Animator anim = go.GetComponent<Animator>();
            anim.runtimeAnimatorController = winController;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateReelColumnPrefab(GameObject symbolCellPrefab)
        {
            const string prefabPath = "Assets/Prefabs/ReelColumn.prefab";
            GameObject root = new GameObject("ReelColumn", typeof(RectTransform), typeof(RectMask2D), typeof(ReelController));

            RectTransform rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 0.5f);
            rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.sizeDelta = new Vector2(110f, 212f);

            GameObject strip = new GameObject("StripContainer", typeof(RectTransform));
            strip.transform.SetParent(root.transform, worldPositionStays: false);
            RectTransform stripRt = strip.GetComponent<RectTransform>();
            stripRt.anchorMin = new Vector2(0.5f, 0.5f);
            stripRt.anchorMax = new Vector2(0.5f, 0.5f);
            stripRt.sizeDelta = new Vector2(110f, 500f);

            Image[] cellImages = new Image[5];
            Animator centerAnimator = null;
            const float spacing = 98f;

            for (int i = 0; i < 5; i++)
            {
                GameObject cell = (GameObject)PrefabUtility.InstantiatePrefab(symbolCellPrefab, strip.transform);
                cell.name = $"SymbolCell_{i}";
                RectTransform cellRt = cell.GetComponent<RectTransform>();
                cellRt.anchoredPosition = new Vector2(0f, (2 - i) * spacing);
                cellImages[i] = cell.GetComponent<Image>();

                if (i == 2)
                {
                    centerAnimator = cell.GetComponent<Animator>();
                }
            }

            ReelController controller = root.GetComponent<ReelController>();
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("stripContainer").objectReferenceValue = stripRt;
            SerializedProperty cellsProp = so.FindProperty("cellImages");
            cellsProp.arraySize = 5;
            for (int i = 0; i < 5; i++)
            {
                cellsProp.GetArrayElementAtIndex(i).objectReferenceValue = cellImages[i];
            }
            so.FindProperty("cellSpacing").floatValue = spacing;
            so.FindProperty("centerCellAnimator").objectReferenceValue = centerAnimator;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateWinPopupPrefab(RuntimeAnimatorController popupController)
        {
            const string prefabPath = "Assets/Prefabs/WinPopup.prefab";

            Sprite popupBg = LoadSprite("Assets/UI/Popups/popup.png");
            Sprite yesNormal = LoadSprite("Assets/UI/Popups/Yes_No_Btn.png", "Yes_No_Btn_0");
            Sprite yesHover = LoadSprite("Assets/UI/Popups/Yes_No_Btn.png", "Yes_No_Btn_2");
            Sprite yesPressed = LoadSprite("Assets/UI/Popups/Yes_No_Btn.png", "Yes_No_Btn_4");

            Sprite noNormal = LoadSprite("Assets/UI/Popups/Yes_No_Btn.png", "Yes_No_Btn_1");
            Sprite noHover = LoadSprite("Assets/UI/Popups/Yes_No_Btn.png", "Yes_No_Btn_3");
            Sprite noPressed = LoadSprite("Assets/UI/Popups/Yes_No_Btn.png", "Yes_No_Btn_5");

            Sprite closeNormal = LoadSprite("Assets/UI/Buttons/slot_machine_buttons-02.png", "slot_machine_buttons-02_0");
            Sprite closeHover = LoadSprite("Assets/UI/Buttons/slot_machine_buttons-02.png", "slot_machine_buttons-02_1");
            Sprite closePressed = LoadSprite("Assets/UI/Buttons/slot_machine_buttons-02.png", "slot_machine_buttons-02_2");
            Sprite closeDisabled = LoadSprite("Assets/UI/Buttons/slot_machine_buttons-02.png", "slot_machine_buttons-02_3");

            GameObject root = new GameObject("WinPopup", typeof(RectTransform), typeof(WinPopupController));
            StretchFull(root.GetComponent<RectTransform>());

            GameObject overlay = CreateUIObject("Overlay", root.transform);
            StretchFull(overlay.GetComponent<RectTransform>());
            Image dimImg = overlay.AddComponent<Image>();
            dimImg.color = new Color(0.02f, 0.02f, 0.07f, 0.74f);

            GameObject card = CreateUIObject("PopupCard", overlay.transform);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchoredPosition = Vector2.zero;
            cardRt.sizeDelta = new Vector2(860f, 490f);
            Image cardImg = card.AddComponent<Image>();
            cardImg.sprite = popupBg;
            cardImg.preserveAspect = true;
            Animator cardAnim = card.AddComponent<Animator>();
            cardAnim.runtimeAnimatorController = popupController;

            TMP_Text titleText = CreateTMP("TitleText", card.transform, new Vector2(0f, 162f), new Vector2(720f, 64f), 48f, FontStyles.Bold, Color.white);
            GameObject iconGo = CreateUIObject("SymbolPreview", card.transform);
            RectTransform iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchoredPosition = new Vector2(0f, 74f);
            iconRt.sizeDelta = new Vector2(96f, 96f);
            Image iconImg = iconGo.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            TMP_Text messageText = CreateTMP("MessageText", card.transform, new Vector2(0f, -16f), new Vector2(740f, 84f), 32f, FontStyles.Bold, Color.white);
            TMP_Text subText = CreateTMP("SubText", card.transform, new Vector2(0f, -78f), new Vector2(760f, 42f), 22f, FontStyles.Normal, new Color(1f, 0.85f, 0.35f, 1f));

            Button yesBtn = CreateSpriteButton("YesButton", card.transform, new Vector2(-145f, -152f), new Vector2(215f, 84f), yesNormal, yesHover, yesPressed, yesNormal);
            Button noBtn = CreateSpriteButton("NoButton", card.transform, new Vector2(145f, -152f), new Vector2(215f, 84f), noNormal, noHover, noPressed, noNormal);
            Button closeBtn = CreateSpriteButton("CloseXButton", card.transform, new Vector2(382f, 192f), new Vector2(64f, 64f), closeNormal, closeHover, closePressed, closeDisabled);

            WinPopupController controller = root.GetComponent<WinPopupController>();
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("rootOverlay").objectReferenceValue = overlay;
            so.FindProperty("popupCard").objectReferenceValue = cardRt;
            so.FindProperty("popupAnimator").objectReferenceValue = cardAnim;
            so.FindProperty("titleText").objectReferenceValue = titleText;
            so.FindProperty("messageText").objectReferenceValue = messageText;
            so.FindProperty("subText").objectReferenceValue = subText;
            so.FindProperty("symbolPreviewImage").objectReferenceValue = iconImg;
            so.FindProperty("yesButton").objectReferenceValue = yesBtn;
            so.FindProperty("noButton").objectReferenceValue = noBtn;
            so.FindProperty("closeXButton").objectReferenceValue = closeBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            overlay.SetActive(false);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildMainScene(SymbolData[] symbols, GameObject reelColumnPrefab, GameObject winPopupPrefab)
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // Preserve Main Camera & Global Light 2D if present, rebuild Canvas & GameManagers cleanly
            GameObject existingCanvas = GameObject.Find("Canvas");
            if (existingCanvas != null)
            {
                UnityEngine.Object.DestroyImmediate(existingCanvas);
            }

            GameObject existingManagers = GameObject.Find("GameManagers");
            if (existingManagers != null)
            {
                UnityEngine.Object.DestroyImmediate(existingManagers);
            }

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.backgroundColor = new Color(0.06f, 0.04f, 0.16f, 1f);
            }

            EnsureEventSystem();

            // Root Canvas
            GameObject canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // 1. Background
            Sprite bgSprite = LoadSprite("Assets/UI/bg_gradient.png", "bg_gradient_0");
            GameObject bgGo = CreateUIObject("Background", canvasGo.transform);
            StretchFull(bgGo.GetComponent<RectTransform>());
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = bgSprite;
            bgImg.raycastTarget = false;

            Sprite middleBox = LoadSprite("Assets/UI/Machine/slot_machine_Middle_box.png", "slot_machine_Middle_box_0");
            Sprite popupPanel = LoadSprite("Assets/UI/Popups/popup.png");

            // 2. Top HUD Bar
            GameObject hudBar = CreateUIObject("TopHudBar", canvasGo.transform);
            StretchFull(hudBar.GetComponent<RectTransform>());

            TMP_Text balanceText = CreateHudBox("BalanceBox", hudBar.transform, new Vector2(-565f, 468f), new Vector2(350f, 98f), middleBox, "BALANCE\n1,000");
            TMP_Text betText = CreateHudBox("BetBox", hudBar.transform, new Vector2(-190f, 468f), new Vector2(280f, 98f), middleBox, "BET\n20");
            TMP_Text lastWinText = CreateHudBox("LastWinBox", hudBar.transform, new Vector2(185f, 468f), new Vector2(350f, 98f), middleBox, "LAST WIN\n0");
            TMP_Text streakText = CreateHudBox("StreakBox", hudBar.transform, new Vector2(580f, 468f), new Vector2(360f, 98f), middleBox, "WIN STREAK: 0\nNEXT WIN: 1x");

            // 3. Left-Side Paytable Card (always visible reference)
            BuildSidePaytableCard(canvasGo.transform, popupPanel, symbols);

            // 4. Slot Machine Cabinet (pixel-aligned layers)
            GameObject machineRoot = CreateUIObject("MachineArtwork", canvasGo.transform);
            RectTransform machineRt = machineRoot.GetComponent<RectTransform>();
            machineRt.anchoredPosition = new Vector2(95f, 18f);
            machineRt.sizeDelta = new Vector2(617f, 624f);
            machineRt.localScale = new Vector3(1.16f, 1.16f, 1f);

            Vector2[] reelOffsets =
            {
                new Vector2(-161.5f, -39f),
                new Vector2(-31.5f, -39f),
                new Vector2(98.5f, -39f)
            };

            // 4a. Light-blue reel cylinder backdrops behind the symbols
            Sprite[] backdropSprites =
            {
                LoadSprite("Assets/UI/Machine/slot-machine5.png", "slot-machine5_0"),
                LoadSprite("Assets/UI/Machine/slot-machine5.png", "slot-machine5_1"),
                LoadSprite("Assets/UI/Machine/slot-machine5.png", "slot-machine5_2")
            };

            GameObject backdropsParent = CreateUIObject("ReelBackdrops", machineRoot.transform);
            StretchFull(backdropsParent.GetComponent<RectTransform>());
            for (int i = 0; i < 3; i++)
            {
                GameObject bd = CreateUIObject($"ReelBackdrop_{i + 1}", backdropsParent.transform);
                RectTransform bdRt = bd.GetComponent<RectTransform>();
                bdRt.anchoredPosition = reelOffsets[i];
                bdRt.sizeDelta = new Vector2(110f, 212f);
                Image bdImg = bd.AddComponent<Image>();
                bdImg.sprite = backdropSprites[i];
                bdImg.raycastTarget = false;
            }

            // 4b. 3 ReelColumn prefabs inside ReelWindow
            GameObject reelWindow = CreateUIObject("ReelWindow", machineRoot.transform);
            StretchFull(reelWindow.GetComponent<RectTransform>());

            ReelController[] reelControllers = new ReelController[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject reelGo = (GameObject)PrefabUtility.InstantiatePrefab(reelColumnPrefab, reelWindow.transform);
                reelGo.name = $"Reel{i + 1}";
                reelGo.GetComponent<RectTransform>().anchoredPosition = reelOffsets[i];
                reelControllers[i] = reelGo.GetComponent<ReelController>();
            }

            // 4c. Front cabinet frame (transparent cutouts reveal reels)
            GameObject cabinetFront = CreateUIObject("CabinetFront", machineRoot.transform);
            RectTransform frontRt = cabinetFront.GetComponent<RectTransform>();
            frontRt.anchoredPosition = Vector2.zero;
            frontRt.sizeDelta = new Vector2(617f, 624f);
            Image frontImg = cabinetFront.AddComponent<Image>();
            frontImg.sprite = LoadSprite("Assets/UI/Machine/slot-machine4.png", "slot-machine4_0");
            frontImg.preserveAspect = true;
            frontImg.raycastTarget = false;

            // 4d. Interactive Side Lever (Up / Down states)
            GameObject leverGo = CreateUIObject("LeverButton", machineRoot.transform);
            RectTransform leverRt = leverGo.GetComponent<RectTransform>();
            leverRt.anchoredPosition = new Vector2(274.5f, -119f);
            leverRt.sizeDelta = new Vector2(96f, 276f);
            Image leverHitbox = leverGo.AddComponent<Image>();
            leverHitbox.color = new Color(1f, 1f, 1f, 0f);
            Button leverButton = leverGo.AddComponent<Button>();

            GameObject leverUp = CreateUIObject("LeverUpVisual", leverGo.transform);
            RectTransform luRt = leverUp.GetComponent<RectTransform>();
            luRt.anchoredPosition = Vector2.zero;
            luRt.sizeDelta = new Vector2(94f, 272f);
            Image luImg = leverUp.AddComponent<Image>();
            luImg.sprite = LoadSprite("Assets/UI/Machine/slot-machine2.png", "slot-machine2_0");
            luImg.preserveAspect = true;
            luImg.raycastTarget = false;

            GameObject leverDown = CreateUIObject("LeverDownVisual", leverGo.transform);
            RectTransform ldRt = leverDown.GetComponent<RectTransform>();
            ldRt.anchoredPosition = new Vector2(0f, -162.5f);
            ldRt.sizeDelta = new Vector2(94f, 61f);
            Image ldImg = leverDown.AddComponent<Image>();
            ldImg.sprite = LoadSprite("Assets/UI/Machine/slot-machine3.png", "slot-machine3_0");
            ldImg.preserveAspect = true;
            ldImg.raycastTarget = false;
            leverDown.SetActive(false);

            // 5. Status Banner
            TMP_Text statusBanner = CreateTMP(
                "StatusBanner", canvasGo.transform, new Vector2(95f, -365f), new Vector2(780f, 44f),
                26f, FontStyles.Bold, Color.white);

            // 6. Bottom Control Dock
            Sprite rightNormal = LoadSprite("Assets/UI/Buttons/slot_machine_buttons-03.png", "slot_machine_buttons-03_0");
            Sprite rightHover = LoadSprite("Assets/UI/Buttons/slot_machine_buttons-03.png", "slot_machine_buttons-03_1");
            Sprite rightPressed = LoadSprite("Assets/UI/Buttons/slot_machine_buttons-03.png", "slot_machine_buttons-03_2");
            Sprite rightDisabled = LoadSprite("Assets/UI/Buttons/slot_machine_buttons-03.png", "slot_machine_buttons-03_3");

            Sprite leftNormal = LoadSprite("Assets/UI/Buttons/slot_machine_buttons-04.png", "slot_machine_buttons-04_0");
            Sprite leftHover = LoadSprite("Assets/UI/Buttons/slot_machine_buttons-04.png", "slot_machine_buttons-04_1");
            Sprite leftPressed = LoadSprite("Assets/UI/Buttons/slot_machine_buttons-04.png", "slot_machine_buttons-04_2");
            Sprite leftDisabled = LoadSprite("Assets/UI/Buttons/slot_machine_buttons-04.png", "slot_machine_buttons-04_3");

            Sprite closeNormal = LoadSprite("Assets/UI/Buttons/slot_machine_buttons-02.png", "slot_machine_buttons-02_0");
            Sprite closeHover = LoadSprite("Assets/UI/Buttons/slot_machine_buttons-02.png", "slot_machine_buttons-02_1");
            Sprite closePressed = LoadSprite("Assets/UI/Buttons/slot_machine_buttons-02.png", "slot_machine_buttons-02_2");
            Sprite closeDisabled = LoadSprite("Assets/UI/Buttons/slot_machine_buttons-02.png", "slot_machine_buttons-02_3");

            Button betDownBtn = CreateSpriteButton("BetDownButton", canvasGo.transform, new Vector2(-335f, -455f), new Vector2(82f, 82f), leftNormal, leftHover, leftPressed, leftDisabled);
            CreateTMP("BetControlCaption", canvasGo.transform, new Vector2(-240f, -455f), new Vector2(96f, 44f), 26f, FontStyles.Bold, new Color(1f, 0.86f, 0.45f, 1f), "BET");
            Button betUpBtn = CreateSpriteButton("BetUpButton", canvasGo.transform, new Vector2(-145f, -455f), new Vector2(82f, 82f), rightNormal, rightHover, rightPressed, rightDisabled);

            Button spinBtn = CreateLabeledBoxButton("SpinButton", canvasGo.transform, new Vector2(95f, -455f), new Vector2(280f, 96f), middleBox, "SPIN", 34f, out TMP_Text spinLabel);
            // Add subtle play-arrow icon inside SpinButton left side
            GameObject spinIcon = CreateUIObject("SpinArrowIcon", spinBtn.transform);
            RectTransform siRt = spinIcon.GetComponent<RectTransform>();
            siRt.anchoredPosition = new Vector2(-92f, 0f);
            siRt.sizeDelta = new Vector2(40f, 40f);
            Image siImg = spinIcon.AddComponent<Image>();
            siImg.sprite = rightNormal;
            siImg.preserveAspect = true;
            siImg.raycastTarget = false;
            spinLabel.rectTransform.anchoredPosition = new Vector2(16f, 0f);

            Button paytableBtn = CreateLabeledBoxButton("PaytableButton", canvasGo.transform, new Vector2(365f, -455f), new Vector2(175f, 82f), middleBox, "RULES", 24f, out _);
            Button muteBtn = CreateLabeledBoxButton("MuteButton", canvasGo.transform, new Vector2(560f, -455f), new Vector2(175f, 82f), middleBox, "SFX: ON", 24f, out TMP_Text muteLabel);

            // 7. Rules / Paytable Modal Overlay
            GameObject paytableOverlay = BuildPaytableModal(canvasGo.transform, popupPanel, closeNormal, closeHover, closePressed, closeDisabled, out Button closePaytableBtn, out TMP_Text paytableDetailsText);

            // 8. WinPopup Prefab Instance
            GameObject winPopupGo = (GameObject)PrefabUtility.InstantiatePrefab(winPopupPrefab, canvasGo.transform);
            winPopupGo.name = "WinPopup";
            WinPopupController winPopupCtrl = winPopupGo.GetComponent<WinPopupController>();

            // 9. GameManagers (AudioManager, UIManager, SlotGameManager)
            GameObject managersGo = new GameObject("GameManagers", typeof(AudioSource), typeof(AudioManager), typeof(UIManager), typeof(SlotGameManager));
            AudioSource audioSource = managersGo.GetComponent<AudioSource>();
            audioSource.playOnAwake = false;

            AudioManager audioMgr = managersGo.GetComponent<AudioManager>();
            SerializedObject audioSo = new SerializedObject(audioMgr);
            audioSo.FindProperty("sfxSource").objectReferenceValue = audioSource;
            audioSo.FindProperty("spinStartClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/spin_start.wav");
            audioSo.FindProperty("reelStopClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/reel_stop.wav");
            audioSo.FindProperty("winClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/win_chime.wav");
            audioSo.FindProperty("jackpotClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/jackpot.wav");
            audioSo.FindProperty("buttonClickClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/button_click.wav");
            audioSo.ApplyModifiedPropertiesWithoutUndo();

            UIManager uiMgr = managersGo.GetComponent<UIManager>();
            SerializedObject uiSo = new SerializedObject(uiMgr);
            uiSo.FindProperty("balanceText").objectReferenceValue = balanceText;
            uiSo.FindProperty("betText").objectReferenceValue = betText;
            uiSo.FindProperty("lastWinText").objectReferenceValue = lastWinText;
            uiSo.FindProperty("streakText").objectReferenceValue = streakText;
            uiSo.FindProperty("statusBannerText").objectReferenceValue = statusBanner;
            uiSo.FindProperty("spinButton").objectReferenceValue = spinBtn;
            uiSo.FindProperty("spinButtonLabel").objectReferenceValue = spinLabel;
            uiSo.FindProperty("leverButton").objectReferenceValue = leverButton;
            uiSo.FindProperty("betDownButton").objectReferenceValue = betDownBtn;
            uiSo.FindProperty("betUpButton").objectReferenceValue = betUpBtn;
            uiSo.FindProperty("paytableButton").objectReferenceValue = paytableBtn;
            uiSo.FindProperty("muteButton").objectReferenceValue = muteBtn;
            uiSo.FindProperty("muteButtonLabel").objectReferenceValue = muteLabel;
            uiSo.FindProperty("leverUpVisual").objectReferenceValue = leverUp;
            uiSo.FindProperty("leverDownVisual").objectReferenceValue = leverDown;
            uiSo.FindProperty("winPopup").objectReferenceValue = winPopupCtrl;
            uiSo.FindProperty("paytableOverlay").objectReferenceValue = paytableOverlay;
            uiSo.FindProperty("closePaytableButton").objectReferenceValue = closePaytableBtn;
            uiSo.FindProperty("paytableDetailsText").objectReferenceValue = paytableDetailsText;
            uiSo.ApplyModifiedPropertiesWithoutUndo();

            SlotGameManager gameMgr = managersGo.GetComponent<SlotGameManager>();
            SerializedObject gmSo = new SerializedObject(gameMgr);
            SerializedProperty symProp = gmSo.FindProperty("symbols");
            symProp.arraySize = symbols.Length;
            for (int i = 0; i < symbols.Length; i++)
            {
                symProp.GetArrayElementAtIndex(i).objectReferenceValue = symbols[i];
            }
            SerializedProperty reelsProp = gmSo.FindProperty("reels");
            reelsProp.arraySize = reelControllers.Length;
            for (int i = 0; i < reelControllers.Length; i++)
            {
                reelsProp.GetArrayElementAtIndex(i).objectReferenceValue = reelControllers[i];
            }
            gmSo.FindProperty("uiManager").objectReferenceValue = uiMgr;
            gmSo.FindProperty("audioManager").objectReferenceValue = audioMgr;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void BuildSidePaytableCard(Transform canvasParent, Sprite panelSprite, SymbolData[] symbols)
        {
            GameObject card = CreateUIObject("PaytablePanel", canvasParent);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(-625f, 18f);
            rt.sizeDelta = new Vector2(430f, 520f);
            Image img = card.AddComponent<Image>();
            img.sprite = panelSprite;
            img.color = new Color(1f, 1f, 1f, 0.94f);
            img.raycastTarget = false;

            CreateTMP("PaytableHeader", card.transform, new Vector2(0f, 200f), new Vector2(360f, 44f), 28f, FontStyles.Bold, new Color(1f, 0.85f, 0.30f, 1f), "PAYTABLE (3 OF A KIND)");

            // Display highest value symbols at top (reverse order: 7, BAR, Bell, Cherry)
            for (int i = 0; i < symbols.Length; i++)
            {
                SymbolData sym = symbols[symbols.Length - 1 - i];
                float rowY = 122f - (i * 80f);

                GameObject iconGo = CreateUIObject($"Icon_{sym.SymbolId}", card.transform);
                RectTransform iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchoredPosition = new Vector2(-125f, rowY);
                iconRt.sizeDelta = new Vector2(58f, 58f);
                Image iconImg = iconGo.AddComponent<Image>();
                iconImg.sprite = sym.Sprite;
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                string label = sym.GrantsFreeSpin
                    ? $"<b>{sym.DisplayName}</b>  <color=#69F0AE>{sym.PayoutMultiplier}x</color>\n<size=17><color=#FFD54F>+1 FREE SPIN</color></size>"
                    : $"<b>{sym.DisplayName}</b>  <color=#69F0AE>{sym.PayoutMultiplier}x</color>";

                TMP_Text rowText = CreateTMP($"Row_{sym.SymbolId}", card.transform, new Vector2(42f, rowY), new Vector2(245f, 64f), 22f, FontStyles.Normal, Color.white, label);
                rowText.alignment = TextAlignmentOptions.Left;
            }

            CreateTMP("BonusFooter", card.transform, new Vector2(0f, -195f), new Vector2(360f, 56f), 19f, FontStyles.Bold, new Color(0.55f, 0.96f, 0.72f, 1f), "BONUS: 2x–3x WIN STREAK\nMULTIPLIER ON CONSECUTIVE WINS!");
        }

        private static GameObject BuildPaytableModal(
            Transform canvasParent,
            Sprite panelSprite,
            Sprite closeNormal,
            Sprite closeHover,
            Sprite closePressed,
            Sprite closeDisabled,
            out Button closeBtn,
            out TMP_Text detailsText)
        {
            GameObject overlay = CreateUIObject("PaytableModal", canvasParent);
            StretchFull(overlay.GetComponent<RectTransform>());
            Image dim = overlay.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.07f, 0.74f);

            GameObject card = CreateUIObject("PaytableModalCard", overlay.transform);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchoredPosition = Vector2.zero;
            cardRt.sizeDelta = new Vector2(860f, 520f);
            Image cardImg = card.AddComponent<Image>();
            cardImg.sprite = panelSprite;
            cardImg.preserveAspect = true;

            CreateTMP("ModalTitle", card.transform, new Vector2(0f, 185f), new Vector2(680f, 56f), 40f, FontStyles.Bold, new Color(1f, 0.85f, 0.30f, 1f), "GAME RULES & PAYTABLE");
            detailsText = CreateTMP("ModalDetails", card.transform, new Vector2(0f, -15f), new Vector2(730f, 320f), 24f, FontStyles.Normal, Color.white);
            detailsText.alignment = TextAlignmentOptions.TopLeft;

            closeBtn = CreateSpriteButton("CloseRulesButton", card.transform, new Vector2(382f, 205f), new Vector2(64f, 64f), closeNormal, closeHover, closePressed, closeDisabled);
            overlay.SetActive(false);
            return overlay;
        }

        private static void EnsureEventSystem()
        {
            EventSystem es = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                GameObject esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es = esGo.GetComponent<EventSystem>();
            }
            else if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            InputSystemUIInputModule uiModule = es.GetComponent<InputSystemUIInputModule>();
            if (uiModule != null && uiModule.actionsAsset == null)
            {
                InputActionAsset defaultActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
                if (defaultActions != null)
                {
                    uiModule.actionsAsset = defaultActions;
                }
            }
        }

        private static void ConfigurePlayerAndBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, enabled: true)
            };

            PlayerSettings.productName = "Unity Slot Machine";
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.dataCaching = false;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Minimal);
        }

        private static TMP_Text CreateHudBox(string name, Transform parent, Vector2 pos, Vector2 size, Sprite boxSprite, string initialText)
        {
            GameObject box = CreateUIObject(name, parent);
            RectTransform rt = box.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = box.AddComponent<Image>();
            img.sprite = boxSprite;
            img.raycastTarget = false;

            return CreateTMP($"{name}_Text", box.transform, Vector2.zero, size - new Vector2(36f, 18f), 25f, FontStyles.Bold, Color.white, initialText);
        }

        private static Button CreateLabeledBoxButton(
            string name,
            Transform parent,
            Vector2 pos,
            Vector2 size,
            Sprite boxSprite,
            string label,
            float fontSize,
            out TMP_Text labelComponent)
        {
            GameObject go = CreateUIObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.sprite = boxSprite;

            Button btn = go.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 0.94f, 0.72f, 1f);
            cb.pressedColor = new Color(0.80f, 0.72f, 0.55f, 1f);
            cb.disabledColor = new Color(0.55f, 0.55f, 0.60f, 0.7f);
            btn.colors = cb;

            labelComponent = CreateTMP($"{name}_Label", go.transform, Vector2.zero, size - new Vector2(28f, 14f), fontSize, FontStyles.Bold, Color.white, label);
            return btn;
        }

        private static Button CreateSpriteButton(
            string name,
            Transform parent,
            Vector2 pos,
            Vector2 size,
            Sprite normal,
            Sprite highlighted,
            Sprite pressed,
            Sprite disabled)
        {
            GameObject go = CreateUIObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.sprite = normal;
            img.preserveAspect = true;

            Button btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = highlighted,
                pressedSprite = pressed,
                selectedSprite = highlighted,
                disabledSprite = disabled
            };
            return btn;
        }

        private static TMP_Text CreateTMP(
            string name,
            Transform parent,
            Vector2 pos,
            Vector2 size,
            float fontSize,
            FontStyles style,
            Color color,
            string text = "")
        {
            GameObject go = CreateUIObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;

            TMP_FontAsset defaultFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (defaultFont != null)
            {
                tmp.font = defaultFont;
            }

            return tmp;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, worldPositionStays: false);
            return go;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Sprite LoadSprite(string assetPath, string subSpriteName = null)
        {
            if (string.IsNullOrEmpty(subSpriteName))
            {
                Sprite single = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (single != null)
                {
                    return single;
                }
            }

            UnityEngine.Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            foreach (UnityEngine.Object obj in all)
            {
                if (obj is Sprite sprite)
                {
                    if (string.IsNullOrEmpty(subSpriteName) || sprite.name == subSpriteName)
                    {
                        return sprite;
                    }
                }
            }

            Debug.LogWarning($"[SlotProjectBuilder] Could not find sprite '{subSpriteName}' in '{assetPath}'.");
            return null;
        }

        private static void SaveAssetReplacing(UnityEngine.Object asset, string path)
        {
            if (AssetDatabase.LoadMainAssetAtPath(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
            AssetDatabase.CreateAsset(asset, path);
        }
    }
}
