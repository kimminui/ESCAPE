using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Escape.MovementPrototype.Tests
{
    /// <summary>
    /// 개편한 Intake 씬에서 늪·속도 신발 규칙, 재시도 위치, 돌진 예고와 오프닝 인계, 무실수 완주와 재회 엔딩을 확인한다.
    /// 프로토타입 스크립트는 Assembly-CSharp에 있어 리플렉션으로 다룬다. 오프닝은 시간 배율을 높여 빠르게 넘긴다.
    /// </summary>
    public sealed class ForestChaseTests
    {
        private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string ScenePath = "Assets/Scenes/Intake.unity";
        private const float BaseSpeed = 5.6f;
        private const float Tolerance = 1e-3f;

        private static readonly Type RunnerType = FindPrototypeType("PrototypeRunner");
        private static readonly Type PursuerType = FindPrototypeType("PrototypePursuer");
        private static readonly Type InputType = FindPrototypeType("PrototypeInput");
        private static readonly Type SessionType = FindPrototypeType("ChaseRunSession");
        private static readonly Type ShoeType = FindPrototypeType("SpeedShoePickup");
        private static readonly Type OpeningType = FindPrototypeType("IntakeOpening");
        private static readonly Type WarningType = FindPrototypeType("PursuitWarning");
        private static readonly Type GateType = FindPrototypeType("ReunionGate");

        private Component runner;
        private Rigidbody2D runnerBody;
        private Component pursuer;
        private Component session;
        private Component input;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("씬 경로로 불러오기는 에디터에서만 할 수 있다.");
#endif
            yield return new WaitForFixedUpdate();
            runner = (Component)Object.FindAnyObjectByType(RunnerType);
            runnerBody = runner.GetComponent<Rigidbody2D>();
            pursuer = (Component)Object.FindAnyObjectByType(PursuerType);
            session = (Component)Object.FindAnyObjectByType(SessionType);
            input = (Component)Object.FindAnyObjectByType(InputType);
            // The editor may run without focus during automated runs; the input ignores presses while unfocused.
            GetField(InputType, "focused").SetValue(input, true);

            Assert.IsFalse(Get<bool>(runner, "HasStarted"), "오프닝 동안에는 자동 전진이 잠겨 있어야 한다.");
            Time.timeScale = 20f;
            float deadline = Time.realtimeSinceStartup + 10f;
            while (!Get<bool>(runner, "HasStarted"))
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "오프닝이 끝나고 첫발에서 추격이 시작돼야 한다.");
                yield return null;
            }

            Time.timeScale = 1f;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Opening_HandsOffOnceWithHudAndChaseGap()
        {
            Component opening = (Component)Object.FindAnyObjectByType(OpeningType);
            Assert.IsTrue(Get<bool>(opening, "HasHandedOff"), "첫발에서 한 번 인계해야 한다.");
            CanvasGroup hud = GameObject.Find("HUD").GetComponent<CanvasGroup>();
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(1f, hud.alpha, Tolerance, "첫발 뒤에는 추격 HUD가 보여야 한다.");
            Assert.Greater(runnerBody.position.x, 1f, "첫발 뒤에는 자동 전진해야 한다.");
            float gap = Get<float>(pursuer, "GapToRunner");
            Assert.That(gap, Is.InRange(2.5f, 4.2f), "첫 추격 간격은 실수 한 번을 만회할 수 있을 만큼 벌어져 있어야 한다.");
        }

        [UnityTest]
        public IEnumerator SpeedShoe_BoostsOnceRefreshesAndExpires()
        {
            yield return Place(8f);
            Assert.AreEqual(BaseSpeed, Get<float>(runner, "CurrentSpeed"), Tolerance, "평지 기본 속도");

            Invoke(runner, "ApplySpeedBoost", 1.2f, 1.5f);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(BaseSpeed * 1.2f, Get<float>(runner, "CurrentSpeed"), Tolerance, "신발 획득 즉시 120%");
            yield return new WaitForSeconds(0.7f);
            float remaining = Get<float>(runner, "SpeedBoostRemaining");
            Assert.That(remaining, Is.InRange(0.6f, 0.9f), "효과 시간이 줄어야 한다.");

            Invoke(runner, "ApplySpeedBoost", 1.2f, 1.5f);
            yield return new WaitForFixedUpdate();
            Assert.Greater(Get<float>(runner, "SpeedBoostRemaining"), 1.4f, "다시 얻으면 시간을 1.5초로 새로 채운다.");
            Assert.AreEqual(BaseSpeed * 1.2f, Get<float>(runner, "CurrentSpeed"), Tolerance, "배율은 겹치지 않는다.");

            yield return new WaitForSeconds(1.6f);
            Assert.AreEqual(0f, Get<float>(runner, "SpeedBoostRemaining"), Tolerance, "1.5초 뒤 효과가 끝난다.");
            Assert.AreEqual(BaseSpeed, Get<float>(runner, "CurrentSpeed"), Tolerance, "효과가 끝나면 기본 속도로 돌아온다.");
            Assert.IsFalse(GameObject.Find("Speed Boost"), "효과가 끝나면 HUD 신발 아이콘과 시간 바가 사라진다.");
        }

        [UnityTest]
        public IEnumerator Swamp_SlowsWhileGroundedAndStacksWithShoe()
        {
            yield return Place(104.2f);
            yield return WaitUntilFixed(() => Get<bool>(runner, "IsOnSwamp"), 20, "늪 바닥에 닿으면 늪 효과가 켜져야 한다.");
            Assert.AreEqual(BaseSpeed * 0.7f, Get<float>(runner, "CurrentSpeed"), Tolerance, "늪에서는 기본 속도의 70%");
            Assert.AreEqual(BaseSpeed * 0.7f, runnerBody.linearVelocityX, 0.01f, "실제 수평 속도도 70%");

            Invoke(runner, "ApplySpeedBoost", 1.2f, 1.5f);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(BaseSpeed * 0.84f, Get<float>(runner, "CurrentSpeed"), Tolerance, "늪과 신발이 겹치면 84%");

            Invoke(input, "QueueJump");
            yield return WaitUntilFixed(() => !Get<bool>(runner, "IsOnSwamp"), 3, "점프로 바닥을 벗어나면 늪 효과가 즉시 끝나야 한다.");
            Assert.AreEqual(BaseSpeed * 1.2f, Get<float>(runner, "CurrentSpeed"), Tolerance, "늪을 벗어나면 남은 시간 동안 120%");
        }

        [UnityTest]
        public IEnumerator Retry_BeforeAndAfterCheckpointRestoresStartGapAndPickups()
        {
            Vector2 chaseStart = (Vector2)GetField(SessionType, "chaseStartRunner").GetValue(session);
            Vector2 pursuerStart = (Vector2)GetField(SessionType, "chaseStartPursuer").GetValue(session);

            yield return Place(54f);
            Component firstShoe = FindShoeNear(57f);
            yield return WaitUntilFixed(() => Get<bool>(firstShoe, "IsCollected"), 80, "평지의 신발은 지나가면 획득된다.");
            Assert.IsFalse(firstShoe.gameObject.activeSelf, "획득한 신발은 월드에서 사라진다.");

            Invoke(session, "Retry");
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(chaseStart.x, runnerBody.position.x, 0.2f, "체크포인트 전 실패는 첫 추격 지점에서 다시 시작한다.");
            Assert.AreEqual(pursuerStart.x, pursuer.transform.position.x, 0.2f, "몬스터도 첫 추격 위치로 돌아간다.");
            Assert.IsTrue(firstShoe.gameObject.activeSelf, "다시 달리는 구간의 신발이 복구된다.");
            Assert.AreEqual(0f, Get<float>(runner, "SpeedBoostRemaining"), Tolerance, "재시도하면 속도 효과가 초기화된다.");

            yield return Place(450f);
            yield return WaitUntilFixed(() => GetProperty(SessionType, "ActiveCheckpoint").GetValue(session) != null, 80, "도시 입구 체크포인트가 활성화돼야 한다.");
            Invoke(runner, "ApplySpeedBoost", 1.2f, 1.5f);
            Invoke(session, "Retry");
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(454f, runnerBody.position.x, 0.2f, "체크포인트 이후 실패는 도시 입구에서 다시 시작한다.");
            Assert.AreEqual(454f - 5.5f, pursuer.transform.position.x, 0.2f, "체크포인트에 지정한 간격으로 몬스터가 다시 시작한다.");
            Assert.AreEqual(0f, Get<float>(runner, "SpeedBoostRemaining"), Tolerance, "재시도하면 속도 효과가 초기화된다.");
            Assert.IsFalse(Get<bool>(runner, "HasEnded"), "재시도 뒤에는 다시 달려야 한다.");
        }

        [UnityTest]
        public IEnumerator Charge_IsAnnouncedBeforeDashAndWarnsWithoutSound()
        {
            yield return Place(466f);
            Component warning = (Component)Object.FindAnyObjectByType(WarningType);
            yield return WaitUntilFixed(() => Get<bool>(pursuer, "IsChargeTelegraphed"), 80, "열린 길에서 몬스터가 돌진을 예고해야 한다.");
            float gapAtWarning = Get<float>(pursuer, "GapToRunner");
            yield return null;
            Assert.Greater(Get<float>(warning, "Intensity"), 0.5f, "예고 중에는 소리 없이도 화면 가장자리 경고가 보여야 한다.");
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(Get<bool>(pursuer, "IsChargeTelegraphed"), "예고는 돌진 전에 알아차릴 만큼 이어져야 한다.");
            Assert.AreEqual(gapAtWarning, Get<float>(pursuer, "GapToRunner"), 0.6f, "예고 중에는 간격이 크게 줄지 않는다.");
        }

        [UnityTest]
        public IEnumerator CleanRun_UpperShoePath_ReachesGateAndReunites()
        {
            ChaseAutopilot pilot = ChaseAutopilot.Attach(runner, input, preferLowerPath: false);
            Time.timeScale = 4f;
            yield return RunToEnd(pilot);
            Assert.IsTrue(pilot.TookUpperShoe, "위 발판 경로에서 두 번째 신발을 얻어야 한다.");
            Time.timeScale = 1f;
            Component gate = (Component)Object.FindAnyObjectByType(GateType);
            yield return new WaitForSeconds(3.5f);
            Assert.AreSame(GetField(GateType, "closedSprite").GetValue(gate),
                gate.GetComponent<SpriteRenderer>().sprite, "러너가 지나간 뒤 친구가 철문을 닫는다.");
            Assert.IsTrue(((GameObject)GetField(GateType, "endingBanner").GetValue(gate)).activeInHierarchy, "재회 장면이 재생된다.");
            Assert.AreEqual(0f, pursuer.GetComponent<Rigidbody2D>().linearVelocityX, Tolerance, "몬스터는 문 밖에서 멈춘다.");
        }

        [UnityTest]
        public IEnumerator CleanRun_LowerDrainPath_ReachesCityEntrance()
        {
            yield return Place(350f);
            ChaseAutopilot pilot = ChaseAutopilot.Attach(runner, input, preferLowerPath: true);
            Time.timeScale = 4f;
            float deadline = Time.realtimeSinceStartup + 60f;
            while (runnerBody.position.x < 400f)
            {
                Assert.IsFalse(Get<bool>(runner, "HasEnded"), $"아래 배수로 경로에서 x={runnerBody.position.x:0.0}에서 포획되면 안 된다.");
                Assert.Less(Time.realtimeSinceStartup, deadline, "제한 시간 안에 배수로를 지나야 한다.");
                yield return null;
            }

            Assert.IsFalse(pilot.TookUpperShoe, "아래 경로는 슬라이드로 지나므로 위의 신발을 얻지 않는다.");
            Assert.Greater(pilot.SlideFrames, 0, "배수로는 홀드 슬라이드로 통과한다.");
        }

        [UnityTest]
        public IEnumerator FirstStep_RespondsToJumpAndSlide()
        {
            yield return WaitUntilFixed(() => runnerBody.position.x > 0.5f, 50, "첫발 뒤 자동 전진해야 한다.");
            Invoke(input, "QueueJump");
            yield return WaitUntilFixed(() => runnerBody.linearVelocityY > 1f, 3, "첫발 직후 점프 입력에 반응해야 한다.");
            yield return WaitUntilFixed(() => GetPrivate<bool>(runner, "isGrounded"), 80, "점프 뒤 착지해야 한다.");

            Invoke(input, "SetSlideButtonHeld", true);
            yield return WaitUntilFixed(() => GetPrivate<bool>(runner, "isSliding"), 3, "첫발 직후 슬라이드 입력에 반응해야 한다.");
            Invoke(input, "SetSlideButtonHeld", false);
        }

        [UnityTest]
        public IEnumerator CloseMonster_CatchesRunnerBlockedByObstacle()
        {
            // The stump at x=22 blocks a runner who does not jump while the monster is right behind.
            Invoke(runner, "Restart", new Vector2(20.4f, 0.01f));
            Invoke(pursuer, "Restart", new Vector2(17.9f, 0f));
            yield return new WaitForFixedUpdate();
            Assert.Less(Get<float>(pursuer, "GapToRunner"), 1f, "몬스터가 바짝 붙은 상태에서 시작한다.");
            yield return WaitUntilFixed(() => Get<bool>(runner, "HasEnded"), 150, "몬스터가 붙은 상태에서 장애물에 걸리면 포획돼야 한다.");
            Assert.IsFalse(Get<bool>(runner, "IsFinished"), "결과는 포획이어야 한다.");
            Assert.IsTrue(CaughtBanner.activeInHierarchy, "포획 배너가 표시돼야 한다.");
        }

        [UnityTest]
        public IEnumerator RetryButton_AfterCatch_RestartsBeforeAndAfterCheckpoint()
        {
            Vector2 chaseStart = (Vector2)GetField(SessionType, "chaseStartRunner").GetValue(session);

            yield return CatchAt(20.4f);
            yield return PressRetry();
            Assert.AreEqual(chaseStart.x, runnerBody.position.x, 0.3f, "체크포인트 전 포획은 첫 추격 지점에서 다시 시작한다.");
            Assert.IsFalse(CaughtBanner.activeInHierarchy, "재시도하면 포획 배너가 사라진다.");
            Assert.IsFalse(Get<bool>(runner, "HasEnded"), "재시도 뒤에는 다시 달린다.");

            yield return Place(450f);
            yield return WaitUntilFixed(() => GetProperty(SessionType, "ActiveCheckpoint").GetValue(session) != null, 80, "도시 입구 체크포인트가 활성화돼야 한다.");
            // The barrier at x=524 blocks a runner who does not jump.
            yield return CatchAt(522.4f);
            yield return PressRetry();
            Assert.AreEqual(454f, runnerBody.position.x, 0.3f, "체크포인트 이후 포획은 도시 입구에서 다시 시작한다.");
            Assert.AreEqual(5.5f, runnerBody.position.x - pursuer.transform.position.x, 0.3f, "체크포인트에 지정한 간격으로 다시 시작한다.");
            Assert.IsFalse(Get<bool>(runner, "HasEnded"), "재시도 뒤에는 다시 달린다.");
        }

        [UnityTest]
        public IEnumerator Gate_FinishThenCatch_KeepsReunion()
        {
            Component gate = (Component)Object.FindAnyObjectByType(GateType);
            yield return Place(661f);
            yield return WaitUntilFixed(() => Get<bool>(runner, "IsFinished"), 100, "철문 안쪽 완료 영역에 들어가면 완주한다.");
            yield return MoveReachOntoRunner();
            Assert.IsTrue(Get<bool>(runner, "IsFinished"), "완주 뒤 몬스터가 닿아도 완주가 유지된다.");
            Assert.IsFalse(CaughtBanner.activeInHierarchy, "완주 뒤에는 포획 배너가 뜨지 않는다.");
            yield return new WaitForSeconds(3.5f);
            Assert.IsTrue(((GameObject)GetField(GateType, "endingBanner").GetValue(gate)).activeInHierarchy, "재회 장면이 재생된다.");
        }

        [UnityTest]
        public IEnumerator Gate_CatchThenEnter_KeepsCatch()
        {
            Component gate = (Component)Object.FindAnyObjectByType(GateType);
            Sprite openGate = gate.GetComponent<SpriteRenderer>().sprite;
            yield return Place(658f);
            yield return MoveReachOntoRunner();
            yield return WaitUntilFixed(() => Get<bool>(runner, "HasEnded"), 20, "몬스터가 닿으면 포획된다.");

            Bounds trigger = gate.GetComponent<Collider2D>().bounds;
            runnerBody.position = new Vector2(trigger.center.x, runnerBody.position.y);
            Physics2D.SyncTransforms();
            yield return new WaitForSeconds(2f);
            Assert.IsFalse(Get<bool>(runner, "IsFinished"), "포획 뒤 철문 안으로 들어가도 포획이 유지된다.");
            Assert.AreSame(openGate, gate.GetComponent<SpriteRenderer>().sprite, "포획 뒤에는 친구가 문을 닫지 않는다.");
            Assert.IsFalse(((GameObject)GetField(GateType, "endingBanner").GetValue(gate)).activeInHierarchy, "포획 뒤에는 재회 장면이 재생되지 않는다.");
        }

        [UnityTest]
        public IEnumerator CleanRun_WhileBoosted_ClearsEveryObstacle()
        {
            // Holding the shoe effect for the whole course checks that every landing and slide gap also works at 120%.
            ChaseAutopilot pilot = ChaseAutopilot.Attach(runner, input, preferLowerPath: false, keepBoosted: true);
            Time.timeScale = 4f;
            // A permanent 120% run outpaces the monster by design, so only the clean finish is checked here.
            yield return RunToEnd(pilot, checkPursuit: false);
        }

        private GameObject CaughtBanner => (GameObject)GetField(PursuerType, "caughtBanner").GetValue(pursuer);

        private IEnumerator CatchAt(float x)
        {
            Invoke(runner, "Restart", new Vector2(x, 0.01f));
            Invoke(pursuer, "Restart", new Vector2(x - 2.5f, 0f));
            yield return WaitUntilFixed(() => Get<bool>(runner, "HasEnded"), 200, $"x={x}에서 장애물에 막힌 러너가 포획돼야 한다.");
            Assert.IsTrue(CaughtBanner.activeInHierarchy, "포획 배너가 표시돼야 한다.");
        }

        private IEnumerator PressRetry()
        {
            // The button ignores the frame that shows the banner, as a held key must not retry instantly.
            yield return null;
            yield return null;
            CaughtBanner.transform.Find("Retry").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
        }

        private IEnumerator MoveReachOntoRunner()
        {
            Rigidbody2D pursuerBody = pursuer.GetComponent<Rigidbody2D>();
            BoxCollider2D reach = pursuer.GetComponent<BoxCollider2D>();
            pursuerBody.position = new Vector2(runnerBody.position.x - reach.offset.x, pursuerBody.position.y);
            pursuerBody.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
        }

        private IEnumerator RunToEnd(ChaseAutopilot pilot, bool checkPursuit = true)
        {
            float deadline = Time.realtimeSinceStartup + 120f;
            float minGap = float.MaxValue;
            float maxGap = 0f;
            float maxGapAt = 0f;
            while (!Get<bool>(runner, "HasEnded"))
            {
                float gap = Get<float>(pursuer, "GapToRunner");
                minGap = Mathf.Min(minGap, gap);
                if (gap > maxGap)
                {
                    maxGap = gap;
                    maxGapAt = runnerBody.position.x;
                }

                Assert.Less(Time.realtimeSinceStartup, deadline, $"제한 시간 안에 완주해야 한다. x={runnerBody.position.x:0.0}");
                yield return new WaitForFixedUpdate();
            }

            string summary = $"최소 간격 {minGap:0.00}, 최대 간격 {maxGap:0.00} (x={maxGapAt:0.0})";
            Debug.Log($"[ForestChase] 무실수 완주 {summary}");
            Assert.IsTrue(Get<bool>(runner, "IsFinished"), $"실수 없이 달리면 포획되지 않고 철문을 통과해야 한다. x={runnerBody.position.x:0.0}, {summary}");
            if (checkPursuit)
            {
                Assert.Less(maxGap, 7f, $"몬스터가 장애물에서 뒤처져도 다시 따라붙어 추격이 이어져야 한다. {summary}");
                Assert.Less(minGap, 2f, $"돌진처럼 몬스터가 바짝 붙는 순간이 있어야 한다. {summary}");
            }
        }

        private IEnumerator Place(float x)
        {
            Invoke(runner, "Restart", new Vector2(x, 0.01f));
            Invoke(pursuer, "Restart", new Vector2(x - 25f, 0f));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
        }

        private static IEnumerator WaitUntilFixed(Func<bool> condition, int maxSteps, string message)
        {
            for (int i = 0; i < maxSteps; i++)
            {
                yield return new WaitForFixedUpdate();
                if (condition())
                {
                    yield break;
                }
            }

            Assert.Fail(message);
        }

        private static Component FindShoeNear(float x)
        {
            foreach (Object found in Object.FindObjectsByType(ShoeType, FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var shoe = (Component)found;
                if (Mathf.Abs(shoe.transform.position.x - x) < 0.5f)
                {
                    return shoe;
                }
            }

            Assert.Fail($"x={x} 근처에 속도 신발이 있어야 한다.");
            return null;
        }

        internal static T Get<T>(Component target, string property)
        {
            return (T)GetProperty(target.GetType(), property).GetValue(target);
        }

        private static T GetPrivate<T>(Component target, string field)
        {
            return (T)GetField(target.GetType(), field).GetValue(target);
        }

        internal static object Invoke(Component target, string method, params object[] arguments)
        {
            MethodInfo info = target.GetType().GetMethod(method, InstanceMembers);
            Assert.IsNotNull(info, $"{target.GetType().Name}.{method} 메서드를 찾아야 한다.");
            return info.Invoke(target, arguments);
        }

        private static PropertyInfo GetProperty(Type type, string name)
        {
            PropertyInfo property = type.GetProperty(name, InstanceMembers);
            Assert.IsNotNull(property, $"{type.Name}.{name} 속성을 찾아야 한다.");
            return property;
        }

        private static FieldInfo GetField(Type type, string fieldName)
        {
            FieldInfo field = type.GetField(fieldName, InstanceMembers);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} 필드를 찾아야 한다.");
            return field;
        }

        private static Type FindPrototypeType(string typeName)
        {
            return Type.GetType($"Escape.MovementPrototype.{typeName}, Assembly-CSharp", throwOnError: true);
        }
    }

    /// <summary>
    /// 실수 없이 달리는 플레이어를 흉내 낸다. 앞의 벽과 늪 앞에서 점프하고, 발판 끝에서 다음 발판으로 뛰며,
    /// 머리 위가 막힌 구간에서는 슬라이드를 누르고 있는다. 실제 입력과 같은 PrototypeInput 경로로 누른다.
    /// </summary>
    internal sealed class ChaseAutopilot : MonoBehaviour
    {
        private const float JumpWindow = 1.35f;
        private static readonly ContactFilter2D Solids = new() { useTriggers = false };
        private static readonly ContactFilter2D All = new() { useTriggers = true };

        private readonly List<RaycastHit2D> hits = new(8);
        private readonly List<Collider2D> overlaps = new(8);
        private Component runner;
        private Component input;
        private Rigidbody2D body;
        private Collider2D runnerCollider;
        private bool preferLowerPath;
        private bool keepBoosted;
        private bool sliding;

        internal bool TookUpperShoe { get; private set; }
        internal int SlideFrames { get; private set; }

        internal static ChaseAutopilot Attach(Component runner, Component input, bool preferLowerPath, bool keepBoosted = false)
        {
            var pilot = new GameObject("Chase Autopilot").AddComponent<ChaseAutopilot>();
            pilot.runner = runner;
            pilot.input = input;
            pilot.body = runner.GetComponent<Rigidbody2D>();
            pilot.runnerCollider = runner.GetComponent<Collider2D>();
            pilot.preferLowerPath = preferLowerPath;
            pilot.keepBoosted = keepBoosted;
            return pilot;
        }

        private void FixedUpdate()
        {
            Vector2 feet = body.position;
            if (keepBoosted)
            {
                ForestChaseTests.Invoke(runner, "ApplySpeedBoost", 1.2f, 1.5f);
            }
            if (feet.y > 1.9f && Mathf.Abs(feet.x - 376f) < 1f)
            {
                TookUpperShoe = true;
            }

            bool grounded = (bool)runner.GetType().GetField("isGrounded", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(runner);
            bool ceiling = IsBlocked(new Vector2(feet.x + 0.9f, feet.y + 1.2f), new Vector2(2.6f, 0.3f));
            if (ceiling != sliding)
            {
                sliding = ceiling;
                ForestChaseTests.Invoke(input, "SetSlideButtonHeld", sliding);
            }

            if (sliding)
            {
                SlideFrames++;
                return;
            }

            if (!grounded)
            {
                return;
            }

            bool wallAhead = WallDistance(feet) < JumpWindow;
            bool swampAhead = feet.y < 0.5f && IsSwamp(new Vector2(feet.x + 0.8f, 0.05f));
            bool edgeAhead = feet.y > 0.5f && !IsBlocked(new Vector2(feet.x + 0.7f, feet.y - 0.2f), new Vector2(0.1f, 0.1f));
            if (edgeAhead && preferLowerPath)
            {
                edgeAhead = false;
            }

            if (wallAhead || swampAhead || edgeAhead)
            {
                ForestChaseTests.Invoke(input, "QueueJump");
            }
        }

        private float WallDistance(Vector2 feet)
        {
            Bounds bounds = runnerCollider.bounds;
            Vector2 origin = new(bounds.center.x, feet.y + 0.5f);
            Physics2D.BoxCast(origin, new Vector2(bounds.size.x, 0.6f), 0f, Vector2.right, Solids, hits, 3f);
            float nearest = float.MaxValue;
            foreach (RaycastHit2D hit in hits)
            {
                if (hit.collider.attachedRigidbody == null && hit.normal.x < -0.5f)
                {
                    nearest = Mathf.Min(nearest, hit.distance);
                }
            }

            return nearest;
        }

        private bool IsBlocked(Vector2 centre, Vector2 size)
        {
            Physics2D.OverlapBox(centre, size, 0f, Solids, overlaps);
            foreach (Collider2D overlap in overlaps)
            {
                if (overlap.attachedRigidbody == null)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsSwamp(Vector2 point)
        {
            Physics2D.OverlapPoint(point, All, overlaps);
            foreach (Collider2D overlap in overlaps)
            {
                if (overlap.GetComponent("SwampSurface") != null)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
