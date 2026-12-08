using UnityEngine;

namespace MB13.Aipocalypse.Core.Debugging
{
    // A firing range target that walks back and forth along its parent's X at a steady speed, from where it was placed out to
    // HalfWidth either side. Game time, so slow motion and pause apply.
    public sealed class MovingTarget : MonoBehaviour
    {
        [SerializeField, Min(0f), Tooltip("Metres per second (a goblin walks about 1.5, runs about 4.5)")] float _speed = 1.5f;
        [SerializeField, Min(0.1f), Tooltip("How far it goes either side of where it was placed, metres")] float _halfWidth = 3f;

        Vector3 _home;
        float _travelled;

        void Awake() => _home = transform.localPosition;

        void Update()
        {
            _travelled += _speed * Time.deltaTime;
            transform.localPosition = _home + Vector3.right * Offset(_travelled, _halfWidth);
        }

        // A triangle wave: out to +halfWidth, back through the start to -halfWidth, and home again every 4 × halfWidth metres.
        public static float Offset(float travelled, float halfWidth)
        {
            float lap = Mathf.Repeat(travelled + halfWidth, 4f * halfWidth);
            return lap < 2f * halfWidth ? lap - halfWidth : 3f * halfWidth - lap;
        }
    }
}
