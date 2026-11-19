using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Escape.MovementPrototype.Tests
{
    /// <summary>
    /// 가상 키보드와 화면 버튼 호출로 슬라이드·점프 입력이 물리 업데이트에 반영되는 시점을 확인한다.
    /// 프로토타입 스크립트는 Assembly-CSharp에 있어 테스트 어셈블리에서 직접 참조할 수 없으므로 리플렉션으로 다룬다.
    /// </summary>
    public sealed class SlideInputTests : InputTestFixture
    {
        private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string ActionsPath = "Assets/InputSystem_Actions.inputactions";
        private const float StandingHeight = 1.35f;
        private const float SlideHeight = 0.75f;
        private const float JumpSpeed = 9.4f;
        private const float HeightTolerance = 0.001f;

        private static readonly Type InputType = FindPrototypeType("PrototypeInput");
        private static readonly Type RunnerType = FindPrototypeType("PrototypeRunner");
        private static readonly Type ButtonType = FindPrototypeType("HoldControlButton");

        private readonly List<GameObject> spawnedObjects = new();
        private Keyboard keyboard;
        private Component input;
        private Component runner;
        private Rigidbody2D body;
        private BoxCollider2D bodyCollider;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();

            CreateSolidBox("Ground", new Vector2(0f, -0.5f), new Vector2(20f, 1f));

            GameObject inputObject = Spawn("Input", active: false);
            input = inputObject.AddComponent(InputType);
            SetField(input, "actions", LoadActions());
            inputObject.SetActive(true);

            GameObject runnerObject = Spawn("Runner", active: false);
            body = runnerObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 2.5f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            bodyCollider = runnerObject.AddComponent<BoxCollider2D>();
            bodyCollider.size = new Vector2(0.72f, StandingHeight);
            runnerObject.AddComponent<SpriteRenderer>();
            runner = runnerObject.AddComponent(RunnerType);
            SetField(runner, "input", input);
            // 제자리에서 판정하도록 자동 전진을 끈다.
            SetField(runner, "runSpeed", 0f);
            runnerObject.SetActive(true);
        }

        public override void TearDown()
        {
            // 입력 시스템을 되돌리기 전에 액션을 사용하는 오브젝트를 먼저 정리한다.
            // 물리 프록시 ID는 해제의 역순으로 재사용되므로, 역순으로 지워 다음 테스트도 지면이 러너보다 앞선 순서를 갖게 한다.
            // 순서가 뒤집히면 Box2D가 러너 면을 기준으로 접점을 만들어 PrototypeRunner의 지면 판정이 달라진다.
            for (int i = spawnedObjects.Count - 1; i >= 0; i--)
            {
                if (spawnedObjects[i] != null)
                {
                    Object.DestroyImmediate(spawnedObjects[i]);
                }
            }

            spawnedObjects.Clear();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator ShortKeyPressBetweenPhysicsSteps_SlidesOnceThenStands()
        {
            yield return SettleOnGround();

            Tap(keyboard.cKey);
            InputAction crouch = (InputAction)GetField(InputType, "crouch").GetValue(input);
            Assert.IsTrue(crouch.WasPressedThisFrame() && crouch.WasReleasedThisFrame(),
                "물리 업데이트 전에 같은 입력 업데이트에서 누름과 해제가 모두 처리돼야 한다.");

            yield return new WaitForFixedUpdate();
            AssertHeight(SlideHeight, "같은 입력 업데이트의 누름·해제가 다음 물리 업데이트에서 슬라이드로 반영돼야 한다.");

            yield return new WaitForFixedUpdate();
            AssertHeight(StandingHeight, "입력이 끝났으면 다음 물리 업데이트에서 기본 높이로 돌아와야 한다.");
        }

        [UnityTest]
        public IEnumerator HeldKey_KeepsSlideUntilReleased()
        {
            yield return SettleOnGround();

            Hold(keyboard.cKey);
            for (int i = 0; i < 10; i++)
            {
                yield return new WaitForFixedUpdate();
                AssertHeight(SlideHeight, "키를 누르는 동안 낮은 높이가 유지돼야 한다.");
            }

            Lift(keyboard.cKey);
            yield return new WaitForFixedUpdate();
            AssertHeight(StandingHeight, "키를 떼면 평지에서 일어서야 한다.");
        }

        [UnityTest]
        public IEnumerator HeldKey_DoesNotQueueRepeatedPresses()
        {
            yield return SettleOnGround();

            Hold(keyboard.cKey);
            yield return new WaitForFixedUpdate();

            for (int i = 0; i < 5; i++)
            {
                Assert.IsFalse(ConsumeSlidePress(), "지속 홀드가 새 슬라이드 누름을 반복해서 만들면 안 된다.");
                yield return new WaitForFixedUpdate();
            }

            Lift(keyboard.cKey);
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(ConsumeSlidePress(), "해제가 슬라이드 누름을 만들면 안 된다.");
        }

        [UnityTest]
        public IEnumerator ShortSlideButtonTap_SlidesOnceThenStands()
        {
            yield return SettleOnGround();
            Component button = CreateSlideButton();

            PressButton(button, pointerId: 1);
            ReleaseButton(button, pointerId: 1);

            yield return new WaitForFixedUpdate();
            AssertHeight(SlideHeight, "화면 버튼의 짧은 탭도 한 번의 슬라이드로 반영돼야 한다.");

            yield return new WaitForFixedUpdate();
            AssertHeight(StandingHeight, "탭이 끝났으면 기본 높이로 돌아와야 한다.");
        }

        [UnityTest]
        public IEnumerator HeldSlideButton_KeepsSlideUntilReleasedWithoutRepeatedPresses()
        {
            yield return SettleOnGround();
            Component button = CreateSlideButton();

            PressButton(button, pointerId: 1);
            yield return new WaitForFixedUpdate();

            // 같은 버튼에 손가락이 더해져도 새 누름으로 보관하지 않는다.
            PressButton(button, pointerId: 2);
            Assert.IsFalse(ConsumeSlidePress(), "이미 누른 버튼에 포인터가 더해져도 새 슬라이드 누름을 만들면 안 된다.");

            for (int i = 0; i < 5; i++)
            {
                yield return new WaitForFixedUpdate();
                AssertHeight(SlideHeight, "화면 버튼을 누르는 동안 낮은 높이가 유지돼야 한다.");
            }

            ReleaseButton(button, pointerId: 1);
            ReleaseButton(button, pointerId: 2);
            yield return new WaitForFixedUpdate();
            AssertHeight(StandingHeight, "마지막 포인터를 떼면 일어서야 한다.");
        }

        [UnityTest]
        public IEnumerator ReleaseUnderShutter_StandsOnlyAfterHeadroomClears()
        {
            yield return SettleOnGround();

            Hold(keyboard.cKey);
            yield return new WaitForFixedUpdate();
            AssertHeight(SlideHeight, "슬라이드가 시작돼야 한다.");

            // 슬라이드 높이보다 높고 기본 높이보다 낮은 셔터를 머리 위에 둔다.
            GameObject shutter = CreateSolidBox("Shutter", new Vector2(0f, 1.05f), new Vector2(4f, 0.3f));
            Lift(keyboard.cKey);

            for (int i = 0; i < 5; i++)
            {
                yield return new WaitForFixedUpdate();
                AssertHeight(SlideHeight, "셔터 아래에서는 입력을 떼도 일어서면 안 된다.");
            }

            Object.DestroyImmediate(shutter);
            yield return new WaitForFixedUpdate();
            AssertHeight(StandingHeight, "머리 위 공간이 생기면 일어서야 한다.");
        }

        [UnityTest]
        public IEnumerator ShortPressBeforeFocusLoss_IsNotAppliedLater()
        {
            yield return SettleOnGround();

            Tap(keyboard.cKey);
            Invoke(input, "OnApplicationFocus", false);
            Invoke(input, "OnApplicationFocus", true);

            yield return AssertStandsFor(3, "포커스를 잃기 전의 짧은 입력이 복귀 후 실행되면 안 된다.");
        }

        [UnityTest]
        public IEnumerator ShortPressBeforePause_IsNotAppliedLater()
        {
            yield return SettleOnGround();

            Tap(keyboard.cKey);
            Invoke(input, "OnApplicationPause", true);
            Invoke(input, "OnApplicationPause", false);

            yield return AssertStandsFor(3, "일시정지 전의 짧은 입력이 복귀 후 실행되면 안 된다.");
        }

        [UnityTest]
        public IEnumerator ShortPressBeforeInputDisabled_IsNotAppliedLater()
        {
            yield return SettleOnGround();

            Tap(keyboard.cKey);
            input.gameObject.SetActive(false);
            input.gameObject.SetActive(true);

            yield return AssertStandsFor(3, "입력이 비활성화되기 전의 짧은 입력이 다시 활성화된 뒤 실행되면 안 된다.");
        }

        [UnityTest]
        public IEnumerator ShortPressAfterRunEnded_IsDiscarded()
        {
            yield return SettleOnGround();
            Assert.IsTrue((bool)Invoke(runner, "TryFinish"), "주행을 완주 상태로 끝내야 한다.");

            Tap(keyboard.cKey);

            yield return AssertStandsFor(3, "주행이 끝난 뒤의 짧은 입력으로 슬라이드하면 안 된다.");
            Assert.IsFalse(ConsumeSlidePress(), "주행이 끝난 뒤의 짧은 입력이 대기 상태로 남으면 안 된다.");
        }

        [UnityTest]
        public IEnumerator JumpAndDoubleJump_StillWork()
        {
            yield return SettleOnGround();

            Tap(keyboard.spaceKey);
            yield return new WaitForFixedUpdate();
            Assert.Greater(body.linearVelocityY, JumpSpeed * 0.8f, "지면에서 점프해야 한다.");

            yield return WaitFixedUpdates(5);
            Tap(keyboard.spaceKey);
            yield return new WaitForFixedUpdate();
            Assert.Greater(body.linearVelocityY, JumpSpeed * 0.8f, "공중에서 2단 점프해야 한다.");

            yield return WaitFixedUpdates(5);
            float velocityBeforeThirdJump = body.linearVelocityY;
            Tap(keyboard.spaceKey);
            yield return new WaitForFixedUpdate();
            Assert.Less(body.linearVelocityY, velocityBeforeThirdJump, "세 번째 점프는 실행되면 안 된다.");
            AssertHeight(StandingHeight, "점프만 눌렀을 때 슬라이드하면 안 된다.");
        }

        [UnityTest]
        public IEnumerator JumpWhileSliding_IsStillIgnored()
        {
            yield return SettleOnGround();

            Hold(keyboard.cKey);
            yield return new WaitForFixedUpdate();

            Tap(keyboard.spaceKey);
            yield return new WaitForFixedUpdate();
            Assert.LessOrEqual(body.linearVelocityY, 0.01f, "슬라이드 중에는 기존처럼 점프하지 않아야 한다.");

            Lift(keyboard.cKey);
            yield return new WaitForFixedUpdate();
            AssertHeight(StandingHeight, "키를 떼면 일어서야 한다.");

            Tap(keyboard.spaceKey);
            yield return new WaitForFixedUpdate();
            Assert.Greater(body.linearVelocityY, JumpSpeed * 0.8f, "일어선 뒤에는 점프해야 한다.");
        }

        private IEnumerator SettleOnGround()
        {
            // 러너가 스스로 지면 접촉을 판정할 때까지 기다려 점프 조건을 테스트 시작 전에 맞춘다.
            const int maxPhysicsSteps = 50;
            int groundedSteps = 0;
            for (int step = 0; step < maxPhysicsSteps && groundedSteps < 3; step++)
            {
                yield return new WaitForFixedUpdate();
                groundedSteps = IsGrounded() ? groundedSteps + 1 : 0;
            }

            Assert.AreEqual(3, groundedSteps, $"테스트 시작 전 {maxPhysicsSteps}회 물리 업데이트 안에 러너가 지면에 서야 한다.");
            AssertHeight(StandingHeight, "테스트 시작 전에 러너가 서 있어야 한다.");
        }

        private bool IsGrounded()
        {
            return (bool)GetField(RunnerType, "isGrounded").GetValue(runner);
        }

        private IEnumerator AssertStandsFor(int physicsSteps, string message)
        {
            for (int i = 0; i < physicsSteps; i++)
            {
                yield return new WaitForFixedUpdate();
                AssertHeight(StandingHeight, message);
            }
        }

        private static IEnumerator WaitFixedUpdates(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return new WaitForFixedUpdate();
            }
        }

        /// <summary>누름과 해제를 같은 입력 업데이트에서 처리해 두 물리 업데이트 사이에 끝나는 짧은 입력을 만든다.</summary>
        private void Tap(ButtonControl button)
        {
            Press(button);
            Release(button);
            ProcessQueuedInput();
        }

        private void Hold(ButtonControl button)
        {
            Press(button);
            ProcessQueuedInput();
        }

        private void Lift(ButtonControl button)
        {
            Release(button);
            ProcessQueuedInput();
        }

        private static void ProcessQueuedInput()
        {
            // [UnityTest]에서 픽스처는 이벤트를 큐에만 넣으므로, 다음 물리 업데이트 전에 처리되도록 직접 갱신한다.
            InputSystem.Update();
        }

        private void AssertHeight(float expected, string message)
        {
            Assert.AreEqual(expected, bodyCollider.size.y, HeightTolerance, message);
        }

        private bool ConsumeSlidePress()
        {
            return (bool)Invoke(input, "ConsumeSlidePress");
        }

        private Component CreateSlideButton()
        {
            GameObject buttonObject = Spawn("Slide Button", active: false);
            buttonObject.AddComponent<Image>();
            Component button = buttonObject.AddComponent(ButtonType);
            SetField(button, "input", input);
            FieldInfo controlField = GetField(ButtonType, "control");
            controlField.SetValue(button, Enum.Parse(controlField.FieldType, "Slide"));
            buttonObject.SetActive(true);
            return button;
        }

        private static void PressButton(Component button, int pointerId)
        {
            ((IPointerDownHandler)button).OnPointerDown(CreatePointerEvent(pointerId));
        }

        private static void ReleaseButton(Component button, int pointerId)
        {
            ((IPointerUpHandler)button).OnPointerUp(CreatePointerEvent(pointerId));
        }

        private static PointerEventData CreatePointerEvent(int pointerId)
        {
            return new PointerEventData(null)
            {
                button = PointerEventData.InputButton.Left,
                pointerId = pointerId
            };
        }

        private GameObject CreateSolidBox(string name, Vector2 position, Vector2 size)
        {
            GameObject box = Spawn(name, active: true);
            box.transform.position = position;
            box.AddComponent<BoxCollider2D>().size = size;
            return box;
        }

        private GameObject Spawn(string name, bool active)
        {
            GameObject spawned = new(name);
            spawned.SetActive(active);
            spawnedObjects.Add(spawned);
            return spawned;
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

        private static object Invoke(Component target, string methodName, params object[] arguments)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, InstanceMembers);
            Assert.IsNotNull(method, $"{target.GetType().Name}.{methodName} 메서드를 찾아야 한다.");
            return method.Invoke(target, arguments);
        }
    }
}
