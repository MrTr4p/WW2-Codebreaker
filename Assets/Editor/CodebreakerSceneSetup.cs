using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Codebreaker.Editor
{
    public static class CodebreakerSceneSetup
    {
        public const string PrefabPath = "Assets/Prefabs/SignalsConsole.prefab";
        private const string SpriteFolder = "Assets/Art/SignalsConsole";
        private struct Piece
        {
            public string group, name;
            public Rect rect;
            public ConsolePartKind? kind;
            public Piece(string group, string name, float x, float y, float w, float h, ConsolePartKind? kind = null)
            { this.group = group; this.name = name; rect = new Rect(x, y, w, h); this.kind = kind; }
        }
        private static readonly Piece[] Pieces =
        {
            new Piece("01 Chassis", "Nameplate and gauges", 0, 0, 1600, 150),
            new Piece("01 Chassis", "Left cable rail", 0, 150, 100, 540),
            new Piece("02 Main CRT", "Main display", 100, 150, 985, 540, ConsolePartKind.MainDisplay),
            new Piece("01 Chassis", "Center rail", 1085, 150, 15, 540),
            new Piece("03 Receiver", "Oscilloscope", 1100, 150, 398, 243, ConsolePartKind.Scope),
            new Piece("03 Receiver", "Audio knob", 1498, 150, 102, 82, ConsolePartKind.AudioKnob),
            new Piece("03 Receiver", "Pause knob", 1498, 232, 102, 73, ConsolePartKind.PauseKnob),
            new Piece("03 Receiver", "Manual knob", 1498, 305, 102, 88, ConsolePartKind.ManualKnob),
            new Piece("04 Teleprinter", "Paper and rollers", 1100, 393, 500, 297, ConsolePartKind.Paper),
            new Piece("01 Chassis", "Lower cable rail", 0, 690, 125, 210),
            new Piece("05 Operation keys", "01 Connect", 125, 690, 200, 210, ConsolePartKind.ConnectKey),
            new Piece("05 Operation keys", "02 Intercept", 325, 690, 205, 210, ConsolePartKind.InterceptKey),
            new Piece("05 Operation keys", "03 Decrypt", 530, 690, 205, 210, ConsolePartKind.DecryptKey),
            new Piece("05 Operation keys", "04 Evaluate", 735, 690, 238, 210, ConsolePartKind.EvaluateKey),
            new Piece("01 Chassis", "Power switches", 973, 690, 127, 210),
            new Piece("06 Cipher dial", "Cipher dial", 1100, 690, 200, 210, ConsolePartKind.CipherDial),
            new Piece("01 Chassis", "Vent and station plate", 1300, 690, 300, 210)
        };

        [MenuItem("Codebreaker/Open Playable Scene")]
        public static void OpenPlayableScene()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before opening Main.");
            PreserveOpenScenes();
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            EnsureSceneObjects(scene);
            EditorSceneManager.SaveScene(scene);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Main.unity");
            var world = UnityEngine.Object.FindFirstObjectByType<ModeledOffice>();
            Selection.activeGameObject = world.gameObject;
            // Expand the saved prefab so opening this scene also reveals its editable parts.
            var hierarchyType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.SceneHierarchyWindow");
            if (hierarchyType != null)
            {
                var hierarchy = EditorWindow.GetWindow(hierarchyType);
                var expand = hierarchyType.GetMethod("SetExpandedRecursive", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                expand?.Invoke(hierarchy, new object[] { world.gameObject.GetInstanceID(), true });
                hierarchy.Repaint();
            }
            SceneView view = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
            view.in2DMode = false;
            view.sceneViewState.showSkybox = false;
            view.drawGizmos = false;
            view.showGrid = false;
            view.pivot = new Vector3(0, 1.6f, 1); view.orthographic = false; view.rotation = Quaternion.Euler(10, 0, 0);
            view.Frame(new Bounds(Vector3.zero, new Vector3(8.6f, 3.8f, 6.7f)), true);
            view.Focus();
            EditorApplication.RepaintHierarchyWindow();
            Debug.Log("CODEBREAKER_SCENE_READY: Main contains the modeled perspective office, two removable computers and three power bays.");
        }

        internal static void PreserveOpenScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isDirty) continue;
                // Never discard a user's unsaved scene when opening the playable one.
                string backup = "Assets/Scenes/Preserved-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + i + ".unity";
                if (!EditorSceneManager.SaveScene(scene, backup, true)) throw new IOException("Unable to preserve " + scene.name);
            }
        }

        public static void EnsureSceneObjects(Scene scene)
        {
            var camera=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>(true)).FirstOrDefault();
            if(camera==null)
            {
                var go=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));
                SceneManager.MoveGameObjectToScene(go,scene);go.tag="MainCamera";camera=go.GetComponent<Camera>();
            }
            var game=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CodebreakerGame>(true)).FirstOrDefault();
            if(game==null){var go=new GameObject("Codebreaker / Game");SceneManager.MoveGameObjectToScene(go,scene);game=go.AddComponent<CodebreakerGame>();}
            CodebreakerModeling.Ensure(scene,camera,game);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
        }

        private static void CreatePrefab()
        {
            Directory.CreateDirectory(SpriteFolder);
            AssetDatabase.Refresh();
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Art/SignalsConsole.png");
            if (texture == null) throw new InvalidOperationException("Missing console artwork.");
            var root = new GameObject("Signals Console — 2D");
            root.AddComponent<ConsoleScene>();
            try
            {
                foreach (Piece piece in Pieces)
                {
                    Transform group = root.transform.Find(piece.group);
                    if (group == null) { var g = new GameObject(piece.group); g.transform.SetParent(root.transform, false); group = g.transform; }
                    // Integer pixel boundaries partition the source texture without overlap.
                    int x0 = Mathf.RoundToInt(piece.rect.x * texture.width / 1600f);
                    int x1 = Mathf.RoundToInt(piece.rect.xMax * texture.width / 1600f);
                    int y0 = Mathf.RoundToInt(piece.rect.y * texture.height / 900f);
                    int y1 = Mathf.RoundToInt(piece.rect.yMax * texture.height / 900f);
                    Rect crop = new Rect(x0, texture.height - y1, x1 - x0, y1 - y0);
                    string path = SpriteFolder + "/" + piece.name.Replace(" ", "-") + ".asset";
                    Sprite sprite = Sprite.Create(texture, crop, Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect);
                    sprite.name = piece.name;
                    AssetDatabase.CreateAsset(sprite, path);
                    var go = new GameObject(piece.name, typeof(SpriteRenderer));
                    go.transform.SetParent(group, false);
                    go.transform.localPosition = new Vector3((piece.rect.center.x - 800) / 100f, (450 - piece.rect.center.y) / 100f, 0);
                    go.transform.localScale = new Vector3(piece.rect.width / crop.width, piece.rect.height / crop.height, 1);
                    var renderer = go.GetComponent<SpriteRenderer>(); renderer.sprite = sprite;
                    renderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
                    if (piece.kind.HasValue)
                    { var part = go.AddComponent<ConsolePart>(); part.kind = piece.kind.Value; part.referenceRect = piece.rect; }
                }
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Codebreaker/Validate Scene Hardware")]
        public static void Validate()
        {
            var game=UnityEngine.Object.FindFirstObjectByType<CodebreakerGame>();
            if(game==null)throw new InvalidOperationException("Missing game controller.");
            CodebreakerModeling.Validate(game.ModeledRoom);
        }
    }
}
