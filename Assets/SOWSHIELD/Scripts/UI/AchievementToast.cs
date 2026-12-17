using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SowShield
{
    /// <summary>
    /// Pemberitahuan "ACHIEVEMENT UNLOCKED!" di tengah bawah layar (sama dengan versi web, achievement_toast.gd).
    /// Beberapa achievement sekaligus ditampilkan bergantian. Tetap berjalan saat game dijeda (kuis, VICTORY) dan
    /// tetap ada saat pindah scene.
    /// </summary>
    public class AchievementToast : MonoBehaviour
    {
        public const float ShownY = 587f; // di area tanah, supaya jalur musuh tidak tertutup
        public const float HiddenY = 660f;
        const float Slide = 0.3f;
        const float Hold = 2.6f;

        public RectTransform card;
        public Image icon;
        public TMP_Text title;
        public TMP_Text description;
        [Tooltip("Logo, urutannya sama dengan Achievements.List.")]
        public Sprite[] icons;

        static AchievementToast _instance;
        static bool _dirty;
        static readonly Queue<int> Waiting = new Queue<int>();
        bool _busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _instance = null;
            _dirty = false;
            Waiting.Clear();
        }

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            card.gameObject.SetActive(false);
        }

        public static void Push(int index) => Waiting.Enqueue(index);

        public static void RequestSave() => _dirty = true;

        void LateUpdate()
        {
            if (_dirty)
            {
                _dirty = false;
                PlayerPrefs.Save();
            }
            if (!_busy && Waiting.Count > 0)
                StartCoroutine(ShowAll());
        }

        IEnumerator ShowAll()
        {
            _busy = true;
            while (Waiting.Count > 0)
            {
                var index = Waiting.Dequeue();
                var item = Achievements.List[index];
                icon.sprite = icons[index];
                title.text = item.title;
                description.text = item.description;
                card.gameObject.SetActive(true);
                yield return Move(HiddenY, ShownY, true);
                yield return new WaitForSecondsRealtime(Hold);
                yield return Move(ShownY, HiddenY, false);
                card.gameObject.SetActive(false);
            }
            _busy = false;
        }

        IEnumerator Move(float from, float to, bool easeOut)
        {
            for (var t = 0f; t < Slide; t += Time.unscaledDeltaTime)
            {
                var k = t / Slide;
                k = easeOut ? 1f - (1f - k) * (1f - k) : k * k;
                SetY(Mathf.Lerp(from, to, k));
                yield return null;
            }
            SetY(to);
        }

        void SetY(float y) => card.anchoredPosition = new Vector2(card.anchoredPosition.x, -y);
    }
}
