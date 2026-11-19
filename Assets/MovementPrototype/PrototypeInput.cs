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
        private bool focused = true;
        private bool paused;

        private bool CanReadInput => isActiveAndEnabled && focused && !paused;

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
            slideButtonHeld = held && CanReadInput;
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            QueueJump();
        }

        private void OnCrouchPerformed(InputAction.CallbackContext context)
        {
            crouchHeld = CanReadInput;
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
        }
    }
}
