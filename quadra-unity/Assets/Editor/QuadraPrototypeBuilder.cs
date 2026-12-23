#if UNITY_EDITOR
using TMPro;
using Quadra;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Quadra.EditorTools
{
    /// <summary>
    /// Generates a graybox 3v3 arena and a basic main menu.
    /// Run from Unity: Tools > QUADRA > Generate Prototype.
    /// This is a development scaffold, not final art or a verified build.
    /// </summary>
    public static class QuadraPrototypeBuilder
    {
        private static Material homeMaterial;
        private static Material awayMaterial;
        private static Material courtMaterial;
        private static Material wallMaterial;
        private static Material ballMaterial;
        private static FormationDefinition defaultFormation;
        private static FormationDefinition[] availableFormations;
        private static TeamDefinition homeTeamDefinition;
        private static TeamDefinition awayTeamDefinition;

        [MenuItem("Tools/QUADRA/Generate Prototype")]
        public static void Generate()
        {
            if (!EditorUtility.DisplayDialog(
                "Generate QUADRA prototype",
                "This creates or replaces Assets/Scenes/MainMenu.unity and Arena_01.unity. Continue?",
                "Generate", "Cancel")) return;

            GeneratePrototype();
            EditorUtility.DisplayDialog(
                "QUADRA prototype created",
                "Graybox scenes saved in Assets/Scenes. Open MainMenu and press Play. Review the Console and Inspector before building.",
                "OK");
        }

        public static void GenerateForCI()
        {
            GeneratePrototype();
        }

        private static void GeneratePrototype()
        {
            EnsureFolders();
            CreateMaterials();
            CreateDefaultFormationAsset();
            CreateAvailableFormations();
            CreateDefaultTeamAssets();
            CreateArena();
            CreateMainMenu();
            ConfigureBuildScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/Data"))
                AssetDatabase.CreateFolder("Assets", "Data");
        }

        private static void CreateMaterials()
        {
            homeMaterial = MakeMaterial("Home_Charcoal", new Color(0.12f, 0.15f, 0.18f));
            awayMaterial = MakeMaterial("Away_Coral", new Color(0.82f, 0.25f, 0.18f));
            courtMaterial = MakeMaterial("Court_Concrete", new Color(0.28f, 0.31f, 0.33f));
            wallMaterial = MakeMaterial("Arena_Walls", new Color(0.08f, 0.09f, 0.11f));
            ballMaterial = MakeMaterial("Ball_OffWhite", new Color(0.92f, 0.91f, 0.82f));
        }

        private static void CreateDefaultFormationAsset()
        {
            const string path = "Assets/Data/Formation_1-1-1.asset";
            defaultFormation = AssetDatabase.LoadAssetAtPath<FormationDefinition>(path);
            if (defaultFormation) return;

            defaultFormation = ScriptableObject.CreateInstance<FormationDefinition>();
            AssetDatabase.CreateAsset(defaultFormation, path);
            EditorUtility.SetDirty(defaultFormation);
        }


        private static void CreateAvailableFormations()
        {
            availableFormations = new[]
            {
                CreateFormationAsset("Formation_1-1-1", "1-1-1", new[]
                {
                    new Vector3(0f, 0f, -2f), new Vector3(-2f, 0f, 1.5f), new Vector3(2f, 0f, 1.5f)
                }),
                CreateFormationAsset("Formation_2-1", "2-1", new[]
                {
                    new Vector3(0f, 0f, -2.2f), new Vector3(-2.2f, 0f, 1.4f), new Vector3(2.2f, 0f, 1.4f)
                }),
                CreateFormationAsset("Formation_1-2", "1-2", new[]
                {
                    new Vector3(0f, 0f, 0.8f), new Vector3(-2.1f, 0f, -1.8f), new Vector3(2.1f, 0f, -1.8f)
                })
            };
            defaultFormation = availableFormations[0];
        }

        private static FormationDefinition CreateFormationAsset(string fileName, string displayName, Vector3[] offsets)
        {
            string assetPath = "Assets/Data/" + fileName + ".asset";
            FormationDefinition asset = AssetDatabase.LoadAssetAtPath<FormationDefinition>(assetPath);
            if (!asset)
            {
                asset = ScriptableObject.CreateInstance<FormationDefinition>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }
            SerializedObject so = new SerializedObject(asset);
            so.FindProperty("formationName").stringValue = displayName;
            SerializedProperty points = so.FindProperty("playerOffsets");
            points.arraySize = offsets.Length;
            for (int i = 0; i < offsets.Length; i++)
                points.GetArrayElementAtIndex(i).vector3Value = offsets[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void CreateDefaultTeamAssets()
        {
            homeTeamDefinition = CreateTeamAsset(
                "Team_Home_StreetCrew", "STREET CREW",
                new Color(0.12f, 0.15f, 0.18f), new Color(0.92f, 0.91f, 0.82f),
                78, 74, 72);
            awayTeamDefinition = CreateTeamAsset(
                "Team_Away_RedDistrict", "RED DISTRICT",
                new Color(0.82f, 0.25f, 0.18f), new Color(0.96f, 0.86f, 0.78f),
                72, 68, 82);
        }

        private static TeamDefinition CreateTeamAsset(string fileName, string displayName,
            Color primary, Color secondary, int pace, int control, int shooting)
        {
            string path = "Assets/Data/" + fileName + ".asset";
            TeamDefinition asset = AssetDatabase.LoadAssetAtPath<TeamDefinition>(path);
            if (!asset)
            {
                asset = ScriptableObject.CreateInstance<TeamDefinition>();
                AssetDatabase.CreateAsset(asset, path);
            }

            SerializedObject so = new SerializedObject(asset);
            so.FindProperty("teamName").stringValue = displayName;
            so.FindProperty("primaryColor").colorValue = primary;
            so.FindProperty("secondaryColor").colorValue = secondary;
            so.FindProperty("pace").intValue = pace;
            so.FindProperty("control").intValue = control;
            so.FindProperty("shooting").intValue = shooting;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static Material MakeMaterial(string name, Color color)
        {
            string path = "Assets/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) shader = Shader.Find("Standard");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void CreateArena()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject root = new GameObject("QUADRA_Arena_01");

            RenderSettings.ambientLight = new Color(0.55f, 0.57f, 0.6f);
            CreateLight();

            GameObject environment = Child("Environment", root.transform);
            GameObject court = GameObject.CreatePrimitive(PrimitiveType.Plane);
            court.name = "Court";
            court.transform.SetParent(environment.transform);
            court.transform.localScale = new Vector3(2f, 1f, 1.7f);
            court.GetComponent<Renderer>().sharedMaterial = courtMaterial;

            CreateWall(environment.transform, "Wall_Left", new Vector3(-10.2f, 1.1f, 0f), new Vector3(0.4f, 2.2f, 17.4f));
            CreateWall(environment.transform, "Wall_Right", new Vector3(10.2f, 1.1f, 0f), new Vector3(0.4f, 2.2f, 17.4f));
            CreateWall(environment.transform, "Wall_Home", new Vector3(0f, 1.1f, -8.7f), new Vector3(20.4f, 2.2f, 0.4f));
            CreateWall(environment.transform, "Wall_Away", new Vector3(0f, 1.1f, 8.7f), new Vector3(20.4f, 2.2f, 0.4f));

            GameObject match = Child("Match", root.transform);
            GameObject kickoff = new GameObject("KickoffPoint");
            kickoff.transform.SetParent(match.transform);
            kickoff.transform.position = new Vector3(0f, 0.25f, 0f);

            GameObject ballObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ballObject.name = "Ball";
            ballObject.transform.SetParent(match.transform);
            ballObject.transform.position = kickoff.transform.position;
            ballObject.transform.localScale = Vector3.one * 0.42f;
            ballObject.GetComponent<Renderer>().sharedMaterial = ballMaterial;
            SphereCollider ballCollider = ballObject.GetComponent<SphereCollider>();
            PhysicMaterial ballPhysics = new PhysicMaterial("QUADRA_Ball_Physics");
            ballPhysics.dynamicFriction = 0.32f;
            ballPhysics.staticFriction = 0.38f;
            ballPhysics.bounciness = 0.16f;
            ballPhysics.frictionCombine = PhysicMaterialCombine.Average;
            ballPhysics.bounceCombine = PhysicMaterialCombine.Minimum;
            ballCollider.material = ballPhysics;

            Rigidbody ballBody = ballObject.AddComponent<Rigidbody>();
            ballBody.mass = 0.45f;
            ballBody.drag = 0.18f;
            ballBody.angularDrag = 0.12f;
            ballBody.maxAngularVelocity = 30f;
            BallController ball = ballObject.AddComponent<BallController>();
            SetObject(ball, "kickoffPoint", kickoff.transform);

            GameObject gameManager = new GameObject("GameManager");
            gameManager.transform.SetParent(root.transform);
            MatchManager matchManager = gameManager.AddComponent<MatchManager>();

            GameObject teams = Child("Teams", root.transform);
            Transform homeRoot = Child("Home", teams.transform).transform;
            Transform awayRoot = Child("Away", teams.transform).transform;
            PlayerMotor[] homePlayers = CreateTeam(homeRoot, "Home", homeMaterial, ball, true);
            PlayerMotor[] awayPlayers = CreateTeam(awayRoot, "Away", awayMaterial, ball, false);
            AssignAITeammates(homePlayers);
            AssignAITeammates(awayPlayers);
            AssignAIOpponents(homePlayers, awayPlayers);
            AssignAIOpponents(awayPlayers, homePlayers);

            TeamStatsController homeStats = homeRoot.gameObject.AddComponent<TeamStatsController>();
            SetEnum(homeStats, "side", (int)TeamSide.Home);
            SetObject(homeStats, "team", homeTeamDefinition);
            SetArray(homeStats, "players", homePlayers);

            TeamStatsController awayStats = awayRoot.gameObject.AddComponent<TeamStatsController>();
            SetEnum(awayStats, "side", (int)TeamSide.Away);
            SetObject(awayStats, "team", awayTeamDefinition);
            SetArray(awayStats, "players", awayPlayers);

            TeamAppearanceController homeAppearance = homeRoot.gameObject.AddComponent<TeamAppearanceController>();
            SetEnum(homeAppearance, "side", (int)TeamSide.Home);
            SetObject(homeAppearance, "team", homeTeamDefinition);
            SetArray(homeAppearance, "players", homePlayers);

            TeamAppearanceController awayAppearance = awayRoot.gameObject.AddComponent<TeamAppearanceController>();
            SetEnum(awayAppearance, "side", (int)TeamSide.Away);
            SetObject(awayAppearance, "team", awayTeamDefinition);
            SetArray(awayAppearance, "players", awayPlayers);

            TeamAIController homeAI = homeRoot.gameObject.AddComponent<TeamAIController>();
            SetArray(homeAI, "players", homePlayers);
            SetArray(homeAI, "opponents", awayPlayers);
            SetObject(homeAI, "ball", ball);
            SetBool(homeAI, "attackPositiveZ", true);

            TeamAIController awayAI = awayRoot.gameObject.AddComponent<TeamAIController>();
            SetArray(awayAI, "players", awayPlayers);
            SetArray(awayAI, "opponents", homePlayers);
            SetObject(awayAI, "ball", ball);
            SetBool(awayAI, "attackPositiveZ", false);

            Transform[] homeSpawns = GetSpawnPoints(homeRoot);
            Transform[] awaySpawns = GetSpawnPoints(awayRoot);

            TeamFormationController homeFormation = homeRoot.gameObject.AddComponent<TeamFormationController>();
            SetEnum(homeFormation, "side", (int)TeamSide.Home);
            SetVector3(homeFormation, "formationOrigin", new Vector3(0f, 0f, -3.2f));
            SetArray(homeFormation, "spawnPoints", homeSpawns);
            SetObject(homeFormation, "formation", defaultFormation);

            TeamFormationController awayFormation = awayRoot.gameObject.AddComponent<TeamFormationController>();
            SetEnum(awayFormation, "side", (int)TeamSide.Away);
            SetVector3(awayFormation, "formationOrigin", new Vector3(0f, 0f, 3.2f));
            SetArray(awayFormation, "spawnPoints", awaySpawns);
            SetObject(awayFormation, "formation", defaultFormation);
            SetBool(awayFormation, "mirrorForwardAxis", true);

            SetObject(matchManager, "ball", ball);
            SetArray(matchManager, "homeSpawnPoints", homeSpawns);
            SetArray(matchManager, "awaySpawnPoints", awaySpawns);

            CreateGoal(match.transform, "Goal_AwayEnd", new Vector3(0f, 0.9f, 8.15f), TeamSide.Home, matchManager);
            CreateGoal(match.transform, "Goal_HomeEnd", new Vector3(0f, 0.9f, -8.15f), TeamSide.Away, matchManager);
            Transform homeKeeper = CreateGoalkeeper(homeRoot, "Home", homeMaterial, ball, true, -7.35f);
            Transform awayKeeper = CreateGoalkeeper(awayRoot, "Away", awayMaterial, ball, false, 7.35f);
            SetArray(homeAppearance, "additionalVisualRoots", new Transform[] { homeKeeper });
            SetArray(awayAppearance, "additionalVisualRoots", new Transform[] { awayKeeper });

            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.fieldOfView = 58f;
            FollowCamera follow = cameraObject.AddComponent<FollowCamera>();
            SetObject(follow, "target", homePlayers[0].transform);
            cameraObject.transform.position = new Vector3(0f, 9f, -8f);

            Canvas canvas = CreateCanvas();
            Transform uiRoot = canvas.transform.Find("SafeAreaRoot");
            TMP_Text homeScore = CreateText(uiRoot, "HomeScore", "0", new Vector2(0.40f, 0.94f), new Vector2(0.07f, 0.06f), 32);
            TMP_Text awayScore = CreateText(uiRoot, "AwayScore", "0", new Vector2(0.60f, 0.94f), new Vector2(0.07f, 0.06f), 32);
            TMP_Text clock = CreateText(uiRoot, "Clock", "03:00", new Vector2(0.50f, 0.94f), new Vector2(0.06f, 0.06f), 25);
            SetObject(matchManager, "homeScoreText", homeScore);
            SetObject(matchManager, "awayScoreText", awayScore);
            SetObject(matchManager, "clockText", clock);

            GameObject resultPanel = CreatePanel(uiRoot, "ResultPanel", new Vector2(0.5f, 0.5f), new Vector2(0.48f, 0.30f));
            TMP_Text resultText = CreateText(resultPanel.transform, "ResultText", "FIM DE JOGO", new Vector2(0.5f, 0.70f), new Vector2(0.9f, 0.34f), 32);
            GameObject restart = CreateButton(resultPanel.transform, "RematchButton", "JOGAR NOVAMENTE", new Vector2(0.30f, 0.24f), new Vector2(0.42f, 0.24f));
            GameObject resultMenu = CreateButton(resultPanel.transform, "ResultMenuButton", "MENU PRINCIPAL", new Vector2(0.70f, 0.24f), new Vector2(0.42f, 0.24f));
            UnityEventTools.AddPersistentListener(restart.GetComponent<Button>().onClick, matchManager.RestartMatch);
            resultPanel.SetActive(false);
            SetObject(matchManager, "resultPanel", resultPanel);
            SetObject(matchManager, "resultText", resultText);

            GameObject stickBase = CreatePanel(uiRoot, "MovementStick", new Vector2(0.14f, 0.19f), new Vector2(0.2f, 0.28f));
            GameObject stickKnob = CreatePanel(stickBase.transform, "Knob", new Vector2(0.5f, 0.5f), new Vector2(0.42f, 0.42f));
            TouchStick stick = stickBase.AddComponent<TouchStick>();
            SetObject(stick, "baseRect", stickBase.GetComponent<RectTransform>());
            SetObject(stick, "knob", stickKnob.GetComponent<RectTransform>());

            // Compact three-column control cluster; spacing is sized to avoid overlapping touch targets.
            GameObject tackleObject = CreateButton(uiRoot, "TackleButton", "DESARME", new Vector2(0.69f, 0.16f), new Vector2(0.105f, 0.105f));
            GameObject passObject = CreateButton(uiRoot, "PassButton", "PASSE", new Vector2(0.81f, 0.16f), new Vector2(0.105f, 0.105f));
            GameObject shootObject = CreateButton(uiRoot, "ShootButton", "CHUTE", new Vector2(0.93f, 0.16f), new Vector2(0.115f, 0.13f));
            GameObject sprintObject = CreateButton(uiRoot, "SprintButton", "CORRER", new Vector2(0.69f, 0.30f), new Vector2(0.105f, 0.105f));
            GameObject shieldObject = CreateButton(uiRoot, "ShieldButton", "PROTEGER", new Vector2(0.81f, 0.30f), new Vector2(0.105f, 0.105f));
            GameObject bodyCheckObject = CreateButton(uiRoot, "BodyCheckButton", "CORPO", new Vector2(0.93f, 0.30f), new Vector2(0.105f, 0.105f));
            GameObject feintObject = CreateButton(uiRoot, "FeintButton", "FINTA", new Vector2(0.81f, 0.44f), new Vector2(0.105f, 0.105f));
            TouchActionButton pass = passObject.AddComponent<TouchActionButton>();
            TouchActionButton shoot = shootObject.AddComponent<TouchActionButton>();
            TouchActionButton tackle = tackleObject.AddComponent<TouchActionButton>();
            TouchActionButton shield = shieldObject.AddComponent<TouchActionButton>();
            TouchActionButton sprint = sprintObject.AddComponent<TouchActionButton>();
            TouchActionButton feint = feintObject.AddComponent<TouchActionButton>();
            TouchActionButton bodyCheck = bodyCheckObject.AddComponent<TouchActionButton>();
            SetEnum(pass, "actionType", 0);
            SetEnum(shoot, "actionType", 1);
            SetEnum(tackle, "actionType", 2);
            SetEnum(shield, "actionType", 3);
            SetEnum(sprint, "actionType", 4);
            SetEnum(feint, "actionType", 5);
            SetEnum(bodyCheck, "actionType", 6);

            GameObject staminaBackground = CreatePanel(uiRoot, "StaminaBackground",
                new Vector2(0.5f, 0.84f), new Vector2(0.22f, 0.025f));
            Image staminaFill = CreatePanel(staminaBackground.transform, "StaminaFill",
                new Vector2(0.5f, 0.5f), new Vector2(1f, 1f)).GetComponent<Image>();
            staminaFill.type = Image.Type.Filled;
            staminaFill.fillMethod = Image.FillMethod.Horizontal;
            staminaFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            staminaFill.fillAmount = 1f;
            staminaFill.color = new Color(0.95f, 0.82f, 0.28f, 1f);
            CreateText(uiRoot, "StaminaLabel", "ENERGIA", new Vector2(0.5f, 0.875f),
                new Vector2(0.12f, 0.025f), 16f);

            GameObject switchObject = CreateButton(uiRoot, "SwitchPlayerButton", "TROCAR", new Vector2(0.93f, 0.44f), new Vector2(0.105f, 0.09f));
            PlayerSwitchButton switcher = switchObject.AddComponent<PlayerSwitchButton>();

            GameObject homeControllerObject = new GameObject("HomeController");
            homeControllerObject.transform.SetParent(homeRoot);
            PlayerTeamController teamController = homeControllerObject.AddComponent<PlayerTeamController>();
            SetArray(teamController, "players", homePlayers);
            SetObject(teamController, "movementStick", stick);
            SetObject(teamController, "passButton", pass);
            SetObject(teamController, "shootButton", shoot);
            SetObject(teamController, "tackleButton", tackle);
            SetObject(teamController, "shieldButton", shield);
            SetObject(teamController, "sprintButton", sprint);
            SetObject(teamController, "feintButton", feint);
            SetObject(teamController, "bodyCheckButton", bodyCheck);
            SetObject(teamController, "staminaFill", staminaFill);
            SetObject(teamController, "followCamera", follow);
            SetObject(teamController, "ball", ball);
            SetObject(matchManager, "playerTeamController", teamController);

            GamepadInputController gamepad = homeControllerObject.AddComponent<GamepadInputController>();
            SetObject(gamepad, "teamController", teamController);

            SetObject(switcher, "teamController", teamController);
            SetBool(switcher, "selectNearestToBall", false);

            GameObject pausePanel = CreatePanel(uiRoot, "PausePanel", new Vector2(0.5f, 0.5f), new Vector2(0.38f, 0.34f));
            CreateText(pausePanel.transform, "PauseTitle", "JOGO PAUSADO", new Vector2(0.5f, 0.75f), new Vector2(0.9f, 0.2f), 34f);
            GameObject resume = CreateButton(pausePanel.transform, "ResumeButton", "CONTINUAR", new Vector2(0.5f, 0.45f), new Vector2(0.58f, 0.2f));
            GameObject returnMenu = CreateButton(pausePanel.transform, "ReturnMenuButton", "MENU PRINCIPAL", new Vector2(0.5f, 0.18f), new Vector2(0.58f, 0.2f));
            pausePanel.SetActive(false);
            GameObject pauseButton = CreateButton(uiRoot, "PauseButton", "II", new Vector2(0.94f, 0.92f), new Vector2(0.07f, 0.08f));

            GameObject flowObject = new GameObject("ArenaGameFlow");
            flowObject.AddComponent<MobilePerformanceSettings>();
            GameFlowController flow = flowObject.AddComponent<GameFlowController>();
            SetObject(flow, "pausePanel", pausePanel);
            SetObject(gamepad, "gameFlow", flow);
            SetBool(flow, "showMainMenuOnStart", false);
            SetString(flow, "mainMenuSceneName", "MainMenu");
            UnityEventTools.AddPersistentListener(pauseButton.GetComponent<Button>().onClick, flow.TogglePause);
            UnityEventTools.AddPersistentListener(resume.GetComponent<Button>().onClick, flow.Resume);
            UnityEventTools.AddPersistentListener(returnMenu.GetComponent<Button>().onClick, flow.ReturnToMainMenu);
            UnityEventTools.AddPersistentListener(resultMenu.GetComponent<Button>().onClick, flow.ReturnToMainMenu);

            EnsureEventSystem();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Arena_01.unity");
        }

        private static void AssignAITeammates(PlayerMotor[] players)
        {
            if (players == null) return;
            foreach (PlayerMotor player in players)
            {
                if (!player) continue;
                SimpleFootballAI ai = player.GetComponent<SimpleFootballAI>();
                if (ai) SetArray(ai, "teammates", players);
            }
        }

        private static void AssignAIOpponents(PlayerMotor[] players, PlayerMotor[] opponents)
        {
            if (players == null) return;
            foreach (PlayerMotor player in players)
            {
                if (!player) continue;
                SimpleFootballAI ai = player.GetComponent<SimpleFootballAI>();
                if (ai) SetArray(ai, "opponents", opponents);
            }
        }

        private static PlayerMotor[] CreateTeam(Transform teamRoot, string prefix, Material material, BallController ball, bool home)
        {
            PlayerMotor[] players = new PlayerMotor[3];
            Vector3[] homePositions =
            {
                new Vector3(0f, 0f, -4.8f),
                new Vector3(-3.3f, 0f, -2.2f),
                new Vector3(3.3f, 0f, -2.2f)
            };
            Vector3[] awayPositions =
            {
                new Vector3(0f, 0f, 4.8f),
                new Vector3(-3.3f, 0f, 2.2f),
                new Vector3(3.3f, 0f, 2.2f)
            };

            for (int i = 0; i < 3; i++)
            {
                GameObject spawn = new GameObject("Spawn_0" + (i + 1));
                spawn.transform.SetParent(teamRoot);
                spawn.transform.position = home ? homePositions[i] : awayPositions[i];
                spawn.transform.rotation = Quaternion.Euler(0f, home ? 0f : 180f, 0f);

                GameObject player = new GameObject(prefix + "_Player_0" + (i + 1));
                player.transform.SetParent(spawn.transform);
                player.transform.localPosition = Vector3.zero;
                CharacterController character = player.AddComponent<CharacterController>();
                character.height = 1.8f;
                character.radius = 0.34f;
                character.center = new Vector3(0f, 0.9f, 0f);

                CreatePlayerVisual(player.transform, material, prefix, i + 1);

                PlayerMotor motor = player.AddComponent<PlayerMotor>();
                PlayerVisualAnimator visualAnimator = player.AddComponent<PlayerVisualAnimator>();
                SetObject(visualAnimator, "motor", motor);
                SetObject(visualAnimator, "visualRoot", player.transform.Find("Visual"));

                PlayerActions actions = player.AddComponent<PlayerActions>();
                SetObject(actions, "motor", motor);
                SetObject(actions, "ball", ball);

                SimpleFootballAI ai = player.AddComponent<SimpleFootballAI>();
                SetObject(ai, "motor", motor);
                SetObject(ai, "ball", ball);
                SetObject(ai, "actions", actions);
                SetObject(ai, "homePosition", spawn.transform);
                SetBool(ai, "chaseBall", !home);
                SetVector3(ai, "attackGoalPosition", home
                    ? new Vector3(0f, 0.9f, 8.15f)
                    : new Vector3(0f, 0.9f, -8.15f));
                players[i] = motor;
            }
            return players;
        }

        private static void CreatePlayerVisual(Transform parent, Material teamMaterial, string teamPrefix, int squadNumber)
        {
            GameObject visualRoot = new GameObject("Visual");
            visualRoot.transform.SetParent(parent, false);

            Material skinMaterial = MakeMaterial("Player_Skin_Neutral", new Color(0.68f, 0.48f, 0.36f));
            Material hairMaterial = MakeMaterial("Player_Hair_Dark", new Color(0.055f, 0.045f, 0.04f));
            Material shortsMaterial = MakeMaterial("Player_Shorts_Base", new Color(0.12f, 0.13f, 0.15f));
            Material shoeMaterial = MakeMaterial("Player_Shoes_Base", new Color(0.035f, 0.04f, 0.05f));
            Material detailMaterial = MakeMaterial("Player_Uniform_Detail", Color.white);
            Material sockMaterial = MakeMaterial("Player_Socks_Base", new Color(0.88f, 0.89f, 0.9f));

            CreateBodyPart(visualRoot.transform, "Jersey", PrimitiveType.Capsule,
                new Vector3(0f, 1.05f, 0f), new Vector3(0.62f, 0.55f, 0.34f), teamMaterial);
            CreateBodyPart(visualRoot.transform, "Head", PrimitiveType.Sphere,
                new Vector3(0f, 1.67f, 0f), new Vector3(0.29f, 0.31f, 0.29f), skinMaterial);
            CreateBodyPart(visualRoot.transform, "Neck", PrimitiveType.Cylinder,
                new Vector3(0f, 1.43f, 0f), new Vector3(0.105f, 0.12f, 0.105f), skinMaterial);
            CreateBodyPart(visualRoot.transform, "Hair", PrimitiveType.Sphere,
                new Vector3(0f, 1.84f, -0.015f), new Vector3(0.30f, 0.13f, 0.30f), hairMaterial);
            CreateBodyPart(visualRoot.transform, "Shorts", PrimitiveType.Capsule,
                new Vector3(0f, 0.62f, 0f), new Vector3(0.52f, 0.28f, 0.31f), shortsMaterial);

            // Team-colored panels and trim make each kit readable from the broadcast camera.
            CreateBodyPart(visualRoot.transform, "Jersey_ChestStripe", PrimitiveType.Cube,
                new Vector3(0f, 1.06f, 0.173f), new Vector3(0.075f, 0.43f, 0.018f), detailMaterial);
            CreateBodyPart(visualRoot.transform, "Jersey_Shoulder_Left", PrimitiveType.Sphere,
                new Vector3(-0.29f, 1.30f, 0f), new Vector3(0.22f, 0.16f, 0.20f), detailMaterial);
            CreateBodyPart(visualRoot.transform, "Jersey_Shoulder_Right", PrimitiveType.Sphere,
                new Vector3(0.29f, 1.30f, 0f), new Vector3(0.22f, 0.16f, 0.20f), detailMaterial);
            CreateBodyPart(visualRoot.transform, "Jersey_Collar", PrimitiveType.Cylinder,
                new Vector3(0f, 1.335f, 0f), new Vector3(0.16f, 0.025f, 0.16f), detailMaterial);
            CreateBodyPart(visualRoot.transform, "Shorts_Trim_Left", PrimitiveType.Cube,
                new Vector3(-0.258f, 0.62f, 0f), new Vector3(0.025f, 0.20f, 0.26f), detailMaterial);
            CreateBodyPart(visualRoot.transform, "Shorts_Trim_Right", PrimitiveType.Cube,
                new Vector3(0.258f, 0.62f, 0f), new Vector3(0.025f, 0.20f, 0.26f), detailMaterial);

            // Limb meshes are children of joint pivots so procedural animation
            // rotates from the shoulder and hip instead of spinning around the mesh center.
            CreateLimbPivot(visualRoot.transform, "Arm_Left",
                new Vector3(-0.34f, 1.31f, 0f), new Vector3(0f, -0.23f, 0f),
                new Vector3(0.19f, 0.48f, 0.19f), skinMaterial, new Vector3(0f, 0f, -12f));
            CreateLimbPivot(visualRoot.transform, "Arm_Right",
                new Vector3(0.34f, 1.31f, 0f), new Vector3(0f, -0.23f, 0f),
                new Vector3(0.19f, 0.48f, 0.19f), skinMaterial, new Vector3(0f, 0f, 12f));

            Transform leftLeg = CreateLimbPivot(visualRoot.transform, "Leg_Left",
                new Vector3(-0.17f, 0.62f, 0f), new Vector3(0f, -0.215f, 0f),
                new Vector3(0.19f, 0.43f, 0.2f), shortsMaterial);
            Transform rightLeg = CreateLimbPivot(visualRoot.transform, "Leg_Right",
                new Vector3(0.17f, 0.62f, 0f), new Vector3(0f, -0.215f, 0f),
                new Vector3(0.19f, 0.43f, 0.2f), shortsMaterial);

            CreateBodyPart(leftLeg, "Socks_Left", PrimitiveType.Capsule,
                new Vector3(0f, -0.30f, 0f), new Vector3(0.205f, 0.16f, 0.21f), sockMaterial);
            CreateBodyPart(rightLeg, "Socks_Right", PrimitiveType.Capsule,
                new Vector3(0f, -0.30f, 0f), new Vector3(0.205f, 0.16f, 0.21f), sockMaterial);
            CreateBodyPart(leftLeg, "Socks_Trim_Left", PrimitiveType.Cylinder,
                new Vector3(0f, -0.22f, 0f), new Vector3(0.105f, 0.018f, 0.105f), detailMaterial);
            CreateBodyPart(rightLeg, "Socks_Trim_Right", PrimitiveType.Cylinder,
                new Vector3(0f, -0.22f, 0f), new Vector3(0.105f, 0.018f, 0.105f), detailMaterial);

            CreateBodyPart(leftLeg, "Shoe_Left", PrimitiveType.Cube,
                new Vector3(0f, -0.45f, 0.09f), new Vector3(0.22f, 0.12f, 0.36f), shoeMaterial);
            CreateBodyPart(rightLeg, "Shoe_Right", PrimitiveType.Cube,
                new Vector3(0f, -0.45f, 0.09f), new Vector3(0.22f, 0.12f, 0.36f), shoeMaterial);
            CreateBodyPart(leftLeg, "Shoe_Sole_Left", PrimitiveType.Cube,
                new Vector3(0f, -0.50f, 0.09f), new Vector3(0.225f, 0.025f, 0.34f), detailMaterial);
            CreateBodyPart(rightLeg, "Shoe_Sole_Right", PrimitiveType.Cube,
                new Vector3(0f, -0.50f, 0.09f), new Vector3(0.225f, 0.025f, 0.34f), detailMaterial);
        }

        private static Transform CreateLimbPivot(Transform parent, string name, Vector3 pivotPosition,
            Vector3 meshOffset, Vector3 meshScale, Material material, Vector3? initialEuler = null)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = pivotPosition;
            if (initialEuler.HasValue) pivot.transform.localEulerAngles = initialEuler.Value;

            CreateBodyPart(pivot.transform, name + "_Mesh", PrimitiveType.Capsule,
                meshOffset, meshScale, material);
            return pivot.transform;
        }

        private static GameObject CreateBodyPart(Transform parent, string name, PrimitiveType shape,
            Vector3 localPosition, Vector3 localScale, Material material, Vector3? localEuler = null)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            if (localEuler.HasValue) part.transform.localEulerAngles = localEuler.Value;
            Renderer renderer = part.GetComponent<Renderer>();
            if (renderer) renderer.sharedMaterial = material;
            Collider collider = part.GetComponent<Collider>();
            if (collider) Object.DestroyImmediate(collider);
            return part;
        }

        private static Transform[] GetSpawnPoints(Transform root)
        {
            Transform[] result = new Transform[root.childCount];
            for (int i = 0; i < root.childCount; i++) result[i] = root.GetChild(i);
            return result;
        }

        private static Transform CreateGoalkeeper(Transform parent, string teamPrefix, Material teamMaterial,
            BallController ball, bool protectsNegativeZ, float goalLineZ)
        {
            GameObject keeper = new GameObject(teamPrefix + "_Goalkeeper");
            keeper.transform.SetParent(parent);
            keeper.transform.position = new Vector3(0f, 0f, goalLineZ);
            keeper.transform.rotation = Quaternion.Euler(0f, protectsNegativeZ ? 0f : 180f, 0f);

            CapsuleCollider capsule = keeper.AddComponent<CapsuleCollider>();
            capsule.height = 1.8f;
            capsule.radius = 0.4f;
            capsule.center = new Vector3(0f, 0.9f, 0f);

            Rigidbody body = keeper.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            CreatePlayerVisual(keeper.transform, teamMaterial, teamPrefix, 0);
            GoalkeeperAI goalkeeperAI = keeper.AddComponent<GoalkeeperAI>();
            goalkeeperAI.Initialize(ball, protectsNegativeZ, goalLineZ);
            return keeper.transform;
        }

        private static void CreateGoal(Transform parent, string name, Vector3 position, TeamSide scoringSide, MatchManager manager)
        {
            GameObject goal = new GameObject(name);
            goal.transform.SetParent(parent);
            goal.transform.position = position;
            BoxCollider collider = goal.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = new Vector3(5.5f, 2.2f, 1.2f);
            GoalTrigger trigger = goal.AddComponent<GoalTrigger>();
            SetEnum(trigger, "scoringSide", (int)scoringSide);
            SetObject(trigger, "matchManager", manager);
        }

        private static void CreateWall(Transform parent, string name, Vector3 position, Vector3 scale)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent);
            wall.transform.position = position;
            wall.transform.localScale = scale;
            wall.GetComponent<Renderer>().sharedMaterial = wallMaterial;
        }

        private static void CreateLight()
        {
            GameObject lightObject = new GameObject("ArenaLight", typeof(Light));
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
        }

        private static Canvas CreateCanvas()
        {
            GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject safeAreaObject = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(SafeAreaFitter));
            safeAreaObject.transform.SetParent(canvasObject.transform, false);
            RectTransform safeAreaRect = safeAreaObject.GetComponent<RectTransform>();
            safeAreaRect.anchorMin = Vector2.zero;
            safeAreaRect.anchorMax = Vector2.one;
            safeAreaRect.offsetMin = Vector2.zero;
            safeAreaRect.offsetMax = Vector2.zero;
            return canvas;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, Vector2 anchor, Vector2 size, float fontSize)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            RectTransform parentRect = parent as RectTransform;
            Vector2 referenceSize = parentRect && parentRect.sizeDelta.sqrMagnitude > 1f
                ? parentRect.sizeDelta
                : new Vector2(1920f, 1080f);
            rect.sizeDelta = new Vector2(referenceSize.x * size.x, referenceSize.y * size.y);
            rect.anchoredPosition = Vector2.zero;
            TMP_Text text = go.GetComponent<TMP_Text>();
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            return text;
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchor, Vector2 normalizedSize)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            RectTransform parentRect = parent as RectTransform;
            Vector2 referenceSize = parentRect && parentRect.sizeDelta.sqrMagnitude > 1f
                ? parentRect.sizeDelta
                : new Vector2(1920f, 1080f);
            rect.sizeDelta = new Vector2(referenceSize.x * normalizedSize.x, referenceSize.y * normalizedSize.y);
            rect.anchoredPosition = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0.06f, 0.07f, 0.08f, 0.62f);
            return go;
        }

        private static Slider CreateVolumeSlider(Transform parent)
        {
            GameObject root = new GameObject("MasterVolumeSlider", typeof(RectTransform), typeof(Image), typeof(Slider));
            root.transform.SetParent(parent, false);
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 0.39f);
            rootRect.sizeDelta = new Vector2(420f, 28f);
            root.GetComponent<Image>().color = new Color(0.12f, 0.13f, 0.15f, 1f);

            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(root.transform, false);
            RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = Vector2.zero;
            fillAreaRect.anchorMax = Vector2.one;
            fillAreaRect.offsetMin = new Vector2(8f, 7f);
            fillAreaRect.offsetMax = new Vector2(-8f, -7f);

            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            Image fillImage = fill.GetComponent<Image>();
            fillImage.color = new Color(0.95f, 0.82f, 0.28f, 1f);

            GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(root.transform, false);
            RectTransform handleAreaRect = handleArea.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(8f, 0f);
            handleAreaRect.offsetMax = new Vector2(-8f, 0f);

            GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            RectTransform handleRect = handle.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(28f, 28f);
            Image handleImage = handle.GetComponent<Image>();
            handleImage.color = new Color(0.95f, 0.96f, 0.94f, 1f);

            Slider slider = root.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImage;
            slider.value = Mathf.Clamp01(AudioListener.volume);
            return slider;
        }

        private static GameObject CreateButton(Transform parent, string name, string label, Vector2 anchor, Vector2 size)
        {
            GameObject go = CreatePanel(parent, name, anchor, size);
            Button button = go.AddComponent<Button>();
            GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(go.transform, false);
            RectTransform rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            TMP_Text text = labelObject.GetComponent<TMP_Text>();
            text.text = label;
            text.fontSize = 24f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            return go;
        }

        private static void CreateMainMenu()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateLight();
            Canvas canvas = CreateCanvas();
            Transform uiRoot = canvas.transform.Find("SafeAreaRoot");
            CreateText(uiRoot, "Title", "QUADRA", new Vector2(0.5f, 0.72f), new Vector2(0.4f, 0.12f), 76f);
            CreateText(uiRoot, "Subtitle", "FUTEBOL DE RUA", new Vector2(0.5f, 0.63f), new Vector2(0.3f, 0.08f), 28f);

            GameObject mainPanel = CreatePanel(uiRoot, "MainMenuPanel", new Vector2(0.5f, 0.42f), new Vector2(0.35f, 0.32f));
            GameObject preMatchPanel = CreatePanel(uiRoot, "PreMatchPanel", new Vector2(0.5f, 0.42f), new Vector2(0.66f, 0.58f));
            CreateText(preMatchPanel.transform, "PreMatchTitle", "PREPARAR PARTIDA", new Vector2(0.5f, 0.9f), new Vector2(0.9f, 0.14f), 34f);
            TMP_Text homeTeamLabel = CreateText(preMatchPanel.transform, "HomeTeamLabel", "CASA", new Vector2(0.5f, 0.73f), new Vector2(0.62f, 0.12f), 25f);
            TMP_Text awayTeamLabel = CreateText(preMatchPanel.transform, "AwayTeamLabel", "VISITANTE", new Vector2(0.5f, 0.54f), new Vector2(0.62f, 0.12f), 25f);
            TMP_Text homeFormationLabel = CreateText(preMatchPanel.transform, "HomeFormationLabel", "FORMAÇÃO CASA", new Vector2(0.5f, 0.35f), new Vector2(0.62f, 0.12f), 23f);
            TMP_Text awayFormationLabel = CreateText(preMatchPanel.transform, "AwayFormationLabel", "FORMAÇÃO VISITANTE", new Vector2(0.5f, 0.17f), new Vector2(0.62f, 0.12f), 23f);
            GameObject homeTeamPrev = CreateButton(preMatchPanel.transform, "HomeTeamPrevious", "<", new Vector2(0.12f, 0.73f), new Vector2(0.12f, 0.12f));
            GameObject homeTeamNext = CreateButton(preMatchPanel.transform, "HomeTeamNext", ">", new Vector2(0.88f, 0.73f), new Vector2(0.12f, 0.12f));
            GameObject awayTeamPrev = CreateButton(preMatchPanel.transform, "AwayTeamPrevious", "<", new Vector2(0.12f, 0.54f), new Vector2(0.12f, 0.12f));
            GameObject awayTeamNext = CreateButton(preMatchPanel.transform, "AwayTeamNext", ">", new Vector2(0.88f, 0.54f), new Vector2(0.12f, 0.12f));
            GameObject homeFormationPrev = CreateButton(preMatchPanel.transform, "HomeFormationPrevious", "<", new Vector2(0.12f, 0.35f), new Vector2(0.12f, 0.12f));
            GameObject homeFormationNext = CreateButton(preMatchPanel.transform, "HomeFormationNext", ">", new Vector2(0.88f, 0.35f), new Vector2(0.12f, 0.12f));
            GameObject awayFormationPrev = CreateButton(preMatchPanel.transform, "AwayFormationPrevious", "<", new Vector2(0.12f, 0.17f), new Vector2(0.12f, 0.12f));
            GameObject awayFormationNext = CreateButton(preMatchPanel.transform, "AwayFormationNext", ">", new Vector2(0.88f, 0.17f), new Vector2(0.12f, 0.12f));
            GameObject preMatchBack = CreateButton(preMatchPanel.transform, "PreMatchBack", "VOLTAR", new Vector2(0.28f, 0.02f), new Vector2(0.28f, 0.12f));
            GameObject preMatchStart = CreateButton(preMatchPanel.transform, "PreMatchStart", "COMEÇAR", new Vector2(0.72f, 0.02f), new Vector2(0.32f, 0.12f));
            GameObject settingsPanel = CreatePanel(uiRoot, "SettingsPanel", new Vector2(0.5f, 0.42f), new Vector2(0.35f, 0.32f));
            CreateText(settingsPanel.transform, "SettingsTitle", "CONFIGURAÇÕES", new Vector2(0.5f, 0.78f), new Vector2(0.9f, 0.2f), 30f);
            TMP_Text volumeLabel = CreateText(settingsPanel.transform, "VolumeLabel", "VOLUME  100%", new Vector2(0.5f, 0.56f), new Vector2(0.82f, 0.14f), 22f);
            Slider volumeSlider = CreateVolumeSlider(settingsPanel.transform);
            TMP_Text qualityLabel = CreateText(settingsPanel.transform, "QualityLabel", "QUALIDADE: PADRÃO", new Vector2(0.5f, 0.25f), new Vector2(0.82f, 0.12f), 18f);
            GameObject qualityButton = CreateButton(settingsPanel.transform, "QualityButton", "ALTERAR QUALIDADE", new Vector2(0.5f, 0.14f), new Vector2(0.58f, 0.12f));
            GameObject back = CreateButton(settingsPanel.transform, "BackButton", "VOLTAR", new Vector2(0.5f, 0.015f), new Vector2(0.42f, 0.08f));
            GameObject start = CreateButton(mainPanel.transform, "StartButton", "JOGAR", new Vector2(0.5f, 0.68f), new Vector2(0.58f, 0.22f));
            GameObject settings = CreateButton(mainPanel.transform, "SettingsButton", "CONFIGURAÇÕES", new Vector2(0.5f, 0.36f), new Vector2(0.58f, 0.22f));
            GameObject quit = CreateButton(mainPanel.transform, "QuitButton", "SAIR", new Vector2(0.5f, 0.08f), new Vector2(0.58f, 0.18f));

            GameObject flowObject = new GameObject("GameFlow");
            flowObject.AddComponent<MobilePerformanceSettings>();
            GameFlowController flow = flowObject.AddComponent<GameFlowController>();
            SetObject(flow, "mainMenuPanel", mainPanel);
            SetObject(flow, "settingsPanel", settingsPanel);
            AudioSettingsController audioSettings = flowObject.AddComponent<AudioSettingsController>();
            SetObject(audioSettings, "masterVolumeSlider", volumeSlider);
            SetObject(audioSettings, "masterVolumeLabel", volumeLabel);
            QualitySettingsController qualitySettings = flowObject.AddComponent<QualitySettingsController>();
            SetObject(qualitySettings, "cycleQualityButton", qualityButton.GetComponent<Button>());
            SetObject(qualitySettings, "qualityLabel", qualityLabel);
            SetString(flow, "arenaSceneName", "Arena_01");
            PreMatchSelectionController selection = flowObject.AddComponent<PreMatchSelectionController>();
            SetObject(selection, "mainMenuPanel", mainPanel);
            SetObject(selection, "preMatchPanel", preMatchPanel);
            SetObject(selection, "homeTeamLabel", homeTeamLabel);
            SetObject(selection, "awayTeamLabel", awayTeamLabel);
            SetObject(selection, "homeFormationLabel", homeFormationLabel);
            SetObject(selection, "awayFormationLabel", awayFormationLabel);
            SetArray(selection, "availableTeams", new[] { homeTeamDefinition, awayTeamDefinition });
            SetArray(selection, "availableFormations", availableFormations);
            SetObject(selection, "gameFlow", flow);
            UnityEventTools.AddPersistentListener(start.GetComponent<Button>().onClick, selection.Open);
            UnityEventTools.AddPersistentListener(homeTeamPrev.GetComponent<Button>().onClick, selection.PreviousHomeTeam);
            UnityEventTools.AddPersistentListener(homeTeamNext.GetComponent<Button>().onClick, selection.NextHomeTeam);
            UnityEventTools.AddPersistentListener(awayTeamPrev.GetComponent<Button>().onClick, selection.PreviousAwayTeam);
            UnityEventTools.AddPersistentListener(awayTeamNext.GetComponent<Button>().onClick, selection.NextAwayTeam);
            UnityEventTools.AddPersistentListener(homeFormationPrev.GetComponent<Button>().onClick, selection.PreviousHomeFormation);
            UnityEventTools.AddPersistentListener(homeFormationNext.GetComponent<Button>().onClick, selection.NextHomeFormation);
            UnityEventTools.AddPersistentListener(awayFormationPrev.GetComponent<Button>().onClick, selection.PreviousAwayFormation);
            UnityEventTools.AddPersistentListener(awayFormationNext.GetComponent<Button>().onClick, selection.NextAwayFormation);
            UnityEventTools.AddPersistentListener(preMatchBack.GetComponent<Button>().onClick, selection.Back);
            UnityEventTools.AddPersistentListener(preMatchStart.GetComponent<Button>().onClick, selection.ConfirmAndStart);
            preMatchPanel.SetActive(false);
            UnityEventTools.AddPersistentListener(settings.GetComponent<Button>().onClick, flow.OpenSettings);
            UnityEventTools.AddPersistentListener(back.GetComponent<Button>().onClick, flow.BackToMainMenu);
            UnityEventTools.AddPersistentListener(quit.GetComponent<Button>().onClick, flow.QuitGame);
            settingsPanel.SetActive(false);

            EnsureEventSystem();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainMenu.unity");
        }

        private static void ConfigureBuildScenes()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            // Unity 2022.3.74f1 documents iOS 13 as the actual minimum despite a UI display issue.
            PlayerSettings.iOS.targetOSVersionString = "13.0";
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Arena_01.unity", true)
            };
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>()) return;
            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private static GameObject Child(string name, Transform parent)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent);
            return child;
        }

        private static void SetObject(Object target, string propertyName, Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null) { Debug.LogWarning("QUADRA builder: missing field " + propertyName, target); return; }
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray<T>(Object target, string propertyName, T[] values) where T : Object
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null) { Debug.LogWarning("QUADRA builder: missing array " + propertyName, target); return; }
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetEnum(Object target, string propertyName, int value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null) return;
            property.enumValueIndex = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetBool(Object target, string propertyName, bool value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null) return;
            property.boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }


        private static void SetVector3(Object target, string propertyName, Vector3 value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null) return;
            property.vector3Value = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetString(Object target, string propertyName, string value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null) return;
            property.stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif