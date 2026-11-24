using UnityEngine;
using UnityEngine.UI;

namespace Escape.MovementPrototype
{
    /// <summary>러너의 속도 신발 효과가 남아 있는 동안 HUD 아이콘과 줄어드는 시간 바, 러너의 속도 효과를 보인다.</summary>
    [DisallowMultipleComponent]
    public sealed class SpeedBoostPresenter : MonoBehaviour
    {
        [SerializeField] private PrototypeRunner runner;
        [SerializeField] private GameObject hudGroup;
        [SerializeField] private Image timerFill;
        [SerializeField] private GameObject runnerEffect;

        private void LateUpdate()
        {
            float duration = runner.SpeedBoostDuration;
            bool active = !runner.HasEnded && runner.SpeedBoostRemaining > 0f && duration > 0f;
            SetActive(hudGroup, active);
            SetActive(runnerEffect, active);
            if (active && timerFill != null)
            {
                timerFill.fillAmount = runner.SpeedBoostRemaining / duration;
            }
        }

        private static void SetActive(GameObject target, bool active)
        {
            if (target != null && target.activeSelf != active)
            {
                target.SetActive(active);
            }
        }
    }
}
