using UnityEngine;
using UnityEngine.UI;

namespace Escape.MovementPrototype
{
    /// <summary>
    /// 몬스터가 가까워지면 화면 왼쪽 가장자리를 붉게 밝히고 발소리를 키운다.
    /// 소리를 꺼도 위험을 알 수 있도록 시각 경고가 항상 같은 정보를 전달한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PursuitWarning : MonoBehaviour
    {
        [SerializeField] private PrototypeRunner runner;
        [SerializeField] private PrototypePursuer pursuer;
        [SerializeField] private Graphic edgeGlow;
        [SerializeField] private AudioSource footsteps;
        [Tooltip("이 간격부터 경고를 보이기 시작한다.")]
        [SerializeField, Min(0f)] private float warnGap = 2.6f;
        [Tooltip("이 간격 이하에서 경고가 가장 강하다.")]
        [SerializeField, Min(0f)] private float dangerGap = 0.6f;
        [SerializeField, Min(0f)] private float pulseRate = 7f;
        [SerializeField, Range(0f, 1f)] private float maxFootstepVolume = 0.9f;

        /// <summary>현재 경고 강도. 0이면 경고가 없고 1이면 가장 가깝다.</summary>
        public float Intensity { get; private set; }

        private void Update()
        {
            float intensity = 0f;
            if (runner.HasStarted && !runner.HasEnded)
            {
                intensity = Mathf.InverseLerp(warnGap, dangerGap, pursuer.GapToRunner);
                if (pursuer.IsCharging)
                {
                    // A charge is announced before it starts, so the edge flares even while the gap is still safe.
                    intensity = Mathf.Max(intensity, 0.75f);
                }
            }

            Intensity = intensity;
            if (edgeGlow != null)
            {
                float pulse = 0.8f + 0.2f * Mathf.Sin(Time.time * pulseRate);
                Color color = edgeGlow.color;
                color.a = intensity * pulse;
                edgeGlow.color = color;
            }

            if (footsteps != null)
            {
                footsteps.volume = intensity * maxFootstepVolume;
                if (intensity > 0f && !footsteps.isPlaying)
                {
                    footsteps.Play();
                }
                else if (intensity <= 0f && footsteps.isPlaying)
                {
                    footsteps.Stop();
                }
            }
        }
    }
}
