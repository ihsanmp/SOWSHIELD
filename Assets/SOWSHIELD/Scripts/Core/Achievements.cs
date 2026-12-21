using System;
using UnityEngine;

namespace SowShield
{
    /// <summary>
    /// Sistem ACHIEVEMENT (sama dengan versi web, modifikasi/achievements.gd):
    /// - Angka dikumpulkan seumur hidup dari semua permainan, disimpan di PlayerPrefs dengan kunci sendiri, terpisah
    ///   dari simpanan progres (SaveGame): START, RESTART, dan VICTORY tidak menghapusnya.
    /// - <see cref="Add"/> menambah angka (musuh, boss, menang, ...); <see cref="Reach"/> mencatat nilai tertinggi (level).
    /// - Saat target tercapai, pemberitahuan muncul di bawah layar (AchievementToast).
    /// - Daftarnya dibuka dengan tombol piala di kanan atas menu utama (AchievementPanel).
    /// Logo: alat/buat_achievement.py di proyek web (Art/Achievements/&lt;id&gt;.png dan &lt;id&gt;_locked.png).
    /// </summary>
    public static class Achievements
    {
        public enum Stat { Kills, Elites, Bosses, Dragons, Level, Wins, Quiz, Coins }

        public sealed class Item
        {
            public readonly string id, title, description;
            public readonly Stat stat;
            public readonly int target;

            public Item(string id, string title, string description, Stat stat, int target)
            {
                this.id = id;
                this.title = title;
                this.description = description;
                this.stat = stat;
                this.target = target;
            }

            public int Progress => Mathf.Min(Value(stat), target);
            public bool Unlocked => Value(stat) >= target;
        }

        public static readonly Item[] List =
        {
            new Item("kills_1", "First Blood", "Defeat your first enemy", Stat.Kills, 1),
            new Item("kills_100", "Monster Hunter", "Defeat 100 enemies", Stat.Kills, 100),
            new Item("kills_1000", "Army Breaker", "Defeat 1,000 enemies", Stat.Kills, 1000),
            new Item("elites_50", "Elite Slayer", "Defeat 50 elite soldiers", Stat.Elites, 50),
            new Item("bosses_5", "Boss Slayer", "Defeat 5 bosses", Stat.Bosses, 5),
            new Item("dragon_1", "Dragon Slayer", "Defeat the dragon on day 20", Stat.Dragons, 1),
            new Item("level_10", "Green Thumb", "Reach level 10", Stat.Level, 10),
            new Item("level_20", "Farm Veteran", "Reach level 20", Stat.Level, 20),
            new Item("wins_1", "Farm Savior", "Win the game", Stat.Wins, 1),
            new Item("wins_10", "Living Legend", "Win the game 10 times", Stat.Wins, 10),
            new Item("quiz_50", "Math Whiz", "Answer 50 math questions correctly", Stat.Quiz, 50),
            new Item("coins_10000", "Golden Harvest", "Collect 10,000 coins", Stat.Coins, 10000),
        };

        static string Key(Stat stat) => "sowshield_achievement_" + stat.ToString().ToLowerInvariant();

        public static int Value(Stat stat) => Mathf.Max(0, PlayerPrefs.GetInt(Key(stat), 0));

        public static int UnlockedCount
        {
            get
            {
                var n = 0;
                foreach (var item in List)
                    if (item.Unlocked)
                        n++;
                return n;
            }
        }

        public static void Add(Stat stat, int amount = 1) => Set(stat, Value(stat) + amount);

        public static void Reach(Stat stat, int reached) => Set(stat, reached);

        static void Set(Stat stat, int to)
        {
            var from = Value(stat);
            if (to <= from)
                return;
            PlayerPrefs.SetInt(Key(stat), to);
            // Ditulis ke penyimpanan di akhir frame oleh AchievementToast: banyak musuh bisa kalah sekaligus (MAGIC).
            AchievementToast.RequestSave();
            for (var i = 0; i < List.Length; i++)
                if (List[i].stat == stat && from < List[i].target && to >= List[i].target)
                    AchievementToast.Push(i);
        }
    }
}
