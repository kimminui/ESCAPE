using System;
using System.Collections.Generic;
using UnityEngine;

namespace Escape.MovementPrototype
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D), typeof(BoxCollider2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PrototypePursuer : MonoBehaviour
    {
        private const float FramesPerSecond = 12f;
        private const float IntakeChaseSpeed = 5.6f;
        private const float WarningDistance = 5.25f;
        private const float DangerDistance = 2f;
        private const float DashAnticipationDuration = 0.9f;
        private const float DashDuration = 0.75f;
        private const float DashAnticipationSpeedMultiplier = 0.95f;
        private const float DashSpeedMultiplier = 1.55f;
        private static readonly ContactFilter2D SolidContacts = new() { useTriggers = false };

        [SerializeField] private PrototypeRunner runner;
        [SerializeField] private GameObject caughtBanner;
        [SerializeField] private Collider2D lowShutter;
        [SerializeField, Min(0f)] private float jumpSpeed = 9.4f;
        [SerializeField, Min(0f)] private float jumpLookAhead = 1f;
        [SerializeField, Min(0f)] private float slideLookAhead = 0.5f;
        [SerializeField, Min(0.01f)] private float slideHeight = 0.875f;
        [SerializeField] private Sprite[] chaseSprites = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] slideSprites = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] catchSprites = Array.Empty<Sprite>();

        private readonly List<ContactPoint2D> groundContacts = new(4);
        private readonly List<RaycastHit2D> wallHits = new(4);
        private readonly List<Collider2D> courseShutters = new();

        private Rigidbody2D body;
        private CapsuleCollider2D bodyCollider;
        private BoxCollider2D reach;
        private SpriteRenderer spriteRenderer;
        private Rigidbody2D runnerBody;
        private Collider2D runnerCollider;
        private Collider2D originalLowShutter;
        private int nextShutter;
        private float standingHeight;
        private Vector2 standingReachOffset;
        private bool isSliding;
        private float runTime;
        private float? caughtAt;
        private bool hasIntakePursuit;
        private float dashStartX;
        private float? dashStartedAt;
        private Sprite[] dashAnticipationSprites = Array.Empty<Sprite>();
        private Sprite intakePose;

        /// <summary>오프닝에서 추격으로 이어지는 첫 프레임을 제공한다.</summary>
        internal Sprite IntakeChasePose => chaseSprites.Length > 0 ? chaseSprites[0] : spriteRenderer.sprite;

        /// <summary>Intake의 돌진 예고가 진행 중인지 나타낸다.</summary>
        internal bool IsDashAnticipating => runner.IsRunning && DashElapsed < DashAnticipationDuration;

        /// <summary>Intake 주행 중 간격과 돌진 예고에 따른 근접 경고 강도를 0부터 1까지 제공한다.</summary>
        internal float WarningStrength
        {
            get
            {
                if (!hasIntakePursuit || !runner.IsRunning)
                {
                    return 0f;
                }

                float gap = runnerBody.position.x - body.position.x;
                float approach = Mathf.InverseLerp(WarningDistance, DangerDistance, gap);
                return IsDashAnticipating ? Mathf.Max(0.85f, approach) : approach;
            }
        }

        private float DashElapsed => dashStartedAt.HasValue ? Time.time - dashStartedAt.Value : float.PositiveInfinity;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<CapsuleCollider2D>();
            reach = GetComponent<BoxCollider2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            runnerBody = runner.GetComponent<Rigidbody2D>();
            runnerCollider = runner.GetComponent<Collider2D>();
            originalLowShutter = lowShutter;
            standingHeight = bodyCollider.size.y;
            standingReachOffset = reach.offset;

            // The monster's feet share the course with the runner but must not shove the runner; only the reach catches.
            Physics2D.IgnoreCollision(bodyCollider, runnerCollider);
        }

        private void FixedUpdate()
        {
            Vector2 velocity = body.linearVelocity;
            if (!runner.IsRunning)
            {
                velocity.x = 0f;
                body.linearVelocity = velocity;
                return;
            }

            bool isGrounded = velocity.y <= 0.01f && HasGroundContact();
            UpdateSlide(slideLookAhead);

            float chaseSpeed = GetChaseSpeed();
            // Stop with the reach under a runner who is out of reach overhead, so the catch happens when the runner comes down.
            float underRunnerX = runnerBody.position.x - reach.offset.x;
            velocity.x = Mathf.Clamp((underRunnerX - body.position.x) / Time.fixedDeltaTime, 0f, chaseSpeed);
            if (isGrounded && velocity.x > 0f)
            {
                runTime += Time.fixedDeltaTime;
                if (!isSliding && IsWallAhead())
                {
                    velocity.y = jumpSpeed;
                }
            }

            body.linearVelocity = velocity;
        }

        /// <summary>코스를 구성할 때 셔터를 등록하면 몬스터가 달리는 순서대로 슬라이드한다.</summary>
        /// <param name="courseShutter">앞선 셔터보다 오른쪽에 배치한 셔터의 하단 충돌체.</param>
        internal void AddCourseShutter(Collider2D courseShutter)
        {
            courseShutters.Add(courseShutter);
        }

        /// <summary>Intake의 독립 추격 속도와 골목의 돌진 위치 및 예고 자세를 설정한다.</summary>
        /// <param name="startX">러너가 돌진 예고에 진입하는 월드 x 좌표.</param>
        /// <param name="anticipateSprites">돌진 직전에 차례로 표시할 예고 프레임.</param>
        internal void ConfigureIntakePursuit(float startX, Sprite[] anticipateSprites)
        {
            hasIntakePursuit = true;
            dashStartX = startX;
            dashAnticipationSprites = anticipateSprites;
        }

        /// <summary>Intake의 새 주행에 앞서 몬스터를 옮기고 포획, 셔터, 돌진 상태를 초기화한다.</summary>
        /// <param name="position">몬스터의 새 발 피벗을 나타내는 월드 좌표.</param>
        internal void ResetIntakePursuit(Vector2 position)
        {
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            body.position = position;
            body.linearVelocity = Vector2.zero;
            lowShutter = originalLowShutter;
            nextShutter = 0;
            runTime = 0f;
            caughtAt = null;
            dashStartedAt = null;
            intakePose = null;
            SetSliding(false);
            caughtBanner.SetActive(false);
        }

        /// <summary>Intake 연출 중 몬스터의 자세를 지정한다.</summary>
        /// <param name="pose">표시할 자세 프레임. <c>null</c>이면 기존 추격 자세를 다시 사용한다.</param>
        internal void SetIntakePose(Sprite pose)
        {
            intakePose = pose;
            spriteRenderer.sprite = pose != null ? pose : IntakeChasePose;
        }

        private float GetChaseSpeed()
        {
            if (!hasIntakePursuit)
            {
                return runner.RunSpeed;
            }

            if (!dashStartedAt.HasValue && runnerBody.position.x >= dashStartX)
            {
                dashStartedAt = Time.time;
            }

            float elapsed = DashElapsed;
            if (elapsed < DashAnticipationDuration)
            {
                return IntakeChaseSpeed * DashAnticipationSpeedMultiplier;
            }

            return elapsed < DashAnticipationDuration + DashDuration
                ? IntakeChaseSpeed * DashSpeedMultiplier
                : IntakeChaseSpeed;
        }

        private void UpdateSlide(float lookAhead)
        {
            // The course moves in one direction; once the tail clears a gate it cannot encounter it again.
            Bounds monster = spriteRenderer.bounds;
            while (nextShutter < courseShutters.Count &&
                   (lowShutter == null || !lowShutter.isActiveAndEnabled || monster.min.x > lowShutter.bounds.max.x))
            {
                lowShutter = courseShutters[nextShutter++];
            }

            bool shouldSlide = false;
            if (lowShutter != null && lowShutter.isActiveAndEnabled)
            {
                // The artwork extends past the capsule at both ends. Keep the tail low until it clears the shutter.
                Bounds shutter = lowShutter.bounds;
                shouldSlide = monster.max.x + lookAhead >= shutter.min.x && monster.min.x <= shutter.max.x;
            }

            SetSliding(shouldSlide);
        }

        private void SetSliding(bool sliding)
        {
            if (sliding == isSliding)
            {
                return;
            }

            isSliding = sliding;
            float height = isSliding ? slideHeight : standingHeight;
            bodyCollider.direction = isSliding ? CapsuleDirection2D.Horizontal : CapsuleDirection2D.Vertical;
            bodyCollider.size = new Vector2(bodyCollider.size.x, height);
            bodyCollider.offset = new Vector2(bodyCollider.offset.x, height * 0.5f);
            reach.offset = isSliding
                ? new Vector2(standingReachOffset.x, height - reach.size.y * 0.5f)
                : standingReachOffset;
        }

        private bool HasGroundContact()
        {
            Bounds bounds = bodyCollider.bounds;
            bodyCollider.GetContacts(SolidContacts, groundContacts);
            foreach (ContactPoint2D contact in groundContacts)
            {
                if (contact.normal.y > 0.5f && contact.point.x >= bounds.min.x && contact.point.x <= bounds.max.x)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsWallAhead()
        {
            bodyCollider.Cast(Vector2.right, SolidContacts, wallHits, jumpLookAhead);
            foreach (RaycastHit2D hit in wallHits)
            {
                if (hit.collider != runnerCollider && hit.collider != lowShutter && hit.normal.x < -0.5f)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent(out PrototypeRunner target) || target != runner || !runner.TryCatch())
            {
                return;
            }

            caughtAt = Time.time;
            // A catch stops forward movement. Stand for the catch only if the shutter is already clear.
            UpdateSlide(0f);
            caughtBanner.SetActive(true);
        }

        private void LateUpdate()
        {
            if (intakePose != null)
            {
                spriteRenderer.sprite = intakePose;
            }
            else if (IsDashAnticipating && dashAnticipationSprites.Length > 0)
            {
                int frame = Mathf.FloorToInt(DashElapsed / DashAnticipationDuration * dashAnticipationSprites.Length);
                spriteRenderer.sprite = dashAnticipationSprites[Mathf.Min(frame, dashAnticipationSprites.Length - 1)];
            }
            else if (isSliding && slideSprites.Length > 0)
            {
                int frame = Mathf.FloorToInt(runTime * FramesPerSecond);
                spriteRenderer.sprite = slideSprites[frame % slideSprites.Length];
            }
            else if (caughtAt.HasValue && catchSprites.Length > 0)
            {
                int frame = Mathf.FloorToInt((Time.time - caughtAt.Value) * FramesPerSecond);
                spriteRenderer.sprite = catchSprites[Mathf.Min(frame, catchSprites.Length - 1)];
            }
            else if (runner.IsRunning && chaseSprites.Length > 0)
            {
                // The stride holds while airborne, so a jump reads as a leap instead of running in the air.
                int frame = Mathf.FloorToInt(runTime * FramesPerSecond);
                spriteRenderer.sprite = chaseSprites[frame % chaseSprites.Length];
            }
        }
    }
}
