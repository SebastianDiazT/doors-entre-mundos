#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

public static partial class DesertSpearAudioSetup
{
    static IEnumerator validation;
    static double next;
    static StringBuilder results;
    static int passed;
    static readonly List<string> errors = new List<string>();
    static void Changed(PlayModeStateChange state)
    {
        if (!SessionState.GetBool("DesertSpearAudio.Test", false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            passed = 0; errors.Clear(); results = new StringBuilder("DESERT_SPEAR_AUDIO_PLAYMODE\n");
            Application.logMessageReceived += Log; validation = RunValidation(); next = 0;
        }
        if (state == PlayModeStateChange.EnteredEditMode) { SessionState.SetBool("DesertSpearAudio.Test", false); Application.logMessageReceived -= Log; }
    }
    static void Log(string message, string stack, LogType type)
    { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message); }
    static void TickValidation()
    {
        if (validation == null || !EditorApplication.isPlaying || EditorApplication.timeSinceStartup < next) return;
        try
        {
            if (!validation.MoveNext()) { FinishValidation(); return; }
            next = EditorApplication.timeSinceStartup + (validation.Current is float delay ? delay : 0f);
        }
        catch (Exception error) { results.AppendLine("FAIL: " + error); FinishValidation(); }
    }
    static void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
        results.AppendLine("PASS " + (++passed) + ": " + message);
        File.WriteAllText("Temp/DesertSpearAudio.progress.txt", results.ToString());
    }
    static void FinishValidation()
    {
        validation = null; Application.logMessageReceived -= Log;
        foreach (string error in errors.Distinct()) results.AppendLine("RUNTIME_ERROR: " + error);
        results.AppendLine("Passed: " + passed);
        if (!results.ToString().Contains("FAIL:") && errors.Count == 0) results.AppendLine("DESERT_SPEAR_AUDIO_PLAYMODE_OK");
        results.AppendLine("Ataque real de atalaya y lanzamiento de patrulla; colisiones fisicas contra jugador y pared. Posiciones y ajustes de prueba descartados al salir de Play. Se comprueba reproduccion de AudioSource, no escucha manual.");
        Directory.CreateDirectory("Documentation/Desierto"); File.WriteAllText("Documentation/Desierto/Audio_Lanzas_Validacion.txt", results.ToString()); File.WriteAllText(Result, results.ToString());
        Time.timeScale = 1f; EditorApplication.isPlaying = false;
    }
    static AudioSource[] Sounds(string name) => Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Where(source => source.name == name).ToArray();
    static SpearProjectile[] Spears() => Object.FindObjectsByType<SpearProjectile>(FindObjectsSortMode.None);
    static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, args);
    static void ClearSounds() { foreach (var sound in Sounds("Lanza_Lanzamiento").Concat(Sounds("Lanza_Impacto"))) Object.Destroy(sound.gameObject); }
    static IEnumerator RunValidation()
    {
        yield return 1.2f;
        var enemies = Object.FindObjectsByType<TribalSpearThrowerAI>(FindObjectsSortMode.None);
        Check(enemies.Length > 1 && enemies.All(ai => ai.sonidoLanzamiento != null && ai.prefabLanza.GetComponent<SpearProjectile>().sonidoImpacto != null), "Ambos sonidos asignados en todos los enemigos y su prefab de lanza");
        foreach (string path in new[] { Launch, Impact })
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            Check(clip.length > 0f && clip.channels == 1 && clip.loadState == AudioDataLoadState.Loaded, "Audio mono precargado: " + clip.name + " (" + clip.length + "s)");
        }
        foreach (var ai in enemies) { ai.InterruptForStun(); ai.enabled = false; var agent = ai.GetComponent<NavMeshAgent>(); if (agent != null) agent.enabled = false; }
        var tower = enemies.First(ai => ai.esGuardiaAtalaya); var normal = enemies.First(ai => !ai.esGuardiaAtalaya);
        var player = PlayerInventory2.Instance.gameObject; player.GetComponent<PlayerMovement>().enabled = false;
        foreach (var look in player.GetComponentsInChildren<MouseLook>()) look.enabled = false;
        var stats = player.GetComponent<PlayerStats>(); stats.currentHealth = stats.maxHealth; stats.UpdateUI();
        Vector3 origin = new Vector3(2000f, 100f, 2000f);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.name = "TEST_SpearFloor"; floor.transform.position = origin - Vector3.up * .5f; floor.transform.localScale = new Vector3(24f, 1f, 24f);
        BackroomsValidation.Move(player, origin + Vector3.right * 7f + Vector3.up * .1f, origin + Vector3.up * 1.5f);
        tower.transform.SetPositionAndRotation(origin, Quaternion.Euler(0f, 90f, 0f)); tower.jugador = player.transform; tower.tiempoApuntado = .6f; tower.tiempoCongeladoPrevio = .2f;
        yield return .15f;
        Check(Sounds("Lanza_Lanzamiento").Length == 0 && Sounds("Lanza_Impacto").Length == 0, "No suenan lanzas al iniciar ni al deambular");
        tower.StartCoroutine((IEnumerator)Call(tower, "RutinaAtaqueLanza")); yield return .2f;
        Check(Sounds("Lanza_Lanzamiento").Length == 0 && Spears().Length == 0, "Apuntar no adelanta el sonido de lanzamiento");
        double deadline = EditorApplication.timeSinceStartup + 2f;
        while (Spears().Length == 0 && EditorApplication.timeSinceStartup < deadline) yield return .01f;
        Check(Spears().Length == 1 && Sounds("Lanza_Lanzamiento").Length == 1, "La atalaya reproduce un sonido exactamente al crear la lanza");
        var projectile = Spears().Single(); projectile.tiempoVidaTrasImpacto = 0f;
        var launchSound = Sounds("Lanza_Lanzamiento").Single();
        Check(launchSound.isPlaying && launchSound.clip == tower.sonidoLanzamiento && launchSound.spatialBlend == 1f && Mathf.Approximately(launchSound.volume, .7f), "Lanzamiento 3D con clip y volumen correctos");
        float health = stats.currentHealth;
        deadline = EditorApplication.timeSinceStartup + 3f;
        while (Sounds("Lanza_Impacto").Length == 0 && EditorApplication.timeSinceStartup < deadline) yield return .01f;
        Check(Sounds("Lanza_Impacto").Length == 1 && Mathf.Approximately(stats.currentHealth, health - 25f), "El impacto fisico contra jugador suena una vez y conserva 25 de dano");
        var hitSound = Sounds("Lanza_Impacto").Single(); yield return .08f;
        Check(projectile == null && hitSound != null && hitSound.isPlaying && hitSound.transform.parent == null, "El impacto termina de sonar aunque se destruya la lanza");
        Check(hitSound.clip == AssetDatabase.LoadAssetAtPath<AudioClip>(Impact) && hitSound.spatialBlend == 1f && Mathf.Approximately(hitSound.volume, .85f) && Vector3.Distance(hitSound.transform.position, player.transform.position) < 2f, "Impacto localizado en el contacto con el jugador, con clip y volumen correctos");
        ClearSounds(); tower.InterruptForStun(); yield return .1f;
        tower.StartCoroutine((IEnumerator)Call(tower, "RutinaAtaqueLanza")); yield return .15f; tower.InterruptForStun(); yield return .7f;
        Check(Spears().Length == 0 && Sounds("Lanza_Lanzamiento").Length == 0, "Interrumpir el apuntado por aturdimiento no produce lanzamiento ni sonido");
        tower.transform.position = origin + Vector3.forward * 20f;
        BackroomsValidation.Move(player, origin + Vector3.forward * 9f + Vector3.up * .1f, origin);
        normal.transform.SetPositionAndRotation(origin, Quaternion.Euler(0f, 90f, 0f)); yield return .1f;
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "TEST_SpearWall"; wall.transform.position = origin + new Vector3(7f, 2f, 0f); wall.transform.localScale = new Vector3(.5f, 4f, 5f);
        Call(normal, "LanzarLanza", wall.transform.position);
        Check(Sounds("Lanza_Lanzamiento").Length == 1 && Sounds("Lanza_Lanzamiento")[0].isPlaying, "El enemigo de patrulla tambien reproduce el lanzamiento");
        deadline = EditorApplication.timeSinceStartup + 3f;
        while (Sounds("Lanza_Impacto").Length == 0 && EditorApplication.timeSinceStartup < deadline) yield return .01f;
        Check(Sounds("Lanza_Impacto").Length == 1 && Spears().Single().transform.parent == wall.transform, "Colision real contra pared: la lanza queda clavada y reproduce impacto");
        yield return .15f;
        Check(Sounds("Lanza_Impacto").Length == 1 && Mathf.Abs(Sounds("Lanza_Impacto")[0].transform.position.x - (wall.transform.position.x - .25f)) < .1f, "Sin sonidos repetidos; el impacto nace en la superficie golpeada");
        foreach (var sound in Sounds("Lanza_Lanzamiento").Concat(Sounds("Lanza_Impacto")))
            Check(sound.rolloffMode == AudioRolloffMode.Linear && sound.minDistance == 2f && sound.maxDistance == 36f && sound.dopplerLevel == 0f && !sound.loop, "Atenuacion 3D 2-36m y reproduccion unica");
        Check(errors.Count == 0, "Sin errores ni excepciones durante la prueba");
    }
}
#endif
