using UnityEngine;

namespace FarmGuard
{
    /// <summary>
    /// Port dari ItemDrop.tscn: koin yang diambil pemain dengan menyentuhnya (+1 koin).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ItemDrop : MonoBehaviour
    {
        bool _taken;

        void OnTriggerEnter2D(Collider2D other)
        {
            if (_taken || other.attachedRigidbody == null || other.attachedRigidbody.GetComponent<Player>() == null)
                return;
            _taken = true;
            if (GameManager.Instance != null)
                GameManager.Instance.AddCoin(1);
            Destroy(gameObject);
        }
    }
}
