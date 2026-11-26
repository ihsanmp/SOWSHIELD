using UnityEngine;

namespace FarmGuard
{
    /// <summary>
    /// Akar UI berukuran 1152x648 (koordinat UI game asli) yang ditarik ke seluruh layar,
    /// sama seperti kamera (ScreenStretch). Semua elemen UI diletakkan di dalamnya dengan
    /// koordinat kiri-atas seperti di Godot.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class UIStretchRoot : MonoBehaviour
    {
        RectTransform _rect;
        Canvas _canvas;

        void Awake()
        {
            _rect = (RectTransform)transform;
            _canvas = GetComponentInParent<Canvas>();
            Fit();
        }

        void LateUpdate() => Fit();

        void Fit()
        {
            var factor = _canvas != null ? _canvas.scaleFactor : 1f;
            _rect.sizeDelta = new Vector2(Px.ScreenW, Px.ScreenH);
            _rect.localScale = new Vector3(Screen.width / factor / Px.ScreenW, Screen.height / factor / Px.ScreenH, 1f);
        }
    }
}
