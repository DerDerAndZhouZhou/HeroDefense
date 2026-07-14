using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BridgeDefenseGame : MonoBehaviour
{
    private enum Phase
    {
        Entry,
        Playing,
        Paused,
        Result
    }

    private enum TargetKind
    {
        RewardTower,
        ZombiePack,
        RedPlatform,
        Boss
    }

    private enum BoostKind
    {
        AttackMultiply,
        AttackAdd,
        CountAdd
    }

    private sealed class BattleTarget
    {
        public TargetKind Kind;
        public GameObject Root;
        public double Hp;
        public double MaxHp;
        public float X;
        public float Y;
        public float Speed;
        public int RewardCount;
        public int RewardAttack;
        public TextMesh Label;
        public bool Dead;
        public string Name;
    }

    private sealed class BoostOption
    {
        public GameObject Root;
        public BoostKind Kind;
        public float X;
        public int Value;
        public string Label;
    }

    private const float PlayerY = -7.05f;
    private const float LaneLimit = 2.62f;
    private const float CombatTopY = 5.8f;
    private const float TargetBottomY = -5.85f;

    private readonly List<GameObject> armyUnits = new List<GameObject>();
    private readonly List<GameObject> attackSparks = new List<GameObject>();
    private readonly List<GameObject> transientObjects = new List<GameObject>();
    private readonly List<BattleTarget> targets = new List<BattleTarget>();
    private readonly List<BoostOption> boostOptions = new List<BoostOption>();

    private Camera mainCamera;
    private Canvas canvas;
    private Font uiFont;

    private Transform worldRoot;
    private Transform targetRoot;
    private Transform armyRoot;
    private Transform streamRoot;
    private Transform fxRoot;

    private GameObject entryPanel;
    private GameObject gameplayHud;
    private GameObject resultPanel;
    private GameObject pausePanel;
    private Text topTitleText;
    private Text countText;
    private Text attackText;
    private Text waveText;
    private Text squadLabel;
    private Text messageText;
    private Text resultTitle;
    private Text resultStats;

    private Sprite pixelSprite;
    private Sprite bridgeBgSprite;
    private Sprite soldierGoldSprite;
    private Sprite soldierWhiteSprite;
    private Sprite attackSparkSprite;
    private Sprite zombieSprite;
    private Sprite redPlatformSprite;
    private Sprite bossSprite;
    private Sprite boostAttackSprite;
    private Sprite boostCountSprite;
    private Sprite boostAttackX2Sprite;
    private Sprite boostAttackPlus5Sprite;
    private Sprite boostCount184Sprite;
    private Sprite boostAttack1200Sprite;
    private Sprite rewardTowerSprite;
    private Sprite impactSprite;
    private Sprite panelSprite;
    private Sprite buttonSprite;
    private Sprite redButtonSprite;
    private Sprite darkPanelSprite;

    private Phase phase;
    private int count;
    private int attack;
    private int waveIndex;
    private int defeatedTargets;
    private float laneX;
    private float elapsed;
    private float combatTimer;
    private float nextDamageTextAt;
    private float nextWaveDelay;
    private float boostTimeout;
    private bool boostActive;
    private bool victory;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindObjectOfType<BridgeDefenseGame>() != null)
        {
            return;
        }

        var root = new GameObject("BridgeDefenseRoot");
        root.AddComponent<BridgeDefenseGame>();
    }

    private void Awake()
    {
        if (GetComponent("ShanhaijingGamePresenter") != null)
        {
            enabled = false;
            return;
        }

        DontDestroyOnLoad(gameObject);
        Initialize();
    }

    private void Initialize()
    {
        CreateCamera();
        LoadArt();
        CreateWorld();
        EnsureEventSystem();
        CreateUi();
        ShowEntry();
    }

    private void Update()
    {
        if (phase != Phase.Playing)
        {
            return;
        }

        Step(Time.deltaTime, true);
    }

    public void StartChallenge()
    {
        ClearRound();
        phase = Phase.Playing;
        entryPanel.SetActive(false);
        gameplayHud.SetActive(true);
        resultPanel.SetActive(false);
        pausePanel.SetActive(false);
        worldRoot.gameObject.SetActive(true);

        count = 24;
        attack = 5;
        waveIndex = 0;
        defeatedTargets = 0;
        laneX = 0f;
        elapsed = 0f;
        combatTimer = 0f;
        nextDamageTextAt = 0f;
        nextWaveDelay = 0.45f;
        boostTimeout = 0f;
        boostActive = false;
        victory = false;

        BuildArmy();
        BuildAttackStream();
        ShowMessage("拖动军团，攻击桥面来敌", 1.3f);
        UpdateHud();
    }

    public void RestartRound()
    {
        StartChallenge();
    }

    public void ReturnToEntry()
    {
        ClearRound();
        phase = Phase.Entry;
        worldRoot.gameObject.SetActive(false);
        entryPanel.SetActive(true);
        gameplayHud.SetActive(false);
        resultPanel.SetActive(false);
        pausePanel.SetActive(false);
    }

    public void TogglePause()
    {
        if (phase == Phase.Playing)
        {
            phase = Phase.Paused;
            pausePanel.SetActive(true);
            Time.timeScale = 0f;
        }
        else if (phase == Phase.Paused)
        {
            phase = Phase.Playing;
            pausePanel.SetActive(false);
            Time.timeScale = 1f;
        }
    }

    public string DebugAdvance(float seconds)
    {
        if (phase != Phase.Playing)
        {
            StartChallenge();
        }

        var steps = Mathf.Clamp(Mathf.CeilToInt(seconds / 0.05f), 1, 2400);
        var dt = seconds / steps;
        for (var i = 0; i < steps && phase == Phase.Playing; i++)
        {
            Step(dt, false);
        }

        return "phase=" + phase + " wave=" + waveIndex + " targets=" + targets.Count + " boost=" + boostActive + " count=" + count + " attack=" + attack + " elapsed=" + elapsed.ToString("0.0");
    }

    private void Step(float dt, bool readInput)
    {
        if (dt <= 0f)
        {
            return;
        }

        elapsed += dt;
        if (readInput)
        {
            HandleInput();
        }

        UpdateArmy(dt);
        UpdateBoosts(dt);
        UpdateWaveSpawner(dt);
        UpdateTargets(dt);
        UpdateCombat(dt);
        UpdateAttackStream(dt);
        UpdateHud();
    }

    private void CreateCamera()
    {
        Screen.SetResolution(1080, 1920, false);
        mainCamera = Camera.main;
        if (mainCamera == null)
        {
            var cameraObject = new GameObject("Main Camera");
            mainCamera = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
        }

        mainCamera.orthographic = true;
        mainCamera.orthographicSize = 10f;
        mainCamera.aspect = 9f / 16f;
        mainCamera.transform.position = new Vector3(0f, 0f, -10f);
        mainCamera.backgroundColor = new Color(0.16f, 0.04f, 0.12f);
        if (mainCamera.GetComponent<AudioListener>() == null)
        {
            mainCamera.gameObject.AddComponent<AudioListener>();
        }
    }

    private void LoadArt()
    {
        pixelSprite = MakeSprite(8, 8, delegate { return Color.white; });
        bridgeBgSprite = LoadSprite("BridgeDefenseV4/battle_bridge_bg_v4", 64f);
        soldierGoldSprite = LoadSprite("BridgeDefenseV4/soldier_gold_v4", 220f);
        soldierWhiteSprite = LoadSprite("BridgeDefenseV4/soldier_white_v4", 220f);
        attackSparkSprite = LoadSprite("BridgeDefenseV4/attack_spark_v4", 150f);
        zombieSprite = LoadSprite("BridgeDefenseV4/enemy_zombie_v4", 180f);
        redPlatformSprite = LoadSprite("BridgeDefenseV4/enemy_red_platform_v4", 150f);
        bossSprite = LoadSprite("BridgeDefenseV4/boss_v4", 210f);
        boostAttackSprite = LoadSprite("BridgeDefenseV4/boost_attack_x2_v4", 155f);
        boostCountSprite = LoadSprite("BridgeDefenseV4/boost_count_184_v4", 155f);
        boostAttackX2Sprite = LoadSprite("BridgeDefenseV4/boost_attack_x2_v4", 155f);
        boostAttackPlus5Sprite = LoadSprite("BridgeDefenseV4/boost_attack_plus5_v4", 155f);
        boostCount184Sprite = LoadSprite("BridgeDefenseV4/boost_count_184_v4", 155f);
        boostAttack1200Sprite = LoadSprite("BridgeDefenseV4/boost_attack_1200_v4", 155f);
        rewardTowerSprite = LoadSprite("BridgeDefenseV4/reward_tower_v4", 155f);
        impactSprite = LoadSprite("BridgeDefenseV4/impact_gold_v4", 150f);

        panelSprite = MakePanelSprite(new Color(0.86f, 0.64f, 0.36f, 0.96f), new Color(0.35f, 0.14f, 0.07f), 8);
        buttonSprite = MakePanelSprite(new Color(0.96f, 0.51f, 0.12f, 1f), new Color(1f, 0.88f, 0.25f), 6);
        redButtonSprite = MakePanelSprite(new Color(0.73f, 0.07f, 0.12f, 1f), new Color(1f, 0.46f, 0.32f), 6);
        darkPanelSprite = MakePanelSprite(new Color(0.12f, 0.07f, 0.08f, 0.86f), new Color(0.42f, 0.19f, 0.18f), 5);
    }

    private void CreateWorld()
    {
        worldRoot = new GameObject("BridgeDefenseWorldV3").transform;
        worldRoot.SetParent(transform, false);

        var bg = CreateSpriteObject("BattleBridgeBackground", worldRoot, bridgeBgSprite, Color.white, -100);
        bg.transform.localScale = new Vector3(1f, 1f, 1f);
        bg.transform.localPosition = Vector3.zero;

        targetRoot = new GameObject("Targets").transform;
        targetRoot.SetParent(worldRoot, false);
        streamRoot = new GameObject("AttackStream").transform;
        streamRoot.SetParent(worldRoot, false);
        armyRoot = new GameObject("Army").transform;
        armyRoot.SetParent(worldRoot, false);
        fxRoot = new GameObject("FX").transform;
        fxRoot.SetParent(worldRoot, false);
        worldRoot.gameObject.SetActive(false);
    }

    private void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null)
        {
            return;
        }

        var eventSystemObject = new GameObject("EventSystem");
        DontDestroyOnLoad(eventSystemObject);
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<StandaloneInputModule>();
    }

    private void CreateUi()
    {
        uiFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 32);
        if (uiFont == null)
        {
            uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        var canvasObject = new GameObject("BridgeDefenseCanvas");
        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = mainCamera;
        canvas.planeDistance = 1f;
        canvas.sortingOrder = 100;
        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        entryPanel = BuildEntryPanel();
        gameplayHud = BuildGameplayHud();
        resultPanel = BuildResultPanel();
        pausePanel = BuildPausePanel();
        gameplayHud.SetActive(false);
        resultPanel.SetActive(false);
        pausePanel.SetActive(false);
    }

    private GameObject BuildEntryPanel()
    {
        var panel = CreateUiObject("EntryPanel", canvas.transform);
        AddFullScreenImage(panel, new Color(0.16f, 0.04f, 0.13f, 1f));

        var board = CreateUiImage("EntryBoard", panel.transform, panelSprite, Color.white);
        SetRect(board.rectTransform, new Vector2(0.5f, 0.53f), new Vector2(820, 1080), Vector2.zero);

        var title = CreateText("Title", board.transform, "守住桥头", 88, new Color(0.92f, 0.04f, 0.03f));
        title.fontStyle = FontStyle.Bold;
        SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(680, 140), new Vector2(0, -130));
        title.GetComponent<Outline>().effectColor = new Color(1f, 0.88f, 0.22f);
        title.GetComponent<Outline>().effectDistance = new Vector2(5f, -5f);

        var preview = CreateUiImage("Preview", board.transform, bridgeBgSprite, Color.white);
        preview.type = Image.Type.Simple;
        SetRect(preview.rectTransform, new Vector2(0.5f, 0.53f), new Vector2(560, 560), new Vector2(0, 80));

        var reward = CreateText("Reward", board.transform, "首通奖励  蓝晶 x2\n日常奖励  宝箱 x8\n剩余次数  1/1", 39, Color.white);
        SetRect(reward.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(680, 180), new Vector2(0, -300));

        var button = CreateButton("ChallengeButton", board.transform, "挑战", 58, buttonSprite, StartChallenge);
        SetRect(button.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(430, 120), new Vector2(0, -470));

        return panel;
    }

    private GameObject BuildGameplayHud()
    {
        var hud = CreateUiObject("GameplayHud", canvas.transform);
        StretchToFullScreen(hud.GetComponent<RectTransform>());

        topTitleText = CreateText("TopTitle", hud.transform, "主线升级  ->  副本玩法  ->  守桥", 38, new Color(1f, 0.82f, 0.18f));
        topTitleText.fontStyle = FontStyle.Bold;
        SetRect(topTitleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(760, 70), new Vector2(0, -52));

        var pause = CreateButton("PauseButton", hud.transform, "Ⅱ", 38, redButtonSprite, TogglePause);
        SetRect(pause.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(72, 72), new Vector2(-52, -50));

        countText = CreateText("CountText", hud.transform, "人数 24", 33, Color.white);
        countText.alignment = TextAnchor.MiddleLeft;
        SetRect(countText.rectTransform, new Vector2(0f, 1f), new Vector2(260, 58), new Vector2(158, -118));

        attackText = CreateText("AttackText", hud.transform, "攻击 5", 33, Color.white);
        attackText.alignment = TextAnchor.MiddleRight;
        SetRect(attackText.rectTransform, new Vector2(1f, 1f), new Vector2(300, 58), new Vector2(-170, -118));

        waveText = CreateText("WaveText", hud.transform, "第1波", 31, new Color(1f, 0.88f, 0.34f));
        waveText.alignment = TextAnchor.MiddleCenter;
        SetRect(waveText.rectTransform, new Vector2(0.5f, 1f), new Vector2(280, 56), new Vector2(0, -118));

        squadLabel = CreateText("SquadLabel", hud.transform, "x24", 44, Color.white);
        squadLabel.fontStyle = FontStyle.Bold;
        SetRect(squadLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(360, 78), new Vector2(0, 300));

        messageText = CreateText("Message", hud.transform, "", 43, new Color(1f, 0.88f, 0.22f));
        messageText.fontStyle = FontStyle.Bold;
        SetRect(messageText.rectTransform, new Vector2(0.5f, 0.83f), new Vector2(850, 78), Vector2.zero);
        messageText.transform.parent.gameObject.SetActive(true);
        messageText.gameObject.SetActive(false);

        return hud;
    }

    private GameObject BuildResultPanel()
    {
        var panel = CreateUiObject("ResultPanel", canvas.transform);
        AddFullScreenImage(panel, new Color(0f, 0f, 0f, 0.42f));
        var board = CreateUiImage("ResultBoard", panel.transform, panelSprite, Color.white);
        SetRect(board.rectTransform, new Vector2(0.5f, 0.52f), new Vector2(790, 780), Vector2.zero);

        resultTitle = CreateText("ResultTitle", board.transform, "守桥成功", 82, new Color(1f, 0.82f, 0.16f));
        resultTitle.fontStyle = FontStyle.Bold;
        SetRect(resultTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(680, 140), new Vector2(0, -130));

        resultStats = CreateText("ResultStats", board.transform, "", 42, new Color(0.34f, 0.13f, 0.05f));
        SetRect(resultStats.rectTransform, new Vector2(0.5f, 0.56f), new Vector2(680, 320), Vector2.zero);

        var again = CreateButton("AgainButton", board.transform, "再来一局", 45, buttonSprite, RestartRound);
        SetRect(again.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(360, 110), new Vector2(0, 190));
        var back = CreateButton("BackButton", board.transform, "返回入口", 38, redButtonSprite, ReturnToEntry);
        SetRect(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(300, 88), new Vector2(0, 78));
        panel.SetActive(false);
        return panel;
    }

    private GameObject BuildPausePanel()
    {
        var panel = CreateUiObject("PausePanel", canvas.transform);
        AddFullScreenImage(panel, new Color(0f, 0f, 0f, 0.52f));
        var board = CreateUiImage("PauseBoard", panel.transform, panelSprite, Color.white);
        SetRect(board.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(760, 520), Vector2.zero);
        var title = CreateText("PauseTitle", board.transform, "是否确认离开", 52, new Color(0.34f, 0.14f, 0.06f));
        SetRect(title.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(620, 100), Vector2.zero);
        var cancel = CreateButton("CancelButton", board.transform, "继续", 42, buttonSprite, TogglePause);
        SetRect(cancel.GetComponent<RectTransform>(), new Vector2(0.3f, 0.25f), new Vector2(260, 100), Vector2.zero);
        var confirm = CreateButton("ConfirmButton", board.transform, "确认", 42, redButtonSprite, ReturnToEntry);
        SetRect(confirm.GetComponent<RectTransform>(), new Vector2(0.7f, 0.25f), new Vector2(260, 100), Vector2.zero);
        panel.SetActive(false);
        return panel;
    }

    private void ShowEntry()
    {
        phase = Phase.Entry;
        worldRoot.gameObject.SetActive(false);
        entryPanel.SetActive(true);
        gameplayHud.SetActive(false);
        resultPanel.SetActive(false);
        pausePanel.SetActive(false);
    }

    private void HandleInput()
    {
        if (Input.touchCount > 0)
        {
            var touch = Input.GetTouch(0);
            var world = mainCamera.ScreenToWorldPoint(new Vector3(touch.position.x, touch.position.y, 10f));
            laneX = Mathf.Clamp(world.x, -LaneLimit, LaneLimit);
        }
        else if (Input.GetMouseButton(0))
        {
            var world = mainCamera.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, 10f));
            laneX = Mathf.Clamp(world.x, -LaneLimit, LaneLimit);
        }
    }

    private void UpdateWaveSpawner(float dt)
    {
        if (boostActive || targets.Count > 0)
        {
            return;
        }

        nextWaveDelay -= dt;
        if (nextWaveDelay > 0f)
        {
            return;
        }

        switch (waveIndex)
        {
            case 0:
                SpawnBoostChoice("攻击x2", BoostKind.AttackMultiply, 2, -1.45f, boostAttackX2Sprite, "攻击+5", BoostKind.AttackAdd, 5, 1.45f, boostAttackPlus5Sprite);
                break;
            case 1:
                SpawnRewardTower(-1.8f, 4.35f, 8200, 0, 65, "5195/5150");
                SpawnZombiePack(1.45f, 4.65f, 6500, 18, 30, "绿尸群");
                nextWaveDelay = 0.25f;
                break;
            case 2:
                SpawnRedPlatform(0.95f, 4.55f, 160000, 50, 500, "红伞阵");
                SpawnRewardTower(-1.85f, 3.45f, 65000, 18, 240, "14992/750");
                nextWaveDelay = 0.25f;
                break;
            case 3:
                SpawnBoostChoice("人数+184", BoostKind.CountAdd, 184, -1.45f, boostCount184Sprite, "攻击+1200", BoostKind.AttackAdd, 1200, 1.45f, boostAttack1200Sprite);
                break;
            case 4:
                SpawnRedPlatform(0.1f, 4.35f, 18000000, 72, 2300, "赤伞压桥");
                SpawnZombiePack(1.75f, 5.2f, 4200000, 28, 700, "符尸队");
                nextWaveDelay = 0.25f;
                break;
            case 5:
                SpawnRewardTower(-1.85f, 4.1f, 96000000, 80, 4200, "宝塔");
                SpawnRedPlatform(1.3f, 4.95f, 120000000, 60, 3600, "火伞阵");
                nextWaveDelay = 0.25f;
                break;
            case 6:
                SpawnBoss(1.15f, 4.45f, 1800000000, "桥头巨魁");
                nextWaveDelay = 0.25f;
                break;
            default:
                EndRound(true);
                break;
        }

        waveIndex++;
    }

    private void SpawnBoostChoice(string leftLabel, BoostKind leftKind, int leftValue, float leftX, Sprite leftSprite, string rightLabel, BoostKind rightKind, int rightValue, float rightX, Sprite rightSprite)
    {
        boostActive = true;
        boostTimeout = 3.2f;
        boostOptions.Clear();
        AddBoost(leftLabel, leftKind, leftValue, leftX, leftSprite);
        AddBoost(rightLabel, rightKind, rightValue, rightX, rightSprite);
        ShowMessage("拖动军团，选择强化", 1.5f);
    }

    private void AddBoost(string label, BoostKind kind, int value, float x, Sprite sprite)
    {
        var root = new GameObject("Boost_" + label);
        root.transform.SetParent(targetRoot, false);
        root.transform.localPosition = new Vector3(x, 3.95f, 0f);
        var icon = CreateSpriteObject("Bubble", root.transform, sprite, Color.white, 26);
        icon.transform.localScale = Vector3.one * 1.08f;
        boostOptions.Add(new BoostOption { Root = root, Kind = kind, Value = value, X = x, Label = label });
    }

    private void UpdateBoosts(float dt)
    {
        if (!boostActive)
        {
            return;
        }

        boostTimeout -= dt;
        BoostOption selected = null;
        for (var i = 0; i < boostOptions.Count; i++)
        {
            if (Mathf.Abs(laneX - boostOptions[i].X) < 0.82f)
            {
                selected = boostOptions[i];
                break;
            }
        }

        if (selected == null && boostTimeout <= 0f && boostOptions.Count > 0)
        {
            selected = boostOptions[0];
        }

        if (selected == null)
        {
            return;
        }

        ApplyBoost(selected);
        ClearBoosts();
        nextWaveDelay = 0.5f;
    }

    private void ApplyBoost(BoostOption option)
    {
        if (option.Kind == BoostKind.AttackMultiply)
        {
            attack *= option.Value;
        }
        else if (option.Kind == BoostKind.AttackAdd)
        {
            attack += option.Value;
        }
        else
        {
            count += option.Value;
            BuildArmy();
        }

        ShowMessage(option.Label, 1.1f);
        SpawnImpact(new Vector3(option.X, 3.95f, -0.5f), 1.0f);
    }

    private void ClearBoosts()
    {
        for (var i = 0; i < boostOptions.Count; i++)
        {
            if (boostOptions[i].Root != null)
            {
                HideAndDestroy(boostOptions[i].Root);
            }
        }
        boostOptions.Clear();
        boostActive = false;
    }

    private void SpawnRewardTower(float x, float y, double hp, int rewardCount, int rewardAttack, string name)
    {
        var root = new GameObject("RewardTower");
        root.transform.SetParent(targetRoot, false);
        root.transform.localPosition = new Vector3(x, y, 0f);
        var body = CreateSpriteObject("TowerSprite", root.transform, rewardTowerSprite, Color.white, 28);
        body.transform.localScale = Vector3.one * 0.95f;
        AddTarget(root, TargetKind.RewardTower, x, y, hp, 0.11f, rewardCount, rewardAttack, name);
    }

    private void SpawnZombiePack(float x, float y, double hp, int rewardCount, int rewardAttack, string name)
    {
        var root = new GameObject("ZombiePack");
        root.transform.SetParent(targetRoot, false);
        root.transform.localPosition = new Vector3(x, y, 0f);
        for (var i = 0; i < 18; i++)
        {
            var unit = CreateSpriteObject("Zombie", root.transform, zombieSprite, Color.white, 30 + i);
            var col = i % 6;
            var row = i / 6;
            unit.transform.localPosition = new Vector3((col - 2.5f) * 0.28f, -row * 0.35f, -0.05f);
            unit.transform.localScale = Vector3.one * 0.68f;
        }
        AddTarget(root, TargetKind.ZombiePack, x, y, hp, 0.18f, rewardCount, rewardAttack, name);
    }

    private void SpawnRedPlatform(float x, float y, double hp, int rewardCount, int rewardAttack, string name)
    {
        var root = new GameObject("RedPlatform");
        root.transform.SetParent(targetRoot, false);
        root.transform.localPosition = new Vector3(x, y, 0f);
        var body = CreateSpriteObject("PlatformSprite", root.transform, redPlatformSprite, Color.white, 31);
        body.transform.localScale = Vector3.one * 1.2f;
        AddTarget(root, TargetKind.RedPlatform, x, y, hp, 0.08f, rewardCount, rewardAttack, name);
    }

    private void SpawnBoss(float x, float y, double hp, string name)
    {
        var root = new GameObject("Boss");
        root.transform.SetParent(targetRoot, false);
        root.transform.localPosition = new Vector3(x, y, 0f);
        var body = CreateSpriteObject("BossSprite", root.transform, bossSprite, Color.white, 34);
        body.transform.localScale = Vector3.one * 1.35f;
        AddTarget(root, TargetKind.Boss, x, y, hp, 0.045f, 0, 0, name);
        ShowMessage("Boss 登场", 1.3f);
    }

    private void AddTarget(GameObject root, TargetKind kind, float x, float y, double hp, float speed, int rewardCount, int rewardAttack, string name)
    {
        var label = CreateWorldText("HpText", root.transform, FormatNumber(hp), 34, Color.white, new Vector3(0f, 0.9f, -0.2f), 540);
        label.GetComponent<TextMesh>().fontStyle = FontStyle.Bold;
        targets.Add(new BattleTarget
        {
            Kind = kind,
            Root = root,
            X = x,
            Y = y,
            Hp = hp,
            MaxHp = hp,
            Speed = speed,
            RewardCount = rewardCount,
            RewardAttack = rewardAttack,
            Label = label.GetComponent<TextMesh>(),
            Name = name
        });
    }

    private void UpdateTargets(float dt)
    {
        for (var i = targets.Count - 1; i >= 0; i--)
        {
            var target = targets[i];
            if (target.Root == null)
            {
                targets.RemoveAt(i);
                continue;
            }

            target.Y -= target.Speed * dt;
            target.Root.transform.localPosition = new Vector3(target.X, target.Y, 0f);

            if (target.Y <= TargetBottomY)
            {
                count = Mathf.Max(0, count - (target.Kind == TargetKind.Boss ? 60 : 18));
                BuildArmy();
                SpawnImpact(target.Root.transform.position, 1.1f);
                HideAndDestroy(target.Root);
                targets.RemoveAt(i);
                ShowMessage("敌阵压近 人数下降", 1.0f);
                if (count <= 0)
                {
                    EndRound(false);
                }
            }
        }
    }

    private void UpdateCombat(float dt)
    {
        if (targets.Count == 0)
        {
            return;
        }

        combatTimer += dt;
        if (combatTimer < 0.065f)
        {
            return;
        }
        combatTimer = 0f;

        var target = GetBestTarget();
        if (target == null)
        {
            return;
        }

        var laneDistance = Mathf.Abs(laneX - target.X);
        var laneFactor = Mathf.Clamp01(1.35f - laneDistance * 0.34f);
        var damage = Math.Max(1d, attack * Math.Max(1, count) * 0.42d * laneFactor);
        if (target.Kind == TargetKind.Boss)
        {
            damage *= 1.08d;
        }

        target.Hp -= damage;
        if (target.Label != null)
        {
            target.Label.text = FormatNumber(Math.Max(0d, target.Hp));
        }

        if (elapsed >= nextDamageTextAt)
        {
            nextDamageTextAt = elapsed + 0.12f;
            SpawnDamageText(target.Root.transform.position + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), UnityEngine.Random.Range(0.2f, 1.0f), -0.4f), "-" + FormatNumber(damage));
        }

        if (target.Hp <= 0d)
        {
            KillTarget(target);
        }
    }

    private BattleTarget GetBestTarget()
    {
        BattleTarget best = null;
        var bestScore = float.MaxValue;
        for (var i = 0; i < targets.Count; i++)
        {
            var target = targets[i];
            if (target.Root == null)
            {
                continue;
            }
            var score = Mathf.Abs(laneX - target.X) * 1.15f - target.Y * 0.08f;
            if (score < bestScore)
            {
                bestScore = score;
                best = target;
            }
        }
        return best;
    }

    private void KillTarget(BattleTarget target)
    {
        targets.Remove(target);
        defeatedTargets++;
        if (target.RewardCount > 0)
        {
            count += target.RewardCount;
        }
        if (target.RewardAttack > 0)
        {
            attack += target.RewardAttack;
        }

        if (target.Kind == TargetKind.RedPlatform)
        {
            attack = Mathf.Min(99999999, attack * 2);
        }
        if (target.Kind == TargetKind.Boss)
        {
            SpawnImpact(target.Root.transform.position, 1.9f);
            HideAndDestroy(target.Root);
            EndRound(true);
            return;
        }

        BuildArmy();
        SpawnImpact(target.Root.transform.position, 1.25f);
        ShowMessage("击破 " + target.Name, 1.0f);
        HideAndDestroy(target.Root);
        nextWaveDelay = 0.45f;
    }

    private void BuildArmy()
    {
        for (var i = 0; i < armyUnits.Count; i++)
        {
            if (armyUnits[i] != null)
            {
                HideAndDestroy(armyUnits[i]);
            }
        }
        armyUnits.Clear();

        var visible = Mathf.Clamp(count, 8, 220);
        var columns = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(visible * 1.4f)), 4, 14);
        var sprite = attack >= 1200 || count >= 120 ? soldierWhiteSprite : soldierGoldSprite;
        for (var i = 0; i < visible; i++)
        {
            var unit = CreateSpriteObject("Soldier", armyRoot, sprite, Color.white, 60 + i);
            var row = i / columns;
            var col = i % columns;
            unit.transform.localPosition = new Vector3((col - (columns - 1) * 0.5f) * 0.31f, row * 0.29f, -row * 0.01f);
            unit.transform.localScale = Vector3.one * 0.62f;
            armyUnits.Add(unit);
        }

        armyRoot.localPosition = new Vector3(laneX, PlayerY, 0f);
    }

    private void BuildAttackStream()
    {
        for (var i = 0; i < 192; i++)
        {
            var spark = CreateSpriteObject("AttackSpark", streamRoot, attackSparkSprite, Color.white, 45 + i);
            spark.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.42f, 0.68f);
            attackSparks.Add(spark);
        }
    }

    private void UpdateArmy(float dt)
    {
        armyRoot.localPosition = Vector3.Lerp(armyRoot.localPosition, new Vector3(laneX, PlayerY, 0f), dt * 13f);
        var pulse = 1f + Mathf.Sin(elapsed * 12f) * 0.012f;
        armyRoot.localScale = new Vector3(pulse, pulse, 1f);
    }

    private void UpdateAttackStream(float dt)
    {
        var target = GetBestTarget();
        var hasTarget = target != null && phase == Phase.Playing;
        var start = new Vector3(laneX, PlayerY + 0.92f, -0.3f);
        var end = hasTarget ? target.Root.transform.position + new Vector3(0f, -0.25f, -0.3f) : new Vector3(laneX, CombatTopY, -0.3f);
        for (var i = 0; i < attackSparks.Count; i++)
        {
            var spark = attackSparks[i];
            if (spark == null)
            {
                continue;
            }

            spark.SetActive(hasTarget);
            if (!hasTarget)
            {
                continue;
            }

            var crowd = Mathf.InverseLerp(24f, 540f, count);
            var columnWidth = Mathf.Lerp(0.44f, 1.55f, crowd);
            var laneSlot = ((i % 19) / 18f - 0.5f) * columnWidth;
            var phaseOffset = Mathf.Repeat(elapsed * 2.7f + i * 0.031f, 1f);
            var t = phaseOffset;
            var x = Mathf.Lerp(start.x + laneSlot * 0.58f, end.x + laneSlot * Mathf.Lerp(0.18f, 0.45f, crowd), t);
            var y = Mathf.Lerp(start.y, end.y, t);
            x += Mathf.Sin(t * Mathf.PI * 2f + i * 0.37f) * Mathf.Lerp(columnWidth * 0.24f, 0.08f, t);
            spark.transform.position = new Vector3(x, y, -0.35f);
            var angle = Mathf.Atan2(end.y - start.y, end.x - start.x) * Mathf.Rad2Deg - 90f;
            spark.transform.rotation = Quaternion.Euler(0f, 0f, angle + Mathf.Sin(elapsed * 8f + i) * 5f);
            var scale = Mathf.Lerp(0.56f, 0.94f, Mathf.Sin((elapsed * 4f + i) % 1f * Mathf.PI) * 0.5f + 0.5f) * Mathf.Lerp(1f, 1.16f, crowd);
            spark.transform.localScale = Vector3.one * scale;
        }
    }

    private void SpawnDamageText(Vector3 position, string text)
    {
        var obj = CreateWorldText("Damage", fxRoot, text, 38, new Color(0.94f, 0.02f, 0.02f), position, 700);
        transientObjects.Add(obj);
        StartCoroutine(FloatAndDestroy(obj, 0.55f));
    }

    private void SpawnImpact(Vector3 position, float scale)
    {
        var obj = CreateSpriteObject("Impact", fxRoot, impactSprite, Color.white, 90);
        obj.transform.position = position + new Vector3(0f, 0.2f, -0.5f);
        obj.transform.localScale = Vector3.one * scale;
        transientObjects.Add(obj);
        StartCoroutine(ScaleAndDestroy(obj, 0.42f));
    }

    private System.Collections.IEnumerator FloatAndDestroy(GameObject obj, float duration)
    {
        var start = Time.time;
        var initial = obj.transform.position;
        while (obj != null && Time.time - start < duration)
        {
            var t = (Time.time - start) / duration;
            obj.transform.position = initial + Vector3.up * t * 0.9f;
            obj.transform.localScale = Vector3.one * (1f + t * 0.25f);
            yield return null;
        }
        if (obj != null) Destroy(obj);
    }

    private System.Collections.IEnumerator ScaleAndDestroy(GameObject obj, float duration)
    {
        var start = Time.time;
        var initial = obj.transform.localScale;
        while (obj != null && Time.time - start < duration)
        {
            var t = (Time.time - start) / duration;
            obj.transform.localScale = Vector3.Lerp(initial, initial * 1.42f, t);
            yield return null;
        }
        if (obj != null) Destroy(obj);
    }

    private void ShowMessage(string text, float seconds)
    {
        if (messageText == null)
        {
            return;
        }

        messageText.text = text;
        messageText.gameObject.SetActive(true);
        CancelInvoke(nameof(HideMessage));
        Invoke(nameof(HideMessage), seconds);
    }

    private void HideMessage()
    {
        if (messageText != null)
        {
            messageText.gameObject.SetActive(false);
        }
    }

    private void UpdateHud()
    {
        if (countText != null) countText.text = "人数 " + FormatNumber(count);
        if (attackText != null) attackText.text = "攻击 " + FormatNumber(attack);
        if (waveText != null) waveText.text = "第" + Mathf.Max(1, waveIndex) + "波";
        if (squadLabel != null) squadLabel.text = "x" + FormatNumber(count);
    }

    private void EndRound(bool didWin)
    {
        if (phase == Phase.Result)
        {
            return;
        }

        phase = Phase.Result;
        victory = didWin;
        gameplayHud.SetActive(false);
        resultPanel.SetActive(true);
        resultTitle.text = didWin ? "守桥成功" : "守桥失败";
        resultTitle.color = didWin ? new Color(1f, 0.82f, 0.16f) : new Color(0.82f, 0.08f, 0.06f);
        resultStats.text =
            "最终人数：" + FormatNumber(count) +
            "\n最终攻击：" + FormatNumber(attack) +
            "\n击破目标：" + defeatedTargets +
            "\n战斗用时：" + Mathf.CeilToInt(elapsed) + "秒" +
            "\n奖励：蓝晶 x2   宝箱 x8";
    }

    private void ClearRound()
    {
        Time.timeScale = 1f;
        ClearBoosts();
        for (var i = 0; i < targets.Count; i++)
        {
            HideAndDestroy(targets[i].Root);
        }
        targets.Clear();
        for (var i = 0; i < armyUnits.Count; i++)
        {
            HideAndDestroy(armyUnits[i]);
        }
        armyUnits.Clear();
        for (var i = 0; i < attackSparks.Count; i++)
        {
            HideAndDestroy(attackSparks[i]);
        }
        attackSparks.Clear();
        for (var i = 0; i < transientObjects.Count; i++)
        {
            HideAndDestroy(transientObjects[i]);
        }
        transientObjects.Clear();
        ClearChildren(targetRoot);
        ClearChildren(armyRoot);
        ClearChildren(streamRoot);
        ClearChildren(fxRoot);
    }

    private void ClearChildren(Transform parent)
    {
        if (parent == null)
        {
            return;
        }

        for (var i = parent.childCount - 1; i >= 0; i--)
        {
            HideAndDestroy(parent.GetChild(i).gameObject);
        }
    }

    private void HideAndDestroy(GameObject obj)
    {
        if (obj == null)
        {
            return;
        }

        obj.SetActive(false);
        Destroy(obj);
    }

    private GameObject CreateSpriteObject(string name, Transform parent, Sprite sprite, Color color, int order)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        var renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite != null ? sprite : pixelSprite;
        renderer.color = color;
        renderer.sortingOrder = order;
        var shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            renderer.sharedMaterial = new Material(shader);
        }
        return obj;
    }

    private GameObject CreateWorldText(string name, Transform parent, string text, int size, Color color, Vector3 localPosition, int order)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPosition;
        var mesh = obj.AddComponent<TextMesh>();
        mesh.text = text;
        mesh.font = uiFont;
        mesh.fontSize = size;
        mesh.characterSize = 0.055f;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.color = color;
        var renderer = obj.GetComponent<MeshRenderer>();
        renderer.sortingOrder = order;
        return obj;
    }

    private Sprite LoadSprite(string resourcePath, float pixelsPerUnit)
    {
        var texture = Resources.Load<Texture2D>(resourcePath);
        if (texture == null)
        {
            return null;
        }
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
    }

    private GameObject CreateUiObject(string name, Transform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private Image CreateUiImage(string name, Transform parent, Sprite sprite, Color color)
    {
        var obj = CreateUiObject(name, parent);
        var image = obj.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.type = Image.Type.Sliced;
        return image;
    }

    private void AddFullScreenImage(GameObject obj, Color color)
    {
        var image = obj.AddComponent<Image>();
        image.sprite = pixelSprite;
        image.color = color;
        var rect = obj.GetComponent<RectTransform>();
        StretchToFullScreen(rect);
    }

    private Text CreateText(string name, Transform parent, string text, int size, Color color)
    {
        var obj = CreateUiObject(name, parent);
        var label = obj.AddComponent<Text>();
        label.text = text;
        label.font = uiFont;
        label.fontSize = size;
        label.color = color;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.alignment = TextAnchor.MiddleCenter;
        var outline = obj.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.72f);
        outline.effectDistance = new Vector2(2f, -2f);
        return label;
    }

    private Button CreateButton(string name, Transform parent, string text, int size, Sprite sprite, UnityEngine.Events.UnityAction action)
    {
        var image = CreateUiImage(name, parent, sprite, Color.white);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        var label = CreateText("Label", image.transform, text, size, Color.white);
        label.fontStyle = FontStyle.Bold;
        SetRect(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(360, 90), Vector2.zero);
        return button;
    }

    private static void SetRect(RectTransform rect, Vector2 anchor, Vector2 size, Vector2 anchoredPosition)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = anchoredPosition;
    }

    private static void StretchToFullScreen(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
    }

    private Sprite MakeSprite(int width, int height, Func<int, int, int, int, Color> pixel)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                texture.SetPixel(x, y, pixel(x, y, width, height));
            }
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 96f, 0, SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12));
    }

    private Sprite MakePanelSprite(Color fill, Color border, int borderSize)
    {
        return MakeSprite(128, 64, delegate(int x, int y, int w, int h)
        {
            var edge = x < borderSize || y < borderSize || x >= w - borderSize || y >= h - borderSize;
            if (edge) return border;
            var highlight = y > h * 0.58f ? 0.12f : 0f;
            return new Color(Mathf.Clamp01(fill.r + highlight), Mathf.Clamp01(fill.g + highlight), Mathf.Clamp01(fill.b + highlight), fill.a);
        });
    }

    private static string FormatNumber(double value)
    {
        var abs = Math.Abs(value);
        if (abs >= 100000000) return (value / 100000000d).ToString("0.##") + "亿";
        if (abs >= 10000) return (value / 10000d).ToString("0.##") + "万";
        return Math.Round(value).ToString("0");
    }
}
