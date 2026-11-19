using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Escape.MovementPrototype.Tests
{
    /// <summary>
    /// 러너 스프라이트의 실제 경계가 16:9와 20:9 화면 안에 남는지로 카메라 세로 추적을 확인한다.
    /// 프로토타입 스크립트는 Assembly-CSharp에 있어 테스트 어셈블리에서 직접 참조할 수 없으므로 리플렉션으로 다룬다.
    /// </summary>
    public sealed class CameraFollowTests
    {
        private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string ScenePath = "Assets/Scenes/MovementPrototype.unity";
        private const string RunnerSpritePath = "Assets/ChaseArt/Characters/PlayerRun.png";
        // ChaseStageRig 프리팹과 PrototypeRunner의 값과 같다.
        private const float BaseHeight = 2.15f;
        private const float OrthographicSize = 4f;
        private const float LookAhead = 3.4f;
        private const float JumpSpeed = 9.4f;
        private const float Gravity = 2.5f * 9.81f;
        private const float RunSpeed = 5.6f;
        private const float TopTreadHeight = 3f;
        private const float ViewportTolerance = 1e-4f;

        private static readonly Type CameraType = FindPrototypeType("PrototypeCamera");
        private static readonly Type RunnerType = FindPrototypeType("PrototypeRunner");
        private static readonly Type InputType = FindPrototypeType("PrototypeInput");

        private static readonly object[] Screens =
        {
            new object[] { 16f / 9f, 60 },
            new object[] { 20f / 9f, 60 },
            new object[] { 16f / 9f, 30 },
            new object[] { 20f / 9f, 30 }
        };

        private readonly List<GameObject> spawnedObjects = new();
        private Camera viewCamera;
        private Transform runner;
        private SpriteRenderer runnerSprite;

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            for (int i = spawnedObjects.Count - 1; i >= 0; i--)
            {
                if (spawnedObjects[i] != null)
                {
                    Object.DestroyImmediate(spawnedObjects[i]);
                }
            }

            spawnedObjects.Clear();
        }

        [UnityTest]
        public IEnumerator FlatGround_KeepsOriginalFraming([ValueSource(nameof(Screens))] object[] screen)
        {
            BuildRig((float)screen[0], (int)screen[1]);
            float x = 0f;
            for (int frame = 0; frame < 120; frame++)
            {
                x += RunSpeed * Time.deltaTime;
                SetRunner(x, 0.01f);
                yield return null;
                Assert.AreEqual(BaseHeight, viewCamera.transform.position.y, 0f, $"frame {frame}: 평지에서는 기존 높이를 유지해야 한다.");
                Assert.AreEqual(x + LookAhead, viewCamera.transform.position.x, 1e-4f, $"frame {frame}: 기존 X 추적을 유지해야 한다.");
            }
        }

        [UnityTest]
        public IEnumerator DoubleJumpFromGround_DoesNotMoveCamera([ValueSource(nameof(Screens))] object[] screen)
        {
            BuildRig((float)screen[0], (int)screen[1]);
            yield return FollowDoubleJump(0f, 0f, frame =>
            {
                AssertOnScreen(frame);
                Assert.AreEqual(BaseHeight, viewCamera.transform.position.y, 0f, $"frame {frame}: 지면 점프는 기존 구도를 유지해야 한다.");
            });
        }

        [UnityTest]
        public IEnumerator DoubleJumpFromTopTread_StaysOnScreenAndReturns([ValueSource(nameof(Screens))] object[] screen)
        {
            BuildRig((float)screen[0], (int)screen[1]);
            float highest = BaseHeight;
            yield return FollowDoubleJump(TopTreadHeight, 0f, frame =>
            {
                AssertOnScreen(frame);
                highest = Mathf.Max(highest, viewCamera.transform.position.y);
            });
            Assert.Greater(highest, BaseHeight + 1f, "세 번째 계단의 2단 점프에서는 카메라가 올라가야 한다.");

            float settleTime = 0f;
            while (viewCamera.transform.position.y != BaseHeight && settleTime < 1.5f)
            {
                SetRunner(runner.position.x + RunSpeed * Time.deltaTime, 0.01f);
                yield return null;
                AssertOnScreen(-1);
                settleTime += Time.deltaTime;
            }

            Assert.AreEqual(BaseHeight, viewCamera.transform.position.y, 0f,
                $"착지 후 기본 높이로 돌아와야 한다. 걸린 시간 {settleTime:F2}초, 최고 높이 {highest:F2}.");
        }

        [UnityTest]
        public IEnumerator RealScene_DoubleJumpFromTopTread_StaysOnScreen([Values(16f / 9f, 20f / 9f)] float aspect)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("씬 경로로 불러오기는 에디터에서만 할 수 있다.");
#endif
            yield return null;
            viewCamera = Camera.main;
            viewCamera.aspect = aspect;
            Component runnerComponent = (Component)Object.FindAnyObjectByType(RunnerType);
            runner = runnerComponent.transform;
            runnerSprite = runner.GetComponent<SpriteRenderer>();
            Rigidbody2D body = runner.GetComponent<Rigidbody2D>();
            Component input = (Component)GetField(RunnerType, "input").GetValue(runnerComponent);
            MethodInfo queueJump = InputType.GetMethod("QueueJump", InstanceMembers);
            Assert.IsNotNull(queueJump, "PrototypeInput.QueueJump 메서드를 찾아야 한다.");

            BoxCollider2D step = Object.FindObjectsByType<BoxCollider2D>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(collider => collider.name == "Step 3")
                .OrderBy(collider => collider.transform.position.x)
                .FirstOrDefault();
            Assert.IsNotNull(step, "씬에 세 번째 계단이 있어야 한다.");
            float treadTop = step.bounds.max.y;
            body.position = new Vector2(step.transform.position.x - 1.6f, treadTop + 0.01f);
            body.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();

            for (int i = 0; i < 15; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.AreEqual(treadTop, body.position.y, 0.05f, "점프 전에 러너가 세 번째 계단 위에 서 있어야 한다.");
            queueJump.Invoke(input, null);
            yield return new WaitForFixedUpdate();
            while (body.linearVelocityY > 0f)
            {
                yield return new WaitForFixedUpdate();
            }

            // 첫 점프의 정점에서 두 번째 점프를 해 가장 높이 올라가게 한다.
            queueJump.Invoke(input, null);
            int frame = 0;
            var violations = new List<string>();
            CameraFollowLateProbe probe = Spawn("Late Probe").AddComponent<CameraFollowLateProbe>();
            probe.OnLateUpdate = () =>
            {
                string failure = DescribeOffScreen(frame);
                if (failure != null)
                {
                    violations.Add(failure);
                }
            };

            float peakFeet = 0f;
            float elapsed = 0f;
            bool roseAboveTread = false;
            while (elapsed < 4f)
            {
                yield return null;
                elapsed += Time.deltaTime;
                frame++;
                peakFeet = Mathf.Max(peakFeet, runner.position.y);
                roseAboveTread |= runner.position.y > treadTop + 2f;
                if (roseAboveTread && runner.position.y < 0.05f && viewCamera.transform.position.y == BaseHeight)
                {
                    break;
                }
            }

            Assert.IsEmpty(violations, string.Join("\n", violations.Take(5)));
            Assert.Greater(peakFeet, treadTop + 3f, "두 번째 점프가 계단보다 충분히 높이 올라가야 한다.");
            Assert.AreEqual(BaseHeight, viewCamera.transform.position.y, 0f, $"착지 후 기본 높이로 돌아와야 한다. 발 최고 높이 {peakFeet:F3}.");
        }

        private void BuildRig(float aspect, int framesPerSecond)
        {
            Time.captureDeltaTime = 1f / framesPerSecond;

            GameObject runnerObject = Spawn("Runner");
            runnerSprite = runnerObject.AddComponent<SpriteRenderer>();
            runnerSprite.sprite = LoadRunnerSprite();
            runner = runnerObject.transform;
            runner.position = new Vector3(0f, 0.01f, 0f);

            GameObject cameraObject = Spawn("Camera", active: false);
            cameraObject.transform.position = new Vector3(LookAhead, BaseHeight, -10f);
            viewCamera = cameraObject.AddComponent<Camera>();
            viewCamera.orthographic = true;
            viewCamera.orthographicSize = OrthographicSize;
            viewCamera.aspect = aspect;
            Component follow = cameraObject.AddComponent(CameraType);
            GetField(CameraType, "target").SetValue(follow, runner);
            cameraObject.SetActive(true);
        }

        private IEnumerator FollowDoubleJump(float floor, float landing, Action<int> check)
        {
            // PrototypeRunner와 같은 포물선이다. 첫 점프의 정점에서 2단 점프하고 착지 높이까지 떨어진다.
            float x = 0f;
            float y = floor;
            float velocity = JumpSpeed;
            bool secondJumpUsed = false;
            int frame = 0;
            while (true)
            {
                float deltaTime = Time.deltaTime;
                x += RunSpeed * deltaTime;
                velocity -= Gravity * deltaTime;
                y += velocity * deltaTime;
                if (!secondJumpUsed && velocity <= 0f)
                {
                    velocity = JumpSpeed;
                    secondJumpUsed = true;
                }

                bool landed = secondJumpUsed && y <= landing;
                SetRunner(x, (landed ? landing : y) + 0.01f);
                yield return null;
                check(frame++);
                if (landed)
                {
                    yield break;
                }
            }
        }

        private void SetRunner(float x, float y)
        {
            runner.position = new Vector3(x, y, 0f);
        }

        private void AssertOnScreen(int frame)
        {
            string failure = DescribeOffScreen(frame);
            Assert.IsNull(failure, failure);
        }

        private string DescribeOffScreen(int frame)
        {
            Bounds bounds = runnerSprite.bounds;
            Vector3 min = viewCamera.WorldToViewportPoint(bounds.min);
            Vector3 max = viewCamera.WorldToViewportPoint(bounds.max);
            bool inside = min.y >= -ViewportTolerance && max.y <= 1f + ViewportTolerance &&
                          min.x >= -ViewportTolerance && max.x <= 1f + ViewportTolerance;
            return inside
                ? null
                : $"frame {frame}: 러너 스프라이트가 화면을 벗어났다. 발 {runner.position.y:F3}, 카메라 {viewCamera.transform.position.y:F3}, " +
                  $"뷰포트 y {min.y:F4}..{max.y:F4}, x {min.x:F4}..{max.x:F4}";
        }

        private GameObject Spawn(string name, bool active = true)
        {
            GameObject spawned = new(name);
            spawned.SetActive(active);
            spawnedObjects.Add(spawned);
            return spawned;
        }

        private static Sprite LoadRunnerSprite()
        {
#if UNITY_EDITOR
            Sprite sprite = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(RunnerSpritePath)
                .OfType<Sprite>()
                .OrderBy(candidate => candidate.name)
                .FirstOrDefault();
            Assert.IsNotNull(sprite, $"{RunnerSpritePath}의 첫 프레임을 불러와야 한다.");
            return sprite;
#else
            Assert.Ignore("스프라이트 에셋은 에디터에서만 불러올 수 있다.");
            return null;
#endif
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
