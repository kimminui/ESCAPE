using UnityEngine;

namespace Escape.MovementPrototype
{
    /// <summary>
    /// 카메라의 자식으로 둔 반복 배경 한 장을 카메라보다 느리게 흘려 보낸다.
    /// SpriteRenderer는 Tiled 그리기 모드로 두고 가로 크기를 스프라이트 폭의 3배로 맞춘다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    // PrototypeCamera.LateUpdate가 옮긴 이번 프레임의 카메라 위치를 읽도록 그 뒤에 실행한다.
    [DefaultExecutionOrder(100)]
    public sealed class ParallaxBackgroundLayer : MonoBehaviour
    {
        [Tooltip("0이면 화면에 고정되고 1이면 코스와 같은 속도로 지나간다.")]
        [SerializeField, Range(0f, 1f)] private float scrollFactor = 0.2f;

        private Transform viewTransform;
        private float tileWidth;
        private float restLocalX;

        private void Awake()
        {
            SpriteRenderer layer = GetComponent<SpriteRenderer>();
            viewTransform = transform.parent;
            tileWidth = layer.sprite.bounds.size.x * transform.localScale.x;
            restLocalX = transform.localPosition.x;
        }

        private void LateUpdate()
        {
            // 한 장 폭만큼 흘러가면 처음 위치로 돌아온다. 좌우로 한 장씩 더 그려 두었으므로 이음매가 화면에 보이지 않는다.
            float scrolled = Mathf.Repeat(viewTransform.position.x * scrollFactor, tileWidth);
            Vector3 position = transform.localPosition;
            position.x = restLocalX + tileWidth * 0.5f - scrolled;
            transform.localPosition = position;
        }
    }
}
