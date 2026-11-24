using UnityEngine;

namespace Escape.MovementPrototype
{
    [DisallowMultipleComponent]
    public sealed class IntakeHud : MonoBehaviour
    {
        [SerializeField] private GameObject jumpButton;
        [SerializeField] private GameObject slideButton;
        [SerializeField] private UnityEngine.UI.Text areaLabel;
        [SerializeField] private GameObject speedIndicator;
        [SerializeField] private UnityEngine.UI.Image speedFill;
        [SerializeField] private UnityEngine.UI.Image pursuitWarning;

        /// <summary>오프닝과 결과 연출 중에는 추격 화면과 조작 버튼을 숨긴다.</summary>
        /// <param name="visible">추격 중이면 <c>true</c>.</param>
        internal void SetRunning(bool visible)
        {
            jumpButton.SetActive(visible);
            slideButton.SetActive(visible);
            areaLabel.transform.parent.gameObject.SetActive(visible);
            if (!visible)
            {
                speedIndicator.SetActive(false);
                pursuitWarning.gameObject.SetActive(false);
            }
        }

        /// <summary>주행 중 현재 구역과 활성 효과를 화면에 갱신한다.</summary>
        /// <param name="area">현재 구역 또는 체크포인트 알림에 사용할 이름.</param>
        /// <param name="speedFraction">남은 신발 효과 시간 비율.</param>
        /// <param name="danger">괴물의 근접 위험도. 0이면 경고를 숨긴다.</param>
        /// <param name="anticipatingDash">괴물이 돌진을 예고하고 있으면 <c>true</c>.</param>
        internal void UpdateRun(string area, float speedFraction, float danger, bool anticipatingDash)
        {
            areaLabel.text = area;
            speedIndicator.SetActive(speedFraction > 0f);
            speedFill.fillAmount = speedFraction;

            bool dangerVisible = danger > 0f || anticipatingDash;
            pursuitWarning.gameObject.SetActive(dangerVisible);
            if (dangerVisible)
            {
                float signal = anticipatingDash ? 1f : Mathf.Lerp(0.35f, 0.9f, danger);
                float pulse = 0.83f + 0.17f * Mathf.Sin(Time.time * (anticipatingDash ? 16f : 8f));
                pursuitWarning.color = new Color(1f, 1f, 1f, signal * pulse);
            }
        }
    }
}
