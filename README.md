# FarmGuard (Unity)

Recreate game **Farm Guard** dari build web Godot 4.4 (`D:\Farm-Guard-Windows`) ke Unity **6000.3.25f1** (URP 2D).
Isi dan perilakunya mengikuti versi web yang sudah dimodifikasi: tanpa login, wallet, maupun quest NFT;
Settings memakai slider musik; ada panel HOW TO PLAY.

## Menjalankan
1. Buka proyek di Unity Hub (`D:\FarmGuard-Unity`).
2. Buka `Assets/FarmGuard/Scenes/Lobby.unity`, lalu tekan Play.

Kontrol (dibuat lebih mudah dari versi asli, lihat `Scripts/Core/GameInput.cs`):

| Aksi | Keyboard | Mouse / Gamepad |
|---|---|---|
| Jalan | A/D atau panah kiri/kanan | Stik kiri / D-pad |
| Lompat | W, panah atas, Space, Enter | Tombol A (bawah) |
| Serang | J, K, X — tahan untuk menyerang terus | Klik kiri (bukan di atas tombol UI) / tombol X (kiri) / RT |
| Menu pause | P / Esc atau ikon pause di kanan atas: menu pause (CONTINUE, RESTART, SETTINGS, EXIT ke lobby). Esc lebih dulu menutup popup setting / panel upgrade / HOW TO PLAY yang terbuka | Start / Select |
| Kuis | 1-4 memilih jawaban, R soal baru (setelah salah), Esc membatalkan kuis upgrade | |
| Layar penuh | F11 | |

Petunjuk kontrol singkat muncul di bawah layar selama 8 detik pertama gameplay.

## Perubahan gameplay (sama dengan versi web)
- **10 level, bukan hari berbasis waktu** (`GameManager`, `EnemySpawner`): level n berisi 3 + (n-1) musuh, boss di level 5 dan 10. Level naik setelah semua musuh level itu dikalahkan; siklus siang/malam dihapus. Saat ganti hari: kuis pemulihan HP (kalau HP tidak penuh), layar langsung gelap dengan teks besar "DAY n" (~2,35 detik), lalu level berikutnya. Setelah level 10: layar VICTORY (RESTART / MAIN MENU).
- **Jarak serang musuh dari tengah badan** (`Enemy.bodyAttackRange` = 45 px): di game asli prajurit yang datang dari kanan berhenti terlalu jauh dan tidak pernah bisa melukai pemain.
- **Boss diperbaiki** (`Scripts/Gameplay/BossEnemy.cs`, sama dengan `modifikasi/enemy_3.gd` di web): menyerang berulang (jeda 1,8 detik, pukulan mendarat 0,35 detik setelah ayunan), jarak serang diukur dari tengah badan, statistik per level boss (level 5: HP 120 / damage 8 / defense 3; level 10: HP 180 / 12 / 5). Di game asli boss hanya menyerang sekali, sering meleset, dan pukulan pemain hanya mengurangi 1 HP. Bar HP boss tampil di tengah atas (`Scripts/UI/BossHpBar.cs`).
- **Progress bar 10 level** di tengah atas (`Scripts/UI/LevelBar.cs`), menggantikan ikon matahari: level selesai berwarna emas, level sekarang terisi sesuai musuh yang dikalahkan, level boss bertanda ikon boss.
- **Kuis matematika sebelum nyawa bertambah** (`Scripts/UI/MathQuiz.cs`): saat naik level, HP hanya pulih penuh kalau soal dijawab benar (dilewati kalau HP sudah penuh); upgrade Health juga harus didahului soal, dan koin hanya terpakai kalau benar. Jawaban salah: nyawa tidak bertambah, ada tombol REFRESH (soal baru) dan EXIT (akhiri permainan, ke layar game over). Soal makin sulit seiring hari dan jumlah jawaban benar (7 tingkat, satu operasi per soal: penjumlahan, pengurangan, lalu paling sulit perkalian dan pembagian). Waktu game berhenti selama kuis.
- **Biaya upgrade dan nilai koin naik seiring hari** (`GameManager.UpgradeCost` / `CoinReward`): biaya 1 koin di hari 1-2, 2 di hari 3-4, dst.; nilai koin x1 di hari 1-3, x2 di hari 4-6, dst. Biaya tampil di bawah tiap tombol UPGRADE, nilai koin di bawah BACK.
- **Judul panel upgrade "STATUS"** (`Art/UI Upgrade/status_panel.png`, dibuat dengan `alat/judul_status.py` di proyek web).
- **Jembatan dan kaki musuh** (`Scripts/Gameplay/BridgeSag.cs`): gambar pemain dan musuh diturunkan mengikuti papan jembatan yang melengkung; musuh juga diturunkan `EnemyBase.footOffsetPx` (prajurit 4,6 px, boss 3,5 px) karena di game asli gambarnya sedikit di atas rumput. Hanya gambar yang digeser, fisika tetap.
- **Menu pause**: CONTINUE, RESTART, SETTINGS, EXIT. Hanya tombol utama (CONTINUE, dan START di lobby) yang terang (`Art/UI/continue_terang.png`, `start_terang.png`); tombol lain diredupkan. Lapisan gelap memakai alpha 0,8 karena color space Linear membuat alpha 0,55 tampak lebih terang dari versi web.
- **Efek suara** (`Assets/FarmGuard/Audio`): ayunan pedang, pedang mengenai musuh, pemain terkena serangan. Dibuat sendiri dengan sintesis (`alat/buat_sfx.py` di proyek web), bebas lisensi.

## Terpasang di laptop (shortcut)
Game dan proyeknya tetap di drive D; yang dipasang hanya shortcut:
| Shortcut | Lokasi | Fungsi |
|---|---|---|
| **FarmGuard** | Desktop dan Start Menu > FarmGuard | Main game (`Builds\Windows\FarmGuard.exe`) |
| **FarmGuard - Edit di Unity** | Start Menu > FarmGuard | Buka proyek ini di Unity 6000.3.25f1 untuk dimodifikasi |
| **FarmGuard - Build Ulang** | Start Menu > FarmGuard | Jalankan `Build-FarmGuard.bat`: bangun ulang scene/prefab lalu `FarmGuard.exe` |
| **FarmGuard - Folder Proyek** | Start Menu > FarmGuard | Buka folder `D:\FarmGuard-Unity` |

Cara memodifikasi:
1. Buka **FarmGuard - Edit di Unity**, ubah skrip di `Assets/FarmGuard/Scripts` atau tata letak di `Assets/FarmGuard/Editor/FarmGuardBuilder.cs` (scene dan prefab dibuat dari builder ini; perubahan langsung di scene akan tertimpa saat build ulang).
2. Coba dulu di Editor: buka `Assets/FarmGuard/Scenes/Lobby.unity`, tekan Play (menu **FarmGuard > Build Everything** setelah mengubah builder).
3. Tutup Unity Editor dan game, lalu jalankan **FarmGuard - Build Ulang**. Shortcut **FarmGuard** otomatis membuka versi terbaru.

Angka yang sering diubah: jumlah level (`GameManager.MaxLevel`), musuh per level dan level boss (`EnemySpawner.BaseEnemies`, `MaxEnemies`, `BossEvery`), HP awal (`Player.maxHp`, `HeartBar.maxHp`, `UpgradePanel.BaseHp`), soal kuis (`MathQuiz.MakeQuestion`).

## Versi Windows (.exe)
Hasil build ada di `Builds\Windows\FarmGuard.exe` (folder `Builds` tidak masuk git). Seluruh isi folder
`Builds\Windows` dibutuhkan, jadi salin satu folder itu kalau ingin memindahkan game. Game langsung dibuka layar penuh;
F11 untuk beralih ke mode jendela.

Membuat ulang .exe (Editor tertutup):
```powershell
& "D:\Unity\6000.3.25f1\Editor\Unity.exe" -batchmode -projectPath "D:\FarmGuard-Unity" -buildTarget Win64 -executeMethod FarmGuard.EditorTools.FarmGuardBuilder.BuildWindows -quit -logFile "D:\FarmGuard-Unity\Logs\build_windows.log"
```

## Struktur
| Folder | Isi |
|---|---|
| `Assets/FarmGuard/Art` | Aset asli hasil ekstraksi dari `index.pck` (sprite, UI, background) + sprite UI tambahan di `Art/UI` |
| `Assets/FarmGuard/Resources/music.mp3` | Musik latar asli |
| `Assets/FarmGuard/Scripts/Core` | Lapisan peniru Godot: `GodotTimer`, `SpriteAnim` (AnimatedSprite2D), `AreaBox` (Area2D), `Px` (konversi koordinat), `MusicRoot`, peregangan layar |
| `Assets/FarmGuard/Scripts/Gameplay` | Port skrip GDScript: `GameManager` (GamePlayScene.gd), `Player`, `Enemy` (Enemy1/enemy_2), `BossEnemy` (enemy_3), `EnemySpawner`, `ItemDrop`, `HeartBar`, `CloudMover` |
| `Assets/FarmGuard/Scripts/UI` | Menu, Settings (slider musik), HOW TO PLAY, panel upgrade |
| `Assets/FarmGuard/Editor/FarmGuardBuilder.cs` | Membangun ulang semua scene dan prefab dari kode |
| `Assets/FarmGuard/Scenes` | `Lobby`, `Settings`, `Gameplay`, `GameOver` (hasil builder) |

## Membangun ulang scene dan prefab
Scene dan prefab dibuat oleh `FarmGuardBuilder`, dengan posisi/ukuran dari scene Godot asli
(piksel, layar 1152x648, 1 unit Unity = 100 piksel). Jalankan lewat menu **FarmGuard → Build Everything**, atau:

```powershell
& "D:\Unity\6000.3.25f1\Editor\Unity.exe" -batchmode -projectPath "D:\FarmGuard-Unity" -executeMethod FarmGuard.EditorTools.FarmGuardBuilder.BuildAll -quit -logFile "D:\FarmGuard-Unity\Logs\build.log"
```

Builder menimpa isi `Assets/FarmGuard/Scenes` dan `Assets/FarmGuard/Prefabs`; perubahan manual di sana akan hilang
saat builder dijalankan lagi.

## Perilaku asli yang sengaja dipertahankan
Supaya permainannya sama dengan versi web, beberapa keanehan di kode asli ikut dipertahankan
(semuanya diberi komentar di kodenya):
- Statistik musuh tidak bertambah per hari: `get_current_day()` tidak ada di skrip asli, jadi selalu hari 0.
- Bar hati di atas pemain selalu 3 hati (maks 30 HP), walau HP maksimal di-upgrade.
- Ada "langit-langit" tak terlihat di tilemap asli (y = 488 piksel) yang membatasi tinggi lompatan.
- Popup setting di gameplay tidak menghentikan permainan.
