using UnityEngine;

namespace SowShield
{
    /// <summary>
    /// Kamera selalu menampilkan area dasar 1152x648 dan menariknya ke seluruh layar
    /// (setara stretch aspect "ignore" di game asli): tanpa pita hitam, proporsi sedikit
    /// berubah di layar yang bukan 16:9.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ScreenStretch : MonoBehaviour
    {
        Camera _cam;

        void Awake() => _cam = GetComponent<Camera>();

        void LateUpdate()
        {
            var hw = Px.ScreenW / 2f / Px.PerUnit;
            var hh = Px.ScreenH / 2f / Px.PerUnit;
            _cam.orthographicSize = hh;
            _cam.projectionMatrix = Matrix4x4.Ortho(-hw, hw, -hh, hh, _cam.nearClipPlane, _cam.farClipPlane);
        }
    }
}
