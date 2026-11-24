using UnityEngine;

namespace Escape.MovementPrototype
{
    /// <summary>러너가 지나가면 한 번 활성화되어 이후 실패를 이 위치에서 다시 시작하게 한다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class ChaseCheckpoint : MonoBehaviour
    {
        [SerializeField] private ChaseRunSession session;
        [SerializeField] private SpriteRenderer marker;
        [SerializeField] private Sprite activeSprite;
        [SerializeField] private AudioSource soundSource;
        [SerializeField] private AudioClip activateClip;

        /// <summary>코스를 배치할 때 재시도 세션, 표시 그림과 활성화 소리를 지정한다.</summary>
        /// <param name="owner">재시작 위치를 기록할 세션.</param>
        /// <param name="markerRenderer">활성화되면 그림을 바꿀 표시.</param>
        /// <param name="active">활성화된 체크포인트 그림.</param>
        /// <param name="source">활성화 소리를 재생할 오디오 소스.</param>
        /// <param name="clip">활성화 소리.</param>
        internal void Configure(ChaseRunSession owner, SpriteRenderer markerRenderer, Sprite active, AudioSource source, AudioClip clip)
        {
            session = owner;
            marker = markerRenderer;
            activeSprite = active;
            soundSource = source;
            activateClip = clip;
        }

        /// <summary>재시작할 때 러너의 발이 놓일 월드 좌표.</summary>
        public Vector2 RespawnPoint => new(transform.position.x, transform.position.y);

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent(out PrototypeRunner runner) || runner.HasEnded || !session.ActivateCheckpoint(this))
            {
                return;
            }

            if (marker != null && activeSprite != null)
            {
                marker.sprite = activeSprite;
            }

            if (soundSource != null && activateClip != null)
            {
                soundSource.PlayOneShot(activateClip);
            }
        }
    }
}
