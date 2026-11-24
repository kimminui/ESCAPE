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
        [Tooltip("SetLookAhead로 앞쪽 거리를 바꿀 때 새 값에 다가가는 시간(초).")]
        [SerializeField, Min(0f)] private float lookAheadSmoothTime = 0.6f;

        private Camera viewCamera;
        private Renderer targetRenderer;
        private float baseHeight;
        private float verticalVelocity;
        private float currentLookAhead;
        private float lookAheadVelocity;
        private float authoredLookAhead;

        /// <summary>Inspector에 지정한 기본 앞쪽 거리. 추격 중에 화면 중심이 러너보다 앞서는 거리다.</summary>
        public float DefaultLookAhead => authoredLookAhead;

        /// <summary>러너보다 화면 중심이 앞서는 거리를 바꾼다. 오프닝처럼 러너 뒤를 보여 줄 때 쓴다.</summary>
        /// <param name="distance">러너 기준 화면 중심의 수평 거리. 음수이면 러너 왼쪽을 보여 준다.</param>
        /// <param name="immediate"><c>true</c>이면 즉시 바꾸고, <c>false</c>이면 부드럽게 다가간다.</param>
        public void SetLookAhead(float distance, bool immediate)
        {
            lookAhead = distance;
            if (immediate)
            {
                currentLookAhead = distance;
                lookAheadVelocity = 0f;
            }
        }

        private void Awake()
        {
            viewCamera = GetComponent<Camera>();
            targetRenderer = target.GetComponent<Renderer>();
            // The authored height is the ground framing. The camera only rises above it.
            baseHeight = transform.position.y;
            currentLookAhead = lookAhead;
            authoredLookAhead = lookAhead;
        }

        private void LateUpdate()
        {
            Vector3 position = transform.position;
            currentLookAhead = Mathf.SmoothDamp(currentLookAhead, lookAhead, ref lookAheadVelocity, lookAheadSmoothTime);
            position.x = target.position.x + currentLookAhead;
            position.y = GetFollowHeight(position.y);
            transform.position = position;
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
