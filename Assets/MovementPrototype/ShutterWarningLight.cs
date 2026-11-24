using UnityEngine;

namespace Escape.MovementPrototype
{
    /// <summary>러너가 셔터에 다가올수록 빠르게 깜박여 슬라이드할 때를 먼저 알린다. 지나가면 꺼진다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ShutterWarningLight : MonoBehaviour
    {
        [SerializeField] private PrototypeRunner runner;
        [SerializeField] private Sprite offSprite;
        [SerializeField] private Sprite onSprite;
        [SerializeField, Min(0f)] private float warnDistance = 10f;
        [SerializeField, Min(0f)] private float slowBlinkRate = 3f;
        [SerializeField, Min(0f)] private float fastBlinkRate = 12f;

        private SpriteRenderer spriteRenderer;

        /// <summary>코스를 배치할 때 거리를 잴 러너와 경고등 그림을 지정한다.</summary>
        /// <param name="target">다가오는 거리를 잴 러너.</param>
        /// <param name="off">꺼진 경고등 그림.</param>
        /// <param name="on">켜진 경고등 그림.</param>
        internal void Configure(PrototypeRunner target, Sprite off, Sprite on)
        {
            runner = target;
            offSprite = off;
            onSprite = on;
        }

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            float distance = transform.position.x - runner.transform.position.x;
            bool lit = false;
            if (!runner.HasEnded && distance > 0f && distance < warnDistance)
            {
                float closeness = 1f - distance / warnDistance;
                float rate = Mathf.Lerp(slowBlinkRate, fastBlinkRate, closeness);
                lit = Mathf.Repeat(Time.time * rate, 1f) < 0.5f;
            }

            spriteRenderer.sprite = lit ? onSprite : offSprite;
        }
    }
}
