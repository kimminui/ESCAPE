using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Escape.MovementPrototype
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class HoldControlButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private enum Control
        {
            Jump,
            Slide
        }

        [SerializeField] private PrototypeInput input = null;
        [SerializeField] private Control control = Control.Jump;
        [SerializeField] private Sprite normalSprite = null;
        [SerializeField] private Sprite pressedSprite = null;

        private readonly HashSet<int> heldPointers = new();
        private Image image;

        private void Awake()
        {
            image = GetComponent<Image>();
            image.sprite = normalSprite;
        }

        /// <summary>새 기본 포인터가 화면 버튼을 누르면 연결된 동작을 시작한다.</summary>
        /// <param name="eventData">UI 이벤트 시스템이 전달한 포인터 누름 데이터.</param>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left ||
                !heldPointers.Add(eventData.pointerId))
            {
                return;
            }

            image.overrideSprite = pressedSprite;

            if (control == Control.Jump)
            {
                input.QueueJump();
            }
            else
            {
                input.SetSlideButtonHeld(true);
            }
        }

        /// <summary>누르고 있던 마지막 포인터가 해제되거나 취소되면 버튼을 놓는다.</summary>
        /// <param name="eventData">UI 이벤트 시스템이 전달한 포인터 해제 데이터.</param>
        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left &&
                heldPointers.Remove(eventData.pointerId) && heldPointers.Count == 0)
            {
                ReleaseButton();
            }
        }

        private void OnDisable()
        {
            ReleaseButton();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ReleaseButton();
            }
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
            {
                ReleaseButton();
            }
        }

        private void ReleaseButton()
        {
            heldPointers.Clear();
            image.overrideSprite = null;

            if (control == Control.Slide)
            {
                input.SetSlideButtonHeld(false);
            }
        }
    }
}
