using UnityEngine;

namespace Escape.MovementPrototype
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class PrototypeCamera : MonoBehaviour
    {
        private const float SettleDistance = 0.001f;

        [SerializeField] private Transform target;
        [SerializeField] private float lookAhead = 3.4f;
        [Tooltip("Space kept between the top of the target sprite and the top of the screen before the camera rises.")]
        [SerializeField, Min(0f)] private float topMargin = 0.5f;
        [Tooltip("Space kept between the bottom of the target sprite and the bottom of the screen while the camera is raised.")]
        [SerializeField, Min(0f)] private float bottomMargin = 0.5f;
        [SerializeField, Min(0f)] private float verticalSmoothTime = 0.12f;

        private Camera viewCamera;
        private Renderer targetRenderer;
        private float baseHeight;
        private float verticalVelocity;

        private void Awake()
        {
            viewCamera = GetComponent<Camera>();
            targetRenderer = target.GetComponent<Renderer>();
            // The authored height is the ground framing. The camera only rises above it.
            baseHeight = transform.position.y;
        }

        private void LateUpdate()
        {
            Vector3 position = transform.position;
            position.x = target.position.x + lookAhead;
            position.y = GetFollowHeight(position.y);
            transform.position = position;
        }

        /// <summary>Intake 재시도로 대상이 순간 이동했을 때 현재 프레임에 다시 지면 높이로 맞춘다.</summary>
        internal void SnapToRunStart()
        {
            verticalVelocity = 0f;
            transform.position = new Vector3(target.position.x + lookAhead, baseHeight, transform.position.z);
        }

        private float GetFollowHeight(float currentHeight)
        {
            float halfHeight = viewCamera.orthographicSize;
            float targetTop = target.position.y;
            float targetBottom = target.position.y;
            if (targetRenderer != null)
            {
                Bounds bounds = targetRenderer.bounds;
                targetTop = bounds.max.y;
                targetBottom = bounds.min.y;
            }

            float desiredHeight = Mathf.Max(baseHeight, targetTop + topMargin - halfHeight);
            float height = Mathf.SmoothDamp(currentHeight, desiredHeight, ref verticalVelocity, verticalSmoothTime);

            // Smoothing lags behind fast jumps and falls, so the screen edges always bound the sprite.
            float lowestHeight = Mathf.Max(baseHeight, targetTop - halfHeight);
            float highestHeight = targetBottom - bottomMargin + halfHeight;
            if (highestHeight >= lowestHeight)
            {
                height = Mathf.Clamp(height, lowestHeight, highestHeight);
            }
            else
            {
                height = lowestHeight;
            }

            if (height - baseHeight <= SettleDistance)
            {
                verticalVelocity = 0f;
                return baseHeight;
            }

            return height;
        }
    }
}
