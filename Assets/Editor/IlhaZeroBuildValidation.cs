using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class IlhaZeroBuildValidation : IPreprocessBuildWithReport, IProcessSceneWithReport {
    const string MainScene = "Assets/Scenes/IlhaZero.unity";
    public int callbackOrder => 1000;
    static void Require(bool condition, string message) {
        if (!condition) throw new BuildFailedException("Ilha Zero preflight: " + message);
    }
    public void OnPreprocessBuild(BuildReport report) {
        if (report.summary.platform != BuildTarget.Android) return;
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).ToArray();
        Require(scenes.Length == 1 && scenes[0].path == MainScene, "a cena principal precisa ser a unica cena habilitada.");
        var mapAsset = Resources.Load<TextAsset>("IslandMap");
        Require(mapAsset != null, "IslandMap nao encontrado.");
        var map = JsonUtility.FromJson<IlhaZeroGame.Island>(mapAsset.text);
        Require(map != null && map.blocks != null && map.blocks.Length > 0 && map.vehicles != null, "mapa invalido.");
        Require(map.blocks.All(b => b != null && b.w > 0 && b.h > 0 && b.d > 0), "dimensoes invalidas no mapa.");
        foreach (string path in new[] {"Models/operador", "Weapons/scarl", "Weapons/mp5a5", "Weapons/shotgun", "Weapons/awm"}) {
            var prefab = Resources.Load<GameObject>(path);
            Require(prefab != null && prefab.GetComponentInChildren<Renderer>(true) != null, "modelo nao importado: " + path);
        }
        foreach (string path in new[] {"LitTemplate", "UnlitTemplate"}) {
            var material = Resources.Load<Material>(path);
            Require(material != null && material.shader != null, "material nao preparado: " + path);
        }
        Require(Resources.Load<RuntimeAnimatorController>("OperatorController") != null, "controlador de animacao nao preparado.");
        Require(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) == ScriptingImplementation.IL2CPP, "backend Android deve ser IL2CPP.");
        Require(PlayerSettings.Android.targetArchitectures == AndroidArchitecture.ARM64, "Android deve ser ARM64.");
        Debug.Log("Ilha Zero preflight: mapa, recursos, animacao e configuracoes Android validados.");
    }
    public void OnProcessScene(Scene scene, BuildReport report) {
        if (report == null || report.summary.platform != BuildTarget.Android) return;
        Require(scene.path == MainScene, "cena inesperada no APK: " + scene.path);
        var controllers = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<IlhaZeroGame>(true)).ToArray();
        Require(controllers.Length == 1 && controllers[0].enabled && controllers[0].gameObject.activeInHierarchy, "a cena exportada precisa de um controlador de jogo ativo.");
        Debug.Log("Ilha Zero preflight: controlador confirmado na cena exportada.");
    }
}
