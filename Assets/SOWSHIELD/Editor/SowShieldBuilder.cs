using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SowShield.EditorTools
{
    /// <summary>
    /// Membangun seluruh game dari kode: pengaturan impor sprite, prefab, dan scene.
    /// Semua posisi/ukuran diambil dari scene Godot asli (piksel, layar 1152x648, y ke bawah).
    ///
    /// Jalankan dari menu "SOWSHIELD/Build Everything", atau batchmode:
    ///   Unity.exe -batchmode -projectPath D:\SOWSHIELD-Unity -executeMethod SowShield.EditorTools.SowShieldBuilder.BuildAll -quit
    /// </summary>
    public static class SowShieldBuilder
    {
        const string Root = "Assets/SOWSHIELD";
        const string Art = Root + "/Art/";
        const string PrefabDir = Root + "/Prefabs";
        const string SceneDir = Root + "/Scenes";

        // Proyek memakai color space Linear: lapisan hitam dengan alpha 0,55 hanya menggelapkan ~30% di layar,
        // jadi alpha dinaikkan supaya sama gelapnya dengan versi web (Godot, alpha 0,55-0,6).
        const float OverlayDim = 0.8f;
        static readonly Color PanelDark = new Color(0.1f, 0.1f, 0.1f, 0.6f);
        static readonly Color Yellow = new Color32(0xff, 0xd2, 0x57, 0xff);
        static readonly Color Body = new Color32(0xff, 0xf1, 0xd0, 0xff);

        // Urutan gambar (Godot menggambar sesuai urutan node).
        const int OrderBackground = -100, OrderFlag = -90, OrderCloud = -80, OrderCoop = 10, OrderGround = 20,
            OrderPlayer = 30, OrderHearts = 31, OrderEnemy = 40, OrderCoin = 50;

        // ------------------------------------------------------------------ entry points

        [MenuItem("SOWSHIELD/Import TMP Essentials")]
        public static void ImportTmpEssentials()
        {
            if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null)
            {
                Debug.Log("[SOWSHIELD] TMP Essentials sudah ada.");
                return;
            }
            // TMP Essentials ada sebagai .unitypackage di dalam paket com.unity.ugui.
            var ugui = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui/package.json");
            if (ugui == null)
                throw new Exception("Paket com.unity.ugui tidak ditemukan.");
            var package = Path.Combine(ugui.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
            if (!File.Exists(package))
                throw new Exception("TMP Essential Resources.unitypackage tidak ditemukan di " + package);
            AssetDatabase.ImportPackage(package, false);
            AssetDatabase.Refresh();
            Debug.Log("[SOWSHIELD] TMP Essentials diimpor dari " + package);
        }

        [MenuItem("SOWSHIELD/Build Everything")]
        public static void BuildAll()
        {
            if (TMP_Settings.defaultFontAsset == null)
                throw new Exception("TMP Essentials belum diimpor. Jalankan SOWSHIELD/Import TMP Essentials dulu.");
            ConfigureSprites();
            ConfigureProject();
            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(SceneDir);
            var coin = BuildCoinPrefab();
            var enemy1 = BuildEnemy1Prefab(coin);
            var enemy2 = BuildEnemy2Prefab(coin);
            var enemy3 = BuildEnemy3Prefab(coin);
            var monsters = new[]
            {
                BuildMonsterPrefab(coin, "Goblin", "goblin", 1.25f, 110, 12, 2, 3, 0),
                BuildMonsterPrefab(coin, "Skeleton", "skeleton", 1.1f, 60, 22, 3, 4, 1),
                BuildMonsterPrefab(coin, "Mushroom", "mushroom", 1.25f, 70, 26, 3, 3, 0)
            };
            // Monster terbang dan boss level 15 (golem) dan 20 (naga): gambar buatan sendiri (alat/buat_bos.py di proyek
            // web). Prefab Fenrir dan Minotaur masih disimpan, tetapi tidak dipakai sejak permainan menjadi 20 level.
            var ptero = BuildMonsterPrefab(coin, "Ptero", "ptero", 1.25f, 100, 14, 2, 4, 0, frame: 58f, feet: 32f, flying: true);
            var bigBosses = new[]
            {
                BuildBigBossPrefab(coin, "GiantGoblin", "giant_goblin", "GIANT GOBLIN", 3.5f, 150f, 101f, 90f, 125f, 55, 100f, 150f, 70f, 0.5f),
                BuildBigBossPrefab(coin, "Golem", "golem", "GOLEM", 1.6f, 48f, 45f, 44f, 56f, 50, 46f, 100f, 34f, 0.42f),
                BuildBigBossPrefab(coin, "Dragon", "dragon", "DRAGON", 2.2f, 210f, 204f, 150f, 120f, 45, 150f, 220f, 110f, 0.42f, canFly: true)
            };
            var scenes = new[]
            {
                BuildLobbyScene(),
                BuildSettingsScene(),
                BuildGameplayScene(enemy1, enemy2, enemy3, monsters, ptero, bigBosses),
                BuildGameOverScene()
            };
            EditorBuildSettings.scenes = scenes.Select(s => new EditorBuildSettingsScene(s, true)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[SOWSHIELD] Build selesai: " + string.Join(", ", scenes));
        }

        /// <summary>
        /// Menjalankan upgrade material URP yang biasanya diminta lewat dialog "URP Material upgrade"
        /// saat Editor dibuka (impor ulang semua material lalu simpan versi). Bisa dijalankan di batchmode.
        /// </summary>
        [MenuItem("SOWSHIELD/Upgrade URP Materials")]
        public static void UpgradeUrpMaterials()
        {
            var type = Type.GetType("UnityEditor.Rendering.Universal.MaterialPostprocessor, Unity.RenderPipelines.Universal.Editor");
            if (type == null)
                throw new Exception("MaterialPostprocessor URP tidak ditemukan.");
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            type.GetMethod("ReimportAllMaterials", flags)?.Invoke(null, null);
            type.GetMethod("SaveAssetsToDisk", flags)?.Invoke(null, null);
            Debug.Log("[SOWSHIELD] Material URP sudah di-upgrade.");
        }

        /// <summary>Build WebGL ke Builds/WebGL (tanpa kompresi, supaya bisa dibuka lewat server lokal sederhana).</summary>
        public static void BuildWebGL() => BuildPlayer(BuildTarget.WebGL, "Builds/WebGL");

        /// <summary>Build Windows ke Builds/Windows/SOWSHIELD.exe.</summary>
        public static void BuildWindows() => BuildPlayer(BuildTarget.StandaloneWindows64, "Builds/Windows/SOWSHIELD.exe");

        static void BuildPlayer(BuildTarget target, string location)
        {
            if (target == BuildTarget.WebGL)
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
                PlayerSettings.WebGL.decompressionFallback = false;
            }
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = location,
                target = target,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[SOWSHIELD] Build {target}: {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} error");
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new Exception("Build gagal: " + report.summary.result);
        }

        // ------------------------------------------------------------------ import & project settings

        static void ConfigureSprites()
        {
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Art" });
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                var rel = path.Substring(Art.Length);
                var changed = imp.textureType != TextureImporterType.Sprite;
                imp.textureType = TextureImporterType.Sprite;
                imp.spritePixelsPerUnit = 100;
                imp.filterMode = FilterMode.Point;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.maxTextureSize = 4096;

                var settings = new TextureImporterSettings();
                imp.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                if (rel.StartsWith("En2/") || rel.StartsWith("Flag/") || rel == "Background/tanah_gameplay.png")
                    settings.spriteAlignment = (int)SpriteAlignment.TopLeft;
                if (rel == "Weapons/arm.png" || rel == "Weapons/arm_armor.png") // berputar di pangkal lengan (bahu)
                    settings.spriteAlignment = (int)SpriteAlignment.LeftCenter;
                settings.spriteBorder = Vector4.zero;
                if (rel == "UI/panel_brown.png")
                    settings.spriteBorder = new Vector4(12, 12, 12, 12);
                else if (rel.StartsWith("UI/button_brown"))
                    settings.spriteBorder = new Vector4(10, 10, 10, 10);
                else if (rel.StartsWith("Achievements/card_"))
                    settings.spriteBorder = new Vector4(7, 7, 7, 7);
                else if (rel == "Achievements/round.png")
                    settings.spriteBorder = new Vector4(3, 3, 3, 3);
                else if (rel == "UI/bingkai.png")
                    settings.spriteBorder = new Vector4(3, 3, 3, 3);
                else if (rel.StartsWith("UI/slider_track") || rel.StartsWith("UI/slider_fill"))
                    settings.spriteBorder = new Vector4(4, 3, 4, 3);

                var sheet = BossSheet(rel);
                var mode = sheet != null ? SpriteImportMode.Multiple : SpriteImportMode.Single;
                // Template 2D Unity 6 mengimpor sprite sebagai Multiple; mode harus diatur di settings juga,
                // karena SetTextureSettings menimpa spriteImportMode dengan nilai yang dibaca di atas.
                settings.spriteMode = (int)mode;
                imp.SetTextureSettings(settings);
                imp.spriteImportMode = mode;
                imp.SaveAndReimport();
                if (sheet != null)
                {
                    SliceSheet(imp, sheet);
                    imp.SaveAndReimport();
                }
                _ = changed;
            }
        }

        /// <summary>Memotong sprite sheet lewat API resmi (TextureImporter.spritesheet sudah usang di Unity 6).</summary>
        static void SliceSheet(TextureImporter imp, SpriteMetaData[] sheet)
        {
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(imp);
            provider.InitSpriteEditorDataProvider();
            var existing = provider.GetSpriteRects();
            var rects = sheet.Select(m =>
            {
                var old = existing.FirstOrDefault(r => r.name == m.name);
                return new SpriteRect
                {
                    name = m.name,
                    rect = m.rect,
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    spriteID = old != null ? old.spriteID : GUID.Generate()
                };
            }).ToArray();
            provider.SetSpriteRects(rects);
            var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            names?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            provider.Apply();
        }

        /// <summary>Potongan sprite sheet boss, dari AtlasTexture di Enemy3.tscn (Godot y ke bawah).</summary>
        static SpriteMetaData[] BossSheet(string rel)
        {
            Rect[] godot;
            if (rel == "MiniBoss1/AtkNoBG1.png")
                godot = new[] { new Rect(0, 0, 263, 332), new Rect(273, 0, 263, 332), new Rect(0, 342, 263, 332), new Rect(0, 684, 263, 332), new Rect(273, 684, 263, 332) };
            else if (rel == "MiniBoss1/JalanNoBG1.png")
                godot = new[] { new Rect(0, 0, 256, 343), new Rect(256, 0, 256, 343), new Rect(512, 0, 256, 343), new Rect(768, 0, 256, 343) };
            else
                return null;
            const float texH = 1024f;
            var baseName = Path.GetFileNameWithoutExtension(rel);
            return godot.Select((r, i) => new SpriteMetaData
            {
                name = $"{baseName}_{i}",
                rect = new Rect(r.x, texH - r.y - r.height, r.width, r.height),
                alignment = (int)SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f)
            }).ToArray();
        }

        static void ConfigureProject()
        {
            Physics2D.gravity = new Vector2(0f, -10f); // 1000 px/s² di game asli
            PlayerSettings.productName = "SOWSHIELD";
            PlayerSettings.companyName = "SOWSHIELD";
            PlayerSettings.defaultScreenWidth = 1152;
            PlayerSettings.defaultScreenHeight = 648;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; // game asli langsung layar penuh di desktop
            PlayerSettings.resizableWindow = true;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "icon.png");
            if (icon != null)
                PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            var names = QualitySettings.names;
            QualitySettings.SetQualityLevel(names.Length - 1, true);
        }

        // ------------------------------------------------------------------ asset helpers

        static Sprite S(string rel)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + rel);
            if (sprite == null)
                throw new Exception("Sprite tidak ditemukan: " + rel);
            return sprite;
        }

        static Sprite SubSprite(string rel, int index)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(Art + rel).OfType<Sprite>().ToList();
            var name = Path.GetFileNameWithoutExtension(rel) + "_" + index;
            var sprite = all.FirstOrDefault(s => s.name == name);
            if (sprite == null)
                throw new Exception("Sub-sprite tidak ditemukan: " + name);
            return sprite;
        }

        static Sprite[] Frames(params string[] rels) => rels.Select(S).ToArray();

        static SpriteAnim.Clip Clip(string name, float fps, bool loop, params Sprite[] frames) =>
            new SpriteAnim.Clip { name = name, fps = fps, loop = loop, frames = frames };

        static PhysicsMaterial2D Frictionless()
        {
            const string path = Root + "/Frictionless.physicsMaterial2D";
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
            if (mat != null)
                return mat;
            mat = new PhysicsMaterial2D("Frictionless") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // ------------------------------------------------------------------ world helpers

        static GameObject Go(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent)
                go.transform.SetParent(parent, false);
            return go;
        }

        /// <summary>Sprite (atau AnimatedSprite) dengan posisi lokal Godot, skala, dan offset.</summary>
        static SpriteRenderer SpriteNode(Transform parent, string name, float x, float y, float sx, float sy, Sprite sprite, int order,
            float offX = 0f, float offY = 0f)
        {
            var go = Go(name, parent);
            go.transform.localPosition = Px.Local(x + offX * sx, y + offY * sy);
            go.transform.localScale = new Vector3(sx, sy, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        static SpriteAnim Animate(SpriteRenderer sr, string start, bool playOnStart, bool topLeft, params SpriteAnim.Clip[] clips)
        {
            var anim = sr.gameObject.AddComponent<SpriteAnim>();
            anim.clips = clips.ToList();
            anim.startAnimation = start;
            anim.playOnStart = playOnStart;
            anim.topLeftAnchored = topLeft;
            var first = clips.First(c => c.name == start);
            sr.sprite = first.frames[0];
            return anim;
        }

        static BoxCollider2D Box(GameObject go, float cx, float cy, float w, float h)
        {
            var box = go.AddComponent<BoxCollider2D>();
            box.offset = Px.Local(cx, cy);
            box.size = Px.Size(w, h);
            return box;
        }

        static GodotTimer Timer(GameObject go, float wait, bool oneShot, bool autostart)
        {
            var t = go.AddComponent<GodotTimer>();
            t.waitTime = wait;
            t.oneShot = oneShot;
            t.autostart = autostart;
            return t;
        }

        static void SetPos(Transform t, float x, float y) => t.position = Px.World(x, y);

        // ------------------------------------------------------------------ prefabs

        /// <summary>Jenis suara musuh per prefab: Audio/Enemies/&lt;jenis&gt;_serang.wav dan _sakit.wav (sama dengan web).</summary>
        static readonly Dictionary<string, string> EnemySfxKind = new Dictionary<string, string>
        {
            { "Enemy1", "soldier" }, { "Enemy2", "elite" }, { "Enemy3", "knight" }, { "Goblin", "goblin" },
            { "Skeleton", "skeleton" }, { "Mushroom", "mushroom" }, { "Ptero", "ptero" }, { "GiantGoblin", "giant_goblin" },
            { "Golem", "golem" }, { "Fenrir", "fenrir" }, { "Minotaur", "minotaur" }, { "Dragon", "dragon" },
        };

        static GameObject SavePrefab(GameObject go, string name)
        {
            var enemy = go.GetComponent<EnemyBase>();
            if (enemy != null && EnemySfxKind.TryGetValue(name, out var kind))
            {
                enemy.attackClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/Enemies/{kind}_serang.wav");
                enemy.hurtClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/Enemies/{kind}_sakit.wav");
                if (enemy.attackClip == null || enemy.hurtClip == null)
                    Debug.LogError($"Suara musuh {kind} tidak ditemukan");
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/{name}.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        static GameObject BuildCoinPrefab()
        {
            var root = Go("Coin");
            var circle = root.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = Px.U(19.0263f);
            root.AddComponent<ItemDrop>();
            var sr = SpriteNode(root.transform, "Sprite2D", 0, 0, 0.083f, 0.05f, null, OrderCoin);
            var anim = Animate(sr, "default", true, false,
                Clip("default", 4f, true, Frames("Coin/c1.png", "Coin/c2.png", "Coin/c3.png", "Coin/c4.png", "Coin/c5.png", "Coin/c6.png",
                    "Coin/c1.png", "Coin/c2.png", "Coin/c3.png")));
            anim.speedScale = 1.1f;
            return SavePrefab(root, "Coin");
        }

        static GameObject EnemyRoot(string name)
        {
            var root = Go(name);
            var body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            return root;
        }

        static GameObject BuildEnemy1Prefab(GameObject coin)
        {
            var root = EnemyRoot("Enemy1");
            Box(root, 40f, -28f, 49f, 54f);
            var sr = SpriteNode(root.transform, "AnimatedSprite2D", 38.245f, -27.163f, 2.538f, 2.956f, null, OrderEnemy);
            var anim = Animate(sr, "attack", false, false,
                Clip("attack", 12f, false, Frames("En1/Soldier attack/a1.png", "En1/Soldier attack/a2.png", "En1/Soldier attack/a3.png",
                    "En1/Soldier attack/a4.png", "En1/Soldier attack/a5.png", "En1/Soldier attack/a6.png")),
                Clip("idle", 7f, true, Frames("En1/Soldier Idle/i1.png", "En1/Soldier Idle/i2.png", "En1/Soldier Idle/i3.png",
                    "En1/Soldier Idle/i4.png", "En1/Soldier Idle/i5.png", "En1/Soldier Idle/i6.png")),
                Clip("run", 5f, false, Frames("En1/Soldier walk/w1.png", "En1/Soldier walk/w2.png", "En1/Soldier walk/w3.png",
                    "En1/Soldier walk/w4.png", "En1/Soldier walk/w5.png", "En1/Soldier walk/w6.png", "En1/Soldier walk/w7.png",
                    "En1/Soldier walk/w8.png")));
            var enemy = root.AddComponent<Enemy>();
            enemy.animatedSprite = anim;
            enemy.attackTimer = Timer(root, 0.7f, true, true);
            enemy.itemDropPrefab = coin;
            enemy.baseHp = 15;
            enemy.baseDamage = 3;
            enemy.hpPerLevel = 2;
            enemy.patrolAnimation = "idle";
            enemy.isElite = false;
            enemy.footOffsetPx = 4.6f; // kaki prajurit digambar di y~579,4, rumput di y=584
            enemy.attackArea = new AreaBox { centerPx = new Vector2(40f, -28f), sizePx = new Vector2(87f, 54.75f) };
            return SavePrefab(root, "Enemy1");
        }

        static GameObject BuildEnemy2Prefab(GameObject coin)
        {
            var root = EnemyRoot("Enemy2");
            Box(root, 17f, -24.25f, 40f, 47.5f);
            // centered = false di Godot: sprite berjangkar kiri-atas (pivot TopLeft saat impor).
            var sr = SpriteNode(root.transform, "AnimatedSprite2D", -2f, -43f, 0.119f, 0.083f, null, OrderEnemy);
            var anim = Animate(sr, "attack", false, true,
                Clip("attack", 10f, true, Frames("En2/Attack/a1.png", "En2/Attack/a2.png", "En2/Attack/a3.png", "En2/Attack/a4.png", "En2/Attack/a5.png")),
                Clip("run", 4f, true, Frames("En2/Jalan/j1.png", "En2/Jalan/j2.png", "En2/Jalan/j3.png", "En2/Jalan/j4.png")));
            var enemy = root.AddComponent<Enemy>();
            enemy.animatedSprite = anim;
            enemy.attackTimer = Timer(root, 0.7f, true, true);
            enemy.itemDropPrefab = coin;
            enemy.baseHp = 20;
            enemy.baseDamage = 5;
            enemy.hpPerLevel = 3;
            enemy.patrolAnimation = "run";
            enemy.isElite = true;
            enemy.armored = true; // ksatria berzirah penuh: pukulan berbunyi dentang logam
            enemy.attackArea = new AreaBox { centerPx = new Vector2(17f, -23.875f), sizePx = new Vector2(86f, 48.25f) };
            return SavePrefab(root, "Enemy2");
        }

        static GameObject BuildEnemy3Prefab(GameObject coin)
        {
            var root = EnemyRoot("Enemy3");
            Box(root, 22f, -34f, 29f, 61f);
            var atk = Enumerable.Range(0, 5).Select(i => SubSprite("MiniBoss1/AtkNoBG1.png", i)).ToArray();
            var run = Enumerable.Range(0, 4).Select(i => SubSprite("MiniBoss1/JalanNoBG1.png", i)).ToArray();
            var sr = SpriteNode(root.transform, "AnimatedSprite2D", 27f, -33f, 0.205f, 0.198f, null, OrderEnemy);
            var anim = Animate(sr, "run", false, false, Clip("attack", 6f, false, atk), Clip("run", 5f, true, run));
            var boss = root.AddComponent<BossEnemy>();
            boss.animatedSprite = anim;
            // Jeda serangan diatur BossEnemy sendiri (timer asli berulang membuat boss hanya menyerang sekali).
            boss.attackTimer = Timer(root, 1f, true, false);
            boss.itemDropPrefab = coin;
            boss.footOffsetPx = 3.5f; // kaki boss digambar di y~581 saat berjalan, rumput di y=584
            boss.armored = true; // boss berzirah: pukulan berbunyi dentang logam
            return SavePrefab(root, "Enemy3");
        }

        /// <summary>Frame monster Art/Monsters/&lt;jenis&gt;/&lt;anim&gt;_NN.png (dibuat alat/monster_art.py di proyek web).</summary>
        static Sprite[] MonsterFrames(string kind, string anim)
        {
            var dir = Art + "Monsters/" + kind;
            var paths = Directory.GetFiles(dir, anim + "_*.png").Select(p => p.Replace('\\', '/')).OrderBy(p => p).ToArray();
            if (paths.Length == 0)
                throw new Exception("Frame monster tidak ditemukan: " + dir + "/" + anim);
            return paths.Select(p => AssetDatabase.LoadAssetAtPath<Sprite>(p)).ToArray();
        }

        /// <summary>
        /// Monster (aset CC0 LuizMelo, frame 150x150, kaki di y=101): collider dan area serang sama dengan prajurit,
        /// gambar diperbesar <paramref name="scale"/> dan kakinya di dasar collider. Sama dengan Enemy1.gd (MONSTERS) di web.
        /// </summary>
        static GameObject BuildMonsterPrefab(GameObject coin, string name, string kind, float scale, int speed, int hp,
            int hpPerLevel, int damage, int armor, float frame = 150f, float feet = 101f, bool flying = false)
        {
            var root = EnemyRoot(name);
            const float feetY = -28f + 54f / 2f;
            SpriteRenderer sr;
            if (flying)
            {
                // Monster terbang: badan kecil di tengah gambar (feet = baris tengah badan); seluruh objek diangkat di udara.
                const float bodyY = feetY - 10f;
                Box(root, 40f, bodyY, 36f, 20f);
                sr = SpriteNode(root.transform, "AnimatedSprite2D", 40f, bodyY - (feet - frame / 2f) * scale, scale, scale, null, OrderEnemy);
            }
            else
            {
                Box(root, 40f, -28f, 49f, 54f);
                sr = SpriteNode(root.transform, "AnimatedSprite2D", 40f, feetY - (feet - frame / 2f) * scale, scale, scale, null, OrderEnemy);
            }
            var anim = Animate(sr, "run", false, false,
                Clip("attack", 12f, false, MonsterFrames(kind, "attack")),
                Clip("idle", 6f, true, MonsterFrames(kind, "idle")),
                Clip("run", 10f, true, MonsterFrames(kind, "run")));
            var enemy = root.AddComponent<Enemy>();
            enemy.animatedSprite = anim;
            enemy.attackTimer = Timer(root, 0.7f, true, true);
            enemy.itemDropPrefab = coin;
            enemy.speed = speed;
            enemy.baseHp = hp;
            enemy.hpPerLevel = hpPerLevel;
            enemy.baseDamage = damage;
            enemy.baseArmor = armor;
            enemy.patrolAnimation = "idle";
            enemy.isElite = false;
            enemy.monster = true;
            enemy.footOffsetPx = flying ? 0f : 4.6f; // sama dengan prajurit: muncul di y=580, rumput di y=584
            enemy.flying = flying;
            enemy.attackArea = new AreaBox { centerPx = new Vector2(40f, -28f), sizePx = new Vector2(87f, 54.75f) };
            return SavePrefab(root, name);
        }

        /// <summary>
        /// Boss level 10: Giant Goblin (goblin aset CC0 LuizMelo, frame 150x150 dengan kaki di y=101, diperbesar 3,5x;
        /// kulit merah tua dan baju besi gelap supaya beda dengan goblin kecil, alat/monster_art.py di proyek web).
        /// Badan, jangkauan serang, dan jarak ke kandang lebih besar; pukulan mendarat saat tebasan berputar
        /// (frame ke-7 dari 8 pada 12 fps). Sama dengan enemy_3.gd (_become_giant_goblin) di web.
        /// </summary>
        static GameObject BuildBigBossPrefab(GameObject coin, string name, string kind, string title, float scale, float frame, float feet,
            float bodyW, float bodyH, int speed, float range, float engage, float baseRange, float windup, bool canFly = false)
        {
            const float feetY = -34f + 61f / 2f;
            var root = EnemyRoot(name);
            Box(root, 22f, feetY - bodyH / 2f, bodyW, bodyH);
            var sr = SpriteNode(root.transform, "AnimatedSprite2D", 22f, feetY - (feet - frame / 2f) * scale, scale, scale, null, OrderEnemy);
            var clips = new[]
            {
                Clip("attack", 12f, false, MonsterFrames(kind, "attack")),
                Clip("run", 10f, true, MonsterFrames(kind, "run"))
            };
            if (canFly)
                clips = clips.Concat(new[]
                {
                    Clip("fly", 10f, true, MonsterFrames(kind, "fly")),
                    Clip("fly_attack", 12f, false, MonsterFrames(kind, "fly_attack"))
                }).ToArray();
            var anim = Animate(sr, "run", false, false, clips);
            var boss = root.AddComponent<BossEnemy>();
            boss.animatedSprite = anim;
            boss.attackTimer = Timer(root, 1f, true, false);
            boss.itemDropPrefab = coin;
            boss.baseSpeed = speed;
            boss.attackRangePx = range;
            boss.attackWindup = windup;
            boss.attackAnimSeconds = 8f / 12f;
            boss.engageRange = engage;
            boss.baseAttackRange = baseRange;
            boss.bossTitle = title;
            boss.monster = true;
            boss.canFly = canFly;
            // Naga (bisa terbang) juga menembakkan bola api (alat/buat_magic.py di proyek web).
            boss.shootsFireball = canFly;
            if (canFly)
            {
                boss.fireballFrames = MonsterFrames("fireball", "run");
                boss.explosionFrames = MonsterFrames("explosion", "run");
            }
            boss.footOffsetPx = 3.5f;
            boss.attackArea = new AreaBox { centerPx = new Vector2(22f, feetY - bodyH / 2f), sizePx = new Vector2(range * 2f + 40f, bodyH + 5f) };
            return SavePrefab(root, name);
        }

        // ------------------------------------------------------------------ scene helpers

        static Scene NewScene(string name, out Transform worldRoot)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = Go("Main Camera");
            cam.tag = "MainCamera";
            cam.transform.position = new Vector3(0, 0, -10);
            var camera = cam.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = Px.ScreenH / 2f / Px.PerUnit;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.3f, 0.3f, 0.3f); // warna latar bawaan Godot
            cam.AddComponent<UniversalAdditionalCameraData>();
            cam.AddComponent<AudioListener>();
            cam.AddComponent<ScreenStretch>();
            worldRoot = Go(name == SceneNames.Gameplay ? "Main" : name).transform;
            return scene;
        }

        static Light2D GlobalLight(Transform parent)
        {
            var go = Go("Global Light 2D", parent);
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
            light.color = Color.white;
            return light;
        }

        static void BuildBackground(Transform parent)
        {
            var bg = Go("Backgroundroot", parent);
            // TextureRect 1012x672 diskalakan (1.138, 0.964) = memenuhi layar 1152x648.
            var tex = S("Background/tanpa flag.png");
            var img = Go("Background", bg.transform).AddComponent<SpriteRenderer>();
            img.sprite = tex;
            img.sortingOrder = OrderBackground;
            img.transform.position = Px.World(576f, 324f);
            img.transform.localScale = new Vector3(Px.ScreenW / tex.rect.width, Px.ScreenH / tex.rect.height, 1f);

            var flagFrames = Frames("Flag/f1.png", "Flag/f2.png", "Flag/f3.png", "Flag/f4.png");
            var f1 = SpriteNode(bg.transform, "Flag1", 0, 0, 0.156f, 0.121f, null, OrderFlag);
            SetPos(f1.transform, 790f, 170f);
            Animate(f1, "default", true, true, Clip("default", 8f, true, flagFrames));
            var f2 = SpriteNode(bg.transform, "Flag2", 0, 0, 0.152f, 0.116f, null, OrderFlag);
            SetPos(f2.transform, 909f, 199f);
            Animate(f2, "default", true, true, Clip("default", 6f, true, flagFrames));

            var clouds = Go("Clouds", bg.transform);
            var cloud = S("Background/awan 2.png");
            (string name, float x, float y, float sx, float sy, float speed)[] defs =
            {
                ("Cloud1", 561f, 68f, 0.375f, 0.459f, 20f),
                ("Cloud2", 642f, 78f, 0.337f, 0.301f, 50f),
                ("Cloud3", 539f, 104f, 0.337f, 0.282f, 60f)
            };
            foreach (var d in defs)
            {
                var c = SpriteNode(clouds.transform, d.name, 0, 0, d.sx, d.sy, cloud, OrderCloud);
                SetPos(c.transform, d.x, d.y);
                c.gameObject.AddComponent<CloudMover>().speed = d.speed;
            }
        }

        static RectTransform MakeCanvas(string name, int sortingOrder)
        {
            var go = Go(name);
            var canvas = go.AddComponent<UnityEngine.Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            go.AddComponent<GraphicRaycaster>();
            var root = Go("Root", go.transform).AddComponent<RectTransform>();
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(Px.ScreenW, Px.ScreenH);
            root.gameObject.AddComponent<UIStretchRoot>();
            return root;
        }

        static void EventSystemObject()
        {
            var es = Go("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        /// <summary>RectTransform dengan koordinat kiri-atas Godot (x, y, lebar, tinggi).</summary>
        static RectTransform RectAt(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = Go(name, parent).AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        static Image ImageAt(Transform parent, string name, Sprite sprite, float x, float y, float w, float h, Color? color = null)
        {
            var img = RectAt(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color ?? Color.white;
            if (sprite != null && sprite.border != Vector4.zero)
                img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Tombol "flat" Godot berikon: area klik seukuran tombol, ikon ukuran asli x skala di tengah.</summary>
        static Button IconButton(Transform parent, string name, Sprite icon, float x, float y, float w, float h, float scaleX, float scaleY)
        {
            var rt = RectAt(parent, name, x, y, w, h);
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(1, 1, 1, 0);
            var iconImg = Go("Icon", rt).AddComponent<Image>();
            iconImg.sprite = icon;
            iconImg.raycastTarget = false;
            var irt = iconImg.rectTransform;
            irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
            irt.sizeDelta = new Vector2(icon.rect.width * scaleX, icon.rect.height * scaleY);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = iconImg;
            NoKeyboardFocus(button);
            var colors = button.colors;
            colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            return button;
        }

        /// <summary>
        /// Tombol tidak tetap terpilih setelah diklik. Bila terpilih, Enter (lompat) menekannya lagi: menu pause atau
        /// STATUS terbuka saat melompat, dan tombol di balik panel bisa terpicu. Sama dengan FOCUS_NONE di versi web.
        /// </summary>
        static void NoKeyboardFocus(Selectable control)
        {
            var nav = control.navigation;
            nav.mode = Navigation.Mode.None;
            control.navigation = nav;
        }

        /// <summary>Meredupkan ikon tombol (pengali kecerahan).</summary>
        static void Dim(Button button, float factor)
        {
            if (button.targetGraphic)
                button.targetGraphic.color = new Color(factor, factor, factor, 1f);
        }

        static TextMeshProUGUI TextAt(Transform parent, string name, string text, float x, float y, float w, float h, float size,
            Color color, TextAlignmentOptions align = TextAlignmentOptions.TopLeft, bool outline = true)
        {
            var tmp = RectAt(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            tmp.font = TMP_Settings.defaultFontAsset;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            if (outline)
                tmp.gameObject.AddComponent<TextOutline>();
            return tmp;
        }

        static Button BrownButton(Transform parent, string name, string label, float x, float y, float w, float h, float fontSize)
        {
            var img = ImageAt(parent, name, S("UI/button_brown.png"), x, y, w, h);
            img.raycastTarget = true;
            var button = img.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.SpriteSwap;
            NoKeyboardFocus(button);
            button.targetGraphic = img;
            button.spriteState = new SpriteState
            {
                highlightedSprite = S("UI/button_brown_hover.png"),
                pressedSprite = S("UI/button_brown_pressed.png"),
                selectedSprite = S("UI/button_brown.png")
            };
            var t = TextAt(img.transform, "Label", label, 0, 0, w, h, fontSize, Yellow, TextAlignmentOptions.Center);
            t.GetComponent<TextOutline>().outlineWidth = 0.3f;
            return button;
        }

        /// <summary>Tinggi gambar settings_panel.png (lebar 500; dibuat alat/panel_settings.py di proyek web).</summary>
        const float SettingsPanelImageH = 369f;

        /// <summary>
        /// Panel Settings: gambar settings_panel.png (judul SETTINGS asli, badan polos) dengan 4 baris:
        /// MUSIC dan SOUND FX (slider), DIFFICULTY dan QUIZ (EASY/NORMAL/HARD). Ukuran dalam satuan
        /// gambar 500 px dikali k = lebar / 500, sama dengan settings_ui.gd di web.
        /// </summary>
        static void BuildSettingsRows(Transform parent, float x, float y, float w, SettingsPanel panel)
        {
            var k = w / 500f;
            ImageAt(parent, "Panel", S("settings/settings_panel.png"), x, y, w, w * SettingsPanelImageH / 500f);
            float RowY(int i) => y + (120f + i * 54f) * k;
            var rowH = 54f * k;
            var ctrlX = x + 200f * k;
            var ctrlW = 268f * k;
            void Title(int i, string text) =>
                TextAt(parent, "Label" + text.Replace(" ", ""), text, x + 34f * k, RowY(i), 160f * k, rowH, Mathf.Round(21f * k), Yellow,
                    TextAlignmentOptions.MidlineLeft).GetComponent<TextOutline>().outlineWidth = 0.25f;
            Button[] Choices(int i, string name, string[] labels)
            {
                const float gap = 6f;
                var bw = (ctrlW - gap * (labels.Length - 1)) / labels.Length;
                var bh = Mathf.Round(rowH * 0.68f);
                return labels.Select((label, j) => BrownButton(parent, name + label, label, ctrlX + j * (bw + gap),
                    RowY(i) + (rowH - bh) / 2f, bw, bh, Mathf.Max(12f, Mathf.Round(15f * k)))).ToArray();
            }

            Title(0, "MUSIC");
            panel.musicSlider = MusicSlider(parent, ctrlX, RowY(0) + (rowH - 28f) / 2f, ctrlW, 28f, out var musicValue, "MusicSlider");
            panel.musicValueLabel = musicValue;
            Title(1, "SOUND FX");
            panel.sfxSlider = MusicSlider(parent, ctrlX, RowY(1) + (rowH - 28f) / 2f, ctrlW, 28f, out var sfxValue, "SfxSlider");
            panel.sfxValueLabel = sfxValue;
            Title(2, "DIFFICULTY");
            panel.difficultyButtons = Choices(2, "Difficulty", GameSettings.DifficultyNames);
            Title(3, "QUIZ");
            panel.quizButtons = Choices(3, "Quiz", GameSettings.QuizNames);
        }

        static Slider MusicSlider(Transform parent, float x, float y, float w, float h, out TextMeshProUGUI valueLabel,
            string name = "MusicSlider")
        {
            const float labelW = 48f;
            var rt = RectAt(parent, name, x, y, w - labelW - 6f, h);
            var slider = rt.gameObject.AddComponent<Slider>();

            var track = Go("Track", rt).AddComponent<Image>();
            track.sprite = S("UI/slider_track.png");
            track.type = Image.Type.Sliced;
            var trt = track.rectTransform;
            trt.anchorMin = new Vector2(0f, 0.5f);
            trt.anchorMax = new Vector2(1f, 0.5f);
            trt.sizeDelta = new Vector2(0f, 8f);

            var fillArea = Go("Fill Area", rt).AddComponent<RectTransform>();
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(-10f, 8f);
            var fill = Go("Fill", fillArea).AddComponent<Image>();
            fill.sprite = S("UI/slider_fill.png");
            fill.type = Image.Type.Sliced;
            fill.rectTransform.sizeDelta = new Vector2(10f, 0f);

            var handleArea = Go("Handle Slide Area", rt).AddComponent<RectTransform>();
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.sizeDelta = new Vector2(-20f, 0f);
            var handle = Go("Handle", handleArea).AddComponent<Image>();
            handle.sprite = S("UI/slider_handle.png");
            handle.rectTransform.sizeDelta = new Vector2(20f, 0f);
            handle.rectTransform.anchorMin = new Vector2(0f, 0f);
            handle.rectTransform.anchorMax = new Vector2(0f, 1f);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0;
            slider.maxValue = 100;
            slider.wholeNumbers = true;
            slider.value = 100;
            NoKeyboardFocus(slider);

            valueLabel = TextAt(parent, name + "Value", "100%", x + w - labelW, y, labelW, h, 16, Yellow, TextAlignmentOptions.MidlineRight);
            return slider;
        }

        static string SaveScene(Scene scene, string name)
        {
            var path = $"{SceneDir}/{name}.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        // ------------------------------------------------------------------ scenes

        static string BuildLobbyScene()
        {
            var scene = NewScene(SceneNames.Lobby, out var root);
            GlobalLight(root);
            BuildBackground(root);
            var ui = MakeCanvas("UI", 0);
            // Posisi asli dirancang untuk 3 tombol; START dan SETTINGS digeser (-15.1, +18.85) agar tepat di tengah.
            const float dx = -15.1f, dy = 18.85f;
            // Hanya START (tombol utama) yang terang (start_terang.png = start r2 x1,17); SETTINGS diredupkan.
            var start = IconButton(ui, "start", S("UI/start_terang.png"), 490f + dx, 241f + dy, 508f * 0.4f, 186f * 0.3f, 0.4f, 0.3f);
            var startAction = start.gameObject.AddComponent<MenuActions>();
            startAction.kind = MenuActions.Kind.NewGame; // START = permainan baru (simpanan progres dihapus)
            startAction.sceneName = SceneNames.Gameplay;
            // CONTINUE (hanya tampil bila ada simpanan progres; posisi diatur LobbyMenu).
            var cont = IconButton(ui, "continue", S("UI/continue_terang.png"), 490f + dx, 241f + dy - 68f, 508f * 0.4f, 186f * 0.3f, 0.4f, 0.3f);
            var contAction = cont.gameObject.AddComponent<MenuActions>();
            contAction.kind = MenuActions.Kind.LoadScene;
            contAction.sceneName = SceneNames.Gameplay;
            var setting = IconButton(ui, "setting", S("Lobby/setting r1.png"), 489f + dx, 309f + dy, 508f * 0.4f, 201f * 0.3f, 0.4f, 0.3f);
            Dim(setting, 0.8f);
            var settingAction = setting.gameObject.AddComponent<MenuActions>();
            settingAction.kind = MenuActions.Kind.LoadScene;
            settingAction.sceneName = SceneNames.Settings;
            var lobby = ui.gameObject.AddComponent<LobbyMenu>();
            lobby.continueButton = cont.GetComponent<RectTransform>();
            lobby.startButton = start.GetComponent<RectTransform>();
            lobby.settingButton = setting.GetComponent<RectTransform>();
            BuildExit(ui);
            EventSystemObject();
            return SaveScene(scene, SceneNames.Lobby);
        }

        static Sprite[] AchievementIcons(string suffix) =>
            Achievements.List.Select(a => S("Achievements/" + a.id + suffix + ".png")).ToArray();

        /// <summary>
        /// Tombol keluar di kiri bawah lobby dan konfirmasinya (ukuran sama dengan exit_dialog.gd). Panel ACHIEVEMENTS
        /// dibuat di antaranya: menutupi tombol keluar, sedangkan konfirmasi keluar menutupi tombol piala.
        /// </summary>
        static void BuildExit(Transform ui)
        {
            var exit = ui.gameObject.AddComponent<ExitDialog>();
            exit.openButton = BrownButton(ui, "Exit", "", 16f, 560f, 72f, 72f, 12f);
            ImageAt(exit.openButton.transform, "Icon", S("UI/power.png"), 11f, 11f, 50f, 50f);
            BuildAchievements(ui);
            var overlay = ImageAt(ui, "ExitDialog", null, 0f, 0f, Px.ScreenW, Px.ScreenH, new Color(0f, 0f, 0f, OverlayDim + 0.02f));
            overlay.raycastTarget = true;
            exit.overlay = overlay.gameObject;
            var box = ImageAt(overlay.transform, "Panel", S("UI/panel_brown.png"), 316f, 214f, 520f, 220f).transform;
            TextAt(box, "Title", "EXIT", 0f, 16f, 520f, 40f, 30f, Yellow, TextAlignmentOptions.Center);
            TextAt(box, "Question", "Exit the game?", 0f, 74f, 520f, 40f, 24f, Body, TextAlignmentOptions.Center);
            exit.cancelButton = BrownButton(box, "Cancel", "CANCEL", 44f, 144f, 204f, 50f, 22f);
            exit.confirmButton = BrownButton(box, "Confirm", "CONFIRM", 272f, 144f, 204f, 50f, 22f);
            overlay.gameObject.SetActive(false);
        }

        /// <summary>Tombol piala di kanan atas lobby dan panel ACHIEVEMENTS (ukuran sama dengan achievement_panel.gd).</summary>
        static void BuildAchievements(Transform ui)
        {
            var panel = ui.gameObject.AddComponent<AchievementPanel>();
            panel.icons = AchievementIcons("");
            panel.lockedIcons = AchievementIcons("_locked");
            panel.frameDone = S("Achievements/card_done.png");
            panel.frameLocked = S("Achievements/card_locked.png");
            panel.openButton = BrownButton(ui, "Achievements", "", 1064f, 16f, 72f, 72f, 12f);
            ImageAt(panel.openButton.transform, "Icon", S("Achievements/trophy.png"), 9f, 9f, 54f, 54f);
            panel.countLabel = TextAt(ui, "AchievementCount", "", 1054f, 88f, 92f, 24f, 17f, Yellow, TextAlignmentOptions.Center);

            var overlay = ImageAt(ui, "AchievementPanel", null, 0f, 0f, Px.ScreenW, Px.ScreenH, new Color(0f, 0f, 0f, OverlayDim + 0.02f));
            overlay.raycastTarget = true;
            panel.overlay = overlay.gameObject;
            var box = ImageAt(overlay.transform, "Panel", S("UI/panel_brown.png"), 26f, 12f, 1100f, 624f);
            TextAt(box.transform, "Title", "ACHIEVEMENTS", 0f, 10f, 1100f, 40f, 30f, Yellow, TextAlignmentOptions.Center)
                .GetComponent<TextOutline>().outlineWidth = 0.25f;
            panel.summaryLabel = TextAt(box.transform, "Summary", "", 876f, 18f, 200f, 28f, 17f, Body, TextAlignmentOptions.Right);
            // Satu halaman kartu (12); AchievementPanel mengisinya sesuai halaman yang dibuka.
            panel.cards = Achievements.List.Take(AchievementPanel.PerPage).Select((item, i) =>
            {
                var frame = ImageAt(box.transform, "Card" + (i + 1), panel.frameLocked, 22f + (i % 2) * 534f, 60f + (i / 2) * 82f, 522f, 76f);
                var t = frame.transform;
                var track = ImageAt(t, "Track", S("Achievements/round.png"), 84f, 55f, 426f, 12f, new Color32(0x3a, 0x1a, 0x08, 0xff));
                return new AchievementPanel.Card
                {
                    frame = frame,
                    icon = ImageAt(t, "Icon", panel.lockedIcons[i], 8f, 6f, 64f, 64f),
                    title = TextAt(t, "Title", item.title, 84f, 5f, 300f, 26f, 20f, Yellow, TextAlignmentOptions.Left),
                    description = TextAt(t, "Description", item.description, 84f, 30f, 420f, 20f, 15f, Body, TextAlignmentOptions.Left),
                    state = TextAt(t, "State", "", 364f, 5f, 146f, 26f, 14f, Body, TextAlignmentOptions.Right),
                    fill = ImageAt(track.transform, "Fill", S("Achievements/round.png"), 2f, 2f, AchievementPanel.FillWidth, 8f)
                };
            }).ToArray();
            panel.closeButton = BrownButton(box.transform, "Close", "CLOSE", 450f, 564f, 200f, 44f, 22f);
            panel.prevButton = BrownButton(box.transform, "PrevPage", "<", 354f, 564f, 80f, 44f, 22f);
            panel.nextButton = BrownButton(box.transform, "NextPage", ">", 666f, 564f, 80f, 44f, 22f);
            panel.pageLabel = TextAt(box.transform, "Page", "", 22f, 570f, 260f, 32f, 17f, Body, TextAlignmentOptions.Left);
            overlay.gameObject.SetActive(false);
        }

        /// <summary>Pemberitahuan "ACHIEVEMENT UNLOCKED!" (di atas HUD, kuis, dan VICTORY; tetap ada saat pindah scene).</summary>
        static void BuildAchievementToast()
        {
            var root = MakeCanvas("AchievementToast", 100);
            var toast = root.parent.gameObject.AddComponent<AchievementToast>();
            toast.icons = AchievementIcons("");
            var card = ImageAt(root, "Card", S("UI/panel_brown.png"), (Px.ScreenW - 380f) / 2f, AchievementToast.HiddenY, 380f, 58f);
            toast.card = card.rectTransform;
            toast.icon = ImageAt(card.transform, "Icon", toast.icons[0], 9f, 5f, 48f, 48f);
            TextAt(card.transform, "Header", "ACHIEVEMENT UNLOCKED!", 68f, 3f, 302f, 15f, 11f, Body, TextAlignmentOptions.Left);
            toast.title = TextAt(card.transform, "Title", "", 68f, 15f, 302f, 25f, 20f, Yellow, TextAlignmentOptions.Left);
            toast.description = TextAt(card.transform, "Description", "", 68f, 37f, 302f, 17f, 13f, Body, TextAlignmentOptions.Left);
            card.gameObject.SetActive(false);
        }

        static string BuildSettingsScene()
        {
            var scene = NewScene(SceneNames.Settings, out var root);
            GlobalLight(root);
            BuildBackground(root);
            var ui = MakeCanvas("UI", 0);
            var settings = Go("Settings", ui).AddComponent<RectTransform>();
            settings.anchorMin = Vector2.zero;
            settings.anchorMax = Vector2.one;
            settings.sizeDelta = Vector2.zero;

            // Panel baru (judul SETTINGS asli + 4 baris pengaturan), tombol di bawahnya; semuanya di tengah layar.
            const float panelW = 437f, panelH = panelW * SettingsPanelImageH / 500f;
            const float top = (Px.ScreenH - (panelH + 10f + 54f + 12f + 46f)) / 2f;
            var panel = settings.gameObject.AddComponent<SettingsPanel>();
            BuildSettingsRows(settings, 359f, top, panelW, panel);
            var buttonsY = top + panelH + 10f;
            var apply = IconButton(settings, "Apply", S("settings/Apply1.png"), 443f, buttonsY, 127f, 52.75f, 0.25f, 0.25f);
            var back = IconButton(settings, "Back", S("settings/Back1.png"), 590f, buttonsY, 127f, 54f, 0.25f, 0.25f);
            var howBtn = BrownButton(settings, "HowToPlay", "HOW TO PLAY", 443f, buttonsY + 66f, 274f, 46f, 24f);
            var how = BuildHowToPlay(ui);

            panel.mode = SettingsPanel.Mode.Lobby;
            panel.applyButton = apply;
            panel.backButton = back;
            panel.howToPlayButton = howBtn;
            panel.howToPlay = how;
            EventSystemObject();
            return SaveScene(scene, SceneNames.Settings);
        }

        /// <summary>Progress bar 20 level di tengah atas (lihat LevelBar): kotak sempit supaya lebarnya tetap ~420 px.</summary>
        static LevelBar BuildLevelBar(Transform hud)
        {
            const int segments = GameManager.MaxLevel;
            const float segW = 19f, segH = 14f, gap = 2f, barY = 22f;
            var width = segments * segW + (segments - 1) * gap;
            var root = RectAt(hud, "LevelBar", (Px.ScreenW - width) / 2f, 2f, width, 64f);
            var bar = root.gameObject.AddComponent<LevelBar>();
            var border = new Color32(0x3a, 0x1a, 0x08, 0xff);
            var bossRed = new Color32(0xd8, 0x43, 0x2f, 0xff);
            var gold = new Color32(0xff, 0xd2, 0x57, 0xff);
            var fills = new RectTransform[segments];
            for (var i = 0; i < segments; i++)
            {
                var x = i * (segW + gap);
                var isBoss = (i + 1) % EnemySpawner.BossEvery == 0;
                ImageAt(root, $"Frame{i + 1}", null, x - 1f, barY - 1f, segW + 2f, segH + 2f, isBoss ? bossRed : border);
                ImageAt(root, $"Empty{i + 1}", null, x, barY, segW, segH, new Color(0f, 0f, 0f, 0.75f));
                fills[i] = ImageAt(root, $"Fill{i + 1}", null, x, barY, 0f, segH, gold).rectTransform;
            }
            bar.fills = fills;
            bar.segmentWidth = segW;
            bar.segmentStep = segW + gap;
            bar.highlight = ImageAt(root, "Current", S("UI/bingkai.png"), -2f, barY - 2f, segW + 4f, segH + 4f).rectTransform;
            bar.highlightPad = 2f;
            bar.info = TextAt(root, "Info", $"LEVEL 1 / {segments}", 0f, 40f, width, 22f, 14f, Body, TextAlignmentOptions.Center);
            bar.info.GetComponent<TextOutline>().outlineWidth = 0.3f;
            return bar;
        }

        /// <summary>Bar HP boss di bawah progress bar level (lihat BossHpBar).</summary>
        static void BuildBossHpBar(Transform hud)
        {
            const float barW = 300f, boxW = barW + 70f;
            var root = RectAt(hud, "BossHpBar", (Px.ScreenW - boxW) / 2f, 68f, boxW, 24f);
            var bar = root.gameObject.AddComponent<BossHpBar>();
            var panel = ImageAt(root, "Panel", null, 0f, 0f, boxW, 24f, new Color(0f, 0f, 0f, 0.6f));
            bar.title = TextAt(panel.transform, "Title", "BOSS", 6f, 0f, 56f, 24f, 14f, new Color32(0xff, 0x7a, 0x6b, 0xff), TextAlignmentOptions.MidlineLeft);
            bar.title.GetComponent<TextOutline>().outlineWidth = 0.3f;
            var back = ImageAt(panel.transform, "Back", null, 62f, 5f, barW, 14f, new Color32(0x3a, 0x1a, 0x08, 0xff));
            bar.fill = ImageAt(back.transform, "Fill", null, 0f, 0f, barW, 14f, new Color32(0xd8, 0x43, 0x2f, 0xff)).rectTransform;
            bar.valueLabel = TextAt(back.transform, "Value", "", 0f, 0f, barW, 14f, 11f, Body, TextAlignmentOptions.Center);
            bar.width = barW;
            bar.panel = panel.gameObject;
        }

        /// <summary>
        /// Kandang ayam sebagai base (lihat FarmBase): bar "BASE" di atas kandang (posisi sama dengan
        /// modifikasi/farm_base.gd di web) dan layar "THE FARM HAS FALLEN!" saat HP kandang habis.
        /// </summary>
        static void BuildFarmBase(Transform hud, SpriteRenderer coop, SpriteRenderer chicken, Player player)
        {
            var farm = coop.gameObject.AddComponent<FarmBase>();
            farm.coopRenderer = coop;
            farm.chickenRenderer = chicken;
            farm.sfxSource = coop.gameObject.AddComponent<AudioSource>();
            farm.sfxSource.playOnAwake = false;
            farm.hitClip = player.hitFleshClip;

            // Kebun tepat di depan (kanan) kandang, papan bawahnya sejajar dasar kandang (sama dengan web):
            // kandang x -4..125, dasar y 586; gambar kebun 114x48.
            var garden = SpriteNode(coop.transform.parent, "Kebun", 0f, 0f, 1f, 1f, S("Kebun/kebun_0.png"), OrderCoop + 2);
            SetPos(garden.transform, 125f + 2f + 57f, 586f - 24f);
            farm.gardenRenderer = garden;
            farm.gardenSprites = Enumerable.Range(0, 4).Select(i => S($"Kebun/kebun_{i}.png")).ToArray();

            const float barW = 72f;
            var box = ImageAt(hud, "BaseHpBar", null, 4f, 438f, barW + 48f, 20f, new Color(0f, 0f, 0f, 0.6f));
            // Paling bawah di HUD supaya tertutup layar gelap menu pause dan "DAY n" (di web lapisannya juga di bawah).
            box.transform.SetAsFirstSibling();
            TextAt(box.transform, "Title", "BASE", 5f, 0f, 40f, 20f, 12f, Yellow, TextAlignmentOptions.MidlineLeft)
                .GetComponent<TextOutline>().outlineWidth = 0.3f;
            var back = ImageAt(box.transform, "Back", null, 43f, 4f, barW, 12f, new Color32(0x3a, 0x1a, 0x08, 0xff));
            var fill = ImageAt(back.transform, "Fill", null, 0f, 0f, barW, 12f, new Color32(0x6f, 0xbf, 0x3f, 0xff));
            farm.fill = fill.rectTransform;
            farm.fillImage = fill;
            farm.valueLabel = TextAt(back.transform, "Value", "100 / 100", 0f, 0f, barW, 12f, 10f, Body, TextAlignmentOptions.Center);
            farm.barWidth = barW;

            // Bar "GARDEN" di samping kanan bar BASE, di atas kebun.
            const float titleW = 58f;
            var gbox = ImageAt(hud, "GardenHpBar", null, 127f, 438f, barW + titleW + 8f, 20f, new Color(0f, 0f, 0f, 0.6f));
            gbox.transform.SetSiblingIndex(box.transform.GetSiblingIndex() + 1);
            TextAt(gbox.transform, "Title", "GARDEN", 5f, 0f, titleW, 20f, 12f, Yellow, TextAlignmentOptions.MidlineLeft)
                .GetComponent<TextOutline>().outlineWidth = 0.3f;
            var gback = ImageAt(gbox.transform, "Back", null, titleW + 3f, 4f, barW, 12f, new Color32(0x3a, 0x1a, 0x08, 0xff));
            var gfill = ImageAt(gback.transform, "Fill", null, 0f, 0f, barW, 12f, new Color32(0x6f, 0xbf, 0x3f, 0xff));
            farm.gardenFill = gfill.rectTransform;
            farm.gardenFillImage = gfill;
            farm.gardenValueLabel = TextAt(gback.transform, "Value", "60 / 60", 0f, 0f, barW, 12f, 10f, Body, TextAlignmentOptions.Center);

            var fallen = ImageAt(hud, "FarmFallen", null, 0f, 0f, Px.ScreenW, Px.ScreenH, new Color(0.25f, 0f, 0f, 0.55f));
            fallen.raycastTarget = true;
            TextAt(fallen.transform, "Title", "THE FARM HAS FALLEN!", 0f, 240f, Px.ScreenW, 120f, 64f,
                new Color32(0xff, 0x7a, 0x6b, 0xff), TextAlignmentOptions.Center).GetComponent<TextOutline>().outlineWidth = 0.25f;
            farm.fallenPanel = fallen.gameObject;
            fallen.gameObject.SetActive(false);
        }

        /// <summary>Layar VICTORY setelah level 10 (RESTART / MAIN MENU).</summary>
        static void BuildVictory(Transform hud, GameManager gm)
        {
            var panel = ImageAt(hud, "Victory", null, 0f, 0f, Px.ScreenW, Px.ScreenH, new Color(0f, 0f, 0f, OverlayDim));
            panel.raycastTarget = true;
            TextAt(panel.transform, "Title", "VICTORY!", 0f, 120f, Px.ScreenW, 100f, 84f, Yellow, TextAlignmentOptions.Center)
                .GetComponent<TextOutline>().outlineWidth = 0.25f;
            gm.victoryStats = TextAt(panel.transform, "Stats", "", 0f, 220f, Px.ScreenW, 70f, 24f, Body, TextAlignmentOptions.Center);
            gm.victoryRestart = IconButton(panel.transform, "Restart", S("game over/ui game over r1.png"), 476f, 330f, 200f, 88f, 0.4f, 0.4f);
            gm.victoryMenu = IconButton(panel.transform, "MainMenu", S("game over/ui game over 2 r1.png"), 476f, 420f, 200f, 89.2f, 0.4f, 0.4f);
            gm.victoryPanel = panel.gameObject;
            panel.gameObject.SetActive(false);
        }

        static MathQuiz BuildMathQuiz(Transform hud)
        {
            var overlay = ImageAt(hud, "MathQuiz", null, 0f, 0f, Px.ScreenW, Px.ScreenH, new Color(0f, 0f, 0f, OverlayDim + 0.02f));
            overlay.raycastTarget = true;
            const float w = 540f, h = 400f;
            var panel = ImageAt(overlay.transform, "Panel", S("UI/panel_brown.png"), (Px.ScreenW - w) / 2f, (Px.ScreenH - h) / 2f, w, h);
            panel.raycastTarget = true;
            // Komponen di HUD (selalu aktif), bukan di overlay yang disembunyikan, supaya Awake langsung berjalan.
            var quiz = hud.gameObject.AddComponent<MathQuiz>();
            quiz.overlay = overlay.gameObject;
            quiz.titleLabel = TextAt(panel.transform, "Title", "", 0f, 12f, w, 40f, 30f, Yellow, TextAlignmentOptions.Center);
            quiz.titleLabel.GetComponent<TextOutline>().outlineWidth = 0.3f;
            quiz.subtitleLabel = TextAt(panel.transform, "Subtitle", "", 20f, 52f, w - 40f, 40f, 15f, Body, TextAlignmentOptions.Center);
            quiz.subtitleLabel.textWrappingMode = TextWrappingModes.Normal;
            quiz.levelLabel = TextAt(panel.transform, "Level", "", w - 110f, 12f, 96f, 20f, 13f, Yellow, TextAlignmentOptions.Right);
            quiz.questionLabel = TextAt(panel.transform, "Question", "", 0f, 96f, w, 60f, 44f, Color.white, TextAlignmentOptions.Center);
            quiz.questionLabel.GetComponent<TextOutline>().outlineWidth = 0.25f;
            const float bw = 220f, bh = 50f, gap = 16f;
            var left = (w - (bw * 2f + gap)) / 2f;
            quiz.choices = Enumerable.Range(0, 4)
                .Select(i => BrownButton(panel.transform, "Choice" + (i + 1), "", left + (i % 2) * (bw + gap), 168f + (i / 2) * (bh + 12f), bw, bh, 24f))
                .ToArray();
            quiz.feedbackLabel = TextAt(panel.transform, "Feedback", "", 20f, 290f, w - 40f, 34f, 17f, Body, TextAlignmentOptions.Center);
            quiz.refreshButton = BrownButton(panel.transform, "Refresh", "TRY AGAIN", left, 334f, bw, 48f, 22f);
            // Ikon panah melingkar (alat/buat_ikon_ulang.py di proyek web) di kiri teks; teks digeser sedikit ke kanan.
            var tryLabel = quiz.refreshButton.transform.Find("Label").GetComponent<RectTransform>();
            tryLabel.anchoredPosition += new Vector2(16f, 0f);
            ImageAt(quiz.refreshButton.transform, "Icon", S("UI/try_again.png"), 30f, 12f, 24f, 24f);
            quiz.exitButton = BrownButton(panel.transform, "Exit", "EXIT", left + bw + gap, 334f, bw, 48f, 22f);
            overlay.transform.SetAsLastSibling();
            overlay.gameObject.SetActive(false);
            return quiz;
        }

        static HowToPlayPanel BuildHowToPlay(Transform ui)
        {
            var overlay = ImageAt(ui, "HowToPlay", null, 0f, 0f, Px.ScreenW, Px.ScreenH, new Color(0f, 0f, 0f, OverlayDim + 0.02f));
            overlay.raycastTarget = true;
            var panel = ImageAt(overlay.transform, "Panel", S("UI/panel_brown.png"), 26f, 12f, 1100f, 624f);
            panel.raycastTarget = true;
            TextAt(panel.transform, "Title", HowToPlayPanel.Title, 0f, 12f, 1100f, 40f, 30f, Color.white, TextAlignmentOptions.Top)
                .GetComponent<TextOutline>().outlineWidth = 0.25f;
            var left = TextAt(panel.transform, "Left", HowToPlayPanel.LeftColumn, 24f, 62f, 508f, 500f, 16f, Body);
            var right = TextAt(panel.transform, "Right", HowToPlayPanel.RightColumn, 568f, 62f, 508f, 500f, 16f, Body);
            foreach (var col in new[] { left, right })
            {
                col.textWrappingMode = TextWrappingModes.Normal;
                col.lineSpacing = 8f;
                col.paragraphSpacing = 2f;
                // Huruf mengecil sendiri (16 sampai 12) supaya semua isi muat di atas tombol CLOSE.
                col.enableAutoSizing = true;
                col.fontSizeMin = 12f;
                col.fontSizeMax = 16f;
            }
            var close = BrownButton(panel.transform, "Close", "CLOSE", 450f, 568f, 200f, 44f, 22f);
            var how = overlay.gameObject.AddComponent<HowToPlayPanel>();
            how.closeButton = close;
            overlay.gameObject.SetActive(false);
            return how;
        }

        static string BuildGameOverScene()
        {
            var scene = NewScene(SceneNames.GameOver, out var root);
            GlobalLight(root);
            BuildBackground(root);
            var ui = MakeCanvas("UI", 0);
            var restart = IconButton(ui, "restart", S("game over/ui game over r1.png"), 450f, 236f, 508f * 0.4f, 231f * 0.3f, 0.4f, 0.3f);
            var a = restart.gameObject.AddComponent<MenuActions>();
            a.kind = MenuActions.Kind.LoadScene;
            a.sceneName = SceneNames.Gameplay;
            // Ada simpanan progres: RESTART tampil sebagai CONTINUE (melanjutkan dari level terakhir yang tersimpan).
            var goMenu = restart.gameObject.AddComponent<GameOverMenu>();
            goMenu.restartImage = restart.targetGraphic as Image;
            goMenu.continueSprite = S("UI/continue_terang.png");
            var menu = IconButton(ui, "backtomenu", S("game over/ui game over 2 r1.png"), 450f, 324f, 508f * 0.4f, 231f * 0.3f, 0.4f, 0.3f);
            var b = menu.gameObject.AddComponent<MenuActions>();
            b.kind = MenuActions.Kind.LoadScene;
            b.sceneName = SceneNames.Lobby;
            EventSystemObject();
            return SaveScene(scene, SceneNames.GameOver);
        }

        [Serializable]
        class GroundInfo
        {
            public float[] image_top_left;
            public float[] image_size;
            public List<float[]> colliders;
        }

        static string BuildGameplayScene(GameObject enemy1, GameObject enemy2, GameObject enemy3, GameObject[] monsters, GameObject flyer,
            GameObject[] bigBosses)
        {
            var scene = NewScene(SceneNames.Gameplay, out var main);
            var light = GlobalLight(main);
            BuildBackground(main);

            // Kandang ayam + ayam berkedip
            var coop = SpriteNode(main, "KandangAyam1", 0, 0, 0.144f, 0.15f, S("KandangAyam/kandang_ayam_doang[1].png"), OrderCoop);
            SetPos(coop.transform, 60.469f, 524.844f);
            var chicken = SpriteNode(coop.transform, "Ayam1", 135.442f, -112.534f, 0.947f, 0.88f, null, OrderCoop + 1);
            Animate(chicken, "default", true, false, Clip("default", 6f, true, Frames(
                Enumerable.Range(1, 8).Select(i => $"KandangAyam/ayamkedip{i}.png").ToArray())));

            // Tanah (TileMapLayer yang sudah di-bake) + collider
            var groundJson = File.ReadAllText(Path.Combine(Application.dataPath, "SOWSHIELD/Editor/tanah_gameplay.json"));
            var ground = ParseGround(groundJson);
            var groundGo = Go("TileMapLayer", main);
            var groundSprite = SpriteNode(groundGo.transform, "Tiles", 0, 0, 1f, 1f, S("Background/tanah_gameplay.png"), OrderGround);
            SetPos(groundSprite.transform, ground.image_top_left[0], ground.image_top_left[1]);
            var colliders = Go("Colliders", groundGo.transform);
            foreach (var c in ground.colliders)
            {
                var box = colliders.AddComponent<BoxCollider2D>();
                var center = Px.World(c[0] + c[2] / 2f, c[1] + c[3] / 2f);
                box.offset = center;
                box.size = Px.Size(c[2], c[3]);
            }

            // Pemain
            var player = Go("Player1", main);
            SetPos(player.transform, 120f, 559f);
            var body = player.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var pbox = Box(player, 2.5f, -4f, 29f, 54f);
            pbox.sharedMaterial = Frictionless();
            var psprite = SpriteNode(player.transform, "AnimatedSprite2D", 3.33f, -11f, 0.085f, 0.114f, null, OrderPlayer, 2f, 1f);
            var panim = Animate(psprite, "idle", false, false,
                Clip("attack", 8f, false, Frames("Ply1.1/attack2/a1.2.png", "Ply1.1/attack2/a2.2.png", "Ply1.1/attack2/a3.2.png", "Ply1.1/attack2/a1.2.png")),
                Clip("idle", 6f, true, Frames("Ply1.1/idle2/i1.png", "Ply1.1/idle2/i2.png", "Ply1.1/idle2/i3.png", "Ply1.1/idle2/i4.png")),
                Clip("jump", 6f, false, Frames("Ply1.1/jump2/j1.1.png", "Ply1.1/jump2/j2.2.png", "Ply1.1/jump2/j3.1.png", "Ply1.1/jump2/j4.1.png")),
                // Jalan: gambar diam dengan kaki bergerak (alat/buat_jalan.py di proyek web); gambar run2 bawaan karakternya lebih besar.
                Clip("run", 10f, false, Frames("Ply1.1/walk/walk_0.png", "Ply1.1/walk/walk_1.png", "Ply1.1/walk/walk_2.png", "Ply1.1/walk/walk_3.png")));
            var hearts = Go("HpBar", player.transform).AddComponent<HeartBar>();
            hearts.heartFull = S("Health bar/Hp full.png");
            hearts.heartEmpty = S("Health bar/Hp empty.png");
            // 5 hati (50 HP, asli 3 hati / 30 HP), digeser 7,5 px ke kiri supaya tetap di tengah kepala pemain.
            hearts.maxHp = 50;
            hearts.hearts = Enumerable.Range(0, 5)
                .Select(i => SpriteNode(hearts.transform, "Heart" + i, -18.5f + 0.1f * (i * 75f + 35.5f), -32.5f, 0.1f, 0.1f, hearts.heartFull, OrderHearts))
                .ToArray();
            var p = player.AddComponent<Player>();
            p.sprite = panim;
            p.hpBar = hearts;
            p.attackTimer = Timer(player, 0.3f, true, true);
            p.sfxSource = player.AddComponent<AudioSource>();
            p.sfxSource.playOnAwake = false;
            p.swingClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/sfx_ayun.wav");
            p.hitClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/sfx_kena.wav");
            p.hitFleshClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/sfx_kena_daging.wav");
            p.hitMonsterClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/sfx_kena_monster.wav");
            p.hurtClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/sfx_sakit.wav");
            // Busur (senjata kedua): tersembunyi sampai pemain menggantinya dengan klik kanan / RB.
            // Wadah lengan, tangan, busur, dan panah terpasang; ikut diturunkan di jembatan (BridgeSag).
            p.bowRig = Go("BowRig", player.transform).transform;
            p.bow = SpriteNode(p.bowRig, "Bow", 3f, -10f, 1f, 1f, S("Weapons/bow.png"), OrderPlayer + 2);
            p.bow.enabled = false;
            // Pemain versi memanah (tanpa lengan menggantung, alat/buat_pemanah.py di proyek web): menggantikan sprite
            // asli selama busur aktif, posisi dan ukuran sama (228x595 x (0.085, 0.114) = 20x68 x (0.969, 0.9975)).
            p.archer = SpriteNode(player.transform, "Archer", 3.33f, -11f, 0.969f, 0.9975f, S("Weapons/archer_0.png"), OrderPlayer);
            p.archer.enabled = false;
            p.archerFrames = new[] { S("Weapons/archer_0.png"), S("Weapons/archer_1.png") };
            p.arm = SpriteNode(p.bowRig, "BowArm", 3f, -3f, 1f, 1f, S("Weapons/arm.png"), OrderPlayer + 1);
            p.arm.enabled = false;
            // Pose memanah dua tangan: lengan penarik di belakang badan, hanya tangannya yang tampil di tali;
            // panah terpasang selama siap ditembak.
            p.armBack = SpriteNode(p.bowRig, "BowArmBack", 3f, -3f, 1f, 1f, S("Weapons/arm.png"), OrderPlayer - 1);
            p.armBack.enabled = false;
            p.drawHand = SpriteNode(p.bowRig, "BowHand", 3f, -3f, 1f, 1f, S("Weapons/hand.png"), OrderPlayer + 4);
            p.drawHand.enabled = false;
            p.nockedArrow = SpriteNode(p.bowRig, "NockedArrow", 3f, -5f, 1f, 1f, S("Weapons/arrow.png"), OrderPlayer + 3);
            p.nockedArrow.enabled = false;
            p.arrowSprite = S("Weapons/arrow.png");
            // Armor (upgrade Defense): pasangan gambar biasa -> ber-armor, nama file sama di Ply1.1/armor
            // (alat/buat_armor.py di proyek web).
            var armorPairs = panim.clips.SelectMany(c => c.frames).Concat(p.archerFrames)
                .Where(s => s).Distinct()
                .Select(s => (normal: s, armored: AssetDatabase.LoadAssetAtPath<Sprite>(Art + "Ply1.1/armor/" + Path.GetFileName(AssetDatabase.GetAssetPath(s)))))
                .Where(t => t.armored)
                .ToList();
            p.armorFrom = armorPairs.Select(t => t.normal).ToArray();
            p.armorTo = armorPairs.Select(t => t.armored).ToArray();
            p.armArmorSprite = S("Weapons/arm_armor.png");
            Debug.Log($"[SOWSHIELD] Armor: {armorPairs.Count} gambar pemain punya versi ber-armor");

            // Spawner
            var spawnerGo = Go("EnemySpawner", main);
            SetPos(spawnerGo.transform, 942f, 580f);
            var markers = new[] { (26f, 0f), (60f, 0f), (114f, 1f) }.Select((m, i) =>
            {
                var mk = Go(i == 0 ? "Marker2D" : $"Marker2D{i + 1}", spawnerGo.transform);
                mk.transform.localPosition = Px.Local(m.Item1, m.Item2);
                return mk.transform;
            }).ToArray();
            var spawner = spawnerGo.AddComponent<EnemySpawner>();
            spawner.enemy1Prefab = enemy1;
            spawner.enemy2Prefab = enemy2;
            spawner.enemy3Prefab = enemy3;
            spawner.monsterPrefabs = monsters;
            spawner.flyerPrefab = flyer;
            spawner.bigBossPrefabs = bigBosses;
            spawner.spawnPositions = markers;
            spawner.enemyParent = main;

            // HUD
            var hud = MakeCanvas("UIHud", 10);
            ImageAt(hud, "KillCountLabel", S("UiCount/ui counting kill[1].png"), 9f, 14f, 105f, 36f);
            var kill = TextAt(hud, "KillScore", "0", 56f, 21f, 51f, 23f, 16f, Color.white);
            ImageAt(hud, "CoinIcon", S("Coin/c1.png"), 10f, 60f, 25f, 25f);
            var score = TextAt(hud, "ScoreLabel", "0", 42f, 54f, 114f, 33f, 16f, Color.white, TextAlignmentOptions.MidlineLeft);
            p.weaponLabel = TextAt(hud, "WeaponLabel", "WEAPON: SWORD", 12f, 90f, 320f, 20f, 13f, Yellow,
                TextAlignmentOptions.MidlineLeft);
            p.weaponLabel.GetComponent<TextOutline>().outlineWidth = 0.3f;
            // MAGIC: label status/cooldown di bawah label senjata, kilatan putih layar penuh, gambar dan suara ledakan.
            p.magicLabel = TextAt(hud, "MagicLabel", "", 12f, 108f, 320f, 20f, 13f, Yellow, TextAlignmentOptions.MidlineLeft);
            p.magicLabel.GetComponent<TextOutline>().outlineWidth = 0.3f;
            p.magicLabel.enabled = false;
            var flash = ImageAt(hud, "MagicFlash", null, 0f, 0f, Px.ScreenW, Px.ScreenH, new Color(1f, 0.95f, 0.8f, 1f));
            p.magicFlash = flash.gameObject.AddComponent<CanvasGroup>();
            p.magicFlash.alpha = 0f;
            p.magicFlash.blocksRaycasts = false;
            p.explosionFrames = MonsterFrames("explosion", "run");
            p.boomClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/sfx_ledakan.wav");
            // Ikon matahari + angka hari diganti progress bar 10 level di tengah atas.
            var levelBar = BuildLevelBar(hud);
            BuildBossHpBar(hud);
            // Layar gelap + teks besar "DAY n" saat ganti hari (di bawah menu pause dan kuis).
            var dayFade = ImageAt(hud, "DayFade", null, 0f, 0f, Px.ScreenW, Px.ScreenH, Color.black);
            var dayGroup = dayFade.gameObject.AddComponent<CanvasGroup>();
            dayGroup.alpha = 0f;
            dayGroup.blocksRaycasts = false;
            var dayTitle = TextAt(dayFade.transform, "Title", "DAY 1", 0f, 220f, Px.ScreenW, 110f, 96f, Yellow, TextAlignmentOptions.Center);
            dayTitle.GetComponent<TextOutline>().outlineWidth = 0.25f;
            var daySub = TextAt(dayFade.transform, "Subtitle", "LEVEL 1 / 10", 0f, 330f, Px.ScreenW, 40f, 26f, Body, TextAlignmentOptions.Center);
            dayFade.gameObject.SetActive(false);

            // Popup setting dalam game
            const float popW = 366f, popPanelH = popW * SettingsPanelImageH / 500f, popH = popPanelH + 52f;
            var popup = ImageAt(hud, "SettingPopUp", null, 395f, (Px.ScreenH - popH) / 2f, 370f, popH, PanelDark);
            popup.raycastTarget = true;
            var popupPanel = popup.gameObject.AddComponent<SettingsPanel>();
            BuildSettingsRows(popup.transform, 1f, 1f, popW, popupPanel);
            var pby = popPanelH + 6f;
            // Hanya APPLY dan BACK, berdampingan di tengah dengan jarak antar-tombol seperti semula (21,4 px).
            // BACK menutup popup dan kembali ke menu pause (keluar ke lobby lewat EXIT di menu pause), jadi dipasang
            // sebagai continueButton (bukan backButton yang pindah ke lobby). Sama dengan web (setting_pop_up.gd).
            const float pbw = 101.6f, pgap = 133f - (10f + pbw);
            const float pbx = (370f - (pbw + pgap + pbw)) / 2f;
            var papply = IconButton(popup.transform, "Apply", S("settings/Apply1.png"), pbx, pby, pbw, 42.2f, 0.2f, 0.2f);
            var pback = IconButton(popup.transform, "Back", S("settings/Back1.png"), pbx + pbw + pgap, pby, pbw, 41.5f, 0.2f, 0.192f);
            popupPanel.mode = SettingsPanel.Mode.InGame;
            popupPanel.applyButton = papply;
            popupPanel.continueButton = pback;
            popup.gameObject.SetActive(false);
            // Ikon gerigi tidak dipakai lagi: Settings dibuka dari menu pause.

            // Upgrade
            // Transparan: latar abu-abu (tiruan latar bawaan Panel Godot) terlihat sebagai bingkai di sekitar gambar panel.
            // Tetap menangkap klik supaya klik di sekitar panel tidak tembus ke game.
            var upPanel = ImageAt(hud, "UpgradePanel", null, 922f, 40f, 152f, 350f, Color.clear);
            upPanel.raycastTarget = true;
            // Judul "STATUS" (gambar aslinya bertuliskan "SETTINGS"; dibuat dengan alat/judul_status.py).
            // Gambar 500x1000 dengan baris ke-4 MAGIC (alat/buat_magic.py di proyek web), tampil x0,3.
            ImageAt(upPanel.transform, "UIUpgradePanel", S("UI Upgrade/status_panel.png"), 1f, -2f, 150f, 300f);
            var atkL = TextAt(upPanel.transform, "AtkPoint", "0", 36f, 68f, 36f, 23f, 16f, Color.white);
            var hpL = TextAt(upPanel.transform, "HeathPoint", "0", 36f, 130f, 37f, 23f, 16f, Color.white);
            var arL = TextAt(upPanel.transform, "ArmorPoint", "0", 36f, 188f, 45f, 23f, 16f, Color.white);
            var upIcon = S("UI Upgrade/tombol upgrade1.png");
            var upgrade = upPanel.gameObject.AddComponent<UpgradePanel>();
            upgrade.atkLabel = atkL;
            upgrade.hpLabel = hpL;
            upgrade.armorLabel = arL;
            upgrade.atkButton = IconButton(upPanel.transform, "Atk", upIcon, 88f, 80f, 51.6f, 21.4f, 0.2f, 0.2f);
            upgrade.healthButton = IconButton(upPanel.transform, "Health", upIcon, 88f, 139f, 51.6f, 21.4f, 0.2f, 0.2f);
            upgrade.armorButton = IconButton(upPanel.transform, "Armor", upIcon, 88f, 201f, 51.6f, 21.4f, 0.2f, 0.2f);
            upgrade.magicLabel = TextAt(upPanel.transform, "MagicPoint", "LOCKED", 36f, 248f, 60f, 23f, 16f, Color.white);
            upgrade.magicButton = IconButton(upPanel.transform, "Magic", upIcon, 88f, 261f, 51.6f, 21.4f, 0.2f, 0.2f);
            upgrade.lockIcon = ImageAt(upPanel.transform, "Lock", S("UI/lock_icon.png"), 102f, 230f, 28f, 26f);
            upgrade.backButton = IconButton(upPanel.transform, "Back", S("settings/Back1.png"), 23f, 306f, 101.6f, 43.2f, 0.2f, 0.2f);
            // Biaya di bawah angka level tiap baris (di bawah tombol UPGRADE menimpa ikon baris berikutnya),
            // nilai koin di bawah BACK. Sama dengan web (upgrade_panel.gd).
            upgrade.costLabels = new[] { 68f, 130f, 188f, 248f }
                .Select((y, i) => TextAt(upPanel.transform, "Cost" + i, "Cost: 10", 16f, y + 22f, 68f, 14f, 11f, Yellow, TextAlignmentOptions.Center))
                .Cast<TMP_Text>().ToArray();
            var info = ImageAt(upPanel.transform, "Info", null, 4f, 352f, 144f, 34f, new Color(0.16f, 0.07f, 0.02f, 0.85f));
            upgrade.infoLabel = TextAt(info.transform, "Label", "", 0f, 0f, 144f, 34f, 11f, Body, TextAlignmentOptions.Center);
            upPanel.gameObject.SetActive(false);

            var upBtn = IconButton(hud, "UpgradeButton", S("UI Upgrade/ui setting buat upgrade2.png"), 1108.65f, 47.25f, 31.75f, 45.69f, 0.0625f, 0.0625f); // 25% lebih besar
            var upAction = upBtn.gameObject.AddComponent<MenuActions>();
            upAction.kind = MenuActions.Kind.ShowPanel;
            upAction.panel = upPanel.gameObject;


            // Pause: ikon di kanan atas (posisi gerigi lama), menu pause dengan CONTINUE, RESTART, SETTINGS, EXIT.
            var pauseBtn = IconButton(hud, "PauseButton", S("UI/pause_button.png"), 1109.65f, 9f, 31.75f, 31.75f, 31.25f / 20f, 31.25f / 20f); // 25% lebih besar
            var overlay = ImageAt(hud, "PauseOverlay", null, 0f, 0f, Px.ScreenW, Px.ScreenH, new Color(0f, 0f, 0f, OverlayDim));
            // Lapisan "DAY n" menutupi HUD lain, tapi tetap di bawah menu pause.
            dayFade.transform.SetSiblingIndex(overlay.transform.GetSiblingIndex());
            overlay.raycastTarget = true;
            TextAt(overlay.transform, "Title", "PAUSED", 0f, 118f, Px.ScreenW, 70f, 56f, Yellow, TextAlignmentOptions.Center)
                .GetComponent<TextOutline>().outlineWidth = 0.3f;
            // Lebar 180, atas ke bawah; hanya CONTINUE yang terang (continue_terang.png = Continue3 x1,4),
            // tombol lain diredupkan ke kecerahan yang sama (~80).
            // Semua tombol seukuran CONTINUE (gambar 500x184): gambar lain yang lebih tinggi sedikit dipipihkan.
            const float menuW = 180f, menuH = menuW * 184f / 500f, menuX = (Px.ScreenW - menuW) / 2f;
            var menuY = 205f;
            Button MenuButton(string name, string sprite, float texW, float texH, float dim)
            {
                var b = IconButton(overlay.transform, name, S(sprite), menuX, menuY, menuW, menuH, menuW / texW, menuH / texH);
                if (dim < 1f)
                    Dim(b, dim);
                menuY += menuH + 10f;
                return b;
            }
            var cont = MenuButton("Continue", "UI/continue_terang.png", 500f, 184f, 1f);
            var restartBtn = MenuButton("Restart", "game over/ui game over r1.png", 500f, 220f, 0.74f);
            var settingsBtn = MenuButton("Settings", "Lobby/setting r1.png", 500f, 193f, 0.8f);
            var exitBtn = MenuButton("Exit", "Lobby/exit r1.png", 500f, 222f, 0.81f);
            // Popup setting tampil di atas menu pause.
            popup.transform.SetAsLastSibling();
            var pause = hud.gameObject.AddComponent<PauseMenu>();
            pause.pauseButton = pauseBtn;
            pause.continueButton = cont;
            pause.settingsButton = settingsBtn;
            pause.restartButton = restartBtn;
            pause.exitButton = exitBtn;
            pause.overlay = overlay.gameObject;
            pause.settingsPopup = popup.gameObject;
            pause.panelsToClose = new[] { upPanel.gameObject };

            // Kuis matematika sebelum HP bertambah (di atas semua UI lain).
            var quiz = BuildMathQuiz(hud);

            // Main
            var gm = main.gameObject.AddComponent<GameManager>();
            gm.player = p;
            gm.globalLight = light;
            gm.spawner = spawner;
            gm.levelBar = levelBar;
            gm.dayFade = dayGroup;
            gm.dayTitle = dayTitle;
            gm.daySubtitle = daySub;
            BuildVictory(hud, gm);
            BuildAchievementToast();
            gm.killCountLabel = kill;
            gm.scoreLabel = score;
            gm.quiz = quiz;
            gm.upgradePanel = upPanel.gameObject;
            BuildFarmBase(hud, coop, chicken, p);
            main.gameObject.AddComponent<BridgeSag>();

            EventSystemObject();
            return SaveScene(scene, SceneNames.Gameplay);
        }

        static GroundInfo ParseGround(string json)
        {
            // JsonUtility tidak bisa membaca array bersarang; urai manual bagian "colliders".
            var info = JsonUtility.FromJson<GroundInfo>(json);
            info.colliders = new List<float[]>();
            var start = json.IndexOf("\"colliders\"", StringComparison.Ordinal);
            var open = json.IndexOf('[', start);
            var depth = 0;
            var current = "";
            for (var i = open; i < json.Length; i++)
            {
                var ch = json[i];
                if (ch == '[')
                {
                    depth++;
                    current = "";
                    continue;
                }
                if (ch == ']')
                {
                    if (depth == 2)
                        info.colliders.Add(current.Split(',').Select(s => float.Parse(s.Trim(), System.Globalization.CultureInfo.InvariantCulture)).ToArray());
                    depth--;
                    if (depth == 0)
                        break;
                    continue;
                }
                if (depth == 2)
                    current += ch;
            }
            return info;
        }
    }
}
