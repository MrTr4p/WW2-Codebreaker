using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Codebreaker.Editor
{
    public static class CodebreakerBunkerSetup
    {
        public const string PrefabPath = "Assets/Prefabs/SignalsBunker.prefab";
        private const string ArtFolder = "Assets/Art/Bunker";
        private static Material SpriteMaterial => AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");

        public static BunkerWorld Ensure(Scene scene, Camera camera, CodebreakerGame game)
        {
            BunkerWorld world = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                world = root.GetComponentInChildren<BunkerWorld>(true);
                if (world != null) break;
            }
            if (world == null)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) CreatePrefab();
                world = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), scene)).GetComponent<BunkerWorld>();
            }
            world.gameObject.SetActive(true);
            world.roomCamera = camera;
            game.Bunker = world;
            camera.orthographicSize = 8.35f;
            return world;
        }

        private static Sprite Slice(Texture2D texture, string name, Rect pixels, float ppu, Vector2? pivot = null)
        {
            string path = ArtFolder + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;
            var sprite = Sprite.Create(texture, pixels, pivot ?? Vector2.one * 0.5f, ppu, 0, SpriteMeshType.FullRect);
            sprite.name = name; AssetDatabase.CreateAsset(sprite, path); return sprite;
        }

        private static SpriteRenderer Visual(Transform parent, string name, Sprite sprite, Vector2 position, int order = 0)
        {
            var obj = new GameObject(name, typeof(SpriteRenderer)); obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            var renderer = obj.GetComponent<SpriteRenderer>(); renderer.sprite = sprite;
            renderer.sharedMaterial = SpriteMaterial; renderer.sortingOrder = order; return renderer;
        }

        private static void Obstacle(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(BoxCollider2D)); go.transform.SetParent(parent, false);
            go.transform.localPosition = position; go.GetComponent<BoxCollider2D>().size = size;
        }

        private static void CreatePrefab()
        {
            Directory.CreateDirectory(ArtFolder); AssetDatabase.Refresh();
            foreach (string file in new[] { "Room", "Operator" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/Resources/Art/Bunker/" + file + ".png");
                importer.textureType = TextureImporterType.Default;
                importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = 2048;
                importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.filterMode = FilterMode.Point; importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            var room = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Art/Bunker/Room.png");
            var operatorSheet = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Art/Bunker/Operator.png");
            // All room coordinates use the source layout's 1536 x 1024 reference plane.
            var root = new GameObject("Signals Bunker — Top Down");
            var world = root.AddComponent<BunkerWorld>();
            try
            {
                var roomSprite = Slice(room, "Bunker-room", new Rect(0, 0, room.width, room.height), room.width / 24f);
                Visual(root.transform, "01 Environment / concrete, pipes and furniture", roomSprite, Vector2.zero, -200);
                var blockers = new GameObject("02 Walls and furniture collisions").transform; blockers.SetParent(root.transform, false);
                Obstacle(blockers, "North wall", new Vector2(0, 7.5f), new Vector2(24, 1));
                Obstacle(blockers, "South wall and locked entry", new Vector2(0, -6.8f), new Vector2(24, 1.4f));
                Obstacle(blockers, "West wall", new Vector2(-11.4f, 0), new Vector2(0.9f, 16));
                Obstacle(blockers, "East wall", new Vector2(11.35f, 0), new Vector2(1, 16));
                Obstacle(blockers, "Bunk and locker", new Vector2(-9.88f, 0.9f), new Vector2(2, 5));
                Obstacle(blockers, "Network desk and chair", new Vector2(-4.1f, 5.1f), new Vector2(5.8f, 3.7f));
                Obstacle(blockers, "Relay equipment", new Vector2(3.55f, 5.45f), new Vector2(5.2f, 3.7f));
                Obstacle(blockers, "Supply crates", new Vector2(8.6f, 5.1f), new Vector2(4.4f, 3));
                Obstacle(blockers, "Teleprinter table", new Vector2(9.6f, 0.95f), new Vector2(2.7f, 3.3f));
                Obstacle(blockers, "Cipher desk and books", new Vector2(-6.1f, -3.7f), new Vector2(6.6f, 3.8f));
                Obstacle(blockers, "Command table and stools", new Vector2(6.4f, -4f), new Vector2(7.1f, 3.9f));

                var stations = new GameObject("03 Equipment / approach markers").transform; stations.SetParent(root.transform, false);
                string[] names = { "Network desk", "Relay rack", "Teleprinter", "Cipher bench", "Command table" };
                Vector2[] points = { new Vector2(-4.1f, 2.55f), new Vector2(3.55f, 2.85f), new Vector2(7.45f, 0.95f), new Vector2(-5.4f, -1.05f), new Vector2(5.5f, -1.3f) };
                world.stations = new BunkerStation[5];
                for (int i = 0; i < 5; i++)
                {
                    var obj = new GameObject(names[i], typeof(BunkerStation)); obj.transform.SetParent(stations, false);
                    obj.transform.localPosition = points[i];
                    var station = obj.GetComponent<BunkerStation>(); station.kind = (StationKind)i; station.displayName = names[i];
                    station.reach = 1.45f; world.stations[i] = station;
                }

                // A native Unity pixel sprite is used only for tiny indicator lights, paper and fan blades.
                string texturePath = ArtFolder + "/Hardware-pixel.asset";
                var pixel = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                if (pixel == null)
                {
                    pixel = new Texture2D(2, 2, TextureFormat.RGBA32, false); pixel.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
                    pixel.Apply(); pixel.filterMode = FilterMode.Point; AssetDatabase.CreateAsset(pixel, texturePath);
                }
                var square = Slice(pixel, "Hardware-pixel-sprite", new Rect(0, 0, 2, 2), 2);
                var activity = new GameObject("04 Live equipment / indicators, fan and dispatch roll").transform; activity.SetParent(root.transform, false);
                Vector2[] lamps = { new Vector2(-4.9f, 6.12f), new Vector2(2.37f, 6.1f), new Vector2(9.1f, 2.15f) };
                world.signalLamps = new SpriteRenderer[3];
                for (int i = 0; i < 3; i++)
                {
                    var lamp = Visual(activity, "Signal lamp " + (i + 1), square, lamps[i], -180);
                    lamp.transform.localScale = new Vector3(i == 0 ? 0.55f : 0.13f, 0.09f, 1); lamp.color = FieldUI.Amber; world.signalLamps[i] = lamp;
                }
                var fan = new GameObject("Rotating ventilation fan").transform; fan.SetParent(activity, false);
                fan.localPosition = new Vector3(-10.25f, 6.25f, 0); world.fan = fan;
                for (int i = 0; i < 4; i++)
                {
                    var blade = Visual(fan, "Fan blade " + i, square, Vector2.zero, -170);
                    blade.transform.localRotation = Quaternion.Euler(0, 0, 90 * i + 30);
                    blade.transform.localPosition = blade.transform.up * 0.22f;
                    blade.transform.localScale = new Vector3(0.12f, 0.32f, 1); blade.color = new Color(0.3f, 0.32f, 0.27f, 0.8f);
                }
                var tape = Visual(activity, "Fresh dispatch / grows as messages arrive", square, new Vector2(9.35f, 1.37f), -160);
                tape.color = FieldUI.Paper; tape.transform.localScale = new Vector3(0.38f, 0.6f, 1); world.printerTape = tape.transform;
                tape.gameObject.SetActive(false);

                var player = new GameObject("05 Operator / WASD + Shift + E", typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(BunkerOperator));
                player.transform.SetParent(root.transform, false); player.transform.localPosition = world.Spawn;
                var body = player.GetComponent<Rigidbody2D>(); body.gravityScale = 0; body.freezeRotation = true;
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous; body.interpolation = RigidbodyInterpolation2D.Interpolate;
                player.GetComponent<CircleCollider2D>().radius = 0.23f;
                var actor = player.GetComponent<BunkerOperator>(); world.player = actor;
                actor.walkFrames = new Sprite[16];
                int cell = operatorSheet.width / 4;
                for (int row = 0; row < 4; row++)
                    for (int col = 0; col < 4; col++)
                        actor.walkFrames[row * 4 + col] = Slice(operatorSheet, "Operator-" + row + "-" + col,
                            new Rect(col * cell, operatorSheet.height - (row + 1) * cell, cell, cell), cell / 1.8f, new Vector2(0.5f, 0.15f));
                actor.body = Visual(player.transform, "Operator sprite / 16 directional walk frames", actor.walkFrames[8], Vector2.zero, 100);
                var shadow = Visual(player.transform, "Ground shadow", square, new Vector2(0, 0.05f), -100);
                shadow.transform.localScale = new Vector3(0.6f, 0.17f, 1); shadow.color = new Color(0, 0, 0, 0.25f);
                actor.dispatch = Visual(player.transform, "Carried dispatch", square, new Vector2(0.35f, 0.35f), 101);
                actor.dispatch.transform.localScale = new Vector3(0.22f, 0.3f, 1); actor.dispatch.color = FieldUI.Paper; actor.dispatch.enabled = false;
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            AssetDatabase.SaveAssets();
        }

        public static void Validate(BunkerWorld world)
        {
            if (world == null || !PrefabUtility.IsPartOfPrefabInstance(world)) throw new InvalidOperationException("Saved bunker prefab missing.");
            if (world.stations.Length != 5 || world.player.walkFrames.Length != 16 || world.GetComponentsInChildren<Collider2D>().Length < 12)
                throw new InvalidOperationException("Incomplete bunker equipment, animation or collisions.");
            foreach (var station in world.stations)
                if (Physics2D.OverlapCircle(station.Approach, 0.25f) != null)
                    throw new InvalidOperationException("Station approach is obstructed: " + station.displayName);
            if (world.roomCamera == null) throw new InvalidOperationException("Bunker camera is not bound.");
            Debug.Log("CODEBREAKER_BUNKER_CHECKS_OK: saved world, five reachable stations, 16 animation frames and collision geometry.");
        }
    }
}
