using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Escape.MovementPrototype.Tests
{
    public sealed class IntakeCheckpointTests
    {
        private const string IntakePath = "Assets/Scenes/Intake.unity";
        private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private string previousScenePath;
        private Scene intakeScene;

        [UnityTest]
        public IEnumerator CaptureOnCheckpointStep_RetryStartsAtCityWithInterpolatedVisualBehind()
        {
#if UNITY_EDITOR
            previousScenePath = SceneManager.GetActiveScene().path;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                IntakePath, new LoadSceneParameters(LoadSceneMode.Single));
            intakeScene = SceneManager.GetSceneByPath(IntakePath);
            yield return null;

            Component run = (Component)Object.FindAnyObjectByType(FindPrototypeType("IntakeRun"));
            Assert.IsNotNull(run);
            Component runner = GetField<Component>(run, "runner");
            Component pursuer = GetField<Component>(run, "pursuer");
            Component cinematic = GetField<Component>(run, "cinematic");
            Button retry = GetField<Component>(run, "retryButton").GetComponent<Button>();
            Rigidbody2D runnerBody = runner.GetComponent<Rigidbody2D>();
            Rigidbody2D pursuerBody = pursuer.GetComponent<Rigidbody2D>();
            BoxCollider2D reach = pursuer.GetComponent<BoxCollider2D>();
            float checkpointX = (float)FindPrototypeType("IntakeCourse").GetField("CheckpointX").GetRawConstantValue();
            float retryGap = GetField<float>(run, "checkpointGap");
            Invoke(cinematic, "FinishOpening");

            SimulationMode2D originalMode = Physics2D.simulationMode;
            try
            {
                Physics2D.simulationMode = SimulationMode2D.Script;
                Vector2 feet = new(checkpointX + 0.04f, 0.01f);
                MoveActor(runnerBody, feet);
                MoveActor(pursuerBody, feet + Vector2.left * reach.offset.x);
                Physics2D.SyncTransforms();
                Physics2D.Simulate(Time.fixedDeltaTime);
                Assert.That(GetField<object>(runner, "result").ToString(), Is.EqualTo("Caught"),
                    "실제 포획 트리거로 같은 물리 단계의 결과를 확정한다.");

                // 보간 표시가 물리 좌표보다 한 단계 뒤에 있는 순간을 같은 프레임에 재현한다.
                Vector3 renderedFeet = runner.transform.position;
                renderedFeet.x = checkpointX - 0.04f;
                runner.transform.position = renderedFeet;
                Assert.That(runnerBody.position.x, Is.GreaterThanOrEqualTo(checkpointX));
                Assert.That(runner.transform.position.x, Is.LessThan(checkpointX));
                Invoke(run, "Update");
            }
            finally
            {
                Physics2D.simulationMode = originalMode;
            }

            // 표시된 프레임의 입력은 무시하는 실제 Retry 버튼을 다음 프레임에 누른다.
            yield return null;
            Assert.That(retry.isActiveAndEnabled, Is.True);
            retry.onClick.Invoke();
            Assert.That(runnerBody.position.x, Is.EqualTo(checkpointX).Within(0.001f),
                "화면의 러너가 체크포인트에 닿기 전에 포획돼도 물리 좌표를 기준으로 도시에서 재시작한다.");
            Assert.That(pursuerBody.position.x, Is.EqualTo(checkpointX - retryGap).Within(0.001f));
#else
            Assert.Ignore("씬 경로로 불러오기는 에디터에서만 할 수 있다.");
            yield break;
#endif
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
#if UNITY_EDITOR
            if (intakeScene.IsValid() && intakeScene.isLoaded)
            {
                if (!string.IsNullOrEmpty(previousScenePath))
                {
                    yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                        previousScenePath, new LoadSceneParameters(LoadSceneMode.Single));
                }
                else
                {
                    SceneManager.SetActiveScene(SceneManager.CreateScene("Intake Checkpoint Test Cleanup"));
                    yield return SceneManager.UnloadSceneAsync(intakeScene);
                }
            }
#else
            yield break;
#endif
        }

        private static Type FindPrototypeType(string name)
        {
            return Type.GetType($"Escape.MovementPrototype.{name}, Assembly-CSharp", throwOnError: true);
        }

        private static T GetField<T>(Component component, string name)
        {
            return (T)component.GetType().GetField(name, InstanceMembers).GetValue(component);
        }

        private static void Invoke(Component component, string method)
        {
            component.GetType().GetMethod(method, InstanceMembers).Invoke(component, null);
        }

        private static void MoveActor(Rigidbody2D body, Vector2 feet)
        {
            body.transform.position = new Vector3(feet.x, feet.y, body.transform.position.z);
            body.position = feet;
            body.linearVelocity = Vector2.zero;
        }
    }
}
