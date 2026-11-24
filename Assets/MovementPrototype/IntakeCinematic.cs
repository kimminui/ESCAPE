using System;
using UnityEngine;
using UnityEngine.Playables;

namespace Escape.MovementPrototype
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayableDirector))]
    public sealed class IntakeCinematic : MonoBehaviour, INotificationReceiver
    {
        private const float ReunionDuration = 3.2f;
        private const float CampOffsetX = -4.7f;
        private const float SeatedOffsetX = -3.25f;
        private const float FriendOffsetX = -6.2f;
        private const float BushOffsetX = -9.35f;
        private const float MusicVolume = 0.40f;
        private const float GateCloseAt = 0.72f;
        private const float GateSealedAt = 1.32f;

        [SerializeField] private Material spriteMaterial;
        [SerializeField] private Sprite[] playerSeated;
        [SerializeField] private Sprite[] playerStartled;
        [SerializeField] private Sprite[] playerFirstStep;
        [SerializeField] private Sprite[] monsterReveal;
        [SerializeField] private Sprite[] friendCamp;
        [SerializeField] private Sprite[] friendReunion;
        [SerializeField] private Sprite[] campfire;
        [SerializeField] private Sprite[] embers;
        [SerializeField] private Sprite[] bush;
        [SerializeField] private Sprite hat;
        [SerializeField] private Sprite[] gate;
        [SerializeField] private AudioClip wind;
        [SerializeField] private AudioClip crackle;
        [SerializeField] private AudioClip branchSnap;
        [SerializeField] private AudioClip attackSound;
        [SerializeField] private AudioClip chaseMusic;
        [SerializeField] private AudioClip gateClose;
        [SerializeField] private AudioClip monsterSteps;

        private PlayableDirector director;
        private PrototypeRunner runner;
        private PrototypePursuer pursuer;
        private Rigidbody2D runnerBody;
        private Rigidbody2D pursuerBody;
        private SpriteRenderer runnerRenderer;
        private SpriteRenderer pursuerRenderer;
        private Camera chaseCamera;
        private Action beginChase;
        private Color runnerColor;
        private Vector2 runnerSpawn;
        private Vector2 pursuerSpawn;
        private Vector3 chaseCameraPosition;
        private float chaseCameraSize;
        private IntakeOpeningBeat beat;
        private float beatStart;
        private SpriteRenderer seatedFriend;
        private SpriteRenderer campfireRenderer;
        private SpriteRenderer emberRenderer;
        private SpriteRenderer bushRenderer;
        private SpriteRenderer hatRenderer;
        private SpriteRenderer gateRenderer;
        private SpriteRenderer waitingFriend;
        private AudioSource windSource;
        private AudioSource fireSource;
        private AudioSource musicSource;
        private AudioSource stepsSource;
        private AudioSource effectsSource;
        private float musicTarget;
        private bool openingPlayed;
        private Vector3 gatePosition;
        private float? reunionStart;
        private Action showResult;
        private bool gateStartedClosing;
        private bool gateSealed;

        private void Awake()
        {
            director = GetComponent<PlayableDirector>();
            windSource = AddSource(wind, true, .65f);
            fireSource = AddSource(crackle, true, .8f);
            musicSource = AddSource(chaseMusic, true, 0f);
            stepsSource = AddSource(monsterSteps, true, .45f);
            effectsSource = AddSource(null, false, 1f);
        }

        /// <summary>새 Intake에서 기존 러너, 괴물, 카메라로 오프닝을 한 번 시작한다.</summary>
        /// <param name="runner">주행 대기 상태이며 첫 주행 위치에 배치된 러너.</param>
        /// <param name="pursuer">첫 주행 위치에 배치된 추격자.</param>
        /// <param name="camera">오프닝 동안 게임플레이 추적이 중지된 씬의 카메라.</param>
        /// <param name="onFirstStep">첫발 연출을 마친 뒤 입력, 주행, 카메라 추적을 여는 콜백.</param>
        public void PlayOpening(PrototypeRunner runner, PrototypePursuer pursuer, Camera camera, Action onFirstStep)
        {
            if (openingPlayed)
            {
                return;
            }

            openingPlayed = true;
            this.runner = runner;
            this.pursuer = pursuer;
            chaseCamera = camera;
            beginChase = onFirstStep;
            runnerBody = runner.GetComponent<Rigidbody2D>();
            pursuerBody = pursuer.GetComponent<Rigidbody2D>();
            runnerRenderer = runner.GetComponent<SpriteRenderer>();
            pursuerRenderer = pursuer.GetComponent<SpriteRenderer>();
            runnerColor = runnerRenderer.color;
            runnerSpawn = runnerBody.position;
            pursuerSpawn = pursuerBody.position;
            chaseCameraPosition = chaseCamera.transform.position;
            chaseCameraSize = chaseCamera.orthographicSize;
            Vector3 ground = new(runnerSpawn.x, 0f, runner.transform.position.z);

            campfireRenderer = AddSprite("Campfire", ground + Vector3.right * CampOffsetX, 2, campfire[0]);
            emberRenderer = AddSprite("Campfire Embers", campfireRenderer.transform.position, 10, null);
            bushRenderer = AddSprite("Rustling Bush", ground + Vector3.right * BushOffsetX, 2, bush[1]);
            seatedFriend = AddSprite("Friend At Camp", ground + Vector3.right * FriendOffsetX, 7, friendCamp[0]);
            hatRenderer = AddSprite("Dropped Cap", ground + Vector3.right * (CampOffsetX - .7f), 3, hat);
            hatRenderer.enabled = false;

            runnerRenderer.flipX = true;
            runnerRenderer.color = new Color(1f, .85f, .72f);
            pursuerRenderer.enabled = false;
            windSource.Play();
            fireSource.Play();
            ApplyOpeningPose(0f);
            director.Play();
        }

        /// <summary>완료 트리거 앞의 철문과 안쪽에서 손짓할 친구를 같은 위치에 배치한다.</summary>
        /// <param name="gateFoot">열린 철문의 바닥 중심 월드 좌표.</param>
        public void SetGatePosition(Vector3 gateFoot)
        {
            gatePosition = gateFoot;
            gateRenderer = AddSprite("Iron Gate", gateFoot, 5, gate[0]);
            waitingFriend = AddSprite("Friend At Iron Gate", gateFoot + Vector3.right * 2.7f, 7, friendReunion[0]);
            waitingFriend.flipX = true;
        }

        /// <summary>완주가 확정되면 철문을 닫고 문 안쪽에서 재회하는 연출을 한 번 시작한다.</summary>
        /// <param name="onReunited">친구가 철문을 닫고 서로 돌아본 뒤 결과를 표시할 콜백.</param>
        public void PlayReunion(Action onReunited)
        {
            if (reunionStart.HasValue)
            {
                return;
            }

            reunionStart = Time.time;
            showResult = onReunited;
            stepsSource.Play();
        }

        /// <summary>주행 중 추격 음악을 재생하고 포획이나 철문 폐쇄 뒤에는 서서히 줄인다.</summary>
        /// <param name="active">주행을 시작하거나 재시도할 때는 <c>true</c>, 포획 뒤에는 <c>false</c>.</param>
        public void SetChaseMusic(bool active)
        {
            musicTarget = active ? MusicVolume : 0f;
            if (active && !musicSource.isPlaying)
            {
                musicSource.Play();
            }
        }

        void INotificationReceiver.OnNotify(Playable origin, INotification notification, object context)
        {
            if (beginChase == null || notification is not IntakeOpeningCue cue)
            {
                return;
            }

            beat = cue.Beat;
            beatStart = (float)cue.time;
            if (beat == IntakeOpeningBeat.Rustle)
            {
                windSource.volume = .04f;
                effectsSource.PlayOneShot(branchSnap, .74f);
            }
            else if (beat == IntakeOpeningBeat.Attack)
            {
                effectsSource.PlayOneShot(attackSound, .81f);
            }
            else if (beat == IntakeOpeningBeat.Escape)
            {
                SetChaseMusic(true);
                musicTarget = .15f;
            }
        }

        private void LateUpdate()
        {
            if (beginChase != null)
            {
                if (beat == IntakeOpeningBeat.Handoff)
                {
                    FinishOpening();
                }
                else
                {
                    ApplyOpeningPose((float)director.time - beatStart);
                }
            }

            if (campfireRenderer != null && campfireRenderer.isVisible)
            {
                campfireRenderer.sprite = LoopFrame(campfire, Time.time, 8f);
            }

            if (waitingFriend != null)
            {
                UpdateReunion();
            }

            musicSource.volume = Mathf.MoveTowards(musicSource.volume, musicTarget, Time.deltaTime);
            if (musicTarget == 0f && musicSource.volume == 0f && musicSource.isPlaying)
            {
                musicSource.Stop();
            }
        }

        private void ApplyOpeningPose(float elapsed)
        {
            float runnerX = runnerSpawn.x + SeatedOffsetX;
            float monsterX = pursuerSpawn.x - 2.8f;
            float monsterY = pursuerSpawn.y;
            switch (beat)
            {
                case IntakeOpeningBeat.Camp:
                    runner.SetIntakePose(LoopFrame(playerSeated, elapsed, 2f));
                    seatedFriend.sprite = friendCamp[Mathf.FloorToInt(elapsed * 2f) % 2];
                    break;
                case IntakeOpeningBeat.Rustle:
                    bushRenderer.sprite = LoopFrame(bush, elapsed, 8f);
                    seatedFriend.flipX = true;
                    seatedFriend.sprite = friendCamp[elapsed < .5f ? 2 : 3];
                    runner.SetIntakePose(SequenceFrame(playerStartled, elapsed - .22f, 5f));
                    pursuerRenderer.enabled = elapsed >= .74f;
                    pursuer.SetIntakePose(monsterReveal[elapsed < 2.6f ? 0 : 1]);
                    monsterX += .55f * Smooth(.74f, 3.6f, elapsed);
                    break;
                case IntakeOpeningBeat.Attack:
                    float lunge = Smooth(0f, .74f, elapsed);
                    monsterX = Mathf.Lerp(monsterX + .55f, pursuerSpawn.x - .22f, lunge);
                    monsterY += .48f * Mathf.Sin(lunge * Mathf.PI);
                    pursuerRenderer.enabled = true;
                    pursuer.SetIntakePose(monsterReveal[2 + Mathf.Min(2, Mathf.FloorToInt(elapsed * 5f))]);
                    seatedFriend.transform.position = new Vector3(
                        runnerSpawn.x + FriendOffsetX - .44f * Smooth(.18f, .47f, elapsed), 0f, runner.transform.position.z);
                    seatedFriend.enabled = elapsed < .46f;
                    runner.SetIntakePose(playerStartled[1]);
                    UpdateCampAttack(elapsed);
                    break;
                case IntakeOpeningBeat.Escape:
                    float cameraBlend = Smooth(.90f, 3.72f, elapsed);
                    float step = Smooth(1.18f, 3.68f, elapsed);
                    runnerX = Mathf.Lerp(runnerX, runnerSpawn.x, step);
                    monsterX = Mathf.Lerp(pursuerSpawn.x - .22f, pursuerSpawn.x, Smooth(1.9f, 3.68f, elapsed));
                    runnerRenderer.flipX = false;
                    runnerRenderer.color = Color.Lerp(new Color(1f, .85f, .72f), runnerColor, step);
                    runner.SetIntakePose(elapsed < 1.55f
                        ? SequenceFrame(playerFirstStep, elapsed, 4f) : runner.IntakeRunPose);
                    pursuer.SetIntakePose(elapsed < 2.3f ? monsterReveal[4] : pursuer.IntakeChasePose);
                    emberRenderer.enabled = false;
                    fireSource.volume = .8f * (1f - cameraBlend);
                    SetCameraPose(cameraBlend);
                    break;
            }

            MoveActor(runnerBody, new Vector2(runnerX, runnerSpawn.y));
            MoveActor(pursuerBody, new Vector2(monsterX, monsterY));
            if (beat != IntakeOpeningBeat.Escape)
            {
                SetCameraPose(0f);
            }
        }

        private void UpdateCampAttack(float elapsed)
        {
            emberRenderer.enabled = elapsed < .67f;
            emberRenderer.sprite = SequenceFrame(embers, elapsed, 12f);
            hatRenderer.enabled = elapsed >= .16f;
            float fall = Mathf.InverseLerp(.16f, .94f, elapsed);
            float height = 1.05f * (1f - fall * fall) + .42f * Mathf.Sin(fall * Mathf.PI);
            hatRenderer.transform.position = new Vector3(
                runnerSpawn.x + Mathf.Lerp(FriendOffsetX + .08f, CampOffsetX - .64f, fall),
                height, runner.transform.position.z);
            hatRenderer.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-126f, 12f, fall));
        }

        private void FinishOpening()
        {
            Action handoff = beginChase;
            beginChase = null;
            director.Stop();
            MoveActor(runnerBody, runnerSpawn);
            MoveActor(pursuerBody, pursuerSpawn);
            SetCameraPose(1f);
            runnerRenderer.flipX = false;
            runnerRenderer.color = runnerColor;
            pursuerRenderer.enabled = true;
            windSource.Stop();
            fireSource.Stop();
            handoff();
            runner.SetIntakePose(null);
            pursuer.SetIntakePose(null);
        }

        private void UpdateReunion()
        {
            if (!reunionStart.HasValue)
            {
                if (waitingFriend.isVisible)
                {
                    waitingFriend.sprite = friendReunion[Mathf.FloorToInt(Time.time * 7f) % 4];
                }

                return;
            }

            float elapsed = Time.time - reunionStart.Value;
            if (elapsed >= GateCloseAt && !gateStartedClosing)
            {
                gateStartedClosing = true;
                effectsSource.PlayOneShot(gateClose, .72f);
            }

            if (elapsed >= GateSealedAt && !gateSealed)
            {
                gateSealed = true;
                stepsSource.Stop();
                SetChaseMusic(false);
            }

            gateRenderer.sprite = SequenceFrame(gate, elapsed - GateCloseAt, 10f);
            float move = Smooth(.10f, .62f, elapsed) - Smooth(1.45f, 2.58f, elapsed);
            waitingFriend.transform.position = gatePosition + Vector3.right * Mathf.Lerp(2.7f, 1.36f, move);
            waitingFriend.sprite = friendReunion[elapsed switch
            {
                < .62f => 0,
                < 1.5f => 4,
                < 2.58f => 5,
                _ => 6
            }];

            if (elapsed >= ReunionDuration && showResult != null)
            {
                Action completeReunion = showResult;
                showResult = null;
                completeReunion();
            }
        }

        private void SetCameraPose(float blend)
        {
            Vector3 campCamera = new(runnerSpawn.x + CampOffsetX, chaseCameraPosition.y - .42f, chaseCameraPosition.z);
            chaseCamera.transform.position = Vector3.Lerp(campCamera, chaseCameraPosition, blend);
            chaseCamera.orthographicSize = Mathf.Lerp(chaseCameraSize * .825f, chaseCameraSize, blend);
        }

        private static void MoveActor(Rigidbody2D body, Vector2 position)
        {
            // Once the actor is at the opening mark, leave its settled ground contact alone.
            if ((body.position - position).sqrMagnitude < 0.0001f)
            {
                return;
            }
            body.position = position;
            body.transform.position = new Vector3(position.x, position.y, body.transform.position.z);
        }

        private SpriteRenderer AddSprite(string name, Vector3 position, int order, Sprite sprite)
        {
            GameObject instance = new(name);
            instance.transform.SetParent(transform);
            instance.transform.position = position;
            SpriteRenderer renderer = instance.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = spriteMaterial;
            renderer.sortingOrder = order;
            renderer.sprite = sprite;
            return renderer;
        }

        private AudioSource AddSource(AudioClip clip, bool loop, float volume)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.clip = clip;
            source.volume = volume;
            return source;
        }

        private static float Smooth(float from, float to, float value)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
        }

        private static Sprite LoopFrame(Sprite[] frames, float seconds, float framesPerSecond)
        {
            return frames[Mathf.Max(0, Mathf.FloorToInt(seconds * framesPerSecond)) % frames.Length];
        }

        private static Sprite SequenceFrame(Sprite[] frames, float seconds, float framesPerSecond)
        {
            return frames[Mathf.Clamp(Mathf.FloorToInt(seconds * framesPerSecond), 0, frames.Length - 1)];
        }
    }
}
