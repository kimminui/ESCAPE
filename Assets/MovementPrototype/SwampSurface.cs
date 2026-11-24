using UnityEngine;

namespace Escape.MovementPrototype
{
    /// <summary>
    /// 늪 바닥 영역을 표시한다. 러너의 발바닥이 이 트리거 안에서 접지해 있는 동안 러너가 스스로 감속한다.
    /// 마른 발판은 이 영역보다 높게 두면 같은 구간에서도 감속하지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class SwampSurface : MonoBehaviour
    {
        private void Reset()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }
    }
}
