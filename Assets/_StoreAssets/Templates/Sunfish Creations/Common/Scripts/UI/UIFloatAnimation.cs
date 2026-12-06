using UnityEngine;

namespace SunfishCreations.Common
{
    /// <summary>
    /// Bobs a UI element up and down around its starting anchored position, used to draw the eye to
    /// prompts such as an arrow pointing at a button.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class UIFloatAnimation : MonoBehaviour
    {
        private const float FullCycleRadians = Mathf.PI * 2f;

        [Header("Float Settings")]
        [Tooltip("How far the element moves up and down from its starting position, in pixels.")]
        [SerializeField] private float amplitude = 20f;

        [Tooltip("How fast the element bobs. Higher values bob faster.")]
        [SerializeField] private float speed = 2f;

        [Tooltip("Starts at a random point of the bob so several floating elements do not move in sync.")]
        [SerializeField] private bool startRandomPhase = true;

        private RectTransform rectTransform;
        private Vector2 startPosition;
        private float timeOffset;

        private void Awake()
        {
            rectTransform = (RectTransform)transform;
            startPosition = rectTransform.anchoredPosition;
            timeOffset = startRandomPhase ? Random.Range(0f, FullCycleRadians) : 0f;
        }

        private void OnDisable()
        {
            // Leave the element at its authored position so layout tools and the next enable start clean.
            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = startPosition;
            }
        }

        private void Update()
        {
            float verticalOffset = Mathf.Sin((Time.time * speed) + timeOffset) * amplitude;
            rectTransform.anchoredPosition = new Vector2(startPosition.x, startPosition.y + verticalOffset);
        }
    }
}
