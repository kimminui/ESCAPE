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

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out PrototypeRunner runner) && runner.TryFinish())
            {
                spriteRenderer.sprite = openSprite;
                completionBanner.SetActive(true);
            }
        }
    }
}
