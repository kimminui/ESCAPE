using System;
using System.Collections;
using UnityEngine;

namespace Escape.MovementPrototype
{
    /// <summary>
    /// 도시 골목 끝의 철문. 러너가 다가오면 문 안쪽에서 친구가 손짓하고, 러너가 문 안쪽 완료 영역에 들어와 완주가 확정되면
    /// 친구가 문을 닫고 재회 장면을 한 번 보여 준다. 먼저 포획됐다면 아무것도 하지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class ReunionGate : MonoBehaviour
    {
        [SerializeField] private PrototypeRunner runner;
        [SerializeField] private SpriteRenderer gateRenderer;
        [SerializeField] private Sprite closedSprite;
        [Tooltip("문을 닫은 뒤 켜서 몬스터가 문 밖에 멈추게 하는 충돌체.")]
        [SerializeField] private Collider2D gateBlocker;
        [SerializeField] private SpriteLoop friend;
        [SerializeField] private Sprite[] friendWaveSprites = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] friendCloseSprites = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] friendReunionSprites = Array.Empty<Sprite>();
        [SerializeField, Min(0f)] private float beckonDistance = 15f;
        [SerializeField] private GameObject endingBanner;
        [SerializeField, Min(0f)] private float bannerDelay = 1.4f;
        [SerializeField] private AudioSource soundSource;
        [SerializeField] private AudioClip closeClip;
        [SerializeField] private AudioSource chaseMusic;
        [SerializeField] private GameObject chaseHud;

        private bool beckoning;
        private bool finished;

        private void Start()
        {
            friend.gameObject.SetActive(false);
            if (gateBlocker != null)
            {
                gateBlocker.enabled = false;
            }
        }

        private void Update()
        {
            if (beckoning || finished || runner.HasEnded)
            {
                return;
            }

            if (transform.position.x - runner.transform.position.x <= beckonDistance)
            {
                beckoning = true;
                friend.gameObject.SetActive(true);
                friend.Play(friendWaveSprites, 8f, true);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (finished || !other.TryGetComponent(out PrototypeRunner target) || target != runner || !runner.TryFinish())
            {
                return;
            }

            finished = true;
            StartCoroutine(PlayReunion());
        }

        private IEnumerator PlayReunion()
        {
            friend.gameObject.SetActive(true);
            friend.Play(friendCloseSprites, 10f, false);
            if (chaseHud != null)
            {
                chaseHud.SetActive(false);
            }

            yield return new WaitForSeconds(0.35f);
            gateRenderer.sprite = closedSprite;
            if (gateBlocker != null)
            {
                gateBlocker.enabled = true;
            }

            if (soundSource != null && closeClip != null)
            {
                soundSource.PlayOneShot(closeClip);
            }

            if (chaseMusic != null)
            {
                // The footsteps stop at the gate; the chase music fades with them instead of cutting out.
                float startVolume = chaseMusic.volume;
                for (float t = 0f; t < 1f; t += Time.deltaTime)
                {
                    chaseMusic.volume = startVolume * (1f - t);
                    yield return null;
                }

                chaseMusic.Stop();
            }

            friend.Play(friendReunionSprites, 4f, true);
            yield return new WaitForSeconds(bannerDelay);
            endingBanner.SetActive(true);
        }
    }
}
