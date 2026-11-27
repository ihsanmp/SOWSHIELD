using System;
using UnityEngine;

namespace SowShield
{
    /// <summary>
    /// Meniru node Timer di Godot: wait_time, one_shot, autostart, is_stopped() dan sinyal timeout.
    /// Timer yang tidak one_shot terus berulang dan tidak pernah "berhenti" sendiri.
    /// </summary>
    public class GodotTimer : MonoBehaviour
    {
        public float waitTime = 1f;
        public bool oneShot;
        public bool autostart;

        public event Action Timeout;

        float _left;
        bool _running;

        public bool IsStopped => !_running;

        void Start()
        {
            if (autostart && !_running)
                StartTimer();
        }

        public void StartTimer()
        {
            _left = waitTime;
            _running = true;
        }

        public void Stop() => _running = false;

        void Update()
        {
            if (!_running)
                return;
            _left -= Time.deltaTime;
            if (_left > 0f)
                return;
            if (oneShot)
                _running = false;
            else
                _left += waitTime;
            Timeout?.Invoke();
        }
    }
}
