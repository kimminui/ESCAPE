using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace Escape.MovementPrototype
{
    [DisallowMultipleComponent]
    public sealed class PrototypeInput : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions = null;
        [SerializeField] private InputSystemUIInputModule uiInput;

        private InputActionAsset runtimeActions;
        private InputActionMap playerActions;
        private InputActionReference pointerPosition;
        private InputAction jump;
        private InputAction crouch;
        private int queuedJumpPresses;
        private bool crouchHeld;
        private bool slideButtonHeld;
        // 누름과 해제가 두 물리 업데이트 사이에 모두 처리돼도 슬라이드를 한 번 반영하도록 누른 사실을 보관한다.
        private bool slidePressPending;
        private bool focused = true;
        private bool paused;
        private bool runInputLocked;

        private bool CanReadInput => isActiveAndEnabled && focused && !paused && !runInputLocked;

        /// <summary>게임 조작이 활성화된 상태에서 키 또는 화면의 슬라이드 버튼을 누르는 중인지 나타낸다.</summary>
        public bool SlideHeld => CanReadInput && (crouchHeld || slideButtonHeld);

        private void Awake()
        {
            // 공용 에셋과 별도로 Player 액션의 활성화 상태를 관리한다.
            runtimeActions = Instantiate(actions);
            playerActions = runtimeActions.FindActionMap("Player", throwIfNotFound: true);
            jump = playerActions.FindAction("Jump", throwIfNotFound: true);
            crouch = playerActions.FindAction("Crouch", throwIfNotFound: true);
        }

        private void Start()
        {
            if (uiInput == null || uiInput.point?.action == null)
            {
                return;
            }

            // 새 UI 모듈이 정지해 있는 포인터의 현재 위치도 초기 입력으로 받게 한다.
            InputAction point = runtimeActions.FindAction(uiInput.point.action.id);
            if (point != null)
            {
                pointerPosition = InputActionReference.Create(point);
                uiInput.point = pointerPosition;
            }
        }

        private void OnEnable()
        {
            jump.performed += OnJumpPerformed;
            crouch.performed += OnCrouchPerformed;
            crouch.canceled += OnCrouchCanceled;
            playerActions.Enable();
        }

        private void OnDisable()
        {
            playerActions.Disable();
            jump.performed -= OnJumpPerformed;
            crouch.performed -= OnCrouchPerformed;
            crouch.canceled -= OnCrouchCanceled;
            ResetInput();
        }

        private void OnDestroy()
        {
            Destroy(pointerPosition);
            Destroy(runtimeActions);
        }

        /// <summary>물리 업데이트에서 처리할 수 있도록 대기 중인 점프 입력 한 건을 꺼낸다.</summary>
        /// <returns>입력이 활성 상태이고 꺼낸 점프 입력이 있으면 <c>true</c>.</returns>
        public bool ConsumeJump()
        {
            if (!CanReadInput || queuedJumpPresses == 0)
            {
                return false;
            }

            queuedJumpPresses--;
            return true;
        }

        /// <summary>
        /// 마지막 호출 이후 입력이 활성화된 상태에서 키 또는 화면 버튼으로 슬라이드를 새로 눌렀는지 꺼내고 대기 상태를 지운다.
        /// 물리 업데이트마다 한 번 호출해 짧은 누름을 <see cref="SlideHeld"/>와 함께 판정한다.
        /// </summary>
        /// <returns>입력이 활성 상태이고 대기 중인 슬라이드 누름이 있었으면 <c>true</c>.</returns>
        public bool ConsumeSlidePress()
        {
            bool pressed = slidePressPending && CanReadInput;
            slidePressPending = false;
            return pressed;
        }

        /// <summary>Intake가 조작을 넘기거나 주행을 멈출 때 입력 상태를 초기화하고 새 누름을 허용하거나 차단한다.</summary>
        /// <param name="locked">새 점프와 슬라이드를 차단하려면 <c>true</c>.</param>
        internal void SetRunInputLocked(bool locked)
        {
            ResetInput();
            runInputLocked = locked;
        }

        /// <summary>입력이 활성화된 동안 점프 버튼을 새로 눌렀을 때 입력 한 건을 저장한다.</summary>
        internal void QueueJump()
        {
            if (CanReadInput)
            {
                queuedJumpPresses++;
            }
        }

        /// <summary>화면 슬라이드 버튼을 누르거나 뗄 때 홀드 상태를 갱신한다.</summary>
        /// <param name="held">화면 버튼을 누른 포인터가 하나 이상 남아 있으면 <c>true</c>.</param>
        internal void SetSlideButtonHeld(bool held)
        {
            bool wasHeld = slideButtonHeld;
            slideButtonHeld = held && CanReadInput;

            // 다른 손가락이 더해져도 이미 누른 상태이면 새 누름으로 보관하지 않는다.
            if (slideButtonHeld && !wasHeld)
            {
                slidePressPending = true;
            }
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            QueueJump();
        }

        private void OnCrouchPerformed(InputAction.CallbackContext context)
        {
            crouchHeld = CanReadInput;
            if (crouchHeld)
            {
                slidePressPending = true;
            }
        }

        private void OnCrouchCanceled(InputAction.CallbackContext context)
        {
            crouchHeld = false;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            focused = hasFocus;
            if (!hasFocus)
            {
                ResetInput();
            }
        }

        private void OnApplicationPause(bool isPaused)
        {
            paused = isPaused;
            if (isPaused)
            {
                ResetInput();
            }
        }

        private void ResetInput()
        {
            queuedJumpPresses = 0;
            crouchHeld = false;
            slideButtonHeld = false;
            slidePressPending = false;
        }
    }
}
