using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Codebreaker.Editor
{
    public static class CodebreakerRoomSetup
    {
        public const string PrefabPath = "Assets/Prefabs/SignalsRoom.prefab";
        public static void Ensure(Scene scene, Camera camera, CodebreakerGame game)
        {
            const string path = "Assets/Resources/Art/SignalsRoom/Room.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.isReadable = true;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            var world = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SignalsRoomWorld>(true)).FirstOrDefault();
            if (world == null)
            {
                var root = new GameObject("Signals Room — Eye Level", typeof(SignalsRoomWorld));
                var renderer = root.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
                root.transform.localScale = new Vector3(1600f / texture.width, 900f / texture.height, 1);
                world = root.GetComponent<SignalsRoomWorld>();
                world.artwork = texture;
                string[] names = { "01 Receiver — power switch and Bash", "02 Interference — power switch and Bash", "03 Tape recorder — live capture", "04 Teleprinter — collect intercept", "05 Cipher machine — alphabet wheel", "06 Dispatch — write and stamp", "07 Operator manual", "08 Wall map", "09 Fan", "10 Clock" };
                Vector2[] points = { SignalsRoomWorld.ReceiverSwitch, SignalsRoomWorld.TransmitterSwitch, new Vector2(820,450), new Vector2(1480,475), new Vector2(95,520), new Vector2(810,610), new Vector2(150,590), new Vector2(1190,170), new Vector2(80,260), new Vector2(790,102) };
                for (int i = 0; i < names.Length; i++)
                {
                    var part = new GameObject(names[i]); part.transform.SetParent(root.transform, false);
                    part.transform.localPosition = new Vector3((points[i].x - 800) / (100 * root.transform.localScale.x), (450 - points[i].y) / (100 * root.transform.localScale.y), -0.1f);
                }
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                UnityEngine.Object.DestroyImmediate(root);
                world = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), scene)).GetComponent<SignalsRoomWorld>();
            }
            world.roomCamera = camera;
            world.gameObject.SetActive(true);
            foreach (var old in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BunkerWorld>(true))) old.gameObject.SetActive(false);
            game.Bunker = null;
            game.SignalsRoom = world;
            camera.orthographicSize = 4.5f;
        }
        public static void Validate(SignalsRoomWorld world)
        {
            if (world == null || world.artwork == null || !world.gameObject.activeInHierarchy || !PrefabUtility.IsPartOfPrefabInstance(world))
                throw new InvalidOperationException("Missing saved eye-level signals room.");
            if (world.transform.childCount != 10) throw new InvalidOperationException("Incomplete physical equipment in the signals room.");
            Debug.Log("CODEBREAKER_ROOM_OK: eye-level artwork, two computers and ten physical equipment markers.");
        }
    }
}
