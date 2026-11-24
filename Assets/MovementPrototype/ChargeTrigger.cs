using UnityEngine;

namespace Escape.MovementPrototype
{
    /// <summary>러너가 이 영역에 들어오면 몬스터가 예고 뒤 한 번 돌진한다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class ChargeTrigger : MonoBehaviour
    {
        [SerializeField] private PrototypePursuer pursuer;
        [SerializeField, Min(0f)] private float windup = 0.9f;
        [SerializeField, Min(0f)] private float dash = 0.8f;
        [SerializeField, Min(1f)] private float speedMultiplier = 1.6f;

        private bool fired;

        /// <summary>재시도할 때 다시 돌진할 수 있게 되돌린다.</summary>
        public void ResetTrigger()
        {
            fired = false;
        }

        /// <summary>코스를 배치할 때 돌진할 몬스터와 돌진 값을 지정한다.</summary>
        /// <param name="target">돌진할 몬스터.</param>
        /// <param name="windupSeconds">예고 시간(초).</param>
        /// <param name="dashSeconds">돌진 시간(초).</param>
        /// <param name="multiplier">돌진 중 추격 속도 배율.</param>
        internal void Configure(PrototypePursuer target, float windupSeconds, float dashSeconds, float multiplier)
        {
            pursuer = target;
            windup = windupSeconds;
            dash = dashSeconds;
            speedMultiplier = multiplier;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (fired || !other.TryGetComponent(out PrototypeRunner runner) || runner.HasEnded)
            {
                return;
            }

            fired = pursuer.BeginCharge(windup, dash, speedMultiplier);
        }
    }
}
