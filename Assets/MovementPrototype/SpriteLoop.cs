using System;
using UnityEngine;

namespace Escape.MovementPrototype
{
    /// <summary>스프라이트 시트의 프레임을 순서대로 재생한다. 반복하지 않으면 마지막 프레임에서 멈춘다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteLoop : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames = Array.Empty<Sprite>();
        [SerializeField, Min(0.01f)] private float framesPerSecond = 8f;
        [SerializeField] private bool loop = true;

        private SpriteRenderer spriteRenderer;
        private float startedAt;

        /// <summary>처음 프레임부터 다시 재생한다.</summary>
        /// <param name="newFrames">재생할 프레임. <c>null</c>이면 지금 프레임을 그대로 쓴다.</param>
        /// <param name="fps">초당 프레임 수. 0 이하이면 지금 값을 그대로 쓴다.</param>
        /// <param name="repeat">마지막 프레임 뒤에 처음으로 돌아갈지 여부.</param>
        public void Play(Sprite[] newFrames = null, float fps = 0f, bool repeat = true)
        {
            if (newFrames != null)
            {
                frames = newFrames;
            }

            if (fps > 0f)
            {
                framesPerSecond = fps;
            }

            loop = repeat;
            startedAt = Time.time;
            Apply();
        }

        /// <summary>재생을 시작하지 않고 프레임과 재생 설정만 바꾼다.</summary>
        /// <param name="newFrames">재생할 프레임.</param>
        /// <param name="fps">초당 프레임 수.</param>
        /// <param name="repeat">마지막 프레임 뒤에 처음으로 돌아갈지 여부.</param>
        internal void Configure(Sprite[] newFrames, float fps, bool repeat)
        {
            frames = newFrames;
            framesPerSecond = fps;
            loop = repeat;
        }

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            startedAt = Time.time;
        }

        private void LateUpdate()
        {
            Apply();
        }

        private void Apply()
        {
            if (frames.Length == 0 || spriteRenderer == null)
            {
                return;
            }

            int frame = Mathf.FloorToInt((Time.time - startedAt) * framesPerSecond);
            frame = loop ? frame % frames.Length : Mathf.Min(frame, frames.Length - 1);
            spriteRenderer.sprite = frames[frame];
        }
    }
}
