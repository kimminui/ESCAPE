using UnityEngine;

namespace Escape.MovementPrototype
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class SpeedShoePickup : MonoBehaviour
    {
        [Tooltip("획득한 러너의 기본 수평 속도에 곱할 배율.")]
        [SerializeField, Min(1f)] private float speedMultiplier = 1.2f;
        [Tooltip("효과를 유지할 시간(초). 효과 중에 다시 얻으면 이 시간으로 다시 채운다.")]
        [SerializeField, Min(0f)] private float duration = 1.5f;
        [SerializeField] private AudioSource soundSource;
        [SerializeField] private AudioClip pickupClip;

        private bool collected;

        /// <summary>신발이 이미 획득되어 월드에서 사라진 상태인지 나타낸다.</summary>
        public bool IsCollected => collected;

        /// <summary>코스를 배치할 때 획득음을 재생할 소스와 소리를 지정한다.</summary>
        /// <param name="source">획득음을 재생할 2D 오디오 소스.</param>
        /// <param name="clip">획득음.</param>
        internal void Configure(AudioSource source, AudioClip clip)
        {
            soundSource = source;
            pickupClip = clip;
        }

        /// <summary>재시도할 때 신발을 획득 전 상태로 되돌려 다시 보이게 한다.</summary>
        public void ResetPickup()
        {
            collected = false;
            gameObject.SetActive(true);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected || !other.TryGetComponent(out PrototypeRunner runner) || runner.HasEnded)
            {
                return;
            }

            collected = true;
            runner.ApplySpeedBoost(speedMultiplier, duration);
            if (soundSource != null && pickupClip != null)
            {
                soundSource.PlayOneShot(pickupClip);
            }

            gameObject.SetActive(false);
        }
    }
}
