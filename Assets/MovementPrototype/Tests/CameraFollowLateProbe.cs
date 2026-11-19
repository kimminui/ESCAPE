using System;
using UnityEngine;

namespace Escape.MovementPrototype.Tests
{
    /// <summary>
    /// 다른 컴포넌트의 LateUpdate가 모두 끝난 뒤 매 프레임 콜백을 호출한다.
    /// 배치 모드에서는 WaitForEndOfFrame을 쓸 수 없으므로, 렌더링될 러너와 카메라 위치를 이 시점에 검사한다.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public sealed class CameraFollowLateProbe : MonoBehaviour
    {
        /// <summary>LateUpdate 마지막 단계에서 호출할 검사. 비어 있으면 아무것도 하지 않는다.</summary>
        public Action OnLateUpdate { get; set; }

        private void LateUpdate()
        {
            OnLateUpdate?.Invoke();
        }
    }
}
