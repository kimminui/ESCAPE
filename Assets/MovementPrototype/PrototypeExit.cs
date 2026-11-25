using UnityEngine;

namespace Escape.MovementPrototype
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
    public sealed class PrototypeExit : MonoBehaviour
    {
        [SerializeField] private Sprite openSprite;
        [SerializeField] private GameObject completionBanner;

        private SpriteRenderer spriteRenderer;
        private bool isIntakeFinish;

        /// <summary>같은 출구 판정을 Intake의 월드 엔딩에 연결한다.</summary>
        internal void UseIntakeFinish()
        {
            isIntakeFinish = true;
        }

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out PrototypeRunner runner) && runner.TryFinish())
            {
                if (!isIntakeFinish)
                {
                    spriteRenderer.sprite = openSprite;
                    completionBanner.SetActive(true);
                }
            }
        }
    }
}
