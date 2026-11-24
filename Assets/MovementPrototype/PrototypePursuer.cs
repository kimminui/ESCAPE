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
        private static readonly ContactFilter2D SolidContacts = new() { useTriggers = false };

        private enum ChargePhase
        {
            None,
            Windup,
            Dash,
            Recover
        }

        [SerializeField] private PrototypeRunner runner;
        [SerializeField] private GameObject caughtBanner;
        [SerializeField] private Collider2D lowShutter;
        [SerializeField, Min(0f)] private float jumpSpeed = 9.4f;
        [SerializeField, Min(0f)] private float jumpLookAhead = 1f;
        [SerializeField, Min(0f)] private float slideLookAhead = 0.5f;
        [SerializeField, Min(0.01f)] private float slideHeight = 0.875f;
        [Tooltip("러너의 감속·가속과 독립된 추격 속도. 0이면 러너의 기본 속도로 달린다.")]
        [SerializeField, Min(0f)] private float chaseSpeed;
        [Tooltip("러너와의 간격이 이보다 벌어지면 따라잡기 배율로 달려 다시 이 간격까지 좁힌다. 0이면 제한하지 않는다.")]
        [SerializeField, Min(0f)] private float maxGap;
        [Tooltip("간격이 maxGap보다 벌어졌을 때 러너의 기본 속도에 곱해 따라잡는 배율.")]
        [SerializeField, Min(1f)] private float catchUpMultiplier = 1.15f;
        [Tooltip("돌진이 끝난 뒤 돌진으로 좁힌 거리를 되돌려 줄 때 추격 속도에 곱하는 배율.")]
        [SerializeField, Range(0.1f, 1f)] private float chargeRecoverMultiplier = 0.75f;
        [SerializeField] private Sprite[] chaseSprites = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] slideSprites = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] catchSprites = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] anticipateSprites = Array.Empty<Sprite>();
        [Tooltip("돌진 예고를 시작할 때 재생할 소리. 비워 두면 재생하지 않는다.")]
        [SerializeField] private AudioSource chargeCue;

        private readonly List<ContactPoint2D> groundContacts = new(4);
        private readonly List<RaycastHit2D> wallHits = new(4);
        private readonly List<Collider2D> courseShutters = new();

        private Rigidbody2D body;
        private CapsuleCollider2D bodyCollider;
        private BoxCollider2D reach;
        private SpriteRenderer spriteRenderer;
        private Rigidbody2D runnerBody;
        private Collider2D runnerCollider;
        private float standingHeight;
        private Vector2 standingReachOffset;
        private bool isSliding;
        private float runTime;
        private float? caughtAt;
        private int nextShutter;
        private ChargePhase chargePhase;
        private float chargePhaseEndsAt;
        private float chargeStartedAt;
        private float dashDuration;
        private float dashMultiplier;
        private float chargeGain;

        /// <summary>러너 충돌체 왼쪽 끝과 포획 범위 오른쪽 끝 사이의 거리. 0 이하이면 포획 범위에 닿은 상태다.</summary>
        public float GapToRunner => runnerCollider.bounds.min.x - reach.bounds.max.x;

        /// <summary>돌진을 예고하는 중인지 나타낸다. 경고 표시가 이 값을 읽는다.</summary>
        public bool IsChargeTelegraphed => chargePhase == ChargePhase.Windup;

        /// <summary>돌진 예고 또는 돌진 중인지 나타낸다.</summary>
        public bool IsCharging => chargePhase == ChargePhase.Windup || chargePhase == ChargePhase.Dash;

        private float BaseSpeed => chaseSpeed > 0f ? chaseSpeed : runner.RunSpeed;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<CapsuleCollider2D>();
            reach = GetComponent<BoxCollider2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            runnerBody = runner.GetComponent<Rigidbody2D>();
            runnerCollider = runner.GetComponent<Collider2D>();
            standingHeight = bodyCollider.size.y;
            standingReachOffset = reach.offset;

            // The monster's feet share the course with the runner but must not shove the runner; only the reach catches.
            Physics2D.IgnoreCollision(bodyCollider, runnerCollider);
        }

        private void FixedUpdate()
        {
            Vector2 velocity = body.linearVelocity;
            if (runner.HasEnded || !runner.HasStarted)
            {
                velocity.x = 0f;
                body.linearVelocity = velocity;
                return;
            }

            bool isGrounded = velocity.y <= 0.01f && HasGroundContact();
            UpdateSlide(slideLookAhead);

            // Only time the runner loses (swamp, blocked obstacles) lets the monster close in; a boost widens the gap.
            // Stop with the reach under a runner who is out of reach overhead, so the catch happens when the runner comes down.
            float underRunnerX = runnerBody.position.x - reach.offset.x;
            velocity.x = Mathf.Clamp((underRunnerX - body.position.x) / Time.fixedDeltaTime, 0f, GetChaseSpeed());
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

        /// <summary>몸을 낮추는 예고 뒤에 짧게 돌진한다. 돌진으로 좁힌 거리는 끝난 뒤 천천히 되돌려 준다.</summary>
        /// <param name="windup">예고 자세와 소리를 보여 줄 시간(초).</param>
        /// <param name="dash">돌진을 유지할 시간(초).</param>
        /// <param name="multiplier">돌진 중 추격 속도에 곱할 배율.</param>
        /// <returns>돌진을 시작했으면 <c>true</c>, 이미 돌진 중이거나 주행이 끝났으면 <c>false</c>.</returns>
        public bool BeginCharge(float windup, float dash, float multiplier)
        {
            if (runner.HasEnded || chargePhase != ChargePhase.None)
            {
                return false;
            }

            chargePhase = ChargePhase.Windup;
            chargeStartedAt = Time.time;
            chargePhaseEndsAt = Time.fixedTime + windup;
            dashDuration = dash;
            dashMultiplier = multiplier;
            chargeGain = 0f;
            if (chargeCue != null)
            {
                chargeCue.Play();
            }

            return true;
        }

        /// <summary>몬스터를 지정한 위치에서 다시 추격하게 한다. 포획 상태, 돌진, 슬라이드와 포획 배너를 초기화한다.</summary>
        /// <param name="feetPosition">몬스터의 발 위치가 될 월드 좌표.</param>
        public void Restart(Vector2 feetPosition)
        {
            caughtAt = null;
            chargePhase = ChargePhase.None;
            chargeGain = 0f;
            lowShutter = null;
            nextShutter = 0;
            SetSliding(false);
            body.position = feetPosition;
            transform.position = feetPosition;
            body.linearVelocity = Vector2.zero;
            if (caughtBanner != null)
            {
                caughtBanner.SetActive(false);
            }
        }

        private float GetChaseSpeed()
        {
            float speed = BaseSpeed;
            if (maxGap > 0f && GapToRunner > maxGap)
            {
                // The monster loses time climbing obstacles, so it closes back in instead of fading off screen.
                speed = Mathf.Max(speed, runner.RunSpeed * catchUpMultiplier);
            }

            float step = Time.fixedDeltaTime;
            switch (chargePhase)
            {
                case ChargePhase.Windup:
                    if (Time.fixedTime >= chargePhaseEndsAt)
                    {
                        chargePhase = ChargePhase.Dash;
                        chargePhaseEndsAt = Time.fixedTime + dashDuration;
                    }

                    break;
                case ChargePhase.Dash:
                    chargeGain += speed * (dashMultiplier - 1f) * step;
                    speed *= dashMultiplier;
                    if (Time.fixedTime >= chargePhaseEndsAt)
                    {
                        chargePhase = ChargePhase.Recover;
                    }

                    break;
                case ChargePhase.Recover:
                    // Give back what the dash took so a clean run returns to the gap it had before the charge.
                    chargeGain -= speed * (1f - chargeRecoverMultiplier) * step;
                    speed *= chargeRecoverMultiplier;
                    if (chargeGain <= 0f)
                    {
                        chargePhase = ChargePhase.None;
                    }

                    break;
            }

            return speed;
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

            if (shouldSlide != isSliding)
            {
                SetSliding(shouldSlide);
            }
        }

        private void SetSliding(bool sliding)
        {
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
            chargePhase = ChargePhase.None;
            // A catch stops forward movement. Stand for the catch only if the shutter is already clear.
            UpdateSlide(0f);
            caughtBanner.SetActive(true);
        }

        private void LateUpdate()
        {
            if (isSliding && slideSprites.Length > 0)
            {
                int frame = Mathf.FloorToInt(runTime * FramesPerSecond);
                spriteRenderer.sprite = slideSprites[frame % slideSprites.Length];
            }
            else if (caughtAt.HasValue && catchSprites.Length > 0)
            {
                int frame = Mathf.FloorToInt((Time.time - caughtAt.Value) * FramesPerSecond);
                spriteRenderer.sprite = catchSprites[Mathf.Min(frame, catchSprites.Length - 1)];
            }
            else if (chargePhase == ChargePhase.Windup && anticipateSprites.Length > 0)
            {
                // The crouch holds its last frame until the dash so the warning reads as one gathering motion.
                int frame = Mathf.FloorToInt((Time.time - chargeStartedAt) * FramesPerSecond);
                spriteRenderer.sprite = anticipateSprites[Mathf.Min(frame, anticipateSprites.Length - 1)];
            }
            else if (!runner.HasEnded && chaseSprites.Length > 0)
            {
                // The stride holds while airborne, so a jump reads as a leap instead of running in the air.
                int frame = Mathf.FloorToInt(runTime * FramesPerSecond);
                spriteRenderer.sprite = chaseSprites[frame % chaseSprites.Length];
            }
        }
    }
}
