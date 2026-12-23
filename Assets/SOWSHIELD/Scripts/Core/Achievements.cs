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
        // Kunci PlayerPrefs = "sowshield_achievement_" + nama huruf kecil; nama lama tidak boleh diganti.
        public enum Stat { Kills, Elites, Bosses, Dragons, Level, Wins, Quiz, Coins, Flyers, Knights, Giants, Golems,
            HardWins, Flawless, Revives, Magic }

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

        /// <summary>
        /// 24 achievement, 12 per halaman panel. Id dan nama stat lama tidak diubah supaya kemajuan pemain tetap ada.
        /// Achievement terbuka bila stat >= target (tidak disimpan per id), jadi target lama hanya boleh tetap atau turun.
        /// Boss per hari: ksatria (5), Giant Goblin (10), golem (15), naga (20). Sama dengan achievements.gd.
        /// </summary>
        public static readonly Item[] List =
        {
            new Item("kills_1", "First Blood", "Defeat your first enemy", Stat.Kills, 1),
            new Item("kills_100", "Monster Hunter", "Defeat 100 enemies", Stat.Kills, 100),
            new Item("kills_500", "Field Marshal", "Defeat 500 enemies", Stat.Kills, 500),
            new Item("kills_1000", "Army Breaker", "Defeat 1,000 enemies", Stat.Kills, 1000),
            new Item("elites_50", "Elite Slayer", "Defeat 50 elite soldiers", Stat.Elites, 50),
            new Item("flyers_50", "Sky Hunter", "Defeat 50 flying monsters", Stat.Flyers, 50),
            new Item("knight_1", "Knight Breaker", "Defeat the knight on day 5", Stat.Knights, 1),
            new Item("giant_1", "Giant Toppler", "Defeat the Giant Goblin on day 10", Stat.Giants, 1),
            new Item("golem_1", "Stone Crusher", "Defeat the golem on day 15", Stat.Golems, 1),
            new Item("dragon_1", "Dragon Slayer", "Defeat the dragon on day 20", Stat.Dragons, 1),
            new Item("bosses_5", "Boss Slayer", "Defeat 5 bosses", Stat.Bosses, 5),
            new Item("bosses_20", "Boss Hunter", "Defeat 20 bosses", Stat.Bosses, 20),
            new Item("level_5", "Sprout", "Reach level 5", Stat.Level, 5),
            new Item("level_10", "Green Thumb", "Reach level 10", Stat.Level, 10),
            new Item("level_15", "Harvest Keeper", "Reach level 15", Stat.Level, 15),
            new Item("level_20", "Farm Veteran", "Reach level 20", Stat.Level, 20),
            new Item("wins_1", "Farm Savior", "Win the game", Stat.Wins, 1),
            new Item("wins_10", "Living Legend", "Win the game 10 times", Stat.Wins, 10),
            new Item("hard_win", "Iron Farmer", "Win the game on HARD difficulty", Stat.HardWins, 1),
            new Item("flawless_5", "Untouchable", "Clear 5 days without losing any HP", Stat.Flawless, 5),
            new Item("revives_10", "Back on Your Feet", "Get back up 10 times after falling", Stat.Revives, 10),
            new Item("magic_50", "Spellcaster", "Cast MAGIC 50 times", Stat.Magic, 50),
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
