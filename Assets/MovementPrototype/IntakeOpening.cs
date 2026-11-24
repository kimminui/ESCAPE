using System;
using System.Collections;
using UnityEngine;

namespace Escape.MovementPrototype
{
    /// <summary>
    /// 새 플레이를 시작할 때 야영지 오프닝을 약 13초 동안 재생하고, 주인공의 첫발에서 같은 씬과 카메라로 추격을 시작한다.
    /// 연출 동안 자동 전진과 포획은 잠겨 있고 추격 HUD는 숨겨진다. 첫발에서 연출용 인물을 실제 러너와 몬스터로 바꾼다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IntakeOpening : MonoBehaviour
    {
        [Header("Game")]
        [SerializeField] private PrototypeRunner runner;
        [SerializeField] private PrototypePursuer pursuer;
        [SerializeField] private PrototypeCamera followCamera;
        [SerializeField] private ChaseRunSession session;
        [SerializeField] private CanvasGroup chaseHud;
        [Tooltip("연출 동안 화면 중심을 러너 기준으로 둘 수평 거리. 모닥불이 화면 중앙에 오게 한다.")]
        [SerializeField] private float openingLookAhead = -2.6f;
        [Tooltip("켜면 오프닝 없이 곧바로 추격을 시작한다. 테스트와 반복 확인용이다.")]
        [SerializeField] private bool skipOpening;

        [Header("Actors")]
        [SerializeField] private SpriteLoop hero;
        [SerializeField] private SpriteLoop friend;
        [SerializeField] private SpriteLoop monster;
        [SerializeField] private SpriteRenderer monsterEyes;
        [SerializeField] private Transform bush;
        [SerializeField] private Transform hat;
        [SerializeField] private SpriteLoop embers;
        [SerializeField] private Transform campfire;

        [Header("Frames")]
        [SerializeField] private Sprite[] heroSit = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] heroStartle = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] heroStand = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] friendSit = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] friendStartle = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] monsterLurk = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] monsterLeap = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] emberBurst = Array.Empty<Sprite>();

        [Header("Sound")]
        [SerializeField] private AudioSource ambience;
        [SerializeField] private AudioSource chaseMusic;
        [SerializeField] private AudioSource effects;
        [SerializeField] private AudioClip rustleClip;
        [SerializeField] private AudioClip roarClip;

        private SpriteRenderer runnerRenderer;
        private SpriteRenderer pursuerRenderer;
        private bool handedOff;

        /// <summary>첫발로 추격이 시작됐는지 나타낸다.</summary>
        public bool HasHandedOff => handedOff;

        private void Awake()
        {
            runnerRenderer = runner.GetComponent<SpriteRenderer>();
            pursuerRenderer = pursuer.GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            hat.gameObject.SetActive(false);
            embers.gameObject.SetActive(false);
            monsterEyes.enabled = false;
            if (skipOpening)
            {
                hero.gameObject.SetActive(false);
                friend.gameObject.SetActive(false);
                monster.gameObject.SetActive(false);
                HandOff(immediateCamera: true);
                return;
            }

            runnerRenderer.enabled = false;
            pursuerRenderer.enabled = false;
            chaseHud.alpha = 0f;
            chaseHud.interactable = false;
            chaseHud.blocksRaycasts = false;
            followCamera.SetLookAhead(openingLookAhead, true);
            StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            // 0-4 s: camp. The hero sits right of the fire facing it; the friend sits left facing the hero.
            SetFacing(hero, left: true);
            SetFacing(friend, left: false);
            hero.Play(heroSit, 3f, true);
            friend.Play(friendSit, 3f, true);
            monster.gameObject.SetActive(false);
            if (ambience != null)
            {
                ambience.Play();
            }

            yield return new WaitForSeconds(4f);

            // 4-8 s: the forest goes quiet, the bush on the left shakes and eyes show at the edge of the light.
            StartCoroutine(FadeVolume(ambience, 0.3f, 1.2f));
            PlayEffect(rustleClip);
            yield return Shake(bush, 1.2f, 0.12f);
            PlayEffect(rustleClip);
            monster.gameObject.SetActive(true);
            SetFacing(monster, left: false);
            monster.Play(monsterLurk, 6f, false);
            SpriteRenderer monsterBody = monster.GetComponent<SpriteRenderer>();
            monsterBody.color = new Color(0.08f, 0.06f, 0.1f, 0f);
            monsterEyes.enabled = true;
            StartCoroutine(Shake(bush, 1.0f, 0.08f));
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f)
            {
                monsterBody.color = new Color(0.08f, 0.06f, 0.1f, t);
                monsterEyes.color = new Color(1f, 1f, 1f, t);
                yield return null;
            }

            SetFacing(friend, left: true);
            hero.Play(heroStartle, 6f, false);
            friend.Play(friendStartle, 6f, false);
            yield return new WaitForSeconds(0.8f);

            // 8-11 s: the monster bursts out, embers fly, the friend vanishes and only the blue hat drops by the fire.
            PlayEffect(roarClip);
            monsterEyes.enabled = false;
            monsterBody.color = Color.white;
            monster.Play(monsterLeap, 12f, true);
            embers.gameObject.SetActive(true);
            embers.Play(emberBurst, 12f, false);
            Vector3 from = monster.transform.position;
            Vector3 to = new(friend.transform.position.x - 0.4f, from.y, from.z);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
            {
                monster.transform.position = Vector3.Lerp(from, to, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 1.2f);
                yield return null;
            }

            monster.transform.position = to;
            Vector3 hatStart = friend.transform.position + new Vector3(0.2f, 1.2f, 0f);
            friend.gameObject.SetActive(false);
            hat.gameObject.SetActive(true);
            Vector3 hatEnd = new(campfire.position.x - 1.1f, campfire.position.y, hatStart.z);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
            {
                hat.position = Vector3.Lerp(hatStart, hatEnd, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.6f);
                hat.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 345f, t));
                yield return null;
            }

            // The brim rests on the ground with a slight tilt so the hat reads as dropped, not worn.
            hat.position = hatEnd;
            hat.rotation = Quaternion.Euler(0f, 0f, -15f);
            monster.Play(monsterLurk, 8f, false);
            yield return new WaitForSeconds(1.6f);

            // 11-13 s: the hero gets up and takes the first step to the right; the monster follows out of the camp.
            SetFacing(hero, left: false);
            hero.Play(heroStand, 6f, false);
            yield return new WaitForSeconds(heroStand.Length / 6f + 0.25f);
            HandOff(immediateCamera: false);
        }

        private void HandOff(bool immediateCamera)
        {
            if (handedOff)
            {
                return;
            }

            handedOff = true;
            Vector2 runnerFeet = runner.transform.position;
            Vector2 pursuerFeet = monster.gameObject.activeSelf ? (Vector2)monster.transform.position : pursuer.transform.position;
            hero.gameObject.SetActive(false);
            monster.gameObject.SetActive(false);
            runnerRenderer.enabled = true;
            pursuerRenderer.enabled = true;
            pursuer.Restart(pursuerFeet);
            runner.StartRun();
            session.SetChaseStart(runnerFeet, pursuerFeet);
            followCamera.SetLookAhead(followCamera.DefaultLookAhead, immediateCamera);
            if (chaseMusic != null)
            {
                chaseMusic.Play();
            }

            StartCoroutine(FadeVolume(ambience, 0f, 1.5f));
            StartCoroutine(ShowHud(immediateCamera ? 0f : 0.6f));
        }

        private IEnumerator ShowHud(float duration)
        {
            chaseHud.interactable = true;
            chaseHud.blocksRaycasts = true;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                chaseHud.alpha = t / duration;
                yield return null;
            }

            chaseHud.alpha = 1f;
        }

        private static IEnumerator FadeVolume(AudioSource source, float target, float duration)
        {
            if (source == null)
            {
                yield break;
            }

            float start = source.volume;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                source.volume = Mathf.Lerp(start, target, t / duration);
                yield return null;
            }

            source.volume = target;
            if (target <= 0f)
            {
                source.Stop();
            }
        }

        private static IEnumerator Shake(Transform target, float duration, float amplitude)
        {
            Vector3 rest = target.localPosition;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float offset = Mathf.Sin(t * 40f) * amplitude * (1f - t / duration);
                target.localPosition = rest + new Vector3(offset, Mathf.Abs(offset) * 0.3f, 0f);
                yield return null;
            }

            target.localPosition = rest;
        }

        private void PlayEffect(AudioClip clip)
        {
            if (effects != null && clip != null)
            {
                effects.PlayOneShot(clip);
            }
        }

        private static void SetFacing(SpriteLoop actor, bool left)
        {
            actor.GetComponent<SpriteRenderer>().flipX = left;
        }
    }
}
