using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Escape.MovementPrototype.Tests
{
    /// <summary>
    /// MovementPrototype 씬에서 출구와 몬스터의 실제 트리거를 차례로 발생시켜, 먼저 받은 결과만 표시되고 자동 전진이 멈춘 채 유지되는지 확인한다.
    /// 프로토타입 스크립트는 Assembly-CSharp에 있어 테스트 어셈블리에서 직접 참조할 수 없으므로 리플렉션으로 다룬다.
    /// </summary>
    public sealed class RunResultOrderTests
    {
        private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string ScenePath = "Assets/Scenes/MovementPrototype.unity";
        private const int PhysicsStepsToHold = 5;
        private const int MaxPhysicsStepsToTrigger = 50;

        private static readonly Type RunnerType = FindPrototypeType("PrototypeRunner");
        private static readonly Type ExitType = FindPrototypeType("PrototypeExit");
        private static readonly Type PursuerType = FindPrototypeType("PrototypePursuer");

        private Component runner;
        private Rigidbody2D runnerBody;
        private Collider2D runnerCollider;
        private Component exit;
        private SpriteRenderer exitSprite;
        private Collider2D exitTrigger;
        private Sprite exitOpenSprite;
        private GameObject completionBanner;
        private Component pursuer;
        private Rigidbody2D pursuerBody;
        private BoxCollider2D pursuerReach;
        private GameObject caughtBanner;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
#if UNITY_EDITOR
            // 매번 씬을 새로 열어 두 경우를 어떤 순서로 몇 번 실행해도 같은 상태에서 시작한다.
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("씬 경로로 불러오기는 에디터에서만 할 수 있다.");
#endif
            yield return new WaitForFixedUpdate();

            runner = (Component)Object.FindAnyObjectByType(RunnerType);
            Assert.IsNotNull(runner, "씬에 PrototypeRunner가 있어야 한다.");
            runnerBody = runner.GetComponent<Rigidbody2D>();
            runnerCollider = runner.GetComponent<Collider2D>();

            exit = (Component)Object.FindAnyObjectByType(ExitType);
            Assert.IsNotNull(exit, "씬에 PrototypeExit가 있어야 한다.");
            exitSprite = exit.GetComponent<SpriteRenderer>();
            exitTrigger = exit.GetComponent<Collider2D>();
            exitOpenSprite = (Sprite)GetField(ExitType, "openSprite").GetValue(exit);
            completionBanner = (GameObject)GetField(ExitType, "completionBanner").GetValue(exit);

            pursuer = (Component)Object.FindAnyObjectByType(PursuerType);
            Assert.IsNotNull(pursuer, "씬에 PrototypePursuer가 있어야 한다.");
            pursuerBody = pursuer.GetComponent<Rigidbody2D>();
            pursuerReach = pursuer.GetComponent<BoxCollider2D>();
            caughtBanner = (GameObject)GetField(PursuerType, "caughtBanner").GetValue(pursuer);

            Assert.AreEqual("Running", GetResult(), "테스트 시작 전에는 주행 중이어야 한다.");
            Assert.IsFalse(completionBanner.activeInHierarchy, "시작 전에는 완주 배너가 숨겨져 있어야 한다.");
            Assert.IsFalse(caughtBanner.activeInHierarchy, "시작 전에는 포획 배너가 숨겨져 있어야 한다.");
            Assert.AreNotSame(exitOpenSprite, exitSprite.sprite, "시작 전에는 출구가 닫혀 있어야 한다.");
        }

        [UnityTest]
        public IEnumerator FinishThenCatch_KeepsFinishAndStaysStopped()
        {
            yield return EnterExit();
            Assert.AreEqual("Finished", GetResult(), "출구에 닿으면 완주해야 한다.");
            AssertFinishedPresentation();

            yield return EnterMonsterReach();
            Assert.AreEqual("Finished", GetResult(), "완주 뒤 포획 범위에 닿아도 완주가 유지돼야 한다.");
            AssertFinishedPresentation();

            yield return AssertStaysStopped("Finished", AssertFinishedPresentation);
        }

        [UnityTest]
        public IEnumerator CatchThenFinish_KeepsCatchAndStaysStopped()
        {
            yield return EnterMonsterReach();
            Assert.AreEqual("Caught", GetResult(), "포획 범위에 닿으면 포획돼야 한다.");
            AssertCaughtPresentation();

            yield return EnterExit();
            Assert.AreEqual("Caught", GetResult(), "포획 뒤 출구에 닿아도 포획이 유지돼야 한다.");
            AssertCaughtPresentation();

            yield return AssertStaysStopped("Caught", AssertCaughtPresentation);
        }

        private IEnumerator EnterExit()
        {
            // 출구 바로 앞에 두고 물리 엔진의 트리거 진입으로 PrototypeExit.OnTriggerEnter2D가 호출되게 한다.
            Bounds trigger = exitTrigger.bounds;
            MoveRunner(new Vector2(trigger.min.x - 0.6f, runnerBody.position.y));
            yield return WaitForTouch(runnerCollider, exitTrigger, "러너가 출구 트리거에 닿아야 한다.", keepRunnerAtExit: true);
        }

        private IEnumerator EnterMonsterReach()
        {
            // 포획 범위의 중심을 러너 위치에 맞춰 PrototypePursuer.OnTriggerEnter2D가 호출되게 한다.
            Vector2 position = new(runnerBody.position.x - pursuerReach.offset.x, pursuerBody.position.y);
            pursuerBody.position = position;
            pursuerBody.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            yield return WaitForTouch(pursuerReach, runnerCollider, "몬스터의 포획 범위가 러너에 닿아야 한다.", keepRunnerAtExit: false);
        }

        private IEnumerator WaitForTouch(Collider2D first, Collider2D second, string message, bool keepRunnerAtExit)
        {
            for (int step = 0; step < MaxPhysicsStepsToTrigger; step++)
            {
                yield return new WaitForFixedUpdate();
                if (first.IsTouching(second))
                {
                    // 트리거 진입 콜백은 접촉이 생긴 물리 단계에서 호출된다. 한 단계 더 진행해 콜백 처리를 마친다.
                    yield return new WaitForFixedUpdate();
                    yield break;
                }

                if (keepRunnerAtExit && GetResult() != "Running")
                {
                    // 이미 끝난 러너는 전진하지 않으므로 직접 출구 안으로 옮긴다.
                    MoveRunner(new Vector2(exitTrigger.bounds.center.x, runnerBody.position.y));
                }
            }

            Assert.Fail(message);
        }

        private IEnumerator AssertStaysStopped(string expectedResult, Action assertPresentation)
        {
            float stoppedX = runnerBody.position.x;
            for (int step = 0; step < PhysicsStepsToHold; step++)
            {
                yield return new WaitForFixedUpdate();
                Assert.AreEqual(expectedResult, GetResult(), $"step {step}: 다음 물리 업데이트에서도 첫 결과가 유지돼야 한다.");
                Assert.AreEqual(0f, runnerBody.linearVelocityX, 0f, $"step {step}: 자동 전진이 멈춰 있어야 한다.");
                Assert.AreEqual(stoppedX, runnerBody.position.x, 1e-4f, $"step {step}: 러너가 앞으로 움직이면 안 된다.");
                assertPresentation();
            }
        }

        private void AssertFinishedPresentation()
        {
            Assert.IsTrue((bool)RunnerType.GetProperty("HasEnded").GetValue(runner), "주행이 끝나야 한다.");
            Assert.IsTrue(completionBanner.activeInHierarchy, "완주 배너가 표시돼야 한다.");
            Assert.IsFalse(caughtBanner.activeInHierarchy, "완주 뒤에는 포획 배너가 표시되면 안 된다.");
            Assert.AreSame(exitOpenSprite, exitSprite.sprite, "완주하면 출구가 열려야 한다.");
        }

        private void AssertCaughtPresentation()
        {
            Assert.IsTrue((bool)RunnerType.GetProperty("HasEnded").GetValue(runner), "주행이 끝나야 한다.");
            Assert.IsTrue(caughtBanner.activeInHierarchy, "포획 배너가 표시돼야 한다.");
            Assert.IsFalse(completionBanner.activeInHierarchy, "포획 뒤에는 완주 배너가 표시되면 안 된다.");
            Assert.AreNotSame(exitOpenSprite, exitSprite.sprite, "포획 뒤에는 출구가 열리면 안 된다.");
        }

        private void MoveRunner(Vector2 position)
        {
            runnerBody.position = position;
            Physics2D.SyncTransforms();
        }

        private string GetResult()
        {
            return GetField(RunnerType, "result").GetValue(runner).ToString();
        }

        private static Type FindPrototypeType(string typeName)
        {
            return Type.GetType($"Escape.MovementPrototype.{typeName}, Assembly-CSharp", throwOnError: true);
        }

        private static FieldInfo GetField(Type type, string fieldName)
        {
            FieldInfo field = type.GetField(fieldName, InstanceMembers);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} 필드를 찾아야 한다.");
            return field;
        }
    }
}
