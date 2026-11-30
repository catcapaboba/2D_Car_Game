using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Editor utility that creates pickup sprites/prefabs, configures CAR.prefab,
/// wires HUD/GameOver/Garage UI across levels, and places sample coins and fuel cans.
/// </summary>
public static class RaceMechanicsSetupTool
{
    private const string GroundLayerName = "Ground";
    private const string CarPrefabPath = "Assets/Prefabs/CAR.prefab";
    private const string CoinPrefabPath = "Assets/Prefabs/Coin.prefab";
    private const string FuelPrefabPath = "Assets/Prefabs/FuelCan.prefab";
    private const string SpritesFolder = "Assets/Sprites/Pickups";
    private const string CoinSpritePath = SpritesFolder + "/Coin.png";
    private const string FuelSpritePath = SpritesFolder + "/FuelCan.png";
    private const string WhiteSpritePath = SpritesFolder + "/WhiteSquare.png";

    private static readonly string[] ScenePaths =
    {
        "Assets/Scenes/Level1.unity",
        "Assets/Scenes/Level2.unity",
        "Assets/Scenes/Level3.unity"
    };

    [MenuItem("Tools/2D Race/Setup Fuel, Coins & Upgrades (All Scenes)")]
    public static void SetupAll()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        string activeScenePath = SceneManager.GetActiveScene().path;

        EnsureTagExists("Player");
        EnsureTagExists("deadZone");
        int groundLayer = EnsureLayerExists(GroundLayerName);

        Sprite whiteSprite = EnsureWhiteSquareSprite();
        Sprite coinSprite = EnsureCoinSprite();
        Sprite fuelSprite = EnsureFuelSprite();

        GameObject coinPrefab = EnsurePickupPrefab(CoinPrefabPath, "Coin", coinSprite, PickupType.Coin, 10, 0f, 0.38f);
        GameObject fuelPrefab = EnsurePickupPrefab(FuelPrefabPath, "FuelCan", fuelSprite, PickupType.Fuel, 0, 40f, 0.45f);

        ConfigureCarPrefab(groundLayer);

        foreach (string scenePath in ScenePaths)
        {
            if (File.Exists(scenePath))
            {
                SetupScene(scenePath, groundLayer, whiteSprite, coinPrefab, fuelPrefab);
            }
        }

        if (!string.IsNullOrEmpty(activeScenePath) && File.Exists(activeScenePath))
        {
            EditorSceneManager.OpenScene(activeScenePath, OpenSceneMode.Single);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        if (!Application.isBatchMode)
        {
            EditorUtility.DisplayDialog(
                "2D Race Setup",
                "Налаштування завершено!\n\nСтворено префаби монет і каністр, додано FuelSystem на авто, HUD, панель Game Over та Гараж у сцени Level1, Level2 і Level3.",
                "OK");
        }
    }

    [MenuItem("Tools/2D Race/Place Sample Coins & Fuel in Current Scene")]
    public static void PlaceSamplePickupsInCurrentScene()
    {
        int groundLayer = EnsureLayerExists(GroundLayerName);
        Sprite coinSprite = EnsureCoinSprite();
        Sprite fuelSprite = EnsureFuelSprite();
        GameObject coinPrefab = EnsurePickupPrefab(CoinPrefabPath, "Coin", coinSprite, PickupType.Coin, 10, 0f, 0.38f);
        GameObject fuelPrefab = EnsurePickupPrefab(FuelPrefabPath, "FuelCan", fuelSprite, PickupType.Fuel, 0, 40f, 0.45f);

        AssignGroundLayerInScene(groundLayer);
        PlaceSamplePickups(groundLayer, coinPrefab, fuelPrefab, forceReplace: true);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    [MenuItem("Tools/2D Race/Create New Level Template")]
    public static void CreateNewLevelTemplate()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        string sourceScene = "Assets/Scenes/Level1.unity";
        if (!File.Exists(sourceScene))
        {
            EditorUtility.DisplayDialog("Помилка", "Не знайдено Assets/Scenes/Level1.unity для шаблону.", "OK");
            return;
        }

        int index = 3;
        while (File.Exists($"Assets/Scenes/Level{index}.unity"))
        {
            index++;
        }

        string newScenePath = $"Assets/Scenes/Level{index}.unity";
        AssetDatabase.CopyAsset(sourceScene, newScenePath);
        AssetDatabase.Refresh();

        List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        buildScenes.Add(new EditorBuildSettingsScene(newScenePath, true));
        EditorBuildSettings.scenes = buildScenes.ToArray();

        EditorSceneManager.OpenScene(newScenePath, OpenSceneMode.Single);
        EditorUtility.DisplayDialog("Новий рівень", $"Створено {newScenePath} і додано в Build Settings!", "OK");
    }

    private static void ConfigureCarPrefab(int groundLayer)
    {
        if (!File.Exists(CarPrefabPath)) return;

        GameObject carRoot = PrefabUtility.LoadPrefabContents(CarPrefabPath);
        carRoot.tag = "Player";

        if (carRoot.GetComponent<FuelSystem>() == null)
        {
            carRoot.AddComponent<FuelSystem>();
        }

        CarController carController = carRoot.GetComponent<CarController>();
        if (carController != null)
        {
            SerializedObject so = new SerializedObject(carController);
            SerializedProperty groundProp = so.FindProperty("groundLayer");
            if (groundProp != null)
            {
                groundProp.intValue = 1 << groundLayer;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        PrefabUtility.SaveAsPrefabAsset(carRoot, CarPrefabPath);
        PrefabUtility.UnloadPrefabContents(carRoot);
    }

    private static void SetupScene(
        string scenePath,
        int groundLayer,
        Sprite whiteSprite,
        GameObject coinPrefab,
        GameObject fuelPrefab)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        AssignGroundLayerInScene(groundLayer);

        CarController car = Object.FindObjectOfType<CarController>();
        if (car != null)
        {
            car.gameObject.tag = "Player";
            if (car.GetComponent<FuelSystem>() == null)
            {
                car.gameObject.AddComponent<FuelSystem>();
            }
            SerializedObject carSo = new SerializedObject(car);
            SerializedProperty groundProp = carSo.FindProperty("groundLayer");
            if (groundProp != null)
            {
                groundProp.intValue = 1 << groundLayer;
                carSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        FinishZone finishZone = Object.FindObjectOfType<FinishZone>();
        GameObject levelCompletePanel = null;
        if (finishZone != null)
        {
            SerializedObject finishSo = new SerializedObject(finishZone);
            SerializedProperty panelProp = finishSo.FindProperty("levelCompletePanel");
            if (panelProp != null)
            {
                levelCompletePanel = panelProp.objectReferenceValue as GameObject;
            }
        }

        RaceGameManager gameManager = EnsureRaceGameManager();
        BuildOrUpdateSceneUI(gameManager, levelCompletePanel, car, whiteSprite);
        PlaceSamplePickups(groundLayer, coinPrefab, fuelPrefab, forceReplace: false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static RaceGameManager EnsureRaceGameManager()
    {
        RaceGameManager existing = Object.FindObjectOfType<RaceGameManager>();
        if (existing != null) return existing;

        GameObject go = new GameObject("RaceGameManager");
        return go.AddComponent<RaceGameManager>();
    }

    private static void BuildOrUpdateSceneUI(
        RaceGameManager gameManager,
        GameObject levelCompletePanel,
        CarController car,
        Sprite whiteSprite)
    {
        GameObject existingCanvasGo = GameObject.Find("RaceUI_Canvas");
        if (existingCanvasGo != null)
        {
            Object.DestroyImmediate(existingCanvasGo);
        }

        Font uiFont = GetDefaultUIFont();

        GameObject canvasGo = new GameObject("RaceUI_Canvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 25;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();

        // 1. Top HUD bar
        GameObject hudGo = CreatePanel("RaceHUD", canvasGo.transform, new Color(0f, 0f, 0f, 0f));
        Image hudBg = hudGo.GetComponent<Image>();
        if (hudBg != null)
        {
            hudBg.raycastTarget = false;
        }
        StretchFull(hudGo.GetComponent<RectTransform>());
        RaceHUD raceHud = hudGo.AddComponent<RaceHUD>();

        GameObject topBar = CreatePanel("TopBar", hudGo.transform, new Color(0.08f, 0.1f, 0.14f, 0.72f));
        RectTransform topBarRt = topBar.GetComponent<RectTransform>();
        topBarRt.anchorMin = new Vector2(0f, 1f);
        topBarRt.anchorMax = new Vector2(1f, 1f);
        topBarRt.pivot = new Vector2(0.5f, 1f);
        topBarRt.anchoredPosition = Vector2.zero;
        topBarRt.sizeDelta = new Vector2(0f, 110f);

        // Fuel bar background + fill
        GameObject fuelBg = CreatePanel("FuelBarBG", topBar.transform, new Color(0.2f, 0.22f, 0.26f, 0.95f));
        RectTransform fuelBgRt = fuelBg.GetComponent<RectTransform>();
        fuelBgRt.anchorMin = new Vector2(0f, 0.5f);
        fuelBgRt.anchorMax = new Vector2(0f, 0.5f);
        fuelBgRt.pivot = new Vector2(0f, 0.5f);
        fuelBgRt.anchoredPosition = new Vector2(30f, 0f);
        fuelBgRt.sizeDelta = new Vector2(380f, 44f);

        GameObject fuelFillGo = new GameObject("FuelFill");
        fuelFillGo.transform.SetParent(fuelBg.transform, false);
        RectTransform fuelFillRt = fuelFillGo.AddComponent<RectTransform>();
        fuelFillRt.anchorMin = Vector2.zero;
        fuelFillRt.anchorMax = Vector2.one;
        fuelFillRt.offsetMin = new Vector2(4f, 4f);
        fuelFillRt.offsetMax = new Vector2(-4f, -4f);

        Image fuelFillImage = fuelFillGo.AddComponent<Image>();
        fuelFillImage.sprite = whiteSprite;
        fuelFillImage.type = Image.Type.Filled;
        fuelFillImage.fillMethod = Image.FillMethod.Horizontal;
        fuelFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        fuelFillImage.fillAmount = 1f;
        fuelFillImage.color = new Color(0.22f, 0.78f, 0.35f, 1f);

        Text fuelText = CreateText(
            "FuelText",
            fuelBg.transform,
            uiFont,
            "Паливо: 100/100",
            24,
            TextAnchor.MiddleCenter,
            Color.white);
        StretchFull(fuelText.GetComponent<RectTransform>());

        Text lowFuelWarning = CreateText(
            "LowFuelWarning",
            hudGo.transform,
            uiFont,
            "МАЛО ПАЛИВА!",
            34,
            TextAnchor.MiddleCenter,
            new Color(1f, 0.32f, 0.25f, 1f));
        RectTransform lowFuelRt = lowFuelWarning.GetComponent<RectTransform>();
        lowFuelRt.anchorMin = new Vector2(0.5f, 1f);
        lowFuelRt.anchorMax = new Vector2(0.5f, 1f);
        lowFuelRt.pivot = new Vector2(0.5f, 1f);
        lowFuelRt.anchoredPosition = new Vector2(0f, -125f);
        lowFuelRt.sizeDelta = new Vector2(420f, 50f);
        lowFuelWarning.gameObject.SetActive(false);

        // Coins & Speed
        Text totalCoinsText = CreateText(
            "TotalCoinsText",
            topBar.transform,
            uiFont,
            "Монети: 0",
            30,
            TextAnchor.MiddleLeft,
            new Color(1f, 0.84f, 0.25f, 1f));
        RectTransform coinsRt = totalCoinsText.GetComponent<RectTransform>();
        coinsRt.anchorMin = new Vector2(0f, 0.5f);
        coinsRt.anchorMax = new Vector2(0f, 0.5f);
        coinsRt.pivot = new Vector2(0f, 0.5f);
        coinsRt.anchoredPosition = new Vector2(440f, 14f);
        coinsRt.sizeDelta = new Vector2(300f, 40f);

        Text runCoinsText = CreateText(
            "RunCoinsText",
            topBar.transform,
            uiFont,
            "+0 за заїзд",
            22,
            TextAnchor.MiddleLeft,
            new Color(0.9f, 0.9f, 0.9f, 0.9f));
        RectTransform runCoinsRt = runCoinsText.GetComponent<RectTransform>();
        runCoinsRt.anchorMin = new Vector2(0f, 0.5f);
        runCoinsRt.anchorMax = new Vector2(0f, 0.5f);
        runCoinsRt.pivot = new Vector2(0f, 0.5f);
        runCoinsRt.anchoredPosition = new Vector2(440f, -18f);
        runCoinsRt.sizeDelta = new Vector2(300f, 32f);

        Text speedText = CreateText(
            "SpeedText",
            topBar.transform,
            uiFont,
            "0 км/год",
            28,
            TextAnchor.MiddleCenter,
            Color.white);
        RectTransform speedRt = speedText.GetComponent<RectTransform>();
        speedRt.anchorMin = new Vector2(0.5f, 0.5f);
        speedRt.anchorMax = new Vector2(0.5f, 0.5f);
        speedRt.anchoredPosition = new Vector2(120f, 0f);
        speedRt.sizeDelta = new Vector2(220f, 50f);

        // Top-right Garage & Restart buttons
        Button hudGarageBtn = CreateButton(
            "HudGarageButton",
            topBar.transform,
            uiFont,
            "ГАРАЖ",
            new Color(0.18f, 0.55f, 0.92f, 1f),
            26);
        RectTransform hudGarageRt = hudGarageBtn.GetComponent<RectTransform>();
        hudGarageRt.anchorMin = new Vector2(1f, 0.5f);
        hudGarageRt.anchorMax = new Vector2(1f, 0.5f);
        hudGarageRt.pivot = new Vector2(1f, 0.5f);
        hudGarageRt.anchoredPosition = new Vector2(-210f, 0f);
        hudGarageRt.sizeDelta = new Vector2(170f, 60f);
        UnityEventTools.AddPersistentListener(hudGarageBtn.onClick, gameManager.OpenGarage);

        Button hudRestartBtn = CreateButton(
            "HudRestartButton",
            topBar.transform,
            uiFont,
            "ЗАНОВО",
            new Color(0.32f, 0.36f, 0.42f, 1f),
            24);
        RectTransform hudRestartRt = hudRestartBtn.GetComponent<RectTransform>();
        hudRestartRt.anchorMin = new Vector2(1f, 0.5f);
        hudRestartRt.anchorMax = new Vector2(1f, 0.5f);
        hudRestartRt.pivot = new Vector2(1f, 0.5f);
        hudRestartRt.anchoredPosition = new Vector2(-25f, 0f);
        hudRestartRt.sizeDelta = new Vector2(165f, 60f);
        UnityEventTools.AddPersistentListener(hudRestartBtn.onClick, gameManager.RestartLevel);

        // Touch/Mouse Pedals at bottom corners
        CreatePedalButton("BrakePedal", hudGo.transform, uiFont, "ГАЛЬМА", false, car);
        CreatePedalButton("GasPedal", hudGo.transform, uiFont, "ГАЗ", true, car);

        // Wire RaceHUD
        SerializedObject hudSo = new SerializedObject(raceHud);
        hudSo.FindProperty("fuelSystem").objectReferenceValue = car != null ? car.GetComponent<FuelSystem>() : null;
        hudSo.FindProperty("carRigidbody").objectReferenceValue = car != null ? car.GetComponent<Rigidbody2D>() : null;
        hudSo.FindProperty("fuelFillImage").objectReferenceValue = fuelFillImage;
        hudSo.FindProperty("fuelValueText").objectReferenceValue = fuelText;
        hudSo.FindProperty("lowFuelWarning").objectReferenceValue = lowFuelWarning.gameObject;
        hudSo.FindProperty("totalCoinsText").objectReferenceValue = totalCoinsText;
        hudSo.FindProperty("runCoinsText").objectReferenceValue = runCoinsText;
        hudSo.FindProperty("speedText").objectReferenceValue = speedText;
        hudSo.ApplyModifiedPropertiesWithoutUndo();

        // 2. Game Over Panel
        GameObject gameOverPanel = CreatePanel("GameOverPanel", canvasGo.transform, new Color(0f, 0f, 0f, 0.72f));
        StretchFull(gameOverPanel.GetComponent<RectTransform>());

        GameObject goCard = CreatePanel("Card", gameOverPanel.transform, new Color(0.14f, 0.16f, 0.22f, 0.98f));
        RectTransform goCardRt = goCard.GetComponent<RectTransform>();
        goCardRt.anchorMin = new Vector2(0.5f, 0.5f);
        goCardRt.anchorMax = new Vector2(0.5f, 0.5f);
        goCardRt.sizeDelta = new Vector2(680f, 420f);

        Text goTitle = CreateText("Title", goCard.transform, uiFont, "ЗАЇЗД ЗАВЕРШЕНО", 44, TextAnchor.MiddleCenter, new Color(1f, 0.42f, 0.35f, 1f));
        RectTransform goTitleRt = goTitle.GetComponent<RectTransform>();
        goTitleRt.anchorMin = new Vector2(0.5f, 1f);
        goTitleRt.anchorMax = new Vector2(0.5f, 1f);
        goTitleRt.anchoredPosition = new Vector2(0f, -70f);
        goTitleRt.sizeDelta = new Vector2(620f, 70f);

        Text goReasonText = CreateText("ReasonText", goCard.transform, uiFont, "Закінчилось паливо!", 32, TextAnchor.MiddleCenter, Color.white);
        RectTransform goReasonRt = goReasonText.GetComponent<RectTransform>();
        goReasonRt.anchorMin = new Vector2(0.5f, 0.5f);
        goReasonRt.anchorMax = new Vector2(0.5f, 0.5f);
        goReasonRt.anchoredPosition = new Vector2(0f, 20f);
        goReasonRt.sizeDelta = new Vector2(620f, 80f);

        Button goRetryBtn = CreateButton("RetryButton", goCard.transform, uiFont, "ЩЕ РАЗ", new Color(0.22f, 0.72f, 0.35f, 1f), 30);
        RectTransform goRetryRt = goRetryBtn.GetComponent<RectTransform>();
        goRetryRt.anchorMin = new Vector2(0.5f, 0f);
        goRetryRt.anchorMax = new Vector2(0.5f, 0f);
        goRetryRt.anchoredPosition = new Vector2(-145f, 85f);
        goRetryRt.sizeDelta = new Vector2(250f, 76f);
        UnityEventTools.AddPersistentListener(goRetryBtn.onClick, gameManager.RestartLevel);

        Button goGarageBtn = CreateButton("GarageButton", goCard.transform, uiFont, "ГАРАЖ", new Color(0.18f, 0.55f, 0.92f, 1f), 30);
        RectTransform goGarageRt = goGarageBtn.GetComponent<RectTransform>();
        goGarageRt.anchorMin = new Vector2(0.5f, 0f);
        goGarageRt.anchorMax = new Vector2(0.5f, 0f);
        goGarageRt.anchoredPosition = new Vector2(145f, 85f);
        goGarageRt.sizeDelta = new Vector2(250f, 76f);
        UnityEventTools.AddPersistentListener(goGarageBtn.onClick, gameManager.OpenGarage);

        gameOverPanel.SetActive(false);

        // 3. Garage / Upgrades Panel
        GaragePanelUI garagePanel = BuildGaragePanel(canvasGo.transform, uiFont, gameManager);
        garagePanel.gameObject.SetActive(false);

        // 4. Add a Garage button to existing LevelCompletePanel if present and missing
        if (levelCompletePanel != null)
        {
            Transform existingFinishGarage = levelCompletePanel.transform.Find("FinishGarageButton");
            if (existingFinishGarage == null)
            {
                Button finishGarageBtn = CreateButton(
                    "FinishGarageButton",
                    levelCompletePanel.transform,
                    uiFont,
                    "ГАРАЖ / АПГРЕЙДИ",
                    new Color(0.18f, 0.55f, 0.92f, 1f),
                    24);
                RectTransform fgRt = finishGarageBtn.GetComponent<RectTransform>();
                fgRt.anchorMin = new Vector2(0.5f, 0f);
                fgRt.anchorMax = new Vector2(0.5f, 0f);
                fgRt.anchoredPosition = new Vector2(0f, 55f);
                fgRt.sizeDelta = new Vector2(280f, 54f);
                UnityEventTools.AddPersistentListener(finishGarageBtn.onClick, gameManager.OpenGarage);
            }
        }

        // Wire RaceGameManager
        SerializedObject gmSo = new SerializedObject(gameManager);
        SerializedProperty hudProp = gmSo.FindProperty("hudPanel");
        if (hudProp != null)
        {
            hudProp.objectReferenceValue = hudGo;
        }
        gmSo.FindProperty("levelCompletePanel").objectReferenceValue = levelCompletePanel;
        gmSo.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
        gmSo.FindProperty("gameOverReasonText").objectReferenceValue = goReasonText;
        gmSo.FindProperty("garagePanel").objectReferenceValue = garagePanel;
        gmSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GaragePanelUI BuildGaragePanel(Transform parent, Font uiFont, RaceGameManager gameManager)
    {
        GameObject overlay = CreatePanel("GaragePanel", parent, new Color(0f, 0f, 0f, 0.8f));
        StretchFull(overlay.GetComponent<RectTransform>());
        GaragePanelUI garage = overlay.AddComponent<GaragePanelUI>();

        GameObject window = CreatePanel("Window", overlay.transform, new Color(0.12f, 0.14f, 0.19f, 0.98f));
        RectTransform winRt = window.GetComponent<RectTransform>();
        winRt.anchorMin = new Vector2(0.5f, 0.5f);
        winRt.anchorMax = new Vector2(0.5f, 0.5f);
        winRt.sizeDelta = new Vector2(980f, 760f);

        Text header = CreateText("Header", window.transform, uiFont, "ГАРАЖ ТА АПГРЕЙДИ", 42, TextAnchor.MiddleLeft, Color.white);
        RectTransform headerRt = header.GetComponent<RectTransform>();
        headerRt.anchorMin = new Vector2(0f, 1f);
        headerRt.anchorMax = new Vector2(0f, 1f);
        headerRt.pivot = new Vector2(0f, 1f);
        headerRt.anchoredPosition = new Vector2(40f, -25f);
        headerRt.sizeDelta = new Vector2(520f, 60f);

        Text coinsText = CreateText("CoinsText", window.transform, uiFont, "Баланс: 0 монет", 32, TextAnchor.MiddleRight, new Color(1f, 0.84f, 0.25f, 1f));
        RectTransform coinsRt = coinsText.GetComponent<RectTransform>();
        coinsRt.anchorMin = new Vector2(1f, 1f);
        coinsRt.anchorMax = new Vector2(1f, 1f);
        coinsRt.pivot = new Vector2(1f, 1f);
        coinsRt.anchoredPosition = new Vector2(-40f, -25f);
        coinsRt.sizeDelta = new Vector2(360f, 60f);

        UpgradeType[] types =
        {
            UpgradeType.Engine,
            UpgradeType.FuelTank,
            UpgradeType.Suspension,
            UpgradeType.Tires
        };

        SerializedObject garageSo = new SerializedObject(garage);
        garageSo.FindProperty("coinsText").objectReferenceValue = coinsText;
        SerializedProperty rowsProp = garageSo.FindProperty("rows");
        rowsProp.arraySize = types.Length;

        for (int i = 0; i < types.Length; i++)
        {
            GameObject rowGo = CreatePanel($"Row_{types[i]}", window.transform, new Color(0.18f, 0.21f, 0.28f, 1f));
            RectTransform rowRt = rowGo.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.5f, 1f);
            rowRt.anchorMax = new Vector2(0.5f, 1f);
            rowRt.pivot = new Vector2(0.5f, 1f);
            rowRt.anchoredPosition = new Vector2(0f, -110f - i * 125f);
            rowRt.sizeDelta = new Vector2(900f, 108f);

            Text title = CreateText("Title", rowGo.transform, uiFont, types[i].ToString(), 30, TextAnchor.MiddleLeft, Color.white);
            RectTransform titleRt = title.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 0.5f);
            titleRt.anchorMax = new Vector2(0f, 0.5f);
            titleRt.pivot = new Vector2(0f, 0.5f);
            titleRt.anchoredPosition = new Vector2(24f, 18f);
            titleRt.sizeDelta = new Vector2(400f, 40f);

            Text desc = CreateText("Description", rowGo.transform, uiFont, string.Empty, 22, TextAnchor.MiddleLeft, new Color(0.75f, 0.8f, 0.88f, 1f));
            RectTransform descRt = desc.GetComponent<RectTransform>();
            descRt.anchorMin = new Vector2(0f, 0.5f);
            descRt.anchorMax = new Vector2(0f, 0.5f);
            descRt.pivot = new Vector2(0f, 0.5f);
            descRt.anchoredPosition = new Vector2(24f, -20f);
            descRt.sizeDelta = new Vector2(460f, 34f);

            Text level = CreateText("Level", rowGo.transform, uiFont, "Рів. 1/5", 28, TextAnchor.MiddleCenter, new Color(0.45f, 0.88f, 1f, 1f));
            RectTransform lvlRt = level.GetComponent<RectTransform>();
            lvlRt.anchorMin = new Vector2(0.5f, 0.5f);
            lvlRt.anchorMax = new Vector2(0.5f, 0.5f);
            lvlRt.anchoredPosition = new Vector2(115f, 0f);
            lvlRt.sizeDelta = new Vector2(160f, 44f);

            Button buyBtn = CreateButton("BuyButton", rowGo.transform, uiFont, "КУПИТИ", new Color(0.22f, 0.72f, 0.35f, 1f), 26);
            RectTransform buyRt = buyBtn.GetComponent<RectTransform>();
            buyRt.anchorMin = new Vector2(1f, 0.5f);
            buyRt.anchorMax = new Vector2(1f, 0.5f);
            buyRt.pivot = new Vector2(1f, 0.5f);
            buyRt.anchoredPosition = new Vector2(-24f, 0f);
            buyRt.sizeDelta = new Vector2(200f, 70f);
            Text buyText = buyBtn.GetComponentInChildren<Text>();

            SerializedProperty elem = rowsProp.GetArrayElementAtIndex(i);
            elem.FindPropertyRelative("upgradeType").enumValueIndex = (int)types[i];
            elem.FindPropertyRelative("titleText").objectReferenceValue = title;
            elem.FindPropertyRelative("descriptionText").objectReferenceValue = desc;
            elem.FindPropertyRelative("levelText").objectReferenceValue = level;
            elem.FindPropertyRelative("costText").objectReferenceValue = buyText;
            elem.FindPropertyRelative("buyButton").objectReferenceValue = buyBtn;
        }

        garageSo.ApplyModifiedPropertiesWithoutUndo();

        // Footer buttons
        Button closeBtn = CreateButton("CloseButton", window.transform, uiFont, "ПРОДОВЖИТИ", new Color(0.22f, 0.6f, 0.92f, 1f), 28);
        RectTransform closeRt = closeBtn.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(0.5f, 0f);
        closeRt.anchorMax = new Vector2(0.5f, 0f);
        closeRt.anchoredPosition = new Vector2(-220f, 65f);
        closeRt.sizeDelta = new Vector2(260f, 68f);
        UnityEventTools.AddPersistentListener(closeBtn.onClick, garage.CloseFromButton);

        Button restartBtn = CreateButton("RestartButton", window.transform, uiFont, "ЗАНОВО", new Color(0.35f, 0.4f, 0.48f, 1f), 28);
        RectTransform restartRt = restartBtn.GetComponent<RectTransform>();
        restartRt.anchorMin = new Vector2(0.5f, 0f);
        restartRt.anchorMax = new Vector2(0.5f, 0f);
        restartRt.anchoredPosition = new Vector2(70f, 65f);
        restartRt.sizeDelta = new Vector2(220f, 68f);
        UnityEventTools.AddPersistentListener(restartBtn.onClick, garage.RestartFromButton);

        Button resetBtn = CreateButton("ResetButton", window.transform, uiFont, "СКИНУТИ", new Color(0.75f, 0.25f, 0.25f, 1f), 24);
        RectTransform resetRt = resetBtn.GetComponent<RectTransform>();
        resetRt.anchorMin = new Vector2(0.5f, 0f);
        resetRt.anchorMax = new Vector2(0.5f, 0f);
        resetRt.anchoredPosition = new Vector2(330f, 65f);
        resetRt.sizeDelta = new Vector2(200f, 68f);
        UnityEventTools.AddPersistentListener(resetBtn.onClick, garage.ResetProgressFromButton);

        return garage;
    }

    private static void CreatePedalButton(
        string name,
        Transform parent,
        Font uiFont,
        string label,
        bool isGas,
        CarController car)
    {
        Color color = isGas
            ? new Color(0.18f, 0.65f, 0.3f, 0.72f)
            : new Color(0.78f, 0.28f, 0.22f, 0.72f);

        Button btn = CreateButton(name, parent, uiFont, label, color, 28);
        RectTransform rt = btn.GetComponent<RectTransform>();
        if (isGas)
        {
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-35f, 35f);
        }
        else
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(35f, 35f);
        }
        rt.sizeDelta = new Vector2(190f, 110f);

        PedalHoldButton hold = btn.gameObject.AddComponent<PedalHoldButton>();
        SerializedObject so = new SerializedObject(hold);
        so.FindProperty("role").enumValueIndex = isGas ? (int)PedalHoldButton.PedalRole.Gas : (int)PedalHoldButton.PedalRole.Brake;
        so.FindProperty("carController").objectReferenceValue = car;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void PlaceSamplePickups(
        int groundLayer,
        GameObject coinPrefab,
        GameObject fuelPrefab,
        bool forceReplace)
    {
        GameObject existingContainer = GameObject.Find("LevelPickups");
        if (existingContainer != null)
        {
            if (!forceReplace) return;
            Object.DestroyImmediate(existingContainer);
        }

        CarController car = Object.FindObjectOfType<CarController>();
        FinishZone finish = Object.FindObjectOfType<FinishZone>();

        float startX = car != null ? car.transform.position.x + 4f : 3f;
        float endX = finish != null ? finish.transform.position.x - 3f : startX + 36f;
        if (endX <= startX + 4f)
        {
            endX = startX + 30f;
        }

        GameObject container = new GameObject("LevelPickups");
        Physics2D.SyncTransforms();

        int groundMask = 1 << groundLayer;
        int steps = Mathf.Max(6, Mathf.FloorToInt((endX - startX) / 3.2f));

        for (int i = 0; i <= steps; i++)
        {
            float t = (float)i / steps;
            float x = Mathf.Lerp(startX, endX, t);

            RaycastHit2D hit = Physics2D.Raycast(new Vector2(x, 80f), Vector2.down, 160f, groundMask);
            if (hit.collider == null) continue;

            bool placeFuel = i > 0 && i % 4 == 0;
            GameObject prefab = placeFuel ? fuelPrefab : coinPrefab;
            if (prefab == null) continue;

            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, container.transform) as GameObject;
            if (instance != null)
            {
                instance.transform.position = new Vector3(x, hit.point.y + (placeFuel ? 0.9f : 1.05f), 0f);
            }
        }
    }

    private static void AssignGroundLayerInScene(int groundLayer)
    {
        foreach (GameObject go in Object.FindObjectsOfType<GameObject>())
        {
            if (go.layer == 0 && go.name.StartsWith("Ground"))
            {
                go.layer = groundLayer;
            }
        }
    }

    private static GameObject EnsurePickupPrefab(
        string prefabPath,
        string name,
        Sprite sprite,
        PickupType pickupType,
        int coinAmount,
        float fuelAmount,
        float colliderRadius)
    {
        string dir = Path.GetDirectoryName(prefabPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        GameObject temp = new GameObject(name);
        SpriteRenderer sr = temp.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 2;

        CircleCollider2D col = temp.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = colliderRadius;

        PickupItem pickup = temp.AddComponent<PickupItem>();
        SerializedObject so = new SerializedObject(pickup);
        so.FindProperty("pickupType").enumValueIndex = (int)pickupType;
        so.FindProperty("coinAmount").intValue = coinAmount;
        so.FindProperty("fuelAmount").floatValue = fuelAmount;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
        Object.DestroyImmediate(temp);
        return prefab;
    }

    private static Sprite EnsureWhiteSquareSprite()
    {
        if (!Directory.Exists(SpritesFolder)) Directory.CreateDirectory(SpritesFolder);

        if (!File.Exists(WhiteSpritePath))
        {
            Texture2D tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[64];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(WhiteSpritePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(WhiteSpritePath);
        }

        ConfigureSpriteImporter(WhiteSpritePath, 8f);
        return AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
    }

    private static Sprite EnsureCoinSprite()
    {
        if (!Directory.Exists(SpritesFolder)) Directory.CreateDirectory(SpritesFolder);

        if (!File.Exists(CoinSpritePath))
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    if (dist <= 28f && dist > 25f)
                        tex.SetPixel(x, y, new Color(0.75f, 0.52f, 0.05f, 1f));
                    else if (dist <= 25f && dist > 19f)
                        tex.SetPixel(x, y, new Color(1f, 0.84f, 0.16f, 1f));
                    else if (dist <= 19f && dist > 16f)
                        tex.SetPixel(x, y, new Color(0.88f, 0.64f, 0.08f, 1f));
                    else if (dist <= 16f)
                        tex.SetPixel(x, y, new Color(1f, 0.9f, 0.35f, 1f));
                    else
                        tex.SetPixel(x, y, Color.clear);
                }
            }

            tex.Apply();
            File.WriteAllBytes(CoinSpritePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(CoinSpritePath);
        }

        ConfigureSpriteImporter(CoinSpritePath, 64f);
        return AssetDatabase.LoadAssetAtPath<Sprite>(CoinSpritePath);
    }

    private static Sprite EnsureFuelSprite()
    {
        if (!Directory.Exists(SpritesFolder)) Directory.CreateDirectory(SpritesFolder);

        if (!File.Exists(FuelSpritePath))
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool body = x >= 12 && x <= 51 && y >= 8 && y <= 48;
                    bool neck = x >= 16 && x <= 28 && y > 48 && y <= 56;
                    bool handleCutout = x >= 34 && x <= 44 && y >= 38 && y <= 44;
                    bool stripe = x >= 18 && x <= 45 && y >= 18 && y <= 28;

                    if (handleCutout)
                        tex.SetPixel(x, y, Color.clear);
                    else if (stripe)
                        tex.SetPixel(x, y, Color.white);
                    else if (neck)
                        tex.SetPixel(x, y, new Color(0.95f, 0.8f, 0.15f, 1f));
                    else if (body)
                        tex.SetPixel(x, y, new Color(0.88f, 0.18f, 0.18f, 1f));
                    else
                        tex.SetPixel(x, y, Color.clear);
                }
            }

            tex.Apply();
            File.WriteAllBytes(FuelSpritePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(FuelSpritePath);
        }

        ConfigureSpriteImporter(FuelSpritePath, 64f);
        return AssetDatabase.LoadAssetAtPath<Sprite>(FuelSpritePath);
    }

    private static void ConfigureSpriteImporter(string assetPath, float pixelsPerUnit)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return;

        bool changed = false;
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            changed = true;
        }
        if (importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            changed = true;
        }
        if (!Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit))
        {
            importer.spritePixelsPerUnit = pixelsPerUnit;
            changed = true;
        }

        if (changed)
        {
            importer.SaveAndReimport();
        }
    }

    private static void EnsureTagExists(string tagName)
    {
        foreach (string existingTag in UnityEditorInternal.InternalEditorUtility.tags)
        {
            if (existingTag == tagName) return;
        }

        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");
        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tagName;
        tagManager.ApplyModifiedProperties();
    }

    private static int EnsureLayerExists(string layerName)
    {
        int existing = LayerMask.NameToLayer(layerName);
        if (existing != -1) return existing;

        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layersProp = tagManager.FindProperty("layers");
        for (int i = 8; i < layersProp.arraySize; i++)
        {
            SerializedProperty sp = layersProp.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(sp.stringValue))
            {
                sp.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                return i;
            }
        }
        return 0;
    }

    private static Font GetDefaultUIFont()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return font;
    }

    private static GameObject CreatePanel(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        Image img = go.AddComponent<Image>();
        img.color = color;
        return go;
    }

    private static Text CreateText(
        string name,
        Transform parent,
        Font font,
        string content,
        int fontSize,
        TextAnchor alignment,
        Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        Text text = go.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateButton(
        string name,
        Transform parent,
        Font font,
        string label,
        Color bgColor,
        int fontSize)
    {
        GameObject go = CreatePanel(name, parent, bgColor);
        Button btn = go.AddComponent<Button>();
        Text txt = CreateText("Label", go.transform, font, label, fontSize, TextAnchor.MiddleCenter, Color.white);
        StretchFull(txt.GetComponent<RectTransform>());
        return btn;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
