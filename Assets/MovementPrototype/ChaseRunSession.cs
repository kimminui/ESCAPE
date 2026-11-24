using UnityEngine;

namespace Escape.MovementPrototype
{
    /// <summary>
    /// 한 번의 플레이 안에서 재시도 위치를 관리한다. 체크포인트 전 실패는 첫 추격 지점, 이후 실패는 체크포인트에서
    /// 다시 시작하며 오프닝은 다시 재생하지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ChaseRunSession : MonoBehaviour
    {
        [SerializeField] private PrototypeRunner runner;
        [SerializeField] private PrototypePursuer pursuer;
        [Tooltip("체크포인트에서 다시 시작할 때 러너 발과 몬스터 발 사이의 수평 거리.")]
        [SerializeField, Min(0f)] private float checkpointLead = 6f;

        private Vector2 chaseStartRunner;
        private Vector2 chaseStartPursuer;
        private bool hasChaseStart;
        private ChaseCheckpoint activeCheckpoint;

        /// <summary>현재 활성화된 체크포인트. 없으면 <c>null</c>이다.</summary>
        public ChaseCheckpoint ActiveCheckpoint => activeCheckpoint;

        /// <summary>첫 추격을 시작한 위치를 기록한다. 체크포인트 전 실패는 이 위치에서 다시 시작한다.</summary>
        /// <param name="runnerFeet">추격을 시작할 때 러너의 발 위치.</param>
        /// <param name="pursuerFeet">추격을 시작할 때 몬스터의 발 위치.</param>
        public void SetChaseStart(Vector2 runnerFeet, Vector2 pursuerFeet)
        {
            chaseStartRunner = runnerFeet;
            chaseStartPursuer = pursuerFeet;
            hasChaseStart = true;
        }

        /// <summary>체크포인트를 활성화한다. 같은 체크포인트나 더 앞선 체크포인트는 무시한다.</summary>
        /// <param name="checkpoint">러너가 지나간 체크포인트.</param>
        /// <returns>이번 호출로 새로 활성화했으면 <c>true</c>.</returns>
        public bool ActivateCheckpoint(ChaseCheckpoint checkpoint)
        {
            if (activeCheckpoint != null && activeCheckpoint.transform.position.x >= checkpoint.transform.position.x)
            {
                return false;
            }

            activeCheckpoint = checkpoint;
            return true;
        }

        /// <summary>
        /// 포획 뒤 재시도한다. 러너와 몬스터를 재시작 위치에 두고 속도 효과와 입력을 비우며, 다시 달릴 구간의 신발과 돌진을 되살린다.
        /// </summary>
        public void Retry()
        {
            if (!hasChaseStart)
            {
                SetChaseStart(runner.transform.position, pursuer.transform.position);
            }

            Vector2 runnerFeet = chaseStartRunner;
            Vector2 pursuerFeet = chaseStartPursuer;
            if (activeCheckpoint != null)
            {
                runnerFeet = activeCheckpoint.RespawnPoint;
                pursuerFeet = runnerFeet + Vector2.left * checkpointLead;
            }

            runner.Restart(runnerFeet);
            pursuer.Restart(pursuerFeet);

            float replayFrom = pursuerFeet.x;
            foreach (SpeedShoePickup pickup in FindObjectsByType<SpeedShoePickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (pickup.transform.position.x >= replayFrom)
                {
                    pickup.ResetPickup();
                }
            }

            foreach (ChargeTrigger charge in FindObjectsByType<ChargeTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (charge.transform.position.x >= replayFrom)
                {
                    charge.ResetTrigger();
                }
            }
        }
    }
}
