using System.Collections;
using UnityEngine;
using UnityEngine.Playables;

namespace Escape.MovementPrototype
{
    /// <summary>
    /// 새 플레이를 시작할 때 야영지 오프닝 Timeline을 재생하고, 끝 프레임인 주인공의 첫발에서 같은 씬과 카메라로 추격을 시작한다.
    /// 인물의 동작·등장·소리는 Timeline이 맡고, 이 컴포넌트는 연출 동안 자동 전진·포획·HUD를 잠그고 첫발에서 한 번 인계한다.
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
        [Tooltip("켜면 오프닝 없이 곧바로 추격을 시작한다. 반복 확인용이다.")]
        [SerializeField] private bool skipOpening;

        [Header("Timeline")]
        [Tooltip("야영 → 인기척 → 습격 → 첫발을 담은 오프닝. 끝 프레임을 유지하도록 Wrap Mode는 Hold로 둔다.")]
        [SerializeField] private PlayableDirector director;
        [Tooltip("첫발에서 실제 러너로 바뀌는 연출용 주인공.")]
        [SerializeField] private GameObject heroActor;
        [Tooltip("첫발에서 실제 몬스터로 바뀌는 연출용 몬스터. 이 위치에서 몬스터가 추격을 시작한다.")]
        [SerializeField] private Transform monsterActor;

        [Header("Sound")]
        [SerializeField] private AudioSource ambience;
        [SerializeField] private AudioSource chaseMusic;
        [Tooltip("인기척이 시작되면 숲 소리가 잠잠해지는 시각(초)과 그때의 음량.")]
        [SerializeField, Min(0f)] private float hushAt = 4f;
        [SerializeField, Range(0f, 1f)] private float hushedVolume = 0.3f;

        private SpriteRenderer runnerRenderer;
        private SpriteRenderer pursuerRenderer;
        private float ambienceVolume;
        private bool handedOff;

        /// <summary>첫발로 추격이 시작됐는지 나타낸다.</summary>
        public bool HasHandedOff => handedOff;

        private void Awake()
        {
            runnerRenderer = runner.GetComponent<SpriteRenderer>();
            pursuerRenderer = pursuer.GetComponent<SpriteRenderer>();
            ambienceVolume = ambience != null ? ambience.volume : 0f;
        }

        private void Start()
        {
            if (skipOpening)
            {
                director.Stop();
                heroActor.SetActive(false);
                monsterActor.gameObject.SetActive(false);
                HandOff(immediateCamera: true);
                return;
            }

            runnerRenderer.enabled = false;
            pursuerRenderer.enabled = false;
            chaseHud.alpha = 0f;
            chaseHud.interactable = false;
            chaseHud.blocksRaycasts = false;
            followCamera.SetLookAhead(openingLookAhead, true);
            if (ambience != null)
            {
                ambience.Play();
            }

            director.extrapolationMode = DirectorWrapMode.Hold;
            director.time = 0d;
            director.Play();
        }

        private void Update()
        {
            if (handedOff)
            {
                return;
            }

            float time = (float)director.time;
            if (ambience != null)
            {
                // The forest goes quiet as the bush starts to move.
                ambience.volume = Mathf.Lerp(ambienceVolume, hushedVolume, Mathf.InverseLerp(hushAt, hushAt + 1.2f, time));
            }

            // Hold keeps the last frame on screen; reaching it is the hero's first step.
            if (director.state == PlayState.Playing && director.time >= director.duration - 1e-4)
            {
                HandOff(immediateCamera: false);
            }
        }

        private void HandOff(bool immediateCamera)
        {
            if (handedOff)
            {
                return;
            }

            handedOff = true;
            Vector2 runnerFeet = runner.transform.position;
            // The last frame already hides the actor, but its transform still marks where the monster landed.
            Vector2 pursuerFeet = monsterActor.position;
            // The Timeline keeps holding its last frame so the dropped hat and the campfire stay where they landed.
            // That frame already hides both actors; hiding them here also covers a skipped opening.
            heroActor.SetActive(false);
            monsterActor.gameObject.SetActive(false);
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

            StartCoroutine(FadeOut(ambience, 1.5f));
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

        private static IEnumerator FadeOut(AudioSource source, float duration)
        {
            if (source == null)
            {
                yield break;
            }

            float start = source.volume;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                source.volume = Mathf.Lerp(start, 0f, t / duration);
                yield return null;
            }

            source.Stop();
        }
    }
}
