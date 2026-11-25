using UnityEngine;
using UnityEngine.EventSystems;

namespace Escape.MovementPrototype
{
    [DisallowMultipleComponent]
    public sealed class IntakeRun : MonoBehaviour
    {
        private enum Phase
        {
            Opening,
            Running,
            Caught,
            Reunion,
            Complete
        }

        [SerializeField] private IntakeCourse course;
        [SerializeField] private PrototypeRunner runner;
        [SerializeField] private PrototypePursuer pursuer;
        [SerializeField] private PrototypeInput input;
        [SerializeField] private PrototypeCamera cameraFollow;
        [SerializeField] private IntakeCinematic cinematic;
        [SerializeField] private IntakeHud hud;
        [SerializeField] private ChaseStageNavigation retryButton;
        [SerializeField] private GameObject completionBanner;
        [SerializeField, Min(1f)] private float checkpointGap = 9f;
        [SerializeField] private AudioSource soundEffects;
        [SerializeField] private AudioSource footsteps;
        [SerializeField] private AudioClip dashWarning;
        [SerializeField] private AudioClip checkpointSound;
        [SerializeField] private AudioClip captureSound;

        private Camera viewCamera;
        private Rigidbody2D runnerBody;
        private Vector2 startPosition;
        private Vector2 pursuerStart;
        private Phase phase;
        private bool checkpointReached;
        private float checkpointNoticeUntil;
        private bool wasAnticipatingDash;

        private void Awake()
        {
            viewCamera = cameraFollow.GetComponent<Camera>();
            runnerBody = runner.GetComponent<Rigidbody2D>();
        }

        private void OnEnable()
        {
            retryButton.SetStageAction(Retry);
        }

        private void OnDisable()
        {
            retryButton.SetStageAction(null);
        }

        private void Start()
        {
            startPosition = runner.transform.position;
            pursuerStart = pursuer.transform.position;
            input.SetRunInputLocked(true);
            hud.SetRunning(false);
            cameraFollow.enabled = false;

            pursuer.ResetIntakePursuit(pursuerStart);
            runner.PrepareIntakeRun(startPosition, false);
            cinematic.SetGatePosition(new Vector3(IntakeCourse.GateX, 0f));
            cinematic.PlayOpening(runner, pursuer, viewCamera, BeginOpeningChase);
        }

        private void Update()
        {
            if (phase != Phase.Running)
            {
                return;
            }

            // 경계 통과와 포획이 같은 물리 단계에 일어나면 화면 위치는 아직 경계 앞에 보간될 수 있다.
            float runnerX = runnerBody.position.x;
            if (!checkpointReached && runnerX >= IntakeCourse.CheckpointX)
            {
                checkpointReached = true;
                checkpointNoticeUntil = Time.time + 2f;
                course.SetCheckpointActive(true);
                soundEffects.PlayOneShot(checkpointSound);
            }

            if (runner.IsCaught)
            {
                phase = Phase.Caught;
                StopChase();
                cinematic.SetChaseMusic(false);
                soundEffects.PlayOneShot(captureSound);
                return;
            }

            if (runner.IsFinished)
            {
                phase = Phase.Reunion;
                StopChase();
                cinematic.PlayReunion(ShowReunionResult);
                return;
            }

            UpdateChaseSignals(runnerX);
        }

        private void BeginOpeningChase()
        {
            if (phase == Phase.Opening)
            {
                StartChase();
            }
        }

        private void StartChase()
        {
            phase = Phase.Running;
            runner.BeginIntakeRun();
            input.SetRunInputLocked(false);
            cameraFollow.enabled = true;
            hud.SetRunning(true);
            cinematic.SetChaseMusic(true);
            UpdateChaseSignals(runnerBody.position.x);
        }

        private void StopChase()
        {
            input.SetRunInputLocked(true);
            hud.SetRunning(false);
            footsteps.Stop();
        }

        private void Retry()
        {
            if (phase != Phase.Caught)
            {
                return;
            }

            EventSystem.current?.SetSelectedGameObject(null);
            Vector2 spawn = checkpointReached ? new Vector2(IntakeCourse.CheckpointX, startPosition.y) : startPosition;
            Vector2 monsterSpawn = checkpointReached ? new Vector2(spawn.x - checkpointGap, pursuerStart.y) : pursuerStart;
            course.RestorePickupsFrom(spawn.x);
            runner.PrepareIntakeRun(spawn, false);
            pursuer.ResetIntakePursuit(monsterSpawn);
            cameraFollow.SnapToRunStart();
            checkpointNoticeUntil = 0f;
            wasAnticipatingDash = false;
            StartChase();
        }

        private void UpdateChaseSignals(float runnerX)
        {
            string area = Time.time < checkpointNoticeUntil ? "CHECKPOINT" : course.GetAreaName(runnerX);
            float danger = pursuer.WarningStrength;
            bool anticipatingDash = pursuer.IsDashAnticipating;
            hud.UpdateRun(area, runner.SpeedBoostFraction, danger, anticipatingDash);

            if (anticipatingDash && !wasAnticipatingDash)
            {
                soundEffects.PlayOneShot(dashWarning);
            }

            wasAnticipatingDash = anticipatingDash;
            if (danger > 0f)
            {
                footsteps.volume = Mathf.Lerp(0.15f, 0.75f, danger);
                if (!footsteps.isPlaying)
                {
                    footsteps.Play();
                }
            }
            else if (footsteps.isPlaying)
            {
                footsteps.Stop();
            }
        }

        private void ShowReunionResult()
        {
            if (phase == Phase.Reunion)
            {
                phase = Phase.Complete;
                completionBanner.SetActive(true);
            }
        }
    }
}
