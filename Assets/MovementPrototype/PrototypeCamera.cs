using UnityEngine;

namespace Escape.MovementPrototype
{
    [DisallowMultipleComponent]
    public sealed class PrototypeCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float lookAhead = 3.4f;

        private void LateUpdate()
        {
            Vector3 position = transform.position;
            position.x = target.position.x + lookAhead;
            transform.position = position;
        }
    }
}
