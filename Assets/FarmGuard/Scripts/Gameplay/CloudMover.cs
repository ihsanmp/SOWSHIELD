using UnityEngine;

namespace FarmGuard
{
    /// <summary>
    /// Port dari cloud_1.gd / cloud_2.gd / cloud_3.gd: awan bergerak ke kanan lalu muncul lagi dari kiri.
    /// Nilai dalam piksel Godot.
    /// </summary>
    public class CloudMover : MonoBehaviour
    {
        public float speed = 20f;
        public float resetX = -300f;
        public float startX = 1280f;

        void Update()
        {
            var x = transform.position.x * Px.PerUnit + Px.ScreenW / 2f;
            x += speed * Time.deltaTime;
            if (x > startX)
                x = resetX;
            var p = transform.position;
            p.x = (x - Px.ScreenW / 2f) / Px.PerUnit;
            transform.position = p;
        }
    }
}
