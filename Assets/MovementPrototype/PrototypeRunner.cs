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
        private const float SwampFootTolerance = 0.08f;
        private const float SwampSpeedMultiplier = 0.7f;
        private const float SpeedShoeMultiplier = 1.2f;
        private const float SpeedShoeDuration = 1.5f;
        private static readonly ContactFilter2D SolidContacts = new() { useTriggers = false };

        [SerializeField] private PrototypeInput input;
        [SerializeField, Min(0f)] private float runSpeed = 5.6f;
        [SerializeField, Min(0f)] private float jumpSpeed = 9.4f;
        [SerializeField, Min(0.01f)] private float standingHeight = 1.35f;
        [SerializeField, Min(0.01f)] private float slideHeight = 0.75f;

        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite[] runSprites = Array.Empty<Sprite>();
        [SerializeField] private Sprite jumpRiseSprite;
        [SerializeField] private Sprite doubleJumpSprite;
        [SerializeField] private Sprite fallSprite;
        [SerializeField] private Sprite[] slideSprites = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] caughtSprites = Array.Empty<Sprite>();

        private readonly List<ContactPoint2D> groundContacts = new(4);
        private readonly List<Collider2D> overheadOverlaps = new(4);
        private readonly List<Bounds> intakeSwamps = new(2);

        private Rigidbody2D body;
        private BoxCollider2D bodyCollider;
        private SpriteRenderer spriteRenderer;
        private int jumpsUsed;
        private bool isGrounded;
        private bool isSliding;
        private bool waitingForIntakeStart;
        private RunResult result;
        private float caughtAt;
        private float speedBoostUntil;
        private float intakeRunStartedAt;
        private Sprite intakePose;
        private Sprite[] swampEffectFrames = Array.Empty<Sprite>();
        private Sprite[] speedEffectFrames = Array.Empty<Sprite>();
        private SpriteRenderer swampEffect;
        private SpriteRenderer speedEffect;

        public bool IsFinished => result == RunResult.Finished;

        /// <summary>완주 또는 포획으로 주행이 끝났는지 나타낸다.</summary>
        public bool HasEnded => result != RunResult.Running;

        /// <summary>추격이 시작됐고 아직 완주하거나 포획되지 않았는지 나타낸다.</summary>
        internal bool IsRunning => !waitingForIntakeStart && !HasEnded;

        /// <summary>현재 주행의 확정된 결과가 포획인지 나타낸다.</summary>
        internal bool IsCaught => result == RunResult.Caught;

        /// <summary>현재 물리 단계에서 러너가 늪 바닥 위에 접지했는지 나타낸다.</summary>
        internal bool IsInSwamp { get; private set; }

        /// <summary>활성 신발 효과의 남은 비율을 HUD에 제공한다. 효과가 없으면 0이다.</summary>
        internal float SpeedBoostFraction => IsRunning ? Mathf.Clamp01((speedBoostUntil - Time.time) / SpeedShoeDuration) : 0f;

        /// <summary>오프닝에서 달리기로 이어지는 첫 프레임을 제공한다.</summary>
        internal Sprite IntakeRunPose => runSprites.Length > 0 ? runSprites[0] : idleSprite;

        /// <summary>러너가 막히지 않았을 때 자동 전진하는 속도. 추격자가 같은 속도로 따라올 때 읽는다.</summary>
        public float RunSpeed => runSpeed;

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
            UpdateSlide(IsRunning && (input.SlideHeld || slidePressed));
            bool jumpRequested = input.ConsumeJump();
            if (IsRunning && jumpRequested && !isSliding && (isGrounded || jumpsUsed == 1))
            {
                velocity.y = jumpSpeed;
                jumpsUsed++;
                isGrounded = false;
            }

            IsInSwamp = IsRunning && isGrounded && intakeSwamps.Count > 0 && IsOnIntakeSwamp();
            float surfaceMultiplier = IsInSwamp ? SwampSpeedMultiplier : 1f;
            float shoeMultiplier = speedBoostUntil > Time.time ? SpeedShoeMultiplier : 1f;
            velocity.x = IsRunning ? runSpeed * surfaceMultiplier * shoeMultiplier : 0f;
            body.linearVelocity = velocity;
        }

        /// <summary>Intake 오프닝 또는 재시도에서 러너를 시작 위치로 옮기고 직전 주행 상태를 초기화한다.</summary>
        /// <param name="position">러너의 새 발 피벗을 나타내는 월드 좌표.</param>
        /// <param name="startImmediately">오프닝 신호를 기다리지 않고 주행을 시작하면 <c>true</c>.</param>
        internal void PrepareIntakeRun(Vector2 position, bool startImmediately)
        {
            waitingForIntakeStart = !startImmediately;
            result = RunResult.Running;
            speedBoostUntil = 0f;
            intakeRunStartedAt = Time.time;
            jumpsUsed = 0;
            isGrounded = false;
            IsInSwamp = false;
            intakePose = null;
            SetSliding(false);
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            body.position = position;
            body.linearVelocity = Vector2.zero;
        }

        /// <summary>오프닝 시작 신호를 받은 러너의 조작, 자동 전진과 결과 판정을 활성화한다.</summary>
        internal void BeginIntakeRun()
        {
            if (!waitingForIntakeStart)
            {
                return;
            }

            waitingForIntakeStart = false;
            intakeRunStartedAt = Time.time;
        }

        /// <summary>Intake 연출 중 러너의 자세를 지정한다.</summary>
        /// <param name="pose">표시할 자세 프레임. <c>null</c>이면 기존 달리기 자세를 다시 사용한다.</param>
        internal void SetIntakePose(Sprite pose)
        {
            intakePose = pose;
            spriteRenderer.sprite = pose != null ? pose : GetCurrentSprite();
        }

        /// <summary>Intake 코스를 만들 때 늪 그림의 범위와 바닥 높이를 등록한다.</summary>
        /// <param name="bounds">늪 그림과 양옆 경계가 같고 윗면이 바닥 높이에 있는 월드 범위.</param>
        internal void AddIntakeSwamp(Bounds bounds)
        {
            intakeSwamps.Add(bounds);
        }

        /// <summary>Intake에서 접지와 속도 상태에 연결할 반복 효과 프레임을 설정한다.</summary>
        /// <param name="swampFrames">발 밑에 그릴 진흙 프레임.</param>
        /// <param name="boostFrames">신발 효과가 활성인 동안 그릴 가속 프레임.</param>
        internal void ConfigureIntakeEffects(Sprite[] swampFrames, Sprite[] boostFrames)
        {
            swampEffectFrames = swampFrames;
            speedEffectFrames = boostFrames;
        }

        /// <summary>주행 중 신발에 닿으면 신발 효과를 즉시 시작하거나 시간을 갱신한다.</summary>
        /// <returns>이번 접촉으로 신발을 획득했으면 <c>true</c>.</returns>
        internal bool TryCollectIntakeSpeedShoe()
        {
            if (!IsRunning)
            {
                return false;
            }

            speedBoostUntil = Time.time + SpeedShoeDuration;
            return true;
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
            if (!IsRunning)
            {
                return false;
            }

            result = finalResult;
            IsInSwamp = false;
            body.linearVelocityX = 0f;
            return true;
        }

        private bool IsOnIntakeSwamp()
        {
            Bounds feet = bodyCollider.bounds;
            foreach (Bounds swamp in intakeSwamps)
            {
                if (feet.center.x >= swamp.min.x && feet.center.x < swamp.max.x &&
                    Mathf.Abs(feet.min.y - swamp.max.y) <= SwampFootTolerance)
                {
                    return true;
                }
            }

            return false;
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
            spriteRenderer.sprite = intakePose != null ? intakePose : GetCurrentSprite();
            UpdateIntakeEffect(ref swampEffect, swampEffectFrames, IsInSwamp, "Sticky Foot Effect", Vector2.up * 0.1f, 1);
            UpdateIntakeEffect(ref speedEffect, speedEffectFrames, SpeedBoostFraction > 0f, "Speed Shoe Effect",
                new Vector2(-0.35f, 0.45f), -1);
        }

        private void UpdateIntakeEffect(ref SpriteRenderer effect, Sprite[] frames, bool active, string effectName,
            Vector2 offset, int sortingOffset)
        {
            if (active && frames.Length > 0)
            {
                if (effect == null)
                {
                    GameObject effectObject = new(effectName);
                    effectObject.transform.SetParent(transform, false);
                    effectObject.transform.localPosition = offset;
                    effect = effectObject.AddComponent<SpriteRenderer>();
                    effect.sharedMaterial = spriteRenderer.sharedMaterial;
                    effect.sortingLayerID = spriteRenderer.sortingLayerID;
                    effect.sortingOrder = spriteRenderer.sortingOrder + sortingOffset;
                }

                effect.enabled = true;
                effect.sprite = GetLoopFrame(frames, 12f);
            }
            else if (effect != null)
            {
                effect.enabled = false;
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

            return IsRunning ? GetLoopFrame(runSprites, 14f, intakeRunStartedAt) : idleSprite;
        }

        private Sprite GetLoopFrame(Sprite[] frames, float framesPerSecond, float startedAt = 0f)
        {
            if (frames.Length == 0)
            {
                return idleSprite;
            }

            return frames[Mathf.FloorToInt((Time.time - startedAt) * framesPerSecond) % frames.Length];
        }
    }
}
