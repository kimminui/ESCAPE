using UnityEngine;

namespace Escape.MovementPrototype
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer), typeof(AudioSource))]
    public sealed class IntakeSpeedShoe : MonoBehaviour
    {
        private BoxCollider2D pickupTrigger;
        private SpriteRenderer spriteRenderer;
        private AudioSource pickupAudio;
        private PrototypeRunner runner;

        private void Awake()
        {
            pickupTrigger = GetComponent<BoxCollider2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            pickupAudio = GetComponent<AudioSource>();
            pickupAudio.playOnAwake = false;
        }

        /// <summary>Intake 코스를 만들 때 신발을 획득할 러너와 획득음을 연결한다.</summary>
        /// <param name="target">신발에 닿았을 때 속도 효과를 받을 러너.</param>
        /// <param name="pickupClip">획득 시 한 번 재생할 소리.</param>
        internal void Configure(PrototypeRunner target, AudioClip pickupClip)
        {
            runner = target;
            pickupAudio.clip = pickupClip;
            pickupAudio.volume = 0.65f;
        }

        /// <summary>신발이 생기는 지점부터 다시 달릴 때 획득 판정과 그림을 복구한다.</summary>
        internal void Restore()
        {
            pickupAudio.Stop();
            pickupTrigger.enabled = true;
            spriteRenderer.enabled = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!pickupTrigger.enabled || !other.TryGetComponent(out PrototypeRunner target) ||
                target != runner || !runner.TryCollectIntakeSpeedShoe())
            {
                return;
            }

            pickupTrigger.enabled = false;
            spriteRenderer.enabled = false;
            if (pickupAudio.clip != null)
            {
                pickupAudio.Play();
            }
        }
    }
}
