# SOWSHIELD (Unity)

Recreate game **SOWSHIELD** dari build web Godot 4.4 (`D:\SOWSHIELD-Web`) ke Unity **6000.3.25f1** (URP 2D).
Isi dan perilakunya mengikuti versi web yang sudah dimodifikasi: tanpa login, wallet, maupun quest NFT;
Settings berisi MUSIC dan SOUND FX (slider), DIFFICULTY dan QUIZ (EASY/NORMAL/HARD), semuanya tersimpan (layar penuh lewat F11); ada panel HOW TO PLAY. DIFFICULTY mengatur kekuatan musuh: EASY = HP x0,75 dan serangan x0,6, NORMAL apa adanya, HARD = HP x1,4 dan serangan x1,5 (prajurit, elite, dan boss; berlaku untuk musuh yang muncul setelah diganti). Lompatan pemain sekitar 120 px, asli 80 px (`Player.jumpForce` = -490). Langit-langit tak terlihat dari tilemap asli (baris tile transparan di y 488-504, ~24 px di atas kepala pemain) dibuang dari `Editor/tanah_gameplay.json`, karena memotong lompatan.

## Menjalankan
Di Unity Editor cukup tekan **Play** (atau menu **SOWSHIELD > Play Game**): game selalu dimulai dari Lobby, scene apa pun yang sedang terbuka (`Editor/PlayFromLobby.cs`).

1. Buka proyek di Unity Hub (`D:\SOWSHIELD-Unity`).
2. Buka `Assets/SOWSHIELD/Scenes/Lobby.unity`, lalu tekan Play.

Kontrol (dibuat lebih mudah dari versi asli, lihat `Scripts/Core/GameInput.cs`):

| Aksi | Keyboard | Mouse / Gamepad |
|---|---|---|
| Jalan | A/D atau panah kiri/kanan | Stik kiri / D-pad |
| Lompat | W, panah atas, Space, Enter | Tombol A (bawah) |
| Serang | J, K, X — tahan untuk menyerang terus | Klik kiri (bukan di atas tombol UI) / tombol X (kiri) / RT |
| Ganti senjata (pedang / busur) | — | Klik kanan mouse/trackpad / RB |
| Bidik busur | — | Kursor mouse / stik kanan (tanpa stik: ke arah hadap) |
| Menu pause | P / Esc atau ikon pause di kanan atas: menu pause (CONTINUE, RESTART, SETTINGS, EXIT ke lobby). Esc lebih dulu menutup popup setting / panel upgrade / HOW TO PLAY yang terbuka | Start / Select |
| Kuis | 1-4 memilih jawaban, R soal baru (setelah salah), Esc membatalkan kuis upgrade | |
| Layar penuh | F11 | |

**Achievement:** tombol piala di kanan atas menu utama membuka 24 achievement dalam 2 halaman (tombol < dan > atau panah kiri/kanan), mis. kalahkan tiap boss (ksatria hari 5, Giant Goblin hari 10, golem hari 15, naga hari 20), capai level 5/10/15/20, menang di HARD, selesaikan hari tanpa kehilangan nyawa, dengan logo dan kemajuannya. Angkanya dikumpulkan dari semua permainan dan disimpan terpisah dari simpanan progres (`Scripts/Core/Achievements.cs`), jadi START, RESTART, dan VICTORY tidak menghapusnya. Saat terbuka, pemberitahuan muncul di bawah layar (`AchievementToast`). Logo dibuat `alat/buat_achievement.py` di proyek web.


## Perubahan gameplay (sama dengan versi web)
- **20 level, bukan hari berbasis waktu** (`GameManager`, `EnemySpawner`): musuh 3 di level 1, +2 per level sampai level 10, lalu +1 per level; boss di level 5 (ksatria), 10 (Giant Goblin), 15 (Golem), dan 20 (naga). Level naik setelah semua musuh level itu dikalahkan; siklus siang/malam dihapus. Saat ganti hari: kuis pemulihan HP (kalau HP tidak penuh), layar langsung gelap dengan teks besar "DAY n" (~2,35 detik), lalu level berikutnya. Setelah level 20: layar VICTORY (RESTART / MAIN MENU).
- **Jarak serang musuh dari tengah badan** (`Enemy.bodyAttackRange` = 45 px): di game asli prajurit yang datang dari kanan berhenti terlalu jauh dan tidak pernah bisa melukai pemain.
- **Boss diperbaiki** (`Scripts/Gameplay/BossEnemy.cs`, sama dengan `modifikasi/enemy_3.gd` di web): menyerang berulang (jeda 1,8 detik, pukulan mendarat 0,35 detik setelah ayunan), jarak serang diukur dari tengah badan, statistik per level boss (level 5: HP 120 / damage 8 / defense 3; level 10: HP 170 / 11 / 4). Di game asli boss hanya menyerang sekali, sering meleset, dan pukulan pemain hanya mengurangi 1 HP. Bar HP boss tampil di tengah atas (`Scripts/UI/BossHpBar.cs`).
- **Busur (senjata kedua)** (`Scripts/Gameplay/Player.cs`, `Arrow.cs`, `GameInput`): klik kanan mouse/trackpad atau RB gamepad mengganti pedang dan busur. Busur dibidik dengan kursor (kursor berubah jadi tanda bidik) atau stik kanan gamepad; tombol serang menembakkan panah lurus 700 px/detik, damage 60% dari Power, jeda 0,55 detik. Panah memakai raycast tiap langkah fisika, berhenti di musuh atau tanah, dan memakai suara kena sesuai jenis musuh. Senjata aktif tampil di HUD di bawah koin. Gambar busur dan panah dibuat sendiri (`alat/buat_busur.py` di proyek web, `Art/Weapons`).
- **Monster dan boss raksasa** (aset CC0 LuizMelo, `Art/Monsters`; prefab Goblin, Skeleton, Mushroom, GiantGoblin dari builder, dipilih `EnemySpawner`): mulai level 3 sebagian musuh diganti monster Goblin (cepat, HP rendah), Skeleton (lambat, armor 1), atau Mushroom (HP tinggi); peluangnya 15% per level di atas level 2, paling banyak 60%. Boss level 10 adalah Giant Goblin: goblin diperbesar 3,5x, badan dan jangkauan serang lebih besar, pukulan mendarat saat tebasan berputar, nama "GIANT GOBLIN" di bar HP. Semua musuh berjalan 25% lebih lambat dari angka dasarnya (prajurit dan elite 60, boss ksatria 45, Goblin 83, Skeleton 45, Mushroom 53, Giant Goblin 41 piksel/detik). Pedang yang mengenai monster memakai suara sendiri (`sfx_kena_monster.wav`). Gambar disiapkan `alat/monster_art.py` di proyek web.
- **Kandang ayam sebagai base** (`Scripts/Gameplay/FarmBase.cs`, `Enemy.cs`, `BossEnemy.cs`): HP 100 dengan bar "BASE" di atas kandang (tidak pulih di antara hari). Musuh berjalan menuju kandang; pemain yang dekat (±90 px) dilawan dulu, musuh yang sampai di depan kandang memukulnya sekali tiap 1,5 detik (boss 1,8 detik) sebesar serangannya. Kandang berkedip merah, bergetar, dan makin gelap seiring HP turun. HP kandang habis: tulisan "THE FARM HAS FALLEN!" lalu layar game over. Di game asli musuh selalu mengejar pemain.
- **Musuh makin kuat tiap level** (`Scripts/Gameplay/Enemy.cs`): prajurit HP 15 + 2 per level, elite HP 20 + 3 per level; serangan +1 tiap 3 level, armor +1 tiap 4 level (level 10 di NORMAL: prajurit HP 33 / serangan 6 / armor 2, elite HP 47 / 8 / 2). Di game asli statistik musuh tidak pernah naik karena `get_current_day()` tidak ada.
- **Bar hati ikut upgrade Health** (`Scripts/Gameplay/HeartBar.cs`): 1 hati = 10 HP, setengah hati = 5 HP. Tiap upgrade Health menambah 5 HP (setengah ikon hati), sampai 10 hati (100 HP). HP tersisa dibulatkan ke atas per setengah hati, dan barisannya tetap di tengah kepala pemain.
- **Progress bar 20 level** di tengah atas (`Scripts/UI/LevelBar.cs`), menggantikan ikon matahari: level selesai berwarna emas, level sekarang terisi sesuai musuh yang dikalahkan, level boss berbingkai merah.
- **Kuis matematika sebelum nyawa bertambah** (`Scripts/UI/MathQuiz.cs`): saat naik level, HP hanya pulih penuh kalau soal dijawab benar (soal selalu muncul, juga saat HP penuh). Upgrade di panel STATUS (termasuk Health) langsung berlaku tanpa soal. Jawaban salah: nyawa tidak bertambah, ada tombol REFRESH (soal baru) dan EXIT (akhiri permainan, ke layar game over). Soal makin sulit seiring hari dan jumlah jawaban benar (7 tingkat, satu operasi per soal: penjumlahan, pengurangan, lalu paling sulit perkalian dan pembagian). Waktu game berhenti selama kuis. Kuis bangkit saat HP habis tidak menjeda game dan dibatasi 5 jawaban salah tiap kali jatuh (`Player.ReviveTries`): bila habis, pemain mati ("YOU DIED!"), lalu CONTINUE di layar Game Over mengulang hari yang sama dengan HP penuh.
- **Biaya upgrade naik per status, nilai koin naik seiring hari** (`UpgradePanel.StatCost` / `GameManager.CoinReward`): tiap status (Power, Health, Defense) punya biaya sendiri, 1 koin (tampil 10) untuk upgrade pertama lalu naik 1 koin setiap kali status itu di-upgrade (10, 20, 30, ...); nilai koin x1 di hari 1-3, x2 di hari 4-6, dst. Biaya tampil di bawah tiap tombol UPGRADE, nilai koin di bawah BACK.
- **Judul panel upgrade "STATUS"** (`Art/UI Upgrade/status_panel.png`, dibuat dengan `alat/judul_status.py` di proyek web). Selama panel STATUS terbuka, game dijeda (`UpgradePanel.IsOpen`); BACK atau Esc menutup panel dan melanjutkan game, P membuka menu pause.
- **Jembatan dan kaki musuh** (`Scripts/Gameplay/BridgeSag.cs`): gambar pemain dan musuh diturunkan mengikuti papan jembatan yang melengkung; musuh juga diturunkan `EnemyBase.footOffsetPx` (prajurit 4,6 px, boss 3,5 px) karena di game asli gambarnya sedikit di atas rumput. Hanya gambar yang digeser, fisika tetap.
- **Tombol keluar** (`Scripts/UI/ExitDialog.cs`): ikon power di kiri bawah menu utama membuka konfirmasi "Exit the game?" (CANCEL / CONFIRM, Esc = batal). CONFIRM menutup game. Ikon dibuat `alat/buat_ikon_power.py` di proyek web.
- **Menu pause**: CONTINUE, RESTART, SETTINGS, EXIT. Hanya tombol utama (CONTINUE, dan START di lobby) yang terang (`Art/UI/continue_terang.png`, `start_terang.png`); tombol lain diredupkan. Lapisan gelap memakai alpha 0,8 karena color space Linear membuat alpha 0,55 tampak lebih terang dari versi web.
- **Ikon game** (`Assets/SOWSHIELD/Art/icon.png`, 1024 px): gambar petani bertopi dengan pedang. Builder memasangnya sebagai ikon aplikasi (`PlayerSettings.SetIcons`), jadi ikut tampil di `SOWSHIELD.exe`, taskbar, dan shortcut. Versi web memakai gambar yang sama.
- **Efek suara** (`Assets/SOWSHIELD/Audio`): ayunan pedang, pedang mengenai musuh, pemain terkena serangan. Suara ayunan pedang dan pedang mengenai musuh berasal dari paket **Kenney** berlisensi **CC0** (domain publik, boleh dipakai dan disebarkan, kredit tidak wajib): `sfx_ayun.wav` = `knifeSlice2.ogg` (RPG Audio), `sfx_kena.wav` = `impactMetal_medium_000.ogg` (Impact Sounds), `sfx_kena_daging.wav` = `impactPunch_medium_000.ogg` dicampur `chop.ogg` (Impact Sounds + RPG Audio). Dikonversi ke WAV mono 44,1 kHz 16-bit dengan `alat/suara_kenney.py` di proyek web. Suara pemain terkena serangan (`sfx_sakit.wav`) tetap sintesis sendiri (`alat/buat_sfx.py` di proyek web). Lihat CREDITS.md.

## Terpasang di laptop (shortcut)
Game dan proyeknya tetap di drive D; yang dipasang hanya shortcut:
| Shortcut | Lokasi | Fungsi |
|---|---|---|
| **SOWSHIELD** | Desktop dan Start Menu > SOWSHIELD | Main game (`Builds\Windows\SOWSHIELD.exe`) |
| **SOWSHIELD - Edit di Unity** | Start Menu > SOWSHIELD | Buka proyek ini di Unity 6000.3.25f1 untuk dimodifikasi |
| **SOWSHIELD - Build Ulang** | Start Menu > SOWSHIELD | Jalankan `Build-SOWSHIELD.bat`: bangun ulang scene/prefab lalu `SOWSHIELD.exe` |
| **SOWSHIELD - Folder Proyek** | Start Menu > SOWSHIELD | Buka folder `D:\SOWSHIELD-Unity` |

Cara memodifikasi:
1. Buka **SOWSHIELD - Edit di Unity**, ubah skrip di `Assets/SOWSHIELD/Scripts` atau tata letak di `Assets/SOWSHIELD/Editor/SowShieldBuilder.cs` (scene dan prefab dibuat dari builder ini; perubahan langsung di scene akan tertimpa saat build ulang).
2. Coba dulu di Editor: buka `Assets/SOWSHIELD/Scenes/Lobby.unity`, tekan Play (menu **SOWSHIELD > Build Everything** setelah mengubah builder).
3. Tutup Unity Editor dan game, lalu jalankan **SOWSHIELD - Build Ulang**. Shortcut **SOWSHIELD** otomatis membuka versi terbaru.

Angka yang sering diubah: jumlah level (`GameManager.MaxLevel`), musuh per level dan level boss (`EnemySpawner.BaseEnemies`, `MaxEnemies`, `BossEvery`), HP awal (`Player.maxHp`, `HeartBar.maxHp`, `UpgradePanel.BaseHp`), soal kuis (`MathQuiz.MakeQuestion`).

## Versi Windows (.exe)
Hasil build ada di `Builds\Windows\SOWSHIELD.exe` (folder `Builds` tidak masuk git). Seluruh isi folder
`Builds\Windows` dibutuhkan, jadi salin satu folder itu kalau ingin memindahkan game. Game langsung dibuka layar penuh;
F11 untuk beralih ke mode jendela.

Membuat ulang .exe (Editor tertutup):
```powershell
& "D:\Unity\6000.3.25f1\Editor\Unity.exe" -batchmode -projectPath "D:\SOWSHIELD-Unity" -buildTarget Win64 -executeMethod SowShield.EditorTools.SowShieldBuilder.BuildWindows -quit -logFile "D:\SOWSHIELD-Unity\Logs\build_windows.log"
```

## Struktur
| Folder | Isi |
|---|---|
| `Assets/SOWSHIELD/Art` | Aset asli hasil ekstraksi dari `index.pck` (sprite, UI, background) + sprite UI tambahan di `Art/UI` |
| `Assets/SOWSHIELD/Resources/music.mp3` | Musik latar asli |
| `Assets/SOWSHIELD/Scripts/Core` | Lapisan peniru Godot: `GodotTimer`, `SpriteAnim` (AnimatedSprite2D), `AreaBox` (Area2D), `Px` (konversi koordinat), `MusicRoot`, peregangan layar |
| `Assets/SOWSHIELD/Scripts/Gameplay` | Port skrip GDScript: `GameManager` (GamePlayScene.gd), `Player`, `Enemy` (Enemy1/enemy_2), `BossEnemy` (enemy_3), `EnemySpawner`, `ItemDrop`, `HeartBar`, `CloudMover` |
| `Assets/SOWSHIELD/Scripts/UI` | Menu, Settings (`SettingsPanel`, nilai disimpan `Scripts/Core/GameSettings.cs`), HOW TO PLAY, panel upgrade |
| `Assets/SOWSHIELD/Editor/SowShieldBuilder.cs` | Membangun ulang semua scene dan prefab dari kode |
| `Assets/SOWSHIELD/Scenes` | `Lobby`, `Settings`, `Gameplay`, `GameOver` (hasil builder) |

## Membangun ulang scene dan prefab
Scene dan prefab dibuat oleh `SowShieldBuilder`, dengan posisi/ukuran dari scene Godot asli
(piksel, layar 1152x648, 1 unit Unity = 100 piksel). Jalankan lewat menu **SOWSHIELD → Build Everything**, atau:

```powershell
& "D:\Unity\6000.3.25f1\Editor\Unity.exe" -batchmode -projectPath "D:\SOWSHIELD-Unity" -executeMethod SowShield.EditorTools.SowShieldBuilder.BuildAll -quit -logFile "D:\SOWSHIELD-Unity\Logs\build.log"
```

Builder menimpa isi `Assets/SOWSHIELD/Scenes` dan `Assets/SOWSHIELD/Prefabs`; perubahan manual di sana akan hilang
saat builder dijalankan lagi.

## Perilaku asli yang sengaja dipertahankan
Supaya permainannya sama dengan versi web, beberapa keanehan di kode asli ikut dipertahankan
(semuanya diberi komentar di kodenya):
- Ada "langit-langit" tak terlihat di tilemap asli (y = 488 piksel) yang membatasi tinggi lompatan.
- Popup setting di gameplay tidak menghentikan permainan.
