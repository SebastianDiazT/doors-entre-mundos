#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static partial class DesertSpearAudioSetup
{
    const string Request = "Temp/DesertSpearAudio.request";
    const string Result = "Temp/DesertSpearAudio.result.txt";
    const string Launch = "Assets/Resources/AudioClips/spear_lanzamiento.mp3";
    const string Impact = "Assets/Resources/AudioClips/spear_impact.mp3";
    static DesertSpearAudioSetup()
    {
        EditorApplication.update += Poll;
        EditorApplication.playModeStateChanged += Changed;
        File.WriteAllText("Temp/DesertSpearAudio.loaded.txt", DateTime.UtcNow.ToString("O"));
    }
    static void Poll()
    {
        TickValidation();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Request)) return;
        string action;
        try { action = File.ReadAllText(Request).Trim(); File.Delete(Request); } catch (IOException) { return; }
        try
        {
            if (action == "survey")
            {
                var report = new StringBuilder();
                foreach (string path in new[] { Launch, Impact })
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path); clip.LoadAudioData();
                    var data = new float[clip.samples * clip.channels];
                    if (!clip.GetData(data, 0)) throw new Exception("Cannot inspect audio: " + path);
                    int first = Array.FindIndex(data, sample => Mathf.Abs(sample) > .01f);
                    int last = Array.FindLastIndex(data, sample => Mathf.Abs(sample) > .01f);
                    report.AppendLine(path + " duration=" + clip.length + " channels=" + clip.channels + " active=" + first / (float)(clip.frequency * clip.channels) + ".." + last / (float)(clip.frequency * clip.channels));
                }
                foreach (var ai in Object.FindObjectsByType<TribalSpearThrowerAI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    report.AppendLine("ENEMY " + ai.name + " tower=" + ai.esGuardiaAtalaya + " spear=" + AssetDatabase.GetAssetPath(ai.prefabLanza));
                File.WriteAllText(Result, report.ToString());
            }
            else if (action == "apply") Apply();
            else if (action == "test")
            {
                EditorSceneManager.SaveOpenScenes(); SessionState.SetBool("DesertSpearAudio.Test", true); EditorApplication.isPlaying = true;
            }
        }
        catch (Exception error) { File.WriteAllText(Result, error.ToString()); Debug.LogException(error); }
    }
    static void Mark(Object item)
    {
        EditorUtility.SetDirty(item);
        if (PrefabUtility.IsPartOfPrefabInstance(item)) PrefabUtility.RecordPrefabInstancePropertyModifications(item);
    }
    static void Apply()
    {
        EditorSceneManager.SaveOpenScenes();
        foreach (string path in new[] { Launch, Impact })
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            importer.forceToMono = true;
            var settings = importer.defaultSampleSettings; settings.preloadAudioData = true; importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
        var launch = AssetDatabase.LoadAssetAtPath<AudioClip>(Launch);
        var impact = AssetDatabase.LoadAssetAtPath<AudioClip>(Impact);
        if (launch == null || impact == null) throw new Exception("Missing spear audio clips.");
        var enemies = Object.FindObjectsByType<TribalSpearThrowerAI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var spearPaths = enemies.Select(ai => AssetDatabase.GetAssetPath(ai.prefabLanza)).Where(path => !string.IsNullOrEmpty(path)).Distinct().ToArray();
        foreach (string path in new[] { "Assets/Prefabs/TribalEnemy_Normal.prefab", "Assets/Prefabs/TribalEnemy_Tower.prefab" }.Concat(spearPaths))
        {
            var prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach (var ai in prefab.GetComponentsInChildren<TribalSpearThrowerAI>(true)) { ai.sonidoLanzamiento = launch; ai.volumenLanzamiento = .7f; }
                foreach (var spear in prefab.GetComponentsInChildren<SpearProjectile>(true)) { spear.sonidoImpacto = impact; spear.volumenImpacto = .85f; }
                PrefabUtility.SaveAsPrefabAsset(prefab, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }
        foreach (var ai in enemies) { ai.sonidoLanzamiento = launch; ai.volumenLanzamiento = .7f; Mark(ai); }
        foreach (var spear in Object.FindObjectsByType<SpearProjectile>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { spear.sonidoImpacto = impact; spear.volumenImpacto = .85f; Mark(spear); }
        AssetDatabase.SaveAssets(); EditorSceneManager.SaveOpenScenes();
        File.WriteAllText(Result, "DESERT_SPEAR_AUDIO_SAVED\nEnemies: " + enemies.Length + "\nSpear prefabs: " + spearPaths.Length + "\nLaunch volume .70; impact .85; 3D range 2-36m.\n");
    }
}
#endif
