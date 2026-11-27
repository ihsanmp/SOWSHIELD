using UnityEngine;

namespace SowShield
{
    /// <summary>
    /// Konversi koordinat dari game asli (Godot, piksel, sumbu Y ke bawah, layar 1152x648)
    /// ke dunia Unity (1 unit = 100 piksel, sumbu Y ke atas, kamera di tengah layar).
    /// </summary>
    public static class Px
    {
        public const float PerUnit = 100f;
        public const float ScreenW = 1152f;
        public const float ScreenH = 648f;

        /// <summary>Posisi layar Godot (x, y) ke posisi dunia Unity.</summary>
        public static Vector3 World(float x, float y) =>
            new Vector3((x - ScreenW / 2f) / PerUnit, (ScreenH / 2f - y) / PerUnit, 0f);

        /// <summary>Offset lokal Godot (dx, dy) ke offset lokal Unity.</summary>
        public static Vector3 Local(float dx, float dy) => new Vector3(dx / PerUnit, -dy / PerUnit, 0f);

        /// <summary>Ukuran piksel ke ukuran unit.</summary>
        public static Vector2 Size(float w, float h) => new Vector2(w / PerUnit, h / PerUnit);

        /// <summary>Kecepatan/percepatan piksel ke unit.</summary>
        public static float U(float px) => px / PerUnit;
    }
}
