using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Escape.MovementPrototype.Tests
{
    /// <summary>
    /// 지면·러너 콜라이더 생성 순서, 발판 끝, Intake 늪과 신발에 따른 접지와 이동을 확인한다.
    /// 프로토타입 스크립트는 Assembly-CSharp에 있어 테스트 어셈블리에서 직접 참조할 수 없으므로 리플렉션으로 다룬다.
    /// </summary>
    public sealed class GroundContactTests
    {
        private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string ActionsPath = "Assets/InputSystem_Actions.inputactions";
        private const float StandingHeight = 1.35f;
        private const float JumpSpeed = 9.4f;
        private const float RunSpeed = 5.6f;
        private const float LedgeTop = 1f;
        private const float LedgeRight = 1f;
        // 발이 발판에서 이만큼 벗어나면 남은 접점이 있어도 공중이다. 러너는 물리 업데이트마다 약 0.11씩 전진한다.
        private const float PastLedgeDistance = 0.05f;

        private static readonly Type InputType = FindPrototypeType("PrototypeInput");
        private static readonly Type RunnerType = FindPrototypeType("PrototypeRunner");
        private static readonly Type SpeedShoeType = FindPrototypeType("IntakeSpeedShoe");

        private readonly List<GameObject> spawnedObjects = new();
        private readonly List<ContactPoint2D> contacts = new();
        private Component input;
        private Component runner;
        private Rigidbody2D body;
        private BoxCollider2D bodyCollider;

        [TearDown]
        public void TearDown()
        {
            // 물리 프록시 ID는 해제의 역순으로 재사용되므로, 역순으로 지워 다음 테스트도 코드에 적은 생성 순서를 그대로 갖게 한다.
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
        public IEnumerator FlatGround_IsGroundedAndJumpsInEitherCreationOrder([Values(true, false)] bool groundCreatedFirst)
        {
            if (groundCreatedFirst)
            {
                CreateSolidBox("Ground", new Vector2(0f, -0.5f), new Vector2(20f, 1f));
                CreateRunner(new Vector2(0f, 0.01f), runSpeed: 0f);
            }
            else
            {
                CreateRunner(new Vector2(0f, 0.01f), runSpeed: 0f);
                CreateSolidBox("Ground", new Vector2(0f, -0.5f), new Vector2(20f, 1f));
            }

            yield return WaitUntilGrounded();
            Debug.Log($"GroundContactTests groundCreatedFirst={groundCreatedFirst}: {DescribeContacts()}");

            QueueJump();
            yield return new WaitForFixedUpdate();
            Assert.Greater(body.linearVelocityY, JumpSpeed * 0.8f, "지면에 서 있는 러너의 첫 점프가 실행돼야 한다.");
            Assert.AreEqual(1, GetJumpsUsed(), "지면 점프로 한 번만 사용해야 한다.");
        }

        [UnityTest]
        public IEnumerator WalkingOffLedge_StaysGroundedUntilFeetLeaveThenCannotStartAirJump([Values(true, false)] bool ledgeCreatedFirst)
        {
            // 윗면이 y=1이고 오른쪽 끝이 x=1인 발판. 아래에는 바닥이 없다.
            Vector2 ledgeCentre = new(LedgeRight - 2f, LedgeTop - 0.5f);
            Vector2 ledgeSize = new(4f, 1f);
            if (ledgeCreatedFirst)
            {
                CreateSolidBox("Ledge", ledgeCentre, ledgeSize);
                CreateRunner(new Vector2(-2f, LedgeTop + 0.01f), runSpeed: 0f);
            }
            else
            {
                CreateRunner(new Vector2(-2f, LedgeTop + 0.01f), runSpeed: 0f);
                CreateSolidBox("Ledge", ledgeCentre, ledgeSize);
            }

            yield return WaitUntilGrounded();
            SetField(runner, "runSpeed", RunSpeed);

            bool sawStaleContact = false;
            for (int step = 0; step < 60; step++)
            {
                yield return new WaitForFixedUpdate();
                float feetLeft = bodyCollider.bounds.min.x;
                if (feetLeft < LedgeRight - PastLedgeDistance)
                {
                    Assert.IsTrue(IsGrounded(), $"step {step}: 발이 발판 위에 있으면 접지여야 한다. 발 왼쪽 {feetLeft:F3}");
                    continue;
                }

                if (feetLeft <= LedgeRight + PastLedgeDistance)
                {
                    continue;
                }

                // 발이 발판을 완전히 벗어났다. 이전 시뮬레이션 단계의 접점이 남아 있어도 공중 점프를 새로 시작하면 안 된다.
                bodyCollider.GetContacts(contacts);
                sawStaleContact = contacts.Count > 0;
                QueueJump();
                yield return new WaitForFixedUpdate();
                Assert.IsFalse(IsGrounded(), $"발판 끝을 지난 뒤에는 접지가 아니어야 한다. 발 왼쪽 {feetLeft:F3}");
                Assert.LessOrEqual(body.linearVelocityY, 0f, "걸어서 떨어진 러너는 공중 점프를 새로 시작하면 안 된다.");
                Assert.AreEqual(0, GetJumpsUsed(), "걸어서 떨어진 러너는 점프 횟수를 쓰지 않아야 한다.");
                Debug.Log($"GroundContactTests ledgeCreatedFirst={ledgeCreatedFirst}: stale contact after ledge={sawStaleContact}");
                yield break;
            }

            Assert.Fail("러너가 발판 끝을 지나지 못했다.");
        }

        [UnityTest]
        public IEnumerator GroundedSwampAndPickups_MultiplyRefreshAndClearWhenJumpingOrExpiring()
        {
#if UNITY_EDITOR
            PhysicsMaterial2D surface = UnityEditor.AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(
                "Assets/MovementPrototype/RunnerSurface.physicsMaterial2D");
            Assert.IsNotNull(surface);
            // 전체 Play Mode 테스트에서 열려 있는 프로토타입의 충돌체를 피한다.
            const float courseStart = -100f;
            CreateSolidBox("Floor", new Vector2(courseStart + 8f, -0.5f), new Vector2(40f, 1f)).sharedMaterial = surface;
            CreateRunner(new Vector2(courseStart, 0.01f), RunSpeed);
            bodyCollider.sharedMaterial = surface;
            RunnerType.GetMethod("AddIntakeSwamp", InstanceMembers).Invoke(runner, new object[]
            {
                new Bounds(new Vector2(courseStart + 14f, -0.5f), new Vector2(24f, 1f))
            });
            BoxCollider2D firstShoe = PlaceSpeedShoe(courseStart + 1f);
            BoxCollider2D secondShoe = PlaceSpeedShoe(courseStart + 4f);

            yield return WaitFor(() => !firstShoe.enabled, "마른 길에서 첫 신발을 한 번 획득한다.");
            yield return new WaitForFixedUpdate();
            AssertSpeed(1.2f);
            Assert.IsFalse(RunnerProperty<bool>("IsInSwamp"));
            Assert.That(RunnerProperty<float>("SpeedBoostFraction"), Is.GreaterThan(0.95f));

            yield return WaitFor(() => RunnerProperty<bool>("IsInSwamp"), "발이 늪 바닥에 닿는다.");
            AssertSpeed(0.84f);
            float remainingBeforeRefresh = RunnerProperty<float>("SpeedBoostFraction");

            yield return WaitFor(() => !secondShoe.enabled, "효과가 남아 있는 동안 두 번째 신발을 획득한다.");
            Assert.That(RunnerProperty<float>("SpeedBoostFraction"), Is.GreaterThan(remainingBeforeRefresh));
            yield return new WaitForFixedUpdate();
            AssertSpeed(0.84f);

            QueueJump();
            yield return new WaitForFixedUpdate();
            Assert.That(body.linearVelocityY, Is.GreaterThan(8f));
            Assert.IsFalse(RunnerProperty<bool>("IsInSwamp"));
            AssertSpeed(1.2f);

            yield return WaitFor(() => RunnerProperty<bool>("IsInSwamp"), "늪 바닥에 다시 착지한다.");
            AssertSpeed(0.84f);
            yield return WaitFor(() => RunnerProperty<float>("SpeedBoostFraction") == 0f, "신발 효과 시간이 끝난다.");
            yield return new WaitForFixedUpdate();
            AssertSpeed(0.7f);
#else
            Assert.Ignore("입력 액션 에셋은 에디터에서만 불러올 수 있다.");
            yield break;
#endif
        }

        private BoxCollider2D PlaceSpeedShoe(float x)
        {
            BoxCollider2D trigger = CreateSolidBox("Speed Shoe", new Vector2(x, 0.5f), new Vector2(0.4f, 0.5f));
            trigger.isTrigger = true;
            Component shoe = trigger.gameObject.AddComponent(SpeedShoeType);
            SpeedShoeType.GetMethod("Configure", InstanceMembers).Invoke(shoe, new object[] { runner, null });
            return trigger;
        }

        private static IEnumerator WaitFor(Func<bool> condition, string failure)
        {
            for (int step = 0; step < 100; step++)
            {
                if (condition())
                {
                    yield break;
                }

                yield return new WaitForFixedUpdate();
            }

            Assert.Fail(failure);
        }

        private void AssertSpeed(float multiplier)
        {
            Assert.That(body.linearVelocityX, Is.EqualTo(RunSpeed * multiplier).Within(0.04f));
        }

        private T RunnerProperty<T>(string name)
        {
            return (T)RunnerType.GetProperty(name, InstanceMembers).GetValue(runner);
        }

        private IEnumerator WaitUntilGrounded()
        {
            const int maxPhysicsSteps = 50;
            int groundedSteps = 0;
            for (int step = 0; step < maxPhysicsSteps && groundedSteps < 3; step++)
            {
                yield return new WaitForFixedUpdate();
                groundedSteps = IsGrounded() ? groundedSteps + 1 : 0;
            }

            Assert.AreEqual(3, groundedSteps,
                $"정지한 러너가 {maxPhysicsSteps}회 물리 업데이트 안에 접지로 판정돼야 한다. 발 {body.position.y:F4}, 수직 속도 {body.linearVelocityY:F4}, {DescribeContacts()}");
        }

        private string DescribeContacts()
        {
            bodyCollider.GetContacts(contacts);
            Bounds bounds = bodyCollider.bounds;
            var parts = new List<string> { $"러너 x {bounds.min.x:F3}..{bounds.max.x:F3}, 접점 {contacts.Count}개" };
            foreach (ContactPoint2D contact in contacts)
            {
                parts.Add($"({contact.point.x:F3}, {contact.point.y:F3}) 법선 {contact.normal}");
            }

            return string.Join(", ", parts);
        }

        private void CreateRunner(Vector2 position, float runSpeed)
        {
            GameObject inputObject = Spawn("Input", active: false);
            input = inputObject.AddComponent(InputType);
            SetField(input, "actions", LoadActions());
            inputObject.SetActive(true);

            GameObject runnerObject = Spawn("Runner", active: false);
            runnerObject.transform.position = position;
            body = runnerObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 2.5f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            bodyCollider = runnerObject.AddComponent<BoxCollider2D>();
            bodyCollider.size = new Vector2(0.72f, StandingHeight);
            runnerObject.AddComponent<SpriteRenderer>();
            runner = runnerObject.AddComponent(RunnerType);
            SetField(runner, "input", input);
            SetField(runner, "runSpeed", runSpeed);
            runnerObject.SetActive(true);
        }

        private BoxCollider2D CreateSolidBox(string name, Vector2 position, Vector2 size)
        {
            GameObject box = Spawn(name, active: true);
            box.transform.position = position;
            BoxCollider2D collider = box.AddComponent<BoxCollider2D>();
            collider.size = size;
            return collider;
        }

        private GameObject Spawn(string name, bool active)
        {
            GameObject spawned = new(name);
            spawned.SetActive(active);
            spawnedObjects.Add(spawned);
            return spawned;
        }

        private void QueueJump()
        {
            MethodInfo method = InputType.GetMethod("QueueJump", InstanceMembers);
            Assert.IsNotNull(method, "PrototypeInput.QueueJump 메서드를 찾아야 한다.");
            method.Invoke(input, null);
        }

        private bool IsGrounded()
        {
            return (bool)GetField(RunnerType, "isGrounded").GetValue(runner);
        }

        private int GetJumpsUsed()
        {
            return (int)GetField(RunnerType, "jumpsUsed").GetValue(runner);
        }

        private static InputActionAsset LoadActions()
        {
#if UNITY_EDITOR
            InputActionAsset actions = UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
            Assert.IsNotNull(actions, $"{ActionsPath}를 불러와야 한다.");
            return actions;
#else
            Assert.Ignore("입력 액션 에셋은 에디터에서만 불러올 수 있다.");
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

        private static void SetField(Component target, string fieldName, object value)
        {
            GetField(target.GetType(), fieldName).SetValue(target, value);
        }
    }
}
