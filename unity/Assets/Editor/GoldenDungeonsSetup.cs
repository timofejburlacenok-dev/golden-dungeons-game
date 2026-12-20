using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GoldenDungeons.EditorTools
{
    /// <summary>
    /// При первом открытии проекта создаёт сцену игры, добавляет её в Build Settings
    /// и сохраняет материалы-ссылки, чтобы нужные шейдеры попали в сборку.
    /// </summary>
    [InitializeOnLoad]
    static class GoldenDungeonsSetup
    {
        const string ScenePath = "Assets/Scenes/GoldenDungeons.unity";

        static GoldenDungeonsSetup()
        {
            EditorApplication.delayCall += Setup;
        }

        [MenuItem("Golden Dungeons/Настроить проект")]
        static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            EnsureShaderMaterials();

            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
                Debug.Log("[Golden Dungeons] Сцена создана: " + ScenePath + ". Нажмите Play!");
            }
            else
            {
                var active = SceneManager.GetActiveScene();
                if (string.IsNullOrEmpty(active.path) && !active.isDirty) EditorSceneManager.OpenScene(ScenePath);
            }

            bool inBuild = false;
            foreach (var s in EditorBuildSettings.scenes) if (s.path == ScenePath) inBuild = true;
            if (!inBuild) EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.productName = "Golden Dungeons";
        }

        static void EnsureShaderMaterials()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            Create("Assets/Resources/GD_Standard.mat", "Standard", false);
            Create("Assets/Resources/GD_StandardEmissive.mat", "Standard", true);
            Create("Assets/Resources/GD_Unlit.mat", "Sprites/Default", false);
            AssetDatabase.SaveAssets();
        }

        static void Create(string path, string shaderName, bool emissive)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            var shader = Shader.Find(shaderName);
            if (shader == null) return;
            var m = new Material(shader);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.white);
            }
            AssetDatabase.CreateAsset(m, path);
        }
    }
}
