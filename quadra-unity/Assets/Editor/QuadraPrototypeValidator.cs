#if UNITY_EDITOR
using TMPro;
using Quadra;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Quadra.EditorTools
{
    /// <summary>Checks the generated scenes for required objects and Inspector references.</summary>
    public static class QuadraPrototypeValidator
    {
        [MenuItem("Tools/QUADRA/Validate Prototype")]
        public static void Validate()
        {
            ValidateInternal(true);
        }

        public static bool ValidateForCI()
        {
            return ValidateInternal(false);
        }

        private static bool ValidateInternal(bool showDialog)
        {
            var issues = new List<string>();
            var previousSetup = EditorSceneManager.GetSceneManagerSetup();

            ValidateMobilePlayerSettings(issues);
            ValidateShotChargeSource(issues);
            ValidatePassAnimationSource(issues);
            ValidateReceivingAndShieldSource(issues);
            ValidateDribbleAndFeintResponseSource(issues);
            ValidateShieldContactAndShotCarrySource(issues);
            ValidateHighSpeedControlAndInterceptionSource(issues);
            ValidatePassReceptionShotVarietyAndKeeperSource(issues);
            ValidateInputRecoveryAndResetStability(issues);
            ValidateInputSystemPackage(issues);
            ValidateArena(issues);
            ValidateMenu(issues);

            EditorSceneManager.RestoreSceneManagerSetup(previousSetup);

            string report = issues.Count == 0
                ? "Nenhum problema estrutural básico encontrado. Isso NÃO substitui testar a partida no Play Mode e em um iPhone."
                : "Problemas encontrados (" + issues.Count + "):\\n\\n- " + string.Join("\\n- ", issues.ToArray());

            Debug.Log("QUADRA validation:\\n" + report);
            if (showDialog)
                EditorUtility.DisplayDialog("QUADRA — validação estrutural", report, "OK");
            return issues.Count == 0;
        }

        private static void ValidateShotChargeSource(List<string> issues)
        {
            string actionsPath = "Assets/Scripts/Player/PlayerActions.cs";
            string animatorPath = "Assets/Scripts/Player/PlayerVisualAnimator.cs";
            string gamepadPath = "Assets/Scripts/Player/GamepadInputController.cs";
            string touchPath = "Assets/Scripts/UI/TouchActionButton.cs";
            string[] paths = { actionsPath, animatorPath, gamepadPath, touchPath };
            for (int i = 0; i < paths.Length; i++)
            {
                if (!System.IO.File.Exists(paths[i]))
                {
                    issues.Add("Projeto: script de carregamento de chute ausente: " + paths[i]);
                    return;
                }
            }

            string actions = System.IO.File.ReadAllText(actionsPath);
            string animator = System.IO.File.ReadAllText(animatorPath);
            string gamepad = System.IO.File.ReadAllText(gamepadPath);
            string touch = System.IO.File.ReadAllText(touchPath);
            if (!actions.Contains("BeginShotCharge") || !actions.Contains("ShootCharged")
                || !actions.Contains("kickAccepted") || !actions.Contains("PlayShot(chargeMultiplierTo01"))
                issues.Add("Projeto: PlayerActions sem confirmação física antes da animação de chute.");
            int cancelStart = actions.IndexOf("public void CancelShotCharge()");
            int cancelEnd = cancelStart >= 0 ? actions.IndexOf("\n        }", cancelStart) : -1;
            string cancelMethod = cancelStart >= 0 && cancelEnd > cancelStart
                ? actions.Substring(cancelStart, cancelEnd - cancelStart)
                : string.Empty;
            if (!cancelMethod.Contains("animator.CancelShotCharge()"))
                issues.Add("Projeto: cancelamento do chute não limpa a preparação visual do atleta.");
            if (!animator.Contains("SetShotCharge") || !animator.Contains("shotChargeActive")
                || !animator.Contains("float impact = 1f - Mathf.SmoothStep")
                || !animator.Contains("float recovery = Mathf.SmoothStep(0.08f, 0.48f, progress)")
                || !animator.Contains("PlayShot(float charge01, bool finesse)"))
                issues.Add("Projeto: PlayerVisualAnimator sem fases de contato e recuperação do chute.");
            if (!gamepad.Contains("actions.UpdateShotCharge(heldCharge)")
                || !gamepad.Contains("pad.buttonEast.wasReleasedThisFrame")
                || !gamepad.Contains("actions.BeginShotCharge(shotChargeFinesse)"))
                issues.Add("Projeto: controle físico sem preparação, atualização ou liberação do carregamento de chute.");
            if (!touch.Contains("shotChargeStartedAt") || !touch.Contains("Time.time - shotChargeStartedAt"))
                issues.Add("Projeto: botão de toque sem duração real do carregamento de chute.");
        }

        private static void ValidatePassAnimationSource(List<string> issues)
        {
            const string actionsPath = "Assets/Scripts/Player/PlayerActions.cs";
            const string animatorPath = "Assets/Scripts/Player/PlayerVisualAnimator.cs";
            const string ballPath = "Assets/Scripts/Ball/BallController.cs";
            if (!System.IO.File.Exists(actionsPath) || !System.IO.File.Exists(animatorPath)
                || !System.IO.File.Exists(ballPath))
            {
                issues.Add("Projeto: scripts de passe/bola/animação ausentes.");
                return;
            }

            string actions = System.IO.File.ReadAllText(actionsPath);
            string animator = System.IO.File.ReadAllText(animatorPath);
            string ball = System.IO.File.ReadAllText(ballPath);
            if (!actions.Contains("PlayPassAnimation(0.35f, false)")
                || !actions.Contains("PlayPassAnimation(0.68f, false)")
                || !actions.Contains("PlayPassAnimation(0.72f, true)")
                || !actions.Contains("if (ball.Kick(motor, direction"))
                issues.Add("Projeto: passes sem perfis distintos ou confirmação do impulso físico.");
            if (!animator.Contains("StartAction(lofted ? 10 : 7")
                || !animator.Contains("actionType == 10")
                || !animator.Contains("public void PlayKick() => PlayPass();"))
                issues.Add("Projeto: animação de passe rasteiro/alto ausente ou alias de passe incorreto.");
            if (!ball.Contains("public bool Kick(") || !ball.Contains("return true;"))
                issues.Add("Projeto: BallController não confirma a execução do passe/chute.");
        }

        private static void ValidateReceivingAndShieldSource(List<string> issues)
        {
            const string motorPath = "Assets/Scripts/Player/PlayerMotor.cs";
            const string ballPath = "Assets/Scripts/Ball/BallController.cs";
            const string animatorPath = "Assets/Scripts/Player/PlayerVisualAnimator.cs";
            if (!System.IO.File.Exists(motorPath) || !System.IO.File.Exists(ballPath)
                || !System.IO.File.Exists(animatorPath))
            {
                issues.Add("Projeto: scripts de orientação/recepção/proteção ausentes.");
                return;
            }

            string motor = System.IO.File.ReadAllText(motorPath);
            string ball = System.IO.File.ReadAllText(ballPath);
            string animator = System.IO.File.ReadAllText(animatorPath);
            if (!motor.Contains("public void FaceDirection(")
                || !motor.Contains("facingOverrideUntil")
                || !ball.Contains("player.FaceDirection(-incomingDirection, 0.3f)")
                || !ball.Contains("PlayReceive(receiveAlignment, receiveSide)"))
                issues.Add("Projeto: recebedor sem orientação para a chegada do passe.");
            if (!animator.Contains("bool shielding = actions && actions.IsShielding && actions.HasPossession")
                || !animator.Contains("shieldPose = Mathf.SmoothDamp")
                || !animator.Contains("public void PlayReceive(float alignment, float incomingSide)"))
                issues.Add("Projeto: postura de proteção ou domínio lateral ausente.");
        }

        private static void ValidateDribbleAndFeintResponseSource(List<string> issues)
        {
            const string ballPath = "Assets/Scripts/Ball/BallController.cs";
            const string actionsPath = "Assets/Scripts/Player/PlayerActions.cs";
            const string aiPath = "Assets/Scripts/Player/SimpleFootballAI.cs";
            if (!System.IO.File.Exists(ballPath) || !System.IO.File.Exists(actionsPath)
                || !System.IO.File.Exists(aiPath))
            {
                issues.Add("Projeto: scripts de condução/finta/IA ausentes.");
                return;
            }

            string ball = System.IO.File.ReadAllText(ballPath);
            string actions = System.IO.File.ReadAllText(actionsPath);
            string ai = System.IO.File.ReadAllText(aiPath);
            if (!ball.Contains("firstTouchCarryUntil")
                || !ball.Contains("firstTouchCarryDistance")
                || !ball.Contains("turnIntensity")
                || !ball.Contains("turnSide"))
                issues.Add("Projeto: primeiro toque conduzido ou controle em curva ausente.");
            if (!ball.Contains("RegisterFeint(PlayerMotor player, float side)")
                || !actions.Contains("ball.RegisterFeint(motor, chosenSide)")
                || !ball.Contains("public float LastFeintSide"))
                issues.Add("Projeto: direção da finta não sincronizada com a bola.");
            if (!ai.Contains("feintEscape * 0.72f")
                || !ai.Contains("ball.LastFeintSide"))
                issues.Add("Projeto: defensor não recupera a posição após uma finta.");
        }

        private static void ValidateShieldContactAndShotCarrySource(List<string> issues)
        {
            const string ballPath = "Assets/Scripts/Ball/BallController.cs";
            const string motorPath = "Assets/Scripts/Player/PlayerMotor.cs";
            const string actionsPath = "Assets/Scripts/Player/PlayerActions.cs";
            if (!System.IO.File.Exists(ballPath) || !System.IO.File.Exists(motorPath)
                || !System.IO.File.Exists(actionsPath))
            {
                issues.Add("Projeto: scripts de proteção/contato/finalização ausentes.");
                return;
            }

            string ball = System.IO.File.ReadAllText(ballPath);
            string motor = System.IO.File.ReadAllText(motorPath);
            string actions = System.IO.File.ReadAllText(actionsPath);
            if (!ball.Contains("shieldResistance = Mathf.Lerp(0.58f, 0.82f")
                || !ball.Contains("approachFromFront"))
                issues.Add("Projeto: proteção da posse não considera o ângulo da disputa.");
            if (!motor.Contains("GetContactResistance(Vector3 pushDirection)")
                || !motor.Contains("controller.Move(horizontal * distance * GetContactResistance(horizontal))")
                || !motor.Contains("EndSprintWithCarry()"))
                issues.Add("Projeto: resistência física ou transição de sprint ausente.");
            if (!actions.Contains("motor.EndSprintWithCarry();")
                || !actions.Contains("public void ShootCharged(float charge01, bool finesse)"))
                issues.Add("Projeto: finalização não preserva a transição de movimento.");
        }

        private static void ValidateHighSpeedControlAndInterceptionSource(List<string> issues)
        {
            const string ballPath = "Assets/Scripts/Ball/BallController.cs";
            const string teamAIPath = "Assets/Scripts/Player/TeamAIController.cs";
            const string simpleAIPath = "Assets/Scripts/Player/SimpleFootballAI.cs";
            const string actionsPath = "Assets/Scripts/Player/PlayerActions.cs";
            if (!System.IO.File.Exists(ballPath) || !System.IO.File.Exists(teamAIPath)
                || !System.IO.File.Exists(simpleAIPath) || !System.IO.File.Exists(actionsPath))
            {
                issues.Add("Projeto: scripts de condução/recepção/interceptação ausentes.");
                return;
            }

            string ball = System.IO.File.ReadAllText(ballPath);
            string teamAI = System.IO.File.ReadAllText(teamAIPath);
            string simpleAI = System.IO.File.ReadAllText(simpleAIPath);
            string actions = System.IO.File.ReadAllText(actionsPath);
            if (!ball.Contains("dribbleAcceleration * Time.fixedDeltaTime")
                || !ball.Contains("distance -= turnIntensity * 0.14f")
                || !ball.Contains("actualSpeed"))
                issues.Add("Projeto: condução adaptativa em velocidade/curvas ausente.");
            if (!ball.Contains("effectiveMaxClaimSpeed") || !ball.Contains("speedAbsorption"))
                issues.Add("Projeto: recepção de passes fortes não considera técnica e velocidade.");
            if (!teamAI.Contains("looseBallDeceleration")
                || !teamAI.Contains("(1f - Mathf.Exp(-looseBallDeceleration * time))"))
                issues.Add("Projeto: previsão de bola dividida não considera desaceleração.");
            if (!simpleAI.Contains("carrierInterceptLeadTime")
                || !simpleAI.Contains("maxCarrierInterceptLead"))
                issues.Add("Projeto: pressão defensiva não antecipa a bola em condução.");
            if (!actions.Contains("public void Pass()") || !actions.Contains("motor.EndSprintWithCarry();"))
                issues.Add("Projeto: transição de sprint para ações com bola ausente.");
        }

        private static void ValidatePassReceptionShotVarietyAndKeeperSource(List<string> issues)
        {
            const string teamPath = "Assets/Scripts/Player/TeamAIController.cs";
            const string aiPath = "Assets/Scripts/Player/SimpleFootballAI.cs";
            const string ballPath = "Assets/Scripts/Ball/BallController.cs";
            const string keeperPath = "Assets/Scripts/Player/GoalkeeperAI.cs";
            if (!System.IO.File.Exists(teamPath) || !System.IO.File.Exists(aiPath)
                || !System.IO.File.Exists(ballPath) || !System.IO.File.Exists(keeperPath))
            {
                issues.Add("Projeto: scripts de passe, finalização, bola ou goleiro ausentes.");
                return;
            }

            string team = System.IO.File.ReadAllText(teamPath);
            string ai = System.IO.File.ReadAllText(aiPath);
            string ball = System.IO.File.ReadAllText(ballPath);
            string keeper = System.IO.File.ReadAllText(keeperPath);
            if (!team.Contains("passReceptionDeceleration")
                || !team.Contains("passReceptionContestWeight")
                || !team.Contains("opponentArrival < travelTime"))
                issues.Add("Projeto: recepção de passes não avalia desaceleração e disputa com adversários.");
            if (!team.Contains("dynamicWidth") || !team.Contains("carrierPace"))
                issues.Add("Projeto: apoio sem bola não adapta profundidade e largura à velocidade do portador.");
            if (!ai.Contains("GoalkeeperAI[] goalkeepers") || !ai.Contains("keeperCoverage * 1.05f"))
                issues.Add("Projeto: escolha de finalização não considera cobertura do goleiro.");
            if (!ball.Contains("OnCollisionEnter(Collision collision)")
                || !ball.Contains("groundBounceRetention") || !ball.Contains("maxGroundBounceSpeed"))
                issues.Add("Projeto: controle de quique e rebote aéreo da bola ausente.");
            if (!keeper.Contains("oneOnOneTriggerDistance")
                || !keeper.Contains("targetZ += fieldDirection * oneOnOneAdvance * urgency"))
                issues.Add("Projeto: posicionamento avançado do goleiro no um contra um ausente.");
        }

        private static void ValidateInputRecoveryAndResetStability(List<string> issues)
        {
            const string gamepadPath = "Assets/Scripts/Player/GamepadInputController.cs";
            const string motorPath = "Assets/Scripts/Player/PlayerMotor.cs";
            const string flowPath = "Assets/Scripts/Core/GameFlowController.cs";
            const string keeperPath = "Assets/Scripts/Player/GoalkeeperAI.cs";
            const string matchPath = "Assets/Scripts/Core/MatchManager.cs";
            const string actionsPath = "Assets/Scripts/Player/PlayerActions.cs";
            const string teamAIPath = "Assets/Scripts/Player/TeamAIController.cs";
            const string simpleAIPath = "Assets/Scripts/Player/SimpleFootballAI.cs";
            const string stickPath = "Assets/Scripts/Player/TouchStick.cs";
            if (!System.IO.File.Exists(gamepadPath) || !System.IO.File.Exists(motorPath)
                || !System.IO.File.Exists(flowPath) || !System.IO.File.Exists(keeperPath)
                || !System.IO.File.Exists(matchPath) || !System.IO.File.Exists(actionsPath)
                || !System.IO.File.Exists(teamAIPath) || !System.IO.File.Exists(simpleAIPath)
                || !System.IO.File.Exists(stickPath))
            {
                issues.Add("Projeto: scripts de recuperação de controles, reset ou goleiro ausentes.");
                return;
            }

            string gamepad = System.IO.File.ReadAllText(gamepadPath);
            string motor = System.IO.File.ReadAllText(motorPath);
            string flow = System.IO.File.ReadAllText(flowPath);
            string keeper = System.IO.File.ReadAllText(keeperPath);
            string match = System.IO.File.ReadAllText(matchPath);
            string actions = System.IO.File.ReadAllText(actionsPath);
            string teamAI = System.IO.File.ReadAllText(teamAIPath);
            string simpleAI = System.IO.File.ReadAllText(simpleAIPath);
            string stick = System.IO.File.ReadAllText(stickPath);
            if (!gamepad.Contains("usingInputSystemPad")
                || !gamepad.Contains("ReleaseHeldControls();")
                || !gamepad.Contains("teamController.ClearGamepadMovement()"))
                issues.Add("Controles: desconexão do gamepad não libera ações e movimento.");
            if (!motor.Contains("facingOverrideUntil = 0f;")
                || !motor.Contains("actionCarryUntil = 0f;"))
                issues.Add("Atletas: ResetTo não limpa todos os estados temporários.");
            if (!actions.Contains("public void ResetForKickoff()")
                || !actions.Contains("nextTackleTime = Time.time;")
                || !actions.Contains("nextBodyChallengeTime = Time.time;")
                || !actions.Contains("nextFeintTime = Time.time;")
                || !actions.Contains("nextSlideTackleTime = Time.time;")
                || !match.Contains("actions.ResetForKickoff();"))
                issues.Add("Atletas: reinício não limpa estados e recargas das ações individuais.");
            if (!teamAI.Contains("public void ResetForKickoff()")
                || !teamAI.Contains("secondManPressRequested = false;")
                || !teamAI.Contains("counterAttackUntil = 0f;")
                || !teamAI.Contains("ai.ResetForKickoff();")
                || !simpleAI.Contains("public void ResetForKickoff()")
                || !simpleAI.Contains("hasTacticalOrder = false;")
                || !match.Contains("ResetTeamAI();")
                || !match.Contains("ResetAfterBallOut()")
                || !match.Contains("ResetAfterGoal()")
                || !match.Contains("public void RestartMatch()"))
                issues.Add("IA: reinício não limpa ordens táticas, pressão e transições das equipes.");
            int ballOutStart = match.IndexOf("private IEnumerator ResetAfterBallOut()");
            int goalStart = match.IndexOf("private IEnumerator ResetAfterGoal()");
            int restartStart = match.IndexOf("public void RestartMatch()");
            int teamResetMethod = match.IndexOf("private void ResetTeamAI()");
            string ballOutReset = ballOutStart >= 0 && goalStart > ballOutStart
                ? match.Substring(ballOutStart, goalStart - ballOutStart) : string.Empty;
            string goalResetBlock = goalStart >= 0 && teamResetMethod > goalStart
                ? match.Substring(goalStart, teamResetMethod - goalStart) : string.Empty;
            int refreshStart = match.IndexOf("private void RefreshUI()", restartStart);
            string restartBlock = restartStart >= 0 && refreshStart > restartStart
                ? match.Substring(restartStart, refreshStart - restartStart) : string.Empty;
            if (!ballOutReset.Contains("ResetTeamAI();")
                || !goalResetBlock.Contains("ResetTeamAI();")
                || !restartBlock.Contains("ResetTeamAI();"))
                issues.Add("IA: nem todos os tipos de reinício limpam o estado tático das equipes.");
            if (!flow.Contains("private void OnDisable()")
                || !flow.Contains("Time.timeScale = 1f;"))
                issues.Add("Fluxo: encerramento/troca de cena não restaura a escala de tempo.");
            if (!keeper.Contains("oneOnOneLeadTime")
                || !keeper.Contains("ball.Owner.MoveDirection * oneOnOneLeadTime"))
                issues.Add("Goleiro: posicionamento no um contra um não antecipa condução lateral.");
            if (!keeper.Contains("private void OnDisable()")
                || !keeper.Contains("hitCollider.radius = baseColliderRadius;")
                || !keeper.Contains("visualRoot.localRotation = Quaternion.identity;"))
                issues.Add("Goleiro: desativação não restaura collider e pose visual após mergulho.");
            if (!match.Contains("IsBallOutOfPlay()") || !match.Contains("ResetAfterBallOut()")
                || !match.Contains("ballOutHalfExtents") || !match.Contains("ballOutMaximumHeight"))
                issues.Add("Partida: bola fora não possui detecção e reinício seguro.");
            int goalResetStart = match.IndexOf("private IEnumerator ResetAfterGoal()");
            int goalResetEnd = match.IndexOf("private void ResetGoalkeepers()", goalResetStart);
            string goalReset = goalResetStart >= 0 && goalResetEnd > goalResetStart
                ? match.Substring(goalResetStart, goalResetEnd - goalResetStart) : string.Empty;
            int outResetStart = match.IndexOf("private IEnumerator ResetAfterBallOut()");
            int outResetEnd = match.IndexOf("private IEnumerator ResetAfterGoal()", outResetStart);
            string outReset = outResetStart >= 0 && outResetEnd > outResetStart
                ? match.Substring(outResetStart, outResetEnd - outResetStart) : string.Empty;
            if (!goalReset.Contains("ResetGoalkeepers();")
                || !outReset.Contains("ResetGoalkeepers();")
                || !match.Contains("ResetGoalkeepers();")
                || !keeper.Contains("public void ResetToInitialPosition()")
                || !keeper.Contains("body.position = initialPosition;"))
                issues.Add("Partida: goleiros não retornam à posição inicial em todos os reinícios.");
            if (!gamepad.Contains("OnApplicationFocus(bool hasFocus)")
                || !gamepad.Contains("OnApplicationPause(bool paused)")
                || !gamepad.Contains("if (!hasFocus) ReleaseHeldControls();")
                || !gamepad.Contains("if (paused) ReleaseHeldControls();"))
                issues.Add("Controles: gamepad não libera ações ao perder foco ou pausar o aplicativo.");
            int pauseGuardStart = gamepad.IndexOf("if (Time.timeScale <= 0f)");
            int pauseGuardEnd = gamepad.IndexOf("PlayerActions actions", pauseGuardStart);
            string pauseGuard = pauseGuardStart >= 0 && pauseGuardEnd > pauseGuardStart
                ? gamepad.Substring(pauseGuardStart, pauseGuardEnd - pauseGuardStart) : string.Empty;
            if (!pauseGuard.Contains("ReleaseHeldControls();") || !pauseGuard.Contains("return;"))
                issues.Add("Controles: gamepad continua processando comandos durante pausa do jogo.");
            if (!pauseGuard.Contains("pausedPad.startButton.wasPressedThisFrame")
                || !pauseGuard.Contains("gameFlow.Resume();"))
                issues.Add("Controles: botão Start não permite retomar a partida pausada.");
            const string touchButtonPath = "Assets/Scripts/UI/TouchActionButton.cs";
            if (!System.IO.File.Exists(touchButtonPath))
                issues.Add("Projeto: TouchActionButton ausente para validar bloqueio de toque durante pausa.");
            else
            {
                string touchButton = System.IO.File.ReadAllText(touchButtonPath);
                if (!touchButton.Contains("Time.timeScale <= 0f && activePointerId != int.MinValue")
                    || !touchButton.Contains("Time.timeScale <= 0f || !playerActions"))
                    issues.Add("Controles: botões touch não cancelam ações ou bloqueiam novos toques durante pausa.");
            }
            const string teamAiPath = "Assets/Scripts/Player/TeamAIController.cs";
            if (!System.IO.File.Exists(teamAiPath))
                issues.Add("Projeto: TeamAIController ausente para validação tática.");
            else
            {
                string teamAi = System.IO.File.ReadAllText(teamAiPath);
                if (!teamAi.Contains("sidelinePressure")
                    || !teamAi.Contains("Mathf.Lerp(1f, 0.72f, sidelinePressure)"))
                    issues.Add("IA: apoio ofensivo não comprime os corredores perto das laterais.");
            }
            if (!stick.Contains("activePointerId") || !stick.Contains("eventData.pointerId != activePointerId")
                || !stick.Contains("ResetStick()"))
                issues.Add("Controles touch: joystick não isola o toque que o está controlando.");
            if (!stick.Contains("OnApplicationFocus(bool hasFocus)")
                || !stick.Contains("OnApplicationPause(bool paused)"))
                issues.Add("Controles touch: joystick precisa zerar o movimento ao perder foco ou suspender o aplicativo.");
        }

        private static void ValidateInputSystemPackage(List<string> issues)
        {
            const string manifestPath = "Packages/manifest.json";
            if (!System.IO.File.Exists(manifestPath))
            {
                issues.Add("Projeto: Packages/manifest.json ausente; dependências não podem ser conferidas.");
                return;
            }

            string manifest = System.IO.File.ReadAllText(manifestPath);
            if (!manifest.Contains("\"com.unity.inputsystem\""))
                issues.Add("Projeto: pacote Input System ausente; controles Bluetooth modernos não estarão disponíveis.");
        }

        private static void ValidateMobilePlayerSettings(List<string> issues)
        {
            if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.LandscapeLeft)
                issues.Add("Player Settings: orientação padrão do jogo deve ser Landscape Left.");
            if (PlayerSettings.iOS.targetOSVersionString != "13.0")
                issues.Add("Player Settings: versão mínima de iOS deve ser 13.0 ou superior para evitar o alvo incorreto documentado no Unity 2022.3.74f1.");
            if (PlayerSettings.allowedAutorotateToPortrait || PlayerSettings.allowedAutorotateToPortraitUpsideDown)
                issues.Add("Player Settings: orientação retrato deve permanecer desativada para o layout atual.");
            if (!PlayerSettings.allowedAutorotateToLandscapeLeft || !PlayerSettings.allowedAutorotateToLandscapeRight)
                issues.Add("Player Settings: as duas orientações de paisagem devem estar permitidas.");
        }

        private static void ValidateArena(List<string> issues)
        {
            const string path = "Assets/Scenes/Arena_01.unity";
            if (!System.IO.File.Exists(path))
            {
                issues.Add("Cena ausente: " + path);
                return;
            }

            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            MatchManager match = Object.FindObjectOfType<MatchManager>();
            BallController ball = Object.FindObjectOfType<BallController>();
            PlayerTeamController team = Object.FindObjectOfType<PlayerTeamController>();
            GamepadInputController gamepad = Object.FindObjectOfType<GamepadInputController>();
            TeamFormationController[] formations = Object.FindObjectsOfType<TeamFormationController>();
            TeamAIController[] teamAIs = Object.FindObjectsOfType<TeamAIController>();
            TeamStatsController[] teamStats = Object.FindObjectsOfType<TeamStatsController>();
            TeamAppearanceController[] appearances = Object.FindObjectsOfType<TeamAppearanceController>();
            FollowCamera follow = Object.FindObjectOfType<FollowCamera>();
            GoalTrigger[] goals = Object.FindObjectsOfType<GoalTrigger>();
            PlayerMotor[] players = Object.FindObjectsOfType<PlayerMotor>();
            PlayerVisualAnimator[] visualAnimators = Object.FindObjectsOfType<PlayerVisualAnimator>();
            GoalkeeperAI[] goalkeepers = Object.FindObjectsOfType<GoalkeeperAI>();
            foreach (GoalkeeperAI goalkeeper in goalkeepers)
            {
                SerializedObject goalkeeperSo = new SerializedObject(goalkeeper);
                SerializedProperty predictionLimit = goalkeeperSo.FindProperty("predictionLimit");
                SerializedProperty movementSpeed = goalkeeperSo.FindProperty("movementSpeed");
                SerializedProperty lateralRange = goalkeeperSo.FindProperty("maxLateralRange");
                SerializedProperty diveDuration = goalkeeperSo.FindProperty("diveDuration");
                SerializedProperty diveCooldown = goalkeeperSo.FindProperty("diveCooldown");
                SerializedProperty diveTriggerOffset = goalkeeperSo.FindProperty("diveTriggerOffset");
                SerializedProperty diveSpeedMultiplier = goalkeeperSo.FindProperty("diveSpeedMultiplier");
                SerializedProperty diveLeanAngle = goalkeeperSo.FindProperty("diveLeanAngle");
                SerializedProperty colliderRadiusMultiplier = goalkeeperSo.FindProperty("diveColliderRadiusMultiplier");
                SerializedProperty colliderReach = goalkeeperSo.FindProperty("diveColliderReach");
                SerializedProperty saveReach = goalkeeperSo.FindProperty("saveReach");
                SerializedProperty saveDepth = goalkeeperSo.FindProperty("saveDepth");
                SerializedProperty saveMinHeight = goalkeeperSo.FindProperty("saveMinHeight");
                SerializedProperty saveMaxHeight = goalkeeperSo.FindProperty("saveMaxHeight");
                SerializedProperty saveCooldown = goalkeeperSo.FindProperty("saveCooldown");
                SerializedProperty goalHalfWidth = goalkeeperSo.FindProperty("goalHalfWidth");
                CapsuleCollider keeperCollider = goalkeeper.GetComponent<CapsuleCollider>();
                if (saveReach == null || saveReach.floatValue < 0.25f || saveReach.floatValue > 1.5f)
                    issues.Add("Arena: alcance lateral da defesa do goleiro inválido.");
                if (saveDepth == null || saveDepth.floatValue < 0.2f || saveDepth.floatValue > 1.2f)
                    issues.Add("Arena: profundidade de acionamento da defesa inválida.");
                if (saveMinHeight == null || saveMaxHeight == null
                    || saveMinHeight.floatValue < 0.05f || saveMaxHeight.floatValue > 2.2f
                    || saveMinHeight.floatValue >= saveMaxHeight.floatValue)
                    issues.Add("Arena: faixa vertical de defesa do goleiro inválida.");
                if (saveCooldown == null || saveCooldown.floatValue < 0.1f || saveCooldown.floatValue > 1.5f)
                    issues.Add("Arena: recarga da defesa do goleiro inválida.");
                if (goalHalfWidth == null || goalHalfWidth.floatValue < 1f || goalHalfWidth.floatValue > 3f
                    || goalHalfWidth.floatValue > 2.75f)
                    issues.Add("Arena: limite lateral de defesa excede a largura útil do gol.");
                if (colliderRadiusMultiplier == null || colliderRadiusMultiplier.floatValue < 1f
                    || colliderRadiusMultiplier.floatValue > 1.8f)
                    issues.Add("Arena: expansão do colisor de defesa inválida.");
                if (colliderReach == null || colliderReach.floatValue < 0f || colliderReach.floatValue > 0.5f)
                    issues.Add("Arena: alcance físico do mergulho inválido.");
                if (!keeperCollider || keeperCollider.radius < 0.2f || keeperCollider.radius > 0.8f)
                    issues.Add("Arena: colisor físico do goleiro ausente ou fora do intervalo.");
                if (predictionLimit == null || predictionLimit.floatValue < 0.1f || predictionLimit.floatValue > 2f)
                    issues.Add("Arena: horizonte de previsão do goleiro inválido.");
                if (movementSpeed == null || movementSpeed.floatValue < 0.5f || movementSpeed.floatValue > 10f)
                    issues.Add("Arena: velocidade de deslocamento do goleiro inválida.");
                if (lateralRange == null || lateralRange.floatValue < 0.5f || lateralRange.floatValue > 4f)
                    issues.Add("Arena: alcance lateral do goleiro inválido.");
                if (diveDuration == null || diveDuration.floatValue < 0.1f || diveDuration.floatValue > 1.5f)
                    issues.Add("Arena: duração do mergulho do goleiro inválida.");
                if (diveCooldown == null || diveCooldown.floatValue < 0.1f || diveCooldown.floatValue > 3f)
                    issues.Add("Arena: recarga do mergulho do goleiro inválida.");
                if (diveTriggerOffset == null || diveTriggerOffset.floatValue < 0f || diveTriggerOffset.floatValue > 3f)
                    issues.Add("Arena: distância de disparo do mergulho inválida.");
                if (diveSpeedMultiplier == null || diveSpeedMultiplier.floatValue < 1f || diveSpeedMultiplier.floatValue > 3f)
                    issues.Add("Arena: multiplicador de velocidade do mergulho inválido.");
                if (diveLeanAngle == null || diveLeanAngle.floatValue < 10f || diveLeanAngle.floatValue > 80f)
                    issues.Add("Arena: inclinação visual do mergulho inválida.");
            }
            Canvas canvas = Object.FindObjectOfType<Canvas>();
            EventSystem eventSystem = Object.FindObjectOfType<EventSystem>();

            Require(match, "Arena: MatchManager ausente.", issues);
            Require(ball, "Arena: BallController ausente.", issues);
            Require(team, "Arena: PlayerTeamController ausente.", issues);

            SimpleFootballAI[] footballAIs = Object.FindObjectsOfType<SimpleFootballAI>();
            foreach (SimpleFootballAI footballAI in footballAIs)
            {
                SerializedObject aiSo = new SerializedObject(footballAI);
                SerializedProperty challengeDistance = aiSo.FindProperty("challengeDecisionDistance");
                if (challengeDistance == null || challengeDistance.floatValue < 0.5f
                    || challengeDistance.floatValue > 4f)
                    issues.Add("Arena: distância de decisão da disputa defensiva inválida.");
                SerializedProperty failedRetry = aiSo.FindProperty("failedChallengeRetryDelay");
                SerializedProperty successfulRecovery = aiSo.FindProperty("successfulChallengeRecovery");
                SerializedProperty shotLaneClearance = aiSo.FindProperty("shotLaneClearance");
                SerializedProperty maxShotLaneRisk = aiSo.FindProperty("maxShotLaneRisk");
                SerializedProperty shotTargetOffset = aiSo.FindProperty("shotTargetOffset");
                SerializedProperty passLeadDistance = aiSo.FindProperty("passLeadDistance");
                if (passLeadDistance == null || passLeadDistance.floatValue < 0f || passLeadDistance.floatValue > 2.5f)
                    issues.Add("Arena: distância de antecipação do passe inválida.");
                if (shotLaneClearance == null || shotLaneClearance.floatValue < 0.5f || shotLaneClearance.floatValue > 2f)
                    issues.Add("Arena: distância de segurança da linha de chute inválida.");
                if (maxShotLaneRisk == null || maxShotLaneRisk.floatValue < 0f || maxShotLaneRisk.floatValue > 5f)
                    issues.Add("Arena: limite de risco para decisão de chute inválido.");
                if (shotTargetOffset == null || shotTargetOffset.floatValue < 0.5f || shotTargetOffset.floatValue > 2f)
                    issues.Add("Arena: variação lateral do alvo de chute inválida.");
                if (failedRetry == null || failedRetry.floatValue < 0.1f || failedRetry.floatValue > 0.8f)
                    issues.Add("Arena: intervalo de nova tentativa após disputa perdida inválido.");
                if (successfulRecovery == null || successfulRecovery.floatValue < 0.4f || successfulRecovery.floatValue > 1.5f)
                    issues.Add("Arena: recuperação após disputa vencida inválida.");
            }

            PlayerActions[] playerActions = Object.FindObjectsOfType<PlayerActions>();
            if (playerActions.Length != 6)
                issues.Add("Arena: esperados seis PlayerActions nos jogadores de linha; encontrados " + playerActions.Length + ".");
            string keeperAppearanceSourcePath = "Assets/Editor/QuadraPrototypeBuilder.cs";
            if (System.IO.File.Exists(keeperAppearanceSourcePath))
            {
                string keeperSource = System.IO.File.ReadAllText(keeperAppearanceSourcePath);
                if (!keeperSource.Contains("SetArray(homeAppearance, \"additionalVisualRoots\"")
                    || !keeperSource.Contains("SetArray(awayAppearance, \"additionalVisualRoots\"")
                    || !keeperSource.Contains("CreateGoalkeeper(homeRoot")
                    || !keeperSource.Contains("CreateGoalkeeper(awayRoot"))
                    issues.Add("Projeto: goleiros não estão vinculados à paleta visual de suas equipes.");
            }
            string playerBuilderSourcePath = "Assets/Editor/QuadraPrototypeBuilder.cs";
            if (System.IO.File.Exists(playerBuilderSourcePath))
            {
                string playerBuilderSource = System.IO.File.ReadAllText(playerBuilderSourcePath);
                string[] requiredKitParts =
                {
                    "Jersey_ChestStripe", "Jersey_Collar", "Shorts_Trim_Left",
                    "Socks_Left", "Shoe_Sole_Left", "Jersey_Shoulder_Left"
                };
                foreach (string partName in requiredKitParts)
                    if (!playerBuilderSource.Contains(partName))
                        issues.Add("Projeto: detalhe de uniforme procedural ausente: " + partName + ".");
            }
            string appearanceSourcePath = "Assets/Scripts/Match/TeamAppearanceController.cs";
            if (System.IO.File.Exists(appearanceSourcePath))
            {
                string appearanceSource = System.IO.File.ReadAllText(appearanceSourcePath);
                if (!appearanceSource.Contains("additionalVisualRoots")
                    || !appearanceSource.Contains("ApplyPaletteToRoot")
                    || !appearanceSource.Contains("StartsWith(\"Jersey_\")")
                    || !appearanceSource.Contains("StartsWith(\"Shorts_Trim\")")
                    || !appearanceSource.Contains("StartsWith(\"Socks_Trim\")"))
                    issues.Add("Projeto: aplicação das cores secundárias do uniforme incompleta.");
            }

            string playerTeamSourcePath = "Assets/Scripts/Player/PlayerTeamController.cs";
            if (System.IO.File.Exists(playerTeamSourcePath))
            {
                string playerTeamSource = System.IO.File.ReadAllText(playerTeamSourcePath);
                if (!playerTeamSource.Contains("FindValidPlayerIndex")
                    || !playerTeamSource.Contains("ResetToStartingPlayer()")
                    || !playerTeamSource.Contains("ball.PhysicsPosition")
                    || !playerTeamSource.Contains("int next = FindValidPlayerIndex(activeIndex + 1, 1)"))
                    issues.Add("Controles: seleção de atleta não protege escalação incompleta nem restaura o titular na revanche.");
            }
            const string gamepadSourcePath = "Assets/Scripts/Player/GamepadInputController.cs";
            if (System.IO.File.Exists(gamepadSourcePath))
            {
                string gamepadSource = System.IO.File.ReadAllText(gamepadSourcePath);
                int activeActionRefreshes = gamepadSource.Split(
                    new[] { "actions = teamController.ActiveActions;" }, System.StringSplitOptions.None).Length - 1;
                int possessionRefreshes = gamepadSource.Split(
                    new[] { "hasBall = actions && actions.HasPossession;" }, System.StringSplitOptions.None).Length - 1;
                if (activeActionRefreshes < 4 || possessionRefreshes < 4
                    || !gamepadSource.Contains("pad.buttonNorth.wasPressedThisFrame")
                    || !gamepadSource.Contains("Input.GetKeyDown(KeyCode.JoystickButton3)")
                    || !gamepadSource.Contains("Input.GetKeyDown(KeyCode.JoystickButton4)"))
                    issues.Add("Controles: gamepad não atualiza o atleta e o estado de posse em todas as rotas de troca.");
                int chargeCancelCalls = gamepadSource.Split(
                    new[] { "shotChargePlayer.CancelShotCharge();" }, System.StringSplitOptions.None).Length - 1;
                if (chargeCancelCalls < 3
                    || !gamepadSource.Contains("pad.buttonEast.wasReleasedThisFrame"))
                    issues.Add("Controles: chute carregado pode manter a preparação visual após cancelamento ou troca de atleta.");
            }
            string matchResetSourcePath = "Assets/Scripts/Core/MatchManager.cs";
            if (System.IO.File.Exists(matchResetSourcePath))
            {
                string matchResetSource = System.IO.File.ReadAllText(matchResetSourcePath);
                int rematchStart = matchResetSource.IndexOf("public void RestartMatch()");
                int rematchEnd = rematchStart >= 0
                    ? matchResetSource.IndexOf("private void RefreshUI()", rematchStart) : -1;
                string rematchBody = rematchStart >= 0 && rematchEnd > rematchStart
                    ? matchResetSource.Substring(rematchStart, rematchEnd - rematchStart) : string.Empty;
                if (!rematchBody.Contains("playerTeamController.ResetToStartingPlayer()"))
                    issues.Add("Partida: revanche não restaura o atleta inicial e seus controles.");
            }

            string simpleAiSourcePath = "Assets/Scripts/Player/SimpleFootballAI.cs";
            if (System.IO.File.Exists(simpleAiSourcePath))
            {
                string simpleAiSource = System.IO.File.ReadAllText(simpleAiSourcePath);
                if (!simpleAiSource.Contains("GetShotLaneRisk")
                    || !simpleAiSource.Contains("GetBestShotTarget")
                    || !simpleAiSource.Contains("TryGetBestPassTarget")
                    || !simpleAiSource.Contains("shotRisk <= maxShotLaneRisk")
                    || !simpleAiSource.Contains("receiverMovement * passLeadDistance"))
                    issues.Add("Projeto: avaliação de corredor de chute ou alternativa de passe ausente.");
            }
            string actionsSourcePath = "Assets/Scripts/Player/PlayerActions.cs";
            if (System.IO.File.Exists(actionsSourcePath))
            {
                string actionsSource = System.IO.File.ReadAllText(actionsSourcePath);
                if (actionsSource.Contains("TrySteal(motor, opponentShielding ?"))
                    issues.Add("Arena: disputa corporal aplica penalidade de proteção duplicada.");
            }
            string visualAnimatorSourcePath = "Assets/Scripts/Player/PlayerVisualAnimator.cs";
            if (System.IO.File.Exists(visualAnimatorSourcePath))
            {
                string visualSource = System.IO.File.ReadAllText(visualAnimatorSourcePath);
                if (!visualSource.Contains("PlaySlideTackle()") || !visualSource.Contains("actionType == 4"))
                    issues.Add("Arena: animação procedural de carrinho ausente.");
                if (!visualSource.Contains("PlayStagger(float side)") || !visualSource.Contains("actionType == 5"))
                    issues.Add("Arena: animação procedural de desequilíbrio ausente.");
                if (!visualSource.Contains("PlayReceive(float alignment)") ||
                    !visualSource.Contains("actionType == 6") ||
                    !visualSource.Contains("actionType == 7") ||
                    !visualSource.Contains("actionType == 8") ||
                    !visualSource.Contains("PlayRecovery()"))
                    issues.Add("Arena: animações de recepção, passe, chute ou recuperação ausentes.");
                if (!visualSource.Contains("Mathf.SmoothDamp(locomotionBlend") ||
                    !visualSource.Contains("gaitPhase += gaitRate * deltaTime") ||
                    !visualSource.Contains("Quaternion.Slerp(smoothedVisualRotation"))
                    issues.Add("Arena: blend suave de locomoção e transição de pose ausentes.");
            }
            string ballSourcePath = "Assets/Scripts/Ball/BallController.cs";
            if (System.IO.File.Exists(ballSourcePath))
            {
                string ballSource = System.IO.File.ReadAllText(ballSourcePath);
                if (!ballSource.Contains("receiverAnimator.PlayReceive(receiveAlignment)"))
                    issues.Add("Arena: recepção da bola não aciona a resposta visual do atleta.");
            }
            string teamAiSourcePath = "Assets/Scripts/Player/TeamAIController.cs";
            if (System.IO.File.Exists(teamAiSourcePath))
            {
                string teamAiSource = System.IO.File.ReadAllText(teamAiSourcePath);
                if (!teamAiSource.Contains("GetDefensiveSupportPoint") ||
                    !teamAiSource.Contains("centralCoverDepth") ||
                    !teamAiSource.Contains("goalSideMark"))
                    issues.Add("Arena: cobertura central e marcação pelo lado do próprio gol ausentes.");
                if (!teamAiSource.Contains("GetBestPressureOutlet") ||
                    !teamAiSource.Contains("GetPassLaneRisk") ||
                    !teamAiSource.Contains("carrierUnderPressure"))
                    issues.Add("Arena: desmarque automático sob pressão e avaliação da linha de passe ausentes.");
            }
            string ballSourcePath = "Assets/Scripts/Ball/BallController.cs";
            if (System.IO.File.Exists(ballSourcePath))
            {
                string ballSource = System.IO.File.ReadAllText(ballSourcePath);
                if (!ballSource.Contains("firstTouchMinimumRetention") ||
                    !ballSource.Contains("Vector3.Dot(incomingDirection, intendedDirection)") ||
                    !ballSource.Contains("player.IsSprinting"))
                    issues.Add("Arena: domínio orientado, controle por atributo ou condução em sprint ausentes.");
            }
            string actionsControlPath = "Assets/Scripts/Player/PlayerActions.cs";
            if (System.IO.File.Exists(actionsControlPath) &&
                !System.IO.File.ReadAllText(actionsControlPath).Contains("ControlQuality => controlMultiplier"))
                issues.Add("Arena: atributo de controle não está exposto para o primeiro toque.");
            string motorSourcePath = "Assets/Scripts/Player/PlayerMotor.cs";
            if (System.IO.File.Exists(motorSourcePath))
            {
                string motorSource = System.IO.File.ReadAllText(motorSourcePath);
                if (!motorSource.Contains("ApplyStagger(Vector3 direction") || !motorSource.Contains("staggerRecoverySpeed"))
                    issues.Add("Arena: recuperação física de desequilíbrio ausente no PlayerMotor.");
            }
            Require(gamepad, "Arena: GamepadInputController ausente; suporte a controle físico não está conectado.", issues);
            if (gamepad)
            {
                SerializedObject gamepadSo = new SerializedObject(gamepad);
                CheckReference(gamepadSo, "teamController", "Arena: GamepadInputController sem PlayerTeamController.", issues);
                string[] requiredGamepadAxes =
                {
                    "horizontalAxis", "verticalAxis", "rightHorizontalAxis", "rightVerticalAxis",
                    "leftTriggerAxis", "rightTriggerAxis"
                };
                foreach (string axisField in requiredGamepadAxes)
                {
                    SerializedProperty axis = gamepadSo.FindProperty(axisField);
                    if (axis == null || string.IsNullOrWhiteSpace(axis.stringValue))
                        issues.Add("Arena: eixo do gamepad não configurado: " + axisField + ".");
                }
                SerializedProperty triggerThreshold = gamepadSo.FindProperty("triggerThreshold");
                SerializedProperty skillThreshold = gamepadSo.FindProperty("skillMoveThreshold");
                SerializedProperty shotChargeDuration = gamepadSo.FindProperty("shotChargeDuration");
                if (shotChargeDuration == null || shotChargeDuration.floatValue < 0.3f || shotChargeDuration.floatValue > 1.5f)
                    issues.Add("Arena: duração de carregamento do chute no gamepad inválida.");
                if (triggerThreshold == null || triggerThreshold.floatValue < 0.1f || triggerThreshold.floatValue > 0.9f)
                    issues.Add("Arena: limiar dos gatilhos do controle inválido.");
                if (skillThreshold == null || skillThreshold.floatValue < 0.2f || skillThreshold.floatValue > 0.95f)
                    issues.Add("Arena: limiar de gesto do analógico direito inválido.");
                string gamepadSourcePath = "Assets/Scripts/Player/GamepadInputController.cs";
                if (System.IO.File.Exists(gamepadSourcePath))
                {
                    string gamepadSource = System.IO.File.ReadAllText(gamepadSourcePath);
                    if (!gamepadSource.Contains("actions.ThroughPass()")
                        || !gamepadSource.Contains("actions.LobPass()")
                        || !gamepadSource.Contains("actions.ShootCharged(charge, shotChargeFinesse")
                        || !gamepadSource.Contains("actions.SlideTackle()")
                        || !gamepadSource.Contains("SetSecondManPress(true)")
                        || !gamepadSource.Contains("TriggerAttackingRun()")
                        || !gamepadSource.Contains("SelectPlayerInDirection(skill)"))
                        issues.Add("Arena: comandos contextuais de ataque/defesa do gamepad estão incompletos.");
                }
                string motorSourcePath = "Assets/Scripts/Player/PlayerMotor.cs";
                if (System.IO.File.Exists(motorSourcePath))
                {
                    string motorSource = System.IO.File.ReadAllText(motorSourcePath);
                    if (!motorSource.Contains("BeginSlideLunge")
                        || !motorSource.Contains("SetContainMode")
                        || !motorSource.Contains("!containMode && !sprintLocked"))
                        issues.Add("Arena: locomoção de carrinho/contenção ou bloqueio de sprint simultâneo ausente.");
                }
                string ballSourcePath = "Assets/Scripts/Ball/BallController.cs";
                if (System.IO.File.Exists(ballSourcePath))
                {
                    string ballSource = System.IO.File.ReadAllText(ballSourcePath);
                    if (!ballSource.Contains("finesseCurveAcceleration")
                        || !ballSource.Contains("lobPassLift")
                        || !ballSource.Contains("finesseCurveUntil"))
                        issues.Add("Arena: perfis físicos de passe alto/chute colocado ausentes.");
                }
            }
            if (formations.Length < 2) issues.Add("Arena: esperados 2 TeamFormationController; encontrados " + formations.Length + ".");
            if (teamAIs.Length < 2) issues.Add("Arena: esperados 2 TeamAIController; encontrados " + teamAIs.Length + ".");
            foreach (TeamAIController teamAI in teamAIs)
            {
                SerializedObject aiSo = new SerializedObject(teamAI);
                CheckArray(aiSo, "players", "Arena: coordenador de IA sem jogadores da própria equipe.", issues);
                CheckArray(aiSo, "opponents", "Arena: coordenador de IA sem jogadores adversários para marcação.", issues);
                ValidateMotorArray(aiSo.FindProperty("players"), "equipe da IA", issues);
                ValidateMotorArray(aiSo.FindProperty("opponents"), "adversários da IA", issues);
                SerializedProperty supportWidth = aiSo.FindProperty("supportWidth");
                SerializedProperty receivingLeadDistance = aiSo.FindProperty("receivingLeadDistance");
                SerializedProperty receiverMinimumSeparation = aiSo.FindProperty("receiverMinimumSeparation");
                SerializedProperty receivingSpaceWeight = aiSo.FindProperty("receivingSpaceWeight");
                SerializedProperty receivingLaneRiskWeight = aiSo.FindProperty("receivingLaneRiskWeight");
                if (receivingLeadDistance == null || receivingLeadDistance.floatValue < 0.5f || receivingLeadDistance.floatValue > 3.5f)
                    issues.Add("Arena: antecipação do ponto de recepção inválida.");
                if (receiverMinimumSeparation == null || receiverMinimumSeparation.floatValue < 1.5f || receiverMinimumSeparation.floatValue > 4.5f)
                    issues.Add("Arena: separação mínima entre recebedores inválida.");
                if (receivingSpaceWeight == null || receivingSpaceWeight.floatValue < 0.2f || receivingSpaceWeight.floatValue > 2f)
                    issues.Add("Arena: peso de espaço livre para recepção inválido.");
                if (receivingLaneRiskWeight == null || receivingLaneRiskWeight.floatValue < 0f || receivingLaneRiskWeight.floatValue > 1.5f)
                    issues.Add("Arena: peso de risco da linha de passe para recepção inválido.");
                SerializedProperty markingDepth = aiSo.FindProperty("markingDepth");
                SerializedProperty centralCoverDepth = aiSo.FindProperty("centralCoverDepth");
                SerializedProperty coverLaneSpacing = aiSo.FindProperty("coverLaneSpacing");
                SerializedProperty transitionRecoveryDuration = aiSo.FindProperty("transitionRecoveryDuration");
                SerializedProperty transitionRetreatDepth = aiSo.FindProperty("transitionRetreatDepth");
                SerializedProperty transitionCompactSpacing = aiSo.FindProperty("transitionCompactSpacing");
                SerializedProperty counterAttackDuration = aiSo.FindProperty("counterAttackDuration");
                SerializedProperty counterAttackSupportDepth = aiSo.FindProperty("counterAttackSupportDepth");
                SerializedProperty counterAttackRunnerDepth = aiSo.FindProperty("counterAttackRunnerDepth");
                SerializedProperty courtExtents = aiSo.FindProperty("courtHalfExtents");
                SerializedProperty interceptHorizon = aiSo.FindProperty("interceptHorizon");
                SerializedProperty interceptSampleStep = aiSo.FindProperty("interceptSampleStep");
                SerializedProperty interceptSpeedEstimate = aiSo.FindProperty("interceptSpeedEstimate");
                SerializedProperty looseBallSupportSpread = aiSo.FindProperty("looseBallSupportSpread");
                SerializedProperty passReceptionHorizon = aiSo.FindProperty("passReceptionHorizon");
                SerializedProperty passReceptionSampleStep = aiSo.FindProperty("passReceptionSampleStep");
                SerializedProperty passReceptionLaneRadius = aiSo.FindProperty("passReceptionLaneRadius");
                SerializedProperty passReceptionArrivalWeight = aiSo.FindProperty("passReceptionArrivalWeight");
                if (passReceptionHorizon == null || passReceptionHorizon.floatValue < 0.4f || passReceptionHorizon.floatValue > 1.8f)
                    issues.Add("Arena: horizonte de recepção de passe inválido.");
                if (passReceptionSampleStep == null || passReceptionSampleStep.floatValue < 0.05f || passReceptionSampleStep.floatValue > 0.25f)
                    issues.Add("Arena: amostragem da trajetória de passe inválida.");
                if (passReceptionLaneRadius == null || passReceptionLaneRadius.floatValue < 0.5f || passReceptionLaneRadius.floatValue > 2.5f)
                    issues.Add("Arena: raio de aproximação para recepção inválido.");
                if (passReceptionArrivalWeight == null || passReceptionArrivalWeight.floatValue < 0.1f || passReceptionArrivalWeight.floatValue > 1.5f)
                    issues.Add("Arena: peso de tempo de chegada do recebedor inválido.");
                if (interceptHorizon == null || interceptHorizon.floatValue < 0.1f || interceptHorizon.floatValue > 1.2f)
                    issues.Add("Arena: horizonte de interceptação da bola livre inválido.");
                if (interceptSampleStep == null || interceptSampleStep.floatValue < 0.05f || interceptSampleStep.floatValue > 0.3f)
                    issues.Add("Arena: intervalo de amostragem da interceptação inválido.");
                if (interceptSpeedEstimate == null || interceptSpeedEstimate.floatValue < 3f || interceptSpeedEstimate.floatValue > 8f)
                    issues.Add("Arena: velocidade estimada de recuperação inválida.");
                if (looseBallSupportSpread == null || looseBallSupportSpread.floatValue < 0f || looseBallSupportSpread.floatValue > 2f)
                    issues.Add("Arena: dispersão de apoio à bola livre inválida.");
                if (supportWidth == null || supportWidth.floatValue <= 0f)
                    issues.Add("Arena: largura de apoio ofensivo inválida na IA da equipe.");
                if (markingDepth == null || markingDepth.floatValue < 0.6f || markingDepth.floatValue > 2.2f)
                    issues.Add("Arena: profundidade da marcação defensiva inválida.");
                if (centralCoverDepth == null || centralCoverDepth.floatValue < 0.8f || centralCoverDepth.floatValue > 3.5f)
                    issues.Add("Arena: profundidade da cobertura central inválida.");
                if (coverLaneSpacing == null || coverLaneSpacing.floatValue < 0.5f || coverLaneSpacing.floatValue > 2.5f)
                    issues.Add("Arena: espaçamento das linhas de cobertura inválido.");
                if (transitionRecoveryDuration == null || transitionRecoveryDuration.floatValue < 0.3f || transitionRecoveryDuration.floatValue > 2f)
                    issues.Add("Arena: duração da recomposição após perda da posse inválida.");
                if (transitionRetreatDepth == null || transitionRetreatDepth.floatValue < 0.8f || transitionRetreatDepth.floatValue > 4f)
                    issues.Add("Arena: profundidade de recuo na transição defensiva inválida.");
                if (transitionCompactSpacing == null || transitionCompactSpacing.floatValue < 0.4f || transitionCompactSpacing.floatValue > 1.5f)
                    issues.Add("Arena: espaçamento compacto da transição defensiva inválido.");
                if (counterAttackDuration == null || counterAttackDuration.floatValue < 0.4f || counterAttackDuration.floatValue > 2.5f)
                    issues.Add("Arena: duração da transição ofensiva inválida.");
                if (counterAttackSupportDepth == null || counterAttackSupportDepth.floatValue < 0.5f || counterAttackSupportDepth.floatValue > 2.5f)
                    issues.Add("Arena: profundidade de apoio no contra-ataque inválida.");
                if (counterAttackRunnerDepth == null || counterAttackRunnerDepth.floatValue < 0.8f || counterAttackRunnerDepth.floatValue > 3.5f)
                    issues.Add("Arena: profundidade da corrida de contra-ataque inválida.");

                const string teamAiSourcePath = "Assets/Scripts/Player/TeamAIController.cs";
                if (!System.IO.File.Exists(teamAiSourcePath))
                    issues.Add("Projeto: TeamAIController.cs ausente.");
                else
                {
                    string teamAiSource = System.IO.File.ReadAllText(teamAiSourcePath);
                    if (!teamAiSource.Contains("TryGetPassReceiver")
                        || !teamAiSource.Contains("IsOwnPlayer(ball.LastKicker)")
                        || !teamAiSource.Contains("passReceptionHorizon"))
                        issues.Add("Projeto: seleção de recebedor para passe em trajetória ausente.");
                    if (!teamAiSource.Contains("receivingLeadDistance")
                        || !teamAiSource.Contains("receiverMinimumSeparation")
                        || !teamAiSource.Contains("GetPassLaneRisk(carrierPosition, candidate)")
                        || !teamAiSource.Contains("receivingSpaceWeight"))
                        issues.Add("Projeto: movimentação de recepção e antecipação de espaços ausente.");
                    if (!teamAiSource.Contains("GetDefensiveMark")
                        || !teamAiSource.Contains("assigned[bestOpponentIndex] = true;")
                        || !teamAiSource.Contains("defensiveTransitionUntil")
                        || !teamAiSource.Contains("recoveryAnchor")
                        || !teamAiSource.Contains("GetBestCounterAttackRunner")
                        || !teamAiSource.Contains("counterAttackUntil"))
                        issues.Add("Projeto: marcação dinâmica ou recomposição compacta após perda da posse ausente.");
                }

                if (courtExtents == null || courtExtents.vector2Value.x <= 0f || courtExtents.vector2Value.y <= 0f)
                    issues.Add("Arena: limites de quadra inválidos na IA da equipe.");
            }
            if (teamStats.Length < 2) issues.Add("Arena: esperados 2 TeamStatsController; encontrados " + teamStats.Length + ".");
            if (match)
                CheckReference(new SerializedObject(match), "playerTeamController",
                    "Arena: MatchManager sem referência ao controlador do jogador para reinício da revanche.", issues);
            if (appearances.Length < 2) issues.Add("Arena: esperados 2 TeamAppearanceController; encontrados " + appearances.Length + ".");
            Require(follow, "Arena: FollowCamera ausente.", issues);
            if (follow)
            {
                SerializedObject cameraFollowSo = new SerializedObject(follow);
                CheckReference(cameraFollowSo, "target", "Arena: câmera sem atleta-alvo inicial.", issues);
                SerializedProperty cameraOffset = cameraFollowSo.FindProperty("offset");
                SerializedProperty followSharpness = cameraFollowSo.FindProperty("followSharpness");
                SerializedProperty lookHeight = cameraFollowSo.FindProperty("lookHeight");
                if (cameraOffset == null || cameraOffset.vector3Value.y <= 0f)
                    issues.Add("Arena: câmera precisa de deslocamento vertical positivo.");
                if (followSharpness == null || followSharpness.floatValue <= 0f)
                    issues.Add("Arena: suavização de acompanhamento da câmera inválida.");
                if (lookHeight == null || lookHeight.floatValue < 0f)
                    issues.Add("Arena: altura do ponto de foco da câmera inválida.");

                Camera sceneCamera = follow.GetComponent<Camera>();
                if (!sceneCamera)
                    issues.Add("Arena: FollowCamera precisa estar no mesmo objeto de uma Camera.");
                else if (sceneCamera.fieldOfView < 35f || sceneCamera.fieldOfView > 85f)
                    issues.Add("Arena: campo de visão da câmera fora da faixa recomendada para o protótipo.");
            }
            Require(canvas, "Arena: Canvas ausente.", issues);
            if (canvas)
            {
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    issues.Add("Arena: Canvas do HUD deve usar Screen Space - Overlay no protótipo.");
                CanvasScaler canvasScaler = canvas.GetComponent<CanvasScaler>();
                if (!canvasScaler)
                    issues.Add("Arena: Canvas sem CanvasScaler para adaptação de resolução.");
                else
                {
                    if (canvasScaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
                        issues.Add("Arena: CanvasScaler deve usar Scale With Screen Size.");
                    if (canvasScaler.referenceResolution.x < 640f || canvasScaler.referenceResolution.y < 360f)
                        issues.Add("Arena: resolução de referência do CanvasScaler muito baixa.");
                    if (canvasScaler.matchWidthOrHeight < 0f || canvasScaler.matchWidthOrHeight > 1f)
                        issues.Add("Arena: Match do CanvasScaler precisa ficar entre 0 e 1.");
                }
                if (!canvas.GetComponent<GraphicRaycaster>())
                    issues.Add("Arena: Canvas sem GraphicRaycaster; controles por toque podem não receber eventos.");

                Transform safeAreaRoot = canvas.transform.Find("SafeAreaRoot");
                if (!safeAreaRoot)
                    issues.Add("Arena: raiz da interface adaptada à safe area está ausente.");
                else if (!safeAreaRoot.GetComponent<SafeAreaFitter>())
                    issues.Add("Arena: SafeAreaRoot sem SafeAreaFitter para proteger a interface dos recortes da tela.");
            }
            Require(eventSystem, "Arena: EventSystem ausente.", issues);

            if (players.Length != 6) issues.Add("Arena: esperados exatamente 6 PlayerMotor (3 por equipe); encontrados " + players.Length + ".");
            if (visualAnimators.Length != 6)
                issues.Add("Arena: esperados exatamente seis PlayerVisualAnimator, um para cada atleta de linha; encontrados " + visualAnimators.Length + ".");
            foreach (PlayerVisualAnimator animator in visualAnimators)
            {
                SerializedObject animatorSo = new SerializedObject(animator);
                CheckReference(animatorSo, "motor", "Arena: PlayerVisualAnimator sem referência ao PlayerMotor: " + animator.name + ".", issues);
                CheckReference(animatorSo, "visualRoot", "Arena: PlayerVisualAnimator sem Visual root: " + animator.name + ".", issues);
            }
            if (goalkeepers.Length != 2) issues.Add("Arena: esperados exatamente 2 GoalkeeperAI; encontrados " + goalkeepers.Length + ".");
            foreach (GoalkeeperAI goalkeeper in goalkeepers)
            {
                SerializedObject goalkeeperSo = new SerializedObject(goalkeeper);
                CheckReference(goalkeeperSo, "ball", "Arena: goleiro sem referência à bola.", issues);

                Rigidbody goalkeeperBody = goalkeeper.GetComponent<Rigidbody>();
                CapsuleCollider goalkeeperCollider = goalkeeper.GetComponent<CapsuleCollider>();
                if (!goalkeeperBody || !goalkeeperBody.isKinematic)
                    issues.Add("Arena: goleiro precisa de Rigidbody cinemático para movimento físico controlado: " + goalkeeper.name + ".");
                if (!goalkeeperCollider || goalkeeperCollider.isTrigger
                    || goalkeeperCollider.height < 1.5f || goalkeeperCollider.radius <= 0f)
                    issues.Add("Arena: colisão física do goleiro ausente ou com dimensões inválidas: " + goalkeeper.name + ".");
            }
            foreach (GoalTrigger goal in goals)
            {
                Collider goalCollider = goal.GetComponent<Collider>();
                if (!goalCollider || !goalCollider.isTrigger)
                    issues.Add("Arena: o gol precisa de Collider configurado como Trigger: " + goal.name + ".");
                SerializedObject goalSo = new SerializedObject(goal);
                CheckReference(goalSo, "matchManager", "Arena: gol sem referência ao MatchManager: " + goal.name + ".", issues);
            }
            foreach (PlayerMotor player in players)
            {
                if (!player) continue;
                Transform visual = player.transform.Find("Visual");
                if (!visual)
                {
                    issues.Add("Arena: jogador sem raiz visual: " + player.name + ".");
                    continue;
                }
                if (!visual.Find("Jersey") || !visual.Find("Head") || !visual.Find("Shorts")
                    || !visual.Find("Arm_Left") || !visual.Find("Arm_Right")
                    || !visual.Find("Leg_Left") || !visual.Find("Leg_Right"))
                    issues.Add("Arena: modelo visual incompleto ou sem pivôs de membros: " + player.name + ".");
                else
                {
                    if (visual.Find("Arm_Left").childCount == 0 || visual.Find("Arm_Right").childCount == 0
                        || visual.Find("Leg_Left").childCount == 0 || visual.Find("Leg_Right").childCount == 0)
                        issues.Add("Arena: pivôs de braços/pernas sem malha filha: " + player.name + ".");
                }
                PlayerVisualAnimator visualAnimator = player.GetComponent<PlayerVisualAnimator>();
                if (!visualAnimator)
                    issues.Add("Arena: animação procedural ausente: " + player.name + ".");

                PlayerActions actions = player.GetComponent<PlayerActions>();
                if (!actions)
                    issues.Add("Arena: jogador sem PlayerActions: " + player.name + ".");
                else
                {
                    SerializedObject actionsSo = new SerializedObject(actions);
                    CheckReference(actionsSo, "motor", "Arena: PlayerActions sem PlayerMotor: " + player.name + ".", issues);
                    CheckReference(actionsSo, "ball", "Arena: PlayerActions sem bola: " + player.name + ".", issues);
                    SerializedProperty bodyRange = actionsSo.FindProperty("bodyChallengeRange");
                    SerializedProperty bodyCooldown = actionsSo.FindProperty("bodyChallengeCooldown");
                    if (bodyRange == null || bodyRange.floatValue <= 0f)
                        issues.Add("Arena: alcance da disputa física inválido: " + player.name + ".");
                    if (bodyCooldown == null || bodyCooldown.floatValue <= 0f)
                        issues.Add("Arena: recarga da disputa física inválida: " + player.name + ".");
                }

                SimpleFootballAI playerAI = player.GetComponent<SimpleFootballAI>();
                CharacterController playerCollider = player.GetComponent<CharacterController>();
                if (!playerCollider || !playerCollider.enabled || playerCollider.isTrigger
                    || playerCollider.height < 1.5f || playerCollider.radius <= 0f)
                    issues.Add("Arena: jogador sem CharacterController físico válido: " + player.name + ".");

                if (playerAI)
                {
                    SerializedObject playerAISo = new SerializedObject(playerAI);
                    SerializedProperty goalProperty = playerAISo.FindProperty("attackGoalPosition");
                    if (goalProperty == null || goalProperty.vector3Value == Vector3.zero)
                        issues.Add("Arena: IA sem alvo do gol adversário: " + player.name + ".");
                    CheckArray(playerAISo, "teammates", "Arena: IA sem lista de companheiros para passe: " + player.name + ".", issues);
                    CheckArray(playerAISo, "opponents", "Arena: IA sem lista de adversários para avaliar linhas de passe: " + player.name + ".", issues);
                    SerializedProperty separationRadius = playerAISo.FindProperty("teammateSeparationRadius");
                    SerializedProperty separationWeight = playerAISo.FindProperty("teammateSeparationWeight");
                    SerializedProperty sprintStart = playerAISo.FindProperty("sprintStartDistance");
                    SerializedProperty sprintStop = playerAISo.FindProperty("sprintStopDistance");
                    if (sprintStart == null || sprintStart.floatValue <= 0f)
                        issues.Add("Arena: distância de início do sprint da IA inválida: " + player.name + ".");
                    if (sprintStop == null || sprintStop.floatValue <= 0f || (sprintStart != null && sprintStop.floatValue >= sprintStart.floatValue))
                        issues.Add("Arena: distância de fim do sprint da IA inválida: " + player.name + ".");
                    if (separationRadius == null || separationRadius.floatValue <= 0f)
                        issues.Add("Arena: raio de separação entre companheiros inválido: " + player.name + ".");
                    if (separationWeight == null || separationWeight.floatValue < 0f)
                        issues.Add("Arena: intensidade de separação entre companheiros inválida: " + player.name + ".");
                    SerializedProperty teammatesProperty = playerAISo.FindProperty("teammates");
                    if (teammatesProperty != null && teammatesProperty.arraySize < 3)
                        issues.Add("Arena: IA precisa reconhecer os três jogadores da equipe: " + player.name + ".");
                }
            }
            if (goals.Length != 2) issues.Add("Arena: esperados exatamente 2 GoalTrigger; encontrados " + goals.Length + ".");

            if (ball && !ball.GetComponent<Rigidbody>())
                issues.Add("Arena: a bola precisa de Rigidbody.");
            if (ball)
            {
                SerializedObject ballSo = new SerializedObject(ball);
                SerializedProperty claimLock = ballSo.FindProperty("postKickClaimLock");
                if (claimLock == null || claimLock.floatValue < 0f)
                    issues.Add("Arena: bloqueio de retomada após chute inválido na bola.");
                SerializedProperty reboundRetention = ballSo.FindProperty("keeperReboundRetention");
                SerializedProperty reboundForward = ballSo.FindProperty("keeperReboundForwardBoost");
                SerializedProperty reboundLateral = ballSo.FindProperty("keeperReboundLateralBoost");
                SerializedProperty reboundMaxSpeed = ballSo.FindProperty("keeperReboundMaxSpeed");
                if (reboundRetention == null || reboundRetention.floatValue < 0.2f || reboundRetention.floatValue > 1f)
                    issues.Add("Arena: retenção de velocidade do rebote do goleiro inválida.");
                if (reboundForward == null || reboundForward.floatValue < 0f || reboundForward.floatValue > 4f)
                    issues.Add("Arena: impulso frontal do rebote inválido.");
                if (reboundLateral == null || reboundLateral.floatValue < 0f || reboundLateral.floatValue > 3f)
                    issues.Add("Arena: impulso lateral do rebote inválido.");
                if (reboundMaxSpeed == null || reboundMaxSpeed.floatValue < 2f || reboundMaxSpeed.floatValue > 14f)
                    issues.Add("Arena: limite de velocidade do rebote inválido.");
                string ballSourcePath = "Assets/Scripts/Ball/BallController.cs";
                if (System.IO.File.Exists(ballSourcePath)
                    && (!System.IO.File.ReadAllText(ballSourcePath).Contains("DeflectFromGoalkeeper")
                        || !System.IO.File.ReadAllText(ballSourcePath).Contains("PhysicsPosition")))
                    issues.Add("Arena: método de rebote do goleiro ausente na bola.");
                string keeperSourcePath = "Assets/Scripts/Player/GoalkeeperAI.cs";
                if (System.IO.File.Exists(keeperSourcePath)
                    && !System.IO.File.ReadAllText(keeperSourcePath).Contains("ballStillBeforeGoalLine"))
                    issues.Add("Arena: defesa do goleiro precisa ocorrer antes da linha de gol.");

                Rigidbody ballBody = ball.GetComponent<Rigidbody>();
                if (ballBody && ballBody.isKinematic)
                    issues.Add("Arena: Rigidbody da bola deve ser dinâmico para receber passes e chutes.");
                if (ballBody && ballBody.collisionDetectionMode != CollisionDetectionMode.ContinuousDynamic)
                    issues.Add("Arena: bola deve usar Continuous Dynamic para reduzir atravessamentos em alta velocidade.");
                if (ballBody && ballBody.interpolation != RigidbodyInterpolation.Interpolate)
                    issues.Add("Arena: bola deve usar interpolação para suavizar o movimento renderizado.");

                SphereCollider ballCollider = ball.GetComponent<SphereCollider>();
                if (!ballCollider)
                    issues.Add("Arena: a bola deve usar SphereCollider.");
                else if (!ballCollider.sharedMaterial)
                    issues.Add("Arena: SphereCollider da bola sem PhysicMaterial configurado.");
                else
                {
                    PhysicMaterial physicsMaterial = ballCollider.sharedMaterial;
                    if (physicsMaterial.bounciness < 0f || physicsMaterial.bounciness > 0.35f)
                        issues.Add("Arena: quique da bola fora do intervalo esperado (0 a 0.35).");
                    if (physicsMaterial.dynamicFriction < 0.1f || physicsMaterial.dynamicFriction > 0.8f)
                        issues.Add("Arena: atrito dinâmico da bola fora do intervalo esperado (0.1 a 0.8).");
                }

                SerializedProperty maxClaimSpeed = ballSo.FindProperty("maxClaimSpeed");
                SerializedProperty firstTouchVelocityRetention = ballSo.FindProperty("firstTouchVelocityRetention");
                SerializedProperty firstTouchSpinRetention = ballSo.FindProperty("firstTouchSpinRetention");
                if (maxClaimSpeed == null || maxClaimSpeed.floatValue < 1f || maxClaimSpeed.floatValue > 20f)
                    issues.Add("Arena: velocidade máxima de recepção da bola inválida.");
                if (firstTouchVelocityRetention == null || firstTouchVelocityRetention.floatValue < 0f
                    || firstTouchVelocityRetention.floatValue > 1f)
                    issues.Add("Arena: retenção de velocidade no primeiro toque inválida.");
                if (firstTouchSpinRetention == null || firstTouchSpinRetention.floatValue < 0f
                    || firstTouchSpinRetention.floatValue > 1f)
                    issues.Add("Arena: retenção de rotação no primeiro toque inválida.");

                SerializedProperty shotLift = ballSo.FindProperty("shotLift");
                SerializedProperty passLift = ballSo.FindProperty("passLift");
                SerializedProperty passGroundBias = ballSo.FindProperty("passGroundBias");
                if (shotLift == null || shotLift.floatValue <= 0f || shotLift.floatValue > 0.35f)
                    issues.Add("Arena: elevação do chute inválida.");
                if (passLift == null || passLift.floatValue < 0f || passLift.floatValue > 0.12f)
                    issues.Add("Arena: elevação do passe inválida.");
                if (shotLift != null && passLift != null && shotLift.floatValue <= passLift.floatValue)
                    issues.Add("Arena: chute deve ter elevação maior que passe.");
                if (passGroundBias == null || passGroundBias.floatValue < 0f || passGroundBias.floatValue > 1f)
                    issues.Add("Arena: viés rasteiro do passe inválido.");
            }

            if (match)
            {
                SerializedObject so = new SerializedObject(match);
                CheckReference(so, "ball", "Arena: MatchManager sem referência à bola.", issues);
                CheckArray(so, "homeSpawnPoints", "Arena: pontos de reposição da equipe da casa vazios.", issues);
                CheckArray(so, "awaySpawnPoints", "Arena: pontos de reposição da equipe visitante vazios.", issues);
                ValidateSpawnArray(so.FindProperty("homeSpawnPoints"), "casa", issues);
                ValidateSpawnArray(so.FindProperty("awaySpawnPoints"), "visitante", issues);
                CheckReference(so, "homeScoreText", "Arena: texto do placar da casa não atribuído.", issues);
                CheckReference(so, "awayScoreText", "Arena: texto do placar visitante não atribuído.", issues);
                CheckReference(so, "clockText", "Arena: cronômetro não atribuído.", issues);
                CheckReference(so, "resultPanel", "Arena: painel de resultado não atribuído.", issues);
                CheckReference(so, "resultText", "Arena: texto de resultado não atribuído.", issues);
            }

            if (canvas)
            {
                Transform uiRoot = canvas.transform.Find("SafeAreaRoot");
                if (uiRoot)
                {
                    ValidateActionButton(uiRoot, "PassButton", 0, issues);
                    ValidateActionButton(uiRoot, "ShootButton", 1, issues);
                    ValidateActionButton(uiRoot, "TackleButton", 2, issues);
                    ValidateActionButton(uiRoot, "ShieldButton", 3, issues);
                    ValidateActionButton(uiRoot, "SprintButton", 4, issues);
                    ValidateActionButton(uiRoot, "FeintButton", 5, issues);
                    ValidateActionButton(uiRoot, "BodyCheckButton", 6, issues);
                    ValidateActionButton(uiRoot, "SwitchPlayerButton", -1, issues);
                    ValidateActionButton(uiRoot, "PauseButton", -1, issues);
                    Vector2 referenceResolution = canvas.GetComponent<CanvasScaler>()
                        ? canvas.GetComponent<CanvasScaler>().referenceResolution
                        : new Vector2(1920f, 1080f);
                    ValidateTouchTargetLayout(uiRoot, referenceResolution, issues);
    
                    Transform stickTransform = uiRoot.Find("MovementStick");
                    if (!stickTransform)
                        issues.Add("Arena: joystick virtual ausente.");
                    else
                    {
                        Component stickComponent = stickTransform.GetComponent("TouchStick");
                        if (!stickComponent)
                            issues.Add("Arena: objeto MovementStick sem componente TouchStick.");
                        if (!stickTransform.Find("Knob"))
                            issues.Add("Arena: joystick sem elemento visual Knob.");
                        RectTransform stickRect = stickTransform as RectTransform;
                        if (!stickRect || stickRect.rect.width < 100f || stickRect.rect.height < 100f)
                            issues.Add("Arena: área de toque do joystick pequena demais.");
                    }
                    }
            }

            Transform safeUiRoot = canvas ? canvas.transform.Find("SafeAreaRoot") : null;
            Image staminaImage = safeUiRoot ? safeUiRoot.Find("StaminaBackground/StaminaFill")?.GetComponent<Image>() : null;
            if (!staminaImage || staminaImage.type != Image.Type.Filled)
                issues.Add("Arena: barra de energia ausente ou sem preenchimento horizontal.");

            if (team)
            {
                SerializedObject so = new SerializedObject(team);
                CheckArray(so, "players", "Arena: lista de jogadores controláveis vazia.", issues);
                SerializedProperty controlledPlayers = so.FindProperty("players");
                if (controlledPlayers != null && controlledPlayers.arraySize != 3)
                    issues.Add("Arena: o controlador principal deve ter exatamente três jogadores de linha.");
                CheckReference(so, "movementStick", "Arena: joystick não atribuído ao controlador.", issues);
                CheckReference(so, "passButton", "Arena: botão de passe não atribuído ao controlador.", issues);
                CheckReference(so, "shootButton", "Arena: botão de chute não atribuído ao controlador.", issues);
                CheckReference(so, "tackleButton", "Arena: botão de desarme não atribuído ao controlador.", issues);
                CheckReference(so, "shieldButton", "Arena: botão de proteção de bola não atribuído ao controlador.", issues);
                CheckReference(so, "sprintButton", "Arena: botão de corrida não atribuído ao controlador.", issues);
                CheckReference(so, "feintButton", "Arena: botão de finta não atribuído ao controlador.", issues);
                CheckReference(so, "bodyCheckButton", "Arena: botão de disputa física não atribuído ao controlador.", issues);
                CheckReference(so, "staminaFill", "Arena: barra de energia não atribuída ao controlador.", issues);
                CheckReference(so, "ball", "Arena: bola não atribuída ao controlador.", issues);
            }

            foreach (TeamStatsController stats in teamStats)
            {
                SerializedObject statsSo = new SerializedObject(stats);
                CheckReference(statsSo, "team", "Arena: equipe sem asset de atributos.", issues);
                CheckArray(statsSo, "players", "Arena: atributos sem jogadores associados.", issues);
                SerializedProperty statsPlayers = statsSo.FindProperty("players");
                if (statsPlayers != null && statsPlayers.arraySize != 3)
                    issues.Add("Arena: cada equipe deve aplicar atributos aos três jogadores de linha.");
                ValidateMotorArray(statsPlayers, "atributos da equipe", issues);
            }

            foreach (TeamAppearanceController appearance in appearances)
            {
                SerializedObject appearanceSo = new SerializedObject(appearance);
                CheckReference(appearanceSo, "team", "Arena: paleta visual sem equipe atribuída.", issues);
                CheckArray(appearanceSo, "players", "Arena: paleta visual sem jogadores associados.", issues);
                SerializedProperty appearancePlayers = appearanceSo.FindProperty("players");
                if (appearancePlayers != null && appearancePlayers.arraySize != 3)
                    issues.Add("Arena: a paleta visual deve cobrir os três jogadores de linha.");
                ValidateMotorArray(appearancePlayers, "visual da equipe", issues);
                CheckArray(appearanceSo, "additionalVisualRoots",
                    "Arena: goleiro sem raiz visual vinculada à paleta da equipe.", issues);
            }

            foreach (TeamAIController teamAI in teamAIs)
            {
                SerializedObject aiSo = new SerializedObject(teamAI);
                CheckArray(aiSo, "players", "Arena: IA de equipe sem jogadores atribuídos.", issues);
                CheckReference(aiSo, "ball", "Arena: IA de equipe sem referência à bola.", issues);
                SerializedProperty lanePreference = aiSo.FindProperty("supportLanePreferenceWeight");
                if (lanePreference == null || lanePreference.floatValue < 0f || lanePreference.floatValue > 3f)
                    issues.Add("Arena: peso de preferência das faixas de apoio inválido.");
            }

            foreach (TeamFormationController formation in formations)
            {
                SerializedObject formationSo = new SerializedObject(formation);
                CheckArray(formationSo, "spawnPoints", "Arena: controlador de formação sem pontos de posicionamento.", issues);
                CheckReference(formationSo, "formation", "Arena: controlador de formação sem asset atribuído.", issues);
                SerializedProperty formationSpawns = formationSo.FindProperty("spawnPoints");
                if (formationSpawns != null && formationSpawns.arraySize != 3)
                    issues.Add("Arena: cada formação precisa controlar exatamente três pontos de posicionamento.");
                ValidateTransformArray(formationSpawns, "formação", issues);
                SerializedProperty formationAsset = formationSo.FindProperty("formation");
                FormationDefinition definition = formationAsset != null
                    ? formationAsset.objectReferenceValue as FormationDefinition : null;
                if (definition && (definition.PlayerOffsets == null || definition.PlayerOffsets.Length != 3))
                    issues.Add("Arena: asset de formação deve conter exatamente três posições para os atletas de linha.");
            }

            if (follow)
                CheckReference(new SerializedObject(follow), "target", "Arena: câmera sem alvo inicial.", issues);

            GameObject resultPanel = GameObject.Find("ResultPanel");
            Button rematchButton = GameObject.Find("RematchButton")
                ? GameObject.Find("RematchButton").GetComponent<Button>() : null;
            Button resultMenuButton = GameObject.Find("ResultMenuButton")
                ? GameObject.Find("ResultMenuButton").GetComponent<Button>() : null;
            GameFlowController arenaFlow = Object.FindObjectOfType<GameFlowController>();
            if (!resultPanel || resultPanel.activeSelf)
                issues.Add("Arena: painel de resultado deve existir e iniciar oculto.");
            if (!rematchButton || rematchButton.onClick.GetPersistentEventCount() == 0
                || rematchButton.onClick.GetPersistentMethodName(0) != "RestartMatch")
                issues.Add("Arena: botão de revanche sem vínculo com RestartMatch.");
            if (!resultMenuButton || resultMenuButton.onClick.GetPersistentEventCount() == 0
                || resultMenuButton.onClick.GetPersistentMethodName(0) != "ReturnToMainMenu"
                || !arenaFlow)
                issues.Add("Arena: resultado sem botão funcional para voltar ao menu principal.");

            int missingScripts = 0;
            foreach (GameObject go in Object.FindObjectsOfType<GameObject>())
                missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            if (missingScripts > 0) issues.Add("Arena: existem " + missingScripts + " componentes com script ausente.");
        }

        private static void ValidateMenu(List<string> issues)
        {
            const string path = "Assets/Scenes/MainMenu.unity";
            if (!System.IO.File.Exists(path))
            {
                issues.Add("Cena ausente: " + path);
                return;
            }

            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            GameFlowController flow = Object.FindObjectOfType<GameFlowController>();
            if (!flow) issues.Add("Menu: GameFlowController ausente.");
            if (Object.FindObjectsOfType<Button>().Length < 3)
                issues.Add("Menu: esperados pelo menos 3 botões (jogar, configurações e sair).");
            if (!Object.FindObjectOfType<EventSystem>())
                issues.Add("Menu: EventSystem ausente.");

            Canvas menuCanvas = Object.FindObjectOfType<Canvas>();
            if (!menuCanvas)
                issues.Add("Menu: Canvas ausente.");
            else
            {
                Transform menuSafeArea = menuCanvas.transform.Find("SafeAreaRoot");
                if (!menuSafeArea || !menuSafeArea.GetComponent<SafeAreaFitter>())
                    issues.Add("Menu: SafeAreaRoot/SafeAreaFitter ausente; elementos podem ficar atrás dos recortes da tela.");
            }

            PreMatchSelectionController selection = Object.FindObjectOfType<PreMatchSelectionController>();
            Require(selection, "Menu: PreMatchSelectionController ausente.", issues);
            const string selectionSourcePath = "Assets/Scripts/UI/PreMatchSelectionController.cs";
            if (!System.IO.File.Exists(selectionSourcePath))
                issues.Add("Projeto: PreMatchSelectionController.cs ausente.");
            else
            {
                string selectionSource = System.IO.File.ReadAllText(selectionSourcePath);
                if (!selectionSource.Contains("private bool HasValidSelections()")
                    || !selectionSource.Contains("!availableTeams[homeTeamIndex]")
                    || !selectionSource.Contains("!availableFormations[homeFormationIndex]")
                    || !selectionSource.Contains("homeTeamIndex != awayTeamIndex"))
                    issues.Add("Projeto: seleção pré-partida não valida referências nulas ou equipes duplicadas.");
            }
            if (selection)
            {
                SerializedObject selectionSo = new SerializedObject(selection);
                CheckReference(selectionSo, "mainMenuPanel", "Menu: painel principal não atribuído à seleção.", issues);
                CheckReference(selectionSo, "preMatchPanel", "Menu: painel pré-partida não atribuído.", issues);
                CheckReference(selectionSo, "homeTeamLabel", "Menu: nome da equipe da casa não atribuído.", issues);
                CheckReference(selectionSo, "awayTeamLabel", "Menu: nome da equipe visitante não atribuído.", issues);
                CheckArray(selectionSo, "availableTeams", "Menu: lista de equipes vazia.", issues);
                CheckArray(selectionSo, "availableFormations", "Menu: lista de formações vazia.", issues);
                SerializedProperty teamsProperty = selectionSo.FindProperty("availableTeams");
                SerializedProperty formationsProperty = selectionSo.FindProperty("availableFormations");
                if (teamsProperty != null && teamsProperty.arraySize < 2)
                    issues.Add("Menu: são necessárias pelo menos duas equipes para um confronto.");
                if (formationsProperty != null && formationsProperty.arraySize < 3)
                    issues.Add("Menu: esperadas três formações iniciais.");
                CheckReference(selectionSo, "gameFlow", "Menu: GameFlow não atribuído à seleção.", issues);
            }
            if (Object.FindObjectsOfType<Button>().Length < 13)
                issues.Add("Menu: faltam botões da seleção pré-partida.");

            const string audioSettingsPath = "Assets/Scripts/UI/AudioSettingsController.cs";
            if (!System.IO.File.Exists(audioSettingsPath))
                issues.Add("Projeto: AudioSettingsController.cs ausente.");
            else
            {
                string audioSource = System.IO.File.ReadAllText(audioSettingsPath);
                if (!audioSource.Contains("masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume)")
                    || !audioSource.Contains("AudioListener.volume = Mathf.Clamp01(value)")
                    || !audioSource.Contains("SetValueWithoutNotify"))
                    issues.Add("Projeto: controlador de volume não aplica, inicializa ou atualiza o volume geral.");
            }

            const string ballControllerPath = "Assets/Scripts/Ball/BallController.cs";
            if (!System.IO.File.Exists(ballControllerPath))
                issues.Add("Projeto: BallController.cs ausente.");
            else
            {
                string ballSource = System.IO.File.ReadAllText(ballControllerPath);
                int fixedStart = ballSource.IndexOf("private void FixedUpdate()");
                int fixedEnd = ballSource.IndexOf("public void RegisterFeint", fixedStart);
                string fixedBlock = fixedStart >= 0 && fixedEnd > fixedStart
                    ? ballSource.Substring(fixedStart, fixedEnd - fixedStart) : string.Empty;
                if (!ballSource.Contains("private PlayerActions ownerActions;")
                    || !ballSource.Contains("private void SetOwner(PlayerMotor newOwner)")
                    || !ballSource.Contains("ownerActions = owner ? owner.GetComponent<PlayerActions>() : null;")
                    || fixedBlock.Contains("GetComponent<PlayerActions>()"))
                    issues.Add("Projeto: cache de PlayerActions da posse da bola ausente ou com busca repetida no FixedUpdate.");
            }

            const string mobilePerformancePath = "Assets/Scripts/Core/MobilePerformanceSettings.cs";
            if (!System.IO.File.Exists(mobilePerformancePath))
                issues.Add("Projeto: MobilePerformanceSettings.cs ausente.");
            else
            {
                string mobileSource = System.IO.File.ReadAllText(mobilePerformancePath);
                if (!mobileSource.Contains("#if UNITY_IOS || UNITY_ANDROID")
                    || !mobileSource.Contains("QualitySettings.vSyncCount = 0")
                    || !mobileSource.Contains("Application.targetFrameRate = Mathf.Clamp"))
                    issues.Add("Projeto: configurações de frame pacing mobile ausentes ou sem limite seguro.");
            }

            MobilePerformanceSettings mobilePerformance = Object.FindObjectOfType<MobilePerformanceSettings>();
            Require(mobilePerformance, "Cena: MobilePerformanceSettings ausente.", issues);

            const string simpleAiPath = "Assets/Scripts/Player/SimpleFootballAI.cs";
            if (!System.IO.File.Exists(simpleAiPath))
                issues.Add("Projeto: SimpleFootballAI.cs ausente.");
            else
            {
                string simpleAiSource = System.IO.File.ReadAllText(simpleAiPath);
                if (!simpleAiSource.Contains("GetSharedGoalkeepers()")
                    || !simpleAiSource.Contains("ResetSharedGoalkeeperCache")
                    || !simpleAiSource.Contains("RuntimeInitializeLoadType.SubsystemRegistration")
                    || !simpleAiSource.Contains("sharedGoalkeepers.Length == 2")
                    || !simpleAiSource.Contains("if (!sharedGoalkeepers[i])"))
                    issues.Add("Projeto: cache compartilhado de goleiros não valida os dois goleiros ativos após troca de cena.");
            }

            const string qualitySettingsPath = "Assets/Scripts/UI/QualitySettingsController.cs";
            if (!System.IO.File.Exists(qualitySettingsPath))
                issues.Add("Projeto: QualitySettingsController.cs ausente.");
            else
            {
                string qualitySource = System.IO.File.ReadAllText(qualitySettingsPath);
                if (!qualitySource.Contains("QualitySettings.SetQualityLevel(level, true)")
                    || !qualitySource.Contains("PlayerPrefs.Save()")
                    || !qualitySource.Contains("cycleQualityButton.onClick.AddListener(CycleQuality)"))
                    issues.Add("Projeto: controlador de qualidade não aplica, persiste ou conecta os perfis gráficos.");
            }

            QualitySettingsController qualitySettings = Object.FindObjectOfType<QualitySettingsController>();
            Require(qualitySettings, "Menu: QualitySettingsController ausente.", issues);
            if (qualitySettings)
            {
                SerializedObject qualitySo = new SerializedObject(qualitySettings);
                CheckReference(qualitySo, "cycleQualityButton", "Menu: botão de qualidade não atribuído.", issues);
                CheckReference(qualitySo, "qualityLabel", "Menu: rótulo de qualidade não atribuído.", issues);
                Button qualityButton = qualitySo.FindProperty("cycleQualityButton")?.objectReferenceValue as Button;
                if (qualityButton && qualityButton.onClick.GetPersistentEventCount() > 0)
                    issues.Add("Menu: botão de qualidade deve ser controlado pelo QualitySettingsController, sem listeners persistentes duplicados.");
            }

            AudioSettingsController audioSettings = Object.FindObjectOfType<AudioSettingsController>();
            Require(audioSettings, "Menu: AudioSettingsController ausente.", issues);
            if (audioSettings)
            {
                SerializedObject audioSo = new SerializedObject(audioSettings);
                CheckReference(audioSo, "masterVolumeSlider", "Menu: slider de volume não atribuído.", issues);
                CheckReference(audioSo, "masterVolumeLabel", "Menu: rótulo de volume não atribuído.", issues);
                Slider volumeSlider = audioSo.FindProperty("masterVolumeSlider")?.objectReferenceValue as Slider;
                if (volumeSlider && (volumeSlider.minValue != 0f || volumeSlider.maxValue != 1f
                    || volumeSlider.handleRect == null || volumeSlider.fillRect == null))
                    issues.Add("Menu: slider de volume precisa de faixa 0–1, preenchimento e alça.");
            }
        }

        private static void ValidateActionButton(Transform canvas, string objectName, int expectedAction, List<string> issues)
        {
            Transform buttonTransform = canvas.Find(objectName);
            if (!buttonTransform)
            {
                issues.Add("Arena: botão " + objectName + " ausente.");
                return;
            }

            Button button = buttonTransform.GetComponent<Button>();
            if (!button || !button.interactable)
                issues.Add("Arena: botão " + objectName + " ausente ou não interativo.");

            if (expectedAction < 0)
            {
                if (!buttonTransform.Find("Label"))
                    issues.Add("Arena: botão " + objectName + " sem rótulo visual.");
                return;
            }

            TouchActionButton action = buttonTransform.GetComponent<TouchActionButton>();
            if (!action)
            {
                issues.Add("Arena: botão " + objectName + " sem TouchActionButton.");
                return;
            }

            SerializedObject actionSo = new SerializedObject(action);
            SerializedProperty actionType = actionSo.FindProperty("actionType");
            if (actionType == null || actionType.enumValueIndex != expectedAction)
                issues.Add("Arena: tipo de ação incorreto no botão " + objectName + ".");

            RectTransform rect = buttonTransform as RectTransform;
            if (!rect || rect.rect.width < 70f || rect.rect.height < 55f)
                issues.Add("Arena: botão " + objectName + " tem área de toque muito pequena.");

            Transform label = buttonTransform.Find("Label");
            TMP_Text labelText = label ? label.GetComponent<TMP_Text>() : null;
            if (!labelText || string.IsNullOrWhiteSpace(labelText.text))
                issues.Add("Arena: botão " + objectName + " sem texto legível.");
        }

        private static void ValidateTouchTargetLayout(Transform uiRoot, Vector2 referenceResolution, List<string> issues)
        {
            string[] names =
            {
                "PassButton", "ShootButton", "TackleButton", "ShieldButton",
                "SprintButton", "FeintButton", "BodyCheckButton", "SwitchPlayerButton"
            };

            for (int i = 0; i < names.Length; i++)
            {
                RectTransform a = uiRoot.Find(names[i]) as RectTransform;
                if (!a) continue;

                Vector2 centerA = (a.anchorMin + a.anchorMax) * 0.5f
                    + new Vector2(a.anchoredPosition.x / referenceResolution.x,
                                  a.anchoredPosition.y / referenceResolution.y);
                Vector2 halfA = new Vector2(
                    a.sizeDelta.x / referenceResolution.x * 0.5f,
                    a.sizeDelta.y / referenceResolution.y * 0.5f);

                if (centerA.x - halfA.x < 0f || centerA.x + halfA.x > 1f
                    || centerA.y - halfA.y < 0f || centerA.y + halfA.y > 1f)
                    issues.Add("Arena: área de toque do botão " + names[i] + " ultrapassa os limites da interface segura.");

                for (int j = i + 1; j < names.Length; j++)
                {
                    RectTransform b = uiRoot.Find(names[j]) as RectTransform;
                    if (!b) continue;

                    Vector2 centerB = (b.anchorMin + b.anchorMax) * 0.5f
                        + new Vector2(b.anchoredPosition.x / referenceResolution.x,
                                      b.anchoredPosition.y / referenceResolution.y);
                    Vector2 halfB = new Vector2(
                        b.sizeDelta.x / referenceResolution.x * 0.5f,
                        b.sizeDelta.y / referenceResolution.y * 0.5f);

                    bool overlapsX = Mathf.Abs(centerA.x - centerB.x) < halfA.x + halfB.x;
                    bool overlapsY = Mathf.Abs(centerA.y - centerB.y) < halfA.y + halfB.y;
                    if (overlapsX && overlapsY)
                        issues.Add("Arena: áreas de toque dos botões " + names[i] + " e " + names[j] + " estão sobrepostas.");
                }
            }
        }

        private static void ValidateSpawnArray(SerializedProperty property, string teamName, List<string> issues)
        {
            if (property == null) return;
            if (property.arraySize != 3)
            {
                issues.Add("Arena: a equipe " + teamName + " deve ter exatamente três pontos de reposição.");
                return;
            }

            for (int i = 0; i < property.arraySize; i++)
            {
                Transform spawn = property.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
                if (!spawn)
                {
                    issues.Add("Arena: ponto de reposição " + (i + 1) + " da equipe " + teamName + " não atribuído.");
                    continue;
                }
                if (!spawn.GetComponentInChildren<PlayerMotor>())
                    issues.Add("Arena: ponto de reposição " + spawn.name + " não contém um PlayerMotor filho.");
            }
        }

        private static void ValidateMotorArray(SerializedProperty property, string label, List<string> issues)
        {
            if (property == null) return;
            if (property.arraySize != 3)
                issues.Add("Arena: a lista de " + label + " deve conter exatamente três atletas.");
            for (int i = 0; i < property.arraySize; i++)
            {
                if (property.GetArrayElementAtIndex(i).objectReferenceValue == null)
                    issues.Add("Arena: referência vazia na lista de " + label + " (posição " + (i + 1) + ").");
                for (int j = i + 1; j < property.arraySize; j++)
                {
                    if (property.GetArrayElementAtIndex(i).objectReferenceValue ==
                        property.GetArrayElementAtIndex(j).objectReferenceValue)
                        issues.Add("Arena: atleta duplicado na lista de " + label + ".");
                }
            }
        }

        private static void ValidateTransformArray(SerializedProperty property, string label, List<string> issues)
        {
            if (property == null) return;
            for (int i = 0; i < property.arraySize; i++)
            {
                if (property.GetArrayElementAtIndex(i).objectReferenceValue == null)
                    issues.Add("Arena: ponto de posicionamento vazio na " + label + " (posição " + (i + 1) + ").");
            }
        }

        private static void Require(Object value, string message, List<string> issues)
        {
            if (!value) issues.Add(message);
        }

        private static void CheckReference(SerializedObject so, string field, string message, List<string> issues)
        {
            SerializedProperty property = so.FindProperty(field);
            if (property == null || property.objectReferenceValue == null) issues.Add(message);
        }

        private static void CheckArray(SerializedObject so, string field, string message, List<string> issues)
        {
            SerializedProperty property = so.FindProperty(field);
            if (property == null || property.arraySize == 0) issues.Add(message);
        }
    }
}
#endif