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
| Menu | Esc: buka/tutup popup setting, tutup panel upgrade / HOW TO PLAY | Start |
| Pause / Continue | P, ikon pause di kanan atas, tombol CONTINUE; Esc juga melanjutkan saat dijeda | Select |
| Layar penuh | F11 | |

Petunjuk kontrol singkat muncul di bawah layar selama 8 detik pertama gameplay.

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
- Boss memakai `day_cycle = 1` (damage 5, HP 95, defense 9) dan timer serangannya berulang, jadi boss hanya menyerang sekali.
- Bar hati di atas pemain selalu 3 hati (maks 30 HP), walau HP maksimal di-upgrade.
- Ada "langit-langit" tak terlihat di tilemap asli (y = 488 piksel) yang membatasi tinggi lompatan.
- Popup setting di gameplay tidak menghentikan permainan.
