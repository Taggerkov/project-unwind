using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;

namespace Unwind.Editor
{
    /// <summary>Import the Blender stage and build the desktop demo from a clean checkout.</summary>
    public static class VespersBuild
    {
        const string Art = "Assets/Resources/Vespers/";
        const string Stage = "Assets/Stages/RuinedCathedral/";

        static Material Surface(string name, string hex, string map = "Stone", float metal = 0, float glow = 0)
        {
            var path = Art + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            ColorUtility.TryParseHtmlString("#" + hex, out var tint);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + map + ".png");
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Smoothness", .24f + metal * .5f);
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + map + "Relief.png"));
            m.EnableKeyword("_NORMALMAP");
            if (glow > 0)
            {
                m.SetTexture("_EmissionMap", tex);
                m.SetColor("_EmissionColor", tint.linear * glow);
                m.EnableKeyword("_EMISSION");
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        [MenuItem("Unwind/Import Vespers")]
        public static void Import()
        {
            foreach (var type in new[] { "Stone", "Cloth", "Metal", "Glass" })
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(Art + type + "Relief.png");
                imp.textureType = TextureImporterType.NormalMap;
                imp.SaveAndReimport();
            }
            Surface("Ash","655C71");
            Surface("Slate","45445B");
            Surface("Basalt","191829");
            Surface("Limestone","71657A");
            Surface("Brass","DA9F54","Metal",.53f,.12f);
            Surface("Azure","385896","Glass",0,1.3f);
            Surface("Wine","A02B49","Glass",0,1.4f);
            Surface("Ice","629AD8","Glass",0,1.6f);
            Surface("Velvet","63172F","Cloth");
            Surface("Wax","F5D6A4");
            Surface("Flame","FF9B38","Glass",0,5);
            Surface("Ivory","FFE6B1","Metal",.32f,.22f);
            Surface("Steel","749DC8","Metal",.48f,.25f);
            Surface("Mail","363244","Metal",.39f);
            Surface("Crimson","EF3040","Cloth",0,.14f);
            Surface("Cobalt","3065D4","Cloth",0,.18f);
            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.OpenScene(Stage + "RuinedCathedralScene.unity");
            foreach (var root in scene.GetRootGameObjects())
                if (root.name != "Common_Spawn") UnityEngine.Object.DestroyImmediate(root);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Stage + "Vespers.fbx");
            var nave = (GameObject)PrefabUtility.InstantiatePrefab(model,scene);
            nave.transform.rotation = Quaternion.Euler(0, 180, 0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(nave.transform);
            foreach (var r in nave.GetComponentsInChildren<MeshRenderer>())
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(Art + r.name + ".mat");
                if (!mat) throw new Exception("No finish for " + r.name);
                r.sharedMaterial = mat;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                Debug.Log(r.name + " " + r.bounds);
            }
            var key = new GameObject("Moonlight").AddComponent<Light>();
            key.type = LightType.Directional;
            key.transform.rotation = Quaternion.Euler(43, -32, 0);
            key.color = new Color(.83f,.89f,1);
            key.intensity = 1.2f;
            key.shadows = LightShadows.Soft;
            for (int i = -3; i <= 3; i++)
            foreach (int side in new[]{-1,1})
            {
                var light = new GameObject("Votive").AddComponent<Light>();
                light.transform.position = new Vector3(i*8 + side*2.28f,3.54f,-2);
                light.color = new Color(1,.4f,.13f);
                light.range = 5;
                light.intensity = 5f;
            }
            var music = new GameObject("Procession").AddComponent<AudioSource>();
            music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Art+"Procession.wav");
            music.volume = .26f;
            music.loop = true;
            music.playOnAwake = true;
            EditorSceneManager.SaveScene(scene);
        }

        public static void Build()
        {
            var target = EditorUserBuildSettings.activeBuildTarget;
            var linux = target == BuildTarget.StandaloneLinux64;
            var mac = target == BuildTarget.StandaloneOSX;
            if (!linux && !mac && target != BuildTarget.StandaloneWindows64) throw new Exception("Desktop targets only");
            AddressableAssetSettings.BuildPlayerContent(out var content);
            if (!string.IsNullOrEmpty(content.Error)) throw new Exception(content.Error);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { "Assets/Scenes/Game.unity" }, target = target,
                locationPathName = linux ? "Builds/Linux/Unwind.x86_64" : mac ? "Builds/macOS/Unwind.app" : "Builds/Windows/Unwind.exe"
            });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());
        }
    }
}
