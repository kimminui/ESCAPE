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
        private readonly Queue<Collider2D> upcomingShutters = new();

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
            if (runner.HasEnded)
            {
                velocity.x = 0f;
                body.linearVelocity = velocity;
                return;
            }

            bool isGrounded = velocity.y <= 0.01f && HasGroundContact();
            UpdateSlide(slideLookAhead);

            // Running at the runner's own speed keeps the gap fixed, so only time lost to obstacles lets the monster close in.
            // Stop with the reach under a runner who is out of reach overhead, so the catch happens when the runner comes down.
            float underRunnerX = runnerBody.position.x - reach.offset.x;
            velocity.x = Mathf.Clamp((underRunnerX - body.position.x) / Time.fixedDeltaTime, 0f, runner.RunSpeed);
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
            upcomingShutters.Enqueue(courseShutter);
        }

        private void UpdateSlide(float lookAhead)
        {
            // The course moves in one direction; once the tail clears a gate it cannot encounter it again.
            Bounds monster = spriteRenderer.bounds;
            while (upcomingShutters.Count > 0 &&
                   (lowShutter == null || !lowShutter.isActiveAndEnabled || monster.min.x > lowShutter.bounds.max.x))
            {
                lowShutter = upcomingShutters.Dequeue();
            }

            bool shouldSlide = false;
            if (lowShutter != null && lowShutter.isActiveAndEnabled)
            {
                // The artwork extends past the capsule at both ends. Keep the tail low until it clears the shutter.
                Bounds shutter = lowShutter.bounds;
                shouldSlide = monster.max.x + lookAhead >= shutter.min.x && monster.min.x <= shutter.max.x;
            }

            if (shouldSlide == isSliding)
            {
                return;
            }

            isSliding = shouldSlide;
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
            else if (!runner.HasEnded && chaseSprites.Length > 0)
            {
                // The stride holds while airborne, so a jump reads as a leap instead of running in the air.
                int frame = Mathf.FloorToInt(runTime * FramesPerSecond);
                spriteRenderer.sprite = chaseSprites[frame % chaseSprites.Length];
            }
        }
    }
}
