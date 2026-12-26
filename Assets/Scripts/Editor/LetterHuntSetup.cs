using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LetterHunt.EditorTools
{
    /// <summary>Üst menü: LETTER HUNT > Sahneyi Kur</summary>
    public static class LetterHuntSetup
    {
        const string ScenePath = "Assets/Scenes/Forest_Arena.unity";
        const string MatPath = "Assets/Materials/LetterHunt_Base.mat";

        static readonly string[] Folders = { "Animations", "Audio", "Materials", "Models", "Prefabs", "Scenes", "Scripts", "Scripts/Player", "Scripts/Hunters", "Scripts/Letters",
            "Scripts/Puzzle", "Scripts/Multiplayer", "Scripts/Map", "Scripts/Editor", "UI", "Textures" };

        // Eski konum > yeni konum
        static readonly string[] Moves =
        {
            "Game/GameManager.cs>Scripts/Player/GameManager.cs", "Game/GameInput.cs>Scripts/Player/GameInput.cs", "Game/CameraRig.cs>Scripts/Player/CameraRig.cs",
            "Game/CharacterView.cs>Scripts/Player/CharacterView.cs", "Game/HunterModel.cs>Scripts/Hunters/HunterModel.cs", "Game/ModelFactory.cs>Scripts/Letters/LetterModel.cs",
            "Core/WordBank.cs>Scripts/Puzzle/WordBank.cs", "Core/MatchSim.cs>Scripts/Multiplayer/MatchSim.cs", "Core/BotBrain.cs>Scripts/Multiplayer/BotBrain.cs",
            "Core/GameConfig.cs>Scripts/Multiplayer/GameConfig.cs", "Core/ForestLayout.cs>Scripts/Map/ForestLayout.cs", "Core/NavGrid.cs>Scripts/Map/NavGrid.cs",
            "Game/ForestView.cs>Scripts/Map/ForestView.cs", "Game/ForestModels.cs>Scripts/Map/ForestModels.cs", "Game/MeshKit.cs>Scripts/Map/MeshKit.cs",
            "Game/Hud.cs>UI/Hud.cs", "Game/Ui.cs>UI/Ui.cs", "Game/Sfx.cs>Audio/Sfx.cs", "Editor/LetterHuntSetup.cs>Scripts/Editor/LetterHuntSetup.cs",
            "Materials/LetterHunt_Base.mat>Materials/LetterHunt_Base.mat", "Materials/LetterHunt_Sky.mat>Materials/LetterHunt_Sky.mat"
        };

        /// <summary>Eski Assets/LetterHunt düzeni varsa dosyaları bir kez yeni klasörlere taşır (sahne bağlantıları bozulmaz).</summary>
        [InitializeOnLoadMethod]
        static void AutoOrganize()
        {
            if (AssetDatabase.IsValidFolder("Assets/LetterHunt")) EditorApplication.delayCall += Organize;
        }

        [MenuItem("LETTER HUNT/Klasörleri Düzenle", false, 20)]
        static void Organize()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode) return;
            foreach (var f in Folders)
            {
                if (AssetDatabase.IsValidFolder("Assets/" + f)) continue;
                int cut = f.LastIndexOf('/');
                AssetDatabase.CreateFolder(cut < 0 ? "Assets" : "Assets/" + f.Substring(0, cut), f.Substring(cut + 1));
            }
            const string old = "Assets/LetterHunt/";
            foreach (var m in Moves)
            {
                var p = m.Split('>');
                if (!File.Exists(old + p[0])) continue;
                var error = AssetDatabase.MoveAsset(old + p[0], "Assets/" + p[1]);
                if (!string.IsNullOrEmpty(error)) Debug.LogWarning("LETTER HUNT taşıma: " + error);
            }
            // Eski klasörü yalnızca içinde hiç dosya kalmadıysa kaldır
            if (Directory.Exists("Assets/LetterHunt"))
            {
                bool empty = true;
                foreach (var f in Directory.GetFiles("Assets/LetterHunt", "*", SearchOption.AllDirectories)) if (!f.EndsWith(".meta")) empty = false;
                if (empty) AssetDatabase.DeleteAsset("Assets/LetterHunt");
            }
            AssetDatabase.Refresh();
            Debug.Log("LETTER HUNT klasörleri düzenlendi.");
        }

        [MenuItem("LETTER HUNT/Sahneyi Kur ve Aç", false, 1)]
        public static void Setup()
        {
            if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("LETTER HUNT", "Önce Play modundan çık.", "Tamam"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("LETTER HUNT", "Forest_Arena sahnesi zaten var. Sıfırdan kurulsun mu? (Sahnede yaptığın değişiklikler silinir)", "Yeniden kur", "Vazgeç"))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Materials");
            AssetDatabase.Refresh();

            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, MatPath); }
            mat.shader = shader;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cam.tag = "MainCamera";
            cam.transform.position = new Vector3(0, 14, -26);
            cam.transform.rotation = Quaternion.Euler(28, 0, 0);
            var c = cam.GetComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.62f, 0.85f, 0.96f);
            c.farClipPlane = 160f;

            var sun = new GameObject("Gunes", typeof(Light));
            sun.transform.rotation = Quaternion.Euler(48, -32, 0);
            var l = sun.GetComponent<Light>();
            l.type = LightType.Directional;
            l.color = new Color(1f, 0.95f, 0.84f);
            l.intensity = 1.35f;
            l.shadows = LightShadows.Soft;
            RenderSettings.sun = l;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.66f, 0.78f, 0.9f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.64f, 0.6f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.4f, 0.28f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = c.backgroundColor;
            RenderSettings.fogStartDistance = 38f;
            RenderSettings.fogEndDistance = 115f;

            var gm = new GameObject("LETTER_HUNT").AddComponent<GameManager>();
            gm.baseMaterial = mat;
            const string skyPath = "Assets/Materials/LetterHunt_Sky.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            var skyShader = Shader.Find("Skybox/Panoramic");
            if (sky == null && skyShader != null) { sky = new Material(skyShader); AssetDatabase.CreateAsset(sky, skyPath); }
            gm.skyMaterial = sky; // telefon derlemesinde gökyüzü shader'ı silinmesin

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            AssetDatabase.SaveAssets();
            Debug.Log("LETTER HUNT hazır. Play'e bas!");
        }
    }
}
