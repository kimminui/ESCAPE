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

        private Rigidbody2D body;
        private BoxCollider2D bodyCollider;
        private SpriteRenderer spriteRenderer;
        private int jumpsUsed;
        private bool isGrounded;
        private bool isSliding;
        private RunResult result;
        private float caughtAt;

        public bool IsFinished => result == RunResult.Finished;

        /// <summary>완주 또는 포획으로 주행이 끝났는지 나타낸다.</summary>
        public bool HasEnded => result != RunResult.Running;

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
            UpdateSlide(!HasEnded && (input.SlideHeld || slidePressed));
            bool jumpRequested = input.ConsumeJump();
            if (!HasEnded && jumpRequested && !isSliding && (isGrounded || jumpsUsed == 1))
            {
                velocity.y = jumpSpeed;
                jumpsUsed++;
                isGrounded = false;
            }

            velocity.x = HasEnded ? 0f : runSpeed;
            body.linearVelocity = velocity;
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

            return IsFinished ? idleSprite : GetLoopFrame(runSprites, 14f);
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
