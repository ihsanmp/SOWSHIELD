using System;
using UnityEngine;

namespace SowShield
{
    /// <summary>Isi simpanan progres (sama dengan versi web, modifikasi/save_game.gd).</summary>
    [Serializable]
    public class SaveData
    {
        public int level = 1;
        public int atk, maxHp, armor, hp;
        public int atkPoints, hpPoints, armorPoints, magicPoints;
        public int coin, kills, eliteKills, solved;
    }

    /// <summary>
    /// Simpan progres supaya permainan bisa dilanjutkan kapan saja:
    /// - Disimpan otomatis di awal tiap level (checkpoint) dan setelah tiap upgrade STATUS.
    /// - Gameplay selalu memuat simpanan bila ada: CONTINUE di lobby dan CONTINUE di layar Game Over
    ///   mengulang dari awal level terakhir yang tersimpan.
    /// - START di lobby dan RESTART di menu pause memulai permainan baru dari hari 1 (simpanan dihapus);
    ///   menang (VICTORY) juga menghapus simpanan.
    /// Disimpan di PlayerPrefs (JSON).
    /// </summary>
    public static class SaveGame
    {
        const string Key = "sowshield_save";

        public static bool HasSave => PlayerPrefs.HasKey(Key);

        public static void Save(SaveData data)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static SaveData Load()
        {
            if (!HasSave)
                return null;
            try
            {
                return JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveGame] Simpanan rusak, diabaikan: " + e.Message);
                return null;
            }
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
