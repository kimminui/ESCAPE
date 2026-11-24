using System;
using System.Collections.Generic;
using UnityEngine;

namespace Escape.MovementPrototype
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public sealed class PrototypeRunner : MonoBehaviour
    {
        private enum RunResult
        {
            Running,
            Finished,
            Caught
        }

        private const float ContactPointTolerance = 0.001f;
        // The probe sits just above the sole so a swamp trigger flush with the ground still contains it.
        private const float FootProbeHeight = 0.05f;
        private static readonly ContactFilter2D SolidContacts = new() { useTriggers = false };
        private static readonly ContactFilter2D AnyContacts = new() { useTriggers = true };

        [SerializeField] private PrototypeInput input;
        [SerializeField, Min(0f)] private float runSpeed = 5.6f;
        [SerializeField, Min(0f)] private float jumpSpeed = 9.4f;
        [SerializeField, Min(0.01f)] private float standingHeight = 1.35f;
        [SerializeField, Min(0.01f)] private float slideHeight = 0.75f;
        [Tooltip("발이 늪 바닥에 닿아 있는 동안 기본 수평 속도에 곱하는 배율.")]
        [SerializeField, Range(0.1f, 1f)] private float swampSpeedMultiplier = 0.7f;
        [Tooltip("켜면 StartRun을 호출할 때까지 제자리에 머물고 입력을 버린다. 오프닝 연출이 있는 스테이지에서 쓴다.")]
        [SerializeField] private bool waitForStartSignal;
        [Tooltip("늪을 밟는 동안 켜는 발 효과 오브젝트. 비워 두면 표시하지 않는다.")]
        [SerializeField] private GameObject swampFootEffect;

        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite[] runSprites = Array.Empty<Sprite>();
        [SerializeField] private Sprite jumpRiseSprite;
        [SerializeField] private Sprite doubleJumpSprite;
        [SerializeField] private Sprite fallSprite;
        [SerializeField] private Sprite[] slideSprites = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] caughtSprites = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] swampSprites = Array.Empty<Sprite>();

        private readonly List<ContactPoint2D> groundContacts = new(4);
        private readonly List<Collider2D> overheadOverlaps = new(4);
        private readonly List<Collider2D> footOverlaps = new(4);

        private Rigidbody2D body;
        private BoxCollider2D bodyCollider;
        private SpriteRenderer spriteRenderer;
        private int jumpsUsed;
        private bool isGrounded;
        private bool isSliding;
        private bool isOnSwamp;
        private bool hasStarted;
        private bool ignoreSlideUntilReleased;
        private RunResult result;
        private float caughtAt;
        private float boostMultiplier = 1f;
        private float boostDuration;
        private float boostRemaining;

        public bool IsFinished => result == RunResult.Finished;

        /// <summary>완주 또는 포획으로 주행이 끝났는지 나타낸다.</summary>
        public bool HasEnded => result != RunResult.Running;

        /// <summary>러너가 막히지 않았을 때 자동 전진하는 속도. 추격자가 같은 속도로 따라올 때 읽는다.</summary>
        public float RunSpeed => runSpeed;

        /// <summary>자동 전진을 시작했는지 나타낸다. 시작 신호를 기다리지 않는 러너는 처음부터 <c>true</c>다.</summary>
        public bool HasStarted => hasStarted || !waitForStartSignal;

        /// <summary>발이 늪 바닥에 닿아 있어 감속 중인지 나타낸다.</summary>
        public bool IsOnSwamp => isOnSwamp;

        /// <summary>속도 신발 효과의 남은 시간(초). 효과가 없으면 0이다.</summary>
        public float SpeedBoostRemaining => boostRemaining;

        /// <summary>마지막으로 받은 속도 신발 효과의 전체 시간(초).</summary>
        public float SpeedBoostDuration => boostDuration;

        /// <summary>늪과 속도 신발 배율을 반영한 현재 자동 전진 속도. 주행이 끝났거나 시작 전이면 0이다.</summary>
        public float CurrentSpeed
        {
            get
            {
                if (HasEnded || !HasStarted)
                {
                    return 0f;
                }

                float speed = runSpeed;
                if (isOnSwamp)
                {
                    speed *= swampSpeedMultiplier;
                }

                if (boostRemaining > 0f)
                {
                    speed *= boostMultiplier;
                }

                return speed;
            }
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<BoxCollider2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            SetSliding(false);
        }

        private void FixedUpdate()
        {
            Vector2 velocity = body.linearVelocity;
            isGrounded = velocity.y <= 0f && HasGroundContact();
            if (isGrounded)
            {
                jumpsUsed = 0;
            }

            // 주행이 끝난 뒤의 누름이 남지 않도록 결과와 관계없이 매번 꺼낸다.
            bool slidePressed = input.ConsumeSlidePress();
            bool jumpRequested = input.ConsumeJump();
            if (!HasStarted)
            {
                isOnSwamp = false;
                velocity.x = 0f;
                body.linearVelocity = velocity;
                return;
            }

            bool slideHeld = input.SlideHeld;
            if (ignoreSlideUntilReleased)
            {
                // A key held through the opening or a retry must not slide on the first running frame.
                ignoreSlideUntilReleased = slideHeld;
                slideHeld = false;
                slidePressed = false;
            }

            UpdateSlide(!HasEnded && (slideHeld || slidePressed));
            if (!HasEnded && jumpRequested && !isSliding && (isGrounded || jumpsUsed == 1))
            {
                velocity.y = jumpSpeed;
                jumpsUsed++;
                isGrounded = false;
            }

            // Jumping off the swamp ends the slowdown immediately, so only a grounded sole counts.
            isOnSwamp = !HasEnded && isGrounded && IsFootOnSwamp();
            if (boostRemaining > 0f && !HasEnded)
            {
                boostRemaining = Mathf.Max(0f, boostRemaining - Time.fixedDeltaTime);
            }

            velocity.x = CurrentSpeed;
            body.linearVelocity = velocity;
        }

        /// <summary>시작 신호를 기다리는 러너의 자동 전진과 조작을 켠다. 연출 중에 누른 입력은 버린다.</summary>
        /// <returns>이번 호출로 주행을 시작했으면 <c>true</c>, 이미 시작했으면 <c>false</c>.</returns>
        public bool StartRun()
        {
            if (hasStarted)
            {
                return false;
            }

            hasStarted = true;
            DiscardPendingInput();
            return true;
        }

        /// <summary>러너를 지정한 위치에서 다시 달리게 한다. 결과, 속도 효과, 슬라이드와 남은 입력을 초기화한다.</summary>
        /// <param name="feetPosition">러너의 발 위치가 될 월드 좌표.</param>
        public void Restart(Vector2 feetPosition)
        {
            result = RunResult.Running;
            caughtAt = 0f;
            jumpsUsed = 0;
            isGrounded = false;
            isOnSwamp = false;
            boostRemaining = 0f;
            boostMultiplier = 1f;
            hasStarted = true;
            SetSliding(false);
            body.position = feetPosition;
            transform.position = feetPosition;
            body.linearVelocity = Vector2.zero;
            DiscardPendingInput();
        }

        /// <summary>속도 신발 효과를 적용한다. 효과 중에 다시 받으면 시간만 새로 채우고 배율은 겹치지 않는다.</summary>
        /// <param name="multiplier">기본 수평 속도에 곱할 배율. 1.2면 120%.</param>
        /// <param name="duration">효과를 유지할 시간(초).</param>
        public void ApplySpeedBoost(float multiplier, float duration)
        {
            boostMultiplier = Mathf.Max(0f, multiplier);
            boostDuration = Mathf.Max(0f, duration);
            boostRemaining = boostDuration;
        }

        private void DiscardPendingInput()
        {
            input.ConsumeJump();
            input.ConsumeSlidePress();
            ignoreSlideUntilReleased = true;
        }

        private bool IsFootOnSwamp()
        {
            Vector2 sole = body.position + Vector2.up * FootProbeHeight;
            Physics2D.OverlapPoint(sole, AnyContacts, footOverlaps);
            foreach (Collider2D overlap in footOverlaps)
            {
                if (overlap.GetComponent<SwampSurface>() != null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>주행 중 출구에 도달한 러너의 완주를 기록하고 자동 전진을 멈춘다.</summary>
        /// <returns>이번 호출로 완주했으면 <c>true</c>, 이미 주행이 끝났으면 <c>false</c>.</returns>
        public bool TryFinish()
        {
            return TryEnd(RunResult.Finished);
        }

        /// <summary>주행 중 몬스터의 포획 범위에 닿은 러너의 포획을 기록하고 자동 전진을 멈춘다.</summary>
        /// <returns>이번 호출로 포획됐으면 <c>true</c>, 이미 주행이 끝났으면 <c>false</c>.</returns>
        public bool TryCatch()
        {
            if (!TryEnd(RunResult.Caught))
            {
                return false;
            }

            caughtAt = Time.time;
            return true;
        }

        private bool TryEnd(RunResult finalResult)
        {
            if (HasEnded)
            {
                return false;
            }

            result = finalResult;
            body.linearVelocityX = 0f;
            return true;
        }

        private bool HasGroundContact()
        {
            Bounds bounds = bodyCollider.bounds;
            // Depending on which collider Box2D picks as the reference face, contact points can sit outside the
            // runner's sides by both colliders' contact offsets. Allow that much so the creation order does not matter.
            float pointSlack = 2f * Physics2D.defaultContactOffset + ContactPointTolerance;
            bodyCollider.GetContacts(SolidContacts, groundContacts);
            foreach (ContactPoint2D contact in groundContacts)
            {
                // A contact from the last simulation step can remain after passing a ledge.
                // The runner moves much farther than the slack in one step, so such a contact still falls outside.
                if (contact.normal.y > 0.5f &&
                    contact.point.x >= bounds.min.x - pointSlack &&
                    contact.point.x <= bounds.max.x + pointSlack)
                {
                    return true;
                }
            }

            return false;
        }

        private void UpdateSlide(bool held)
        {
            if (held && !isSliding)
            {
                SetSliding(true);
            }
            else if (!held && isSliding && CanStand())
            {
                SetSliding(false);
            }
        }

        private void SetSliding(bool sliding)
        {
            isSliding = sliding;

            float height = sliding ? Mathf.Min(slideHeight, standingHeight) : standingHeight;
            bodyCollider.size = new Vector2(bodyCollider.size.x, height);
            bodyCollider.offset = new Vector2(bodyCollider.offset.x, height * 0.5f);
        }

        private bool CanStand()
        {
            float addedHeight = standingHeight - bodyCollider.size.y;
            if (addedHeight <= 0f)
            {
                return true;
            }

            // The feet stay in place, so only the new headroom needs to be clear.
            // Keep the full height of the check while allowing contact along a side wall.
            float width = Mathf.Max(0.01f, bodyCollider.size.x - 2f * Physics2D.defaultContactOffset);
            Vector2 size = new(width, addedHeight);
            Vector2 center = body.position + bodyCollider.offset + Vector2.up * (standingHeight * 0.5f);
            Physics2D.OverlapBox(center, size, 0f, SolidContacts, overheadOverlaps);
            foreach (Collider2D overlap in overheadOverlaps)
            {
                if (overlap != bodyCollider)
                {
                    return false;
                }
            }

            return true;
        }

        private void LateUpdate()
        {
            spriteRenderer.sprite = GetCurrentSprite();
            if (swampFootEffect != null && swampFootEffect.activeSelf != isOnSwamp)
            {
                swampFootEffect.SetActive(isOnSwamp);
            }
        }

        private Sprite GetCurrentSprite()
        {
            if (result == RunResult.Caught)
            {
                if (caughtSprites.Length == 0)
                {
                    return idleSprite;
                }

                int frame = Mathf.FloorToInt((Time.time - caughtAt) * 10f);
                return caughtSprites[Mathf.Min(frame, caughtSprites.Length - 1)];
            }

            if (isSliding)
            {
                return GetLoopFrame(slideSprites, 8f);
            }

            if (!isGrounded)
            {
                if (body.linearVelocityY <= 0f)
                {
                    return fallSprite;
                }

                return jumpsUsed == 2 ? doubleJumpSprite : jumpRiseSprite;
            }

            if (IsFinished || !HasStarted)
            {
                return idleSprite;
            }

            return isOnSwamp && swampSprites.Length > 0 ? GetLoopFrame(swampSprites, 8f) : GetLoopFrame(runSprites, 14f);
        }

        private Sprite GetLoopFrame(Sprite[] frames, float framesPerSecond)
        {
            if (frames.Length == 0)
            {
                return idleSprite;
            }

            return frames[Mathf.FloorToInt(Time.time * framesPerSecond) % frames.Length];
        }
    }
}
