using UnityEngine;

namespace FarmGuard
{
    /// <summary>Petunjuk kontrol singkat di awal gameplay yang memudar sendiri.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ControlsHint : MonoBehaviour
    {
        public float showSeconds = 8f;
        public float fadeSeconds = 1.5f;

        public const string Text =
            "<b>A/D</b> or <b>Arrows</b>: move     <b>W</b> / <b>Space</b>: jump     " +
            "<b>J</b> / <b>X</b> / <b>Click</b>: attack (hold)     <b>P</b> / <b>Esc</b>: pause & settings";

        CanvasGroup _group;
        float _t;

        void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
        }

        void Update()
        {
            // Dibatasi per frame: setelah jendela tidak fokus atau scene baru dimuat, satu frame bisa
            // mencatat jeda yang panjang dan membuat petunjuk langsung hilang.
            _t += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            _group.alpha = Mathf.Clamp01(1f - (_t - showSeconds) / fadeSeconds);
            if (_t > showSeconds + fadeSeconds)
                gameObject.SetActive(false);
        }
    }
}
