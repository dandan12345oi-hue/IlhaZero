using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEditor.Build;
using UnityEngine;

public static class IlhaZeroSetup {
    const string ScenePath="Assets/Scenes/IlhaZero.unity";
    const string ModelPath="Assets/Resources/Models/operador.glb";
    [MenuItem("Ilha Zero/1 - Preparar cena")]
    public static void Prepare() {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/Resources");
        AssetDatabase.Refresh();
        // Do not replace a previously edited scene.
        if(!File.Exists(ScenePath)){
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Ilha Zero runtime").AddComponent<IlhaZeroGame>();
            EditorSceneManager.SaveScene(scene,ScenePath);
        } else {
            var scene=EditorSceneManager.OpenScene(ScenePath);
            if(!scene.GetRootGameObjects().Any(g=>g.GetComponentInChildren<IlhaZeroGame>(true))) {
                new GameObject("Ilha Zero runtime").AddComponent<IlhaZeroGame>();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        CreateMaterial("LitTemplate","Standard");
        CreateMaterial("UnlitTemplate","Unlit/Color");
        PrepareRecoveredArt();
        BuildAnimationController();
        PlayerSettings.productName="Ilha Zero";
        PlayerSettings.companyName="Ilha Zero Studio";
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"com.ilhazero.prototype");
        PlayerSettings.bundleVersion="0.2.2";
        PlayerSettings.Android.bundleVersionCode=4;
        PlayerSettings.Android.forceInternetPermission=true;
        // Runtime uses the legacy Input API. The default Unity input system is sufficient.
        AssetDatabase.SaveAssets();
        Debug.Log("Ilha Zero: cena pronta. Pressione Play.");
    }
    static void PrepareRecoveredArt() {
        const string prefix="Assets/Resources/Recovered/art/pbr/";
        foreach (string name in new[]{"ground-albedo","ground-normal","ground-roughness"}) {
            var importer=AssetImporter.GetAtPath(prefix+name+".png") as TextureImporter;
            if(importer==null)continue;
            importer.wrapMode=TextureWrapMode.Repeat;
            importer.mipmapEnabled=true;
            importer.maxTextureSize=2048;
            if(name=="ground-normal")importer.textureType=TextureImporterType.NormalMap;
            if(name=="ground-roughness")importer.sRGBTexture=false;
            importer.SaveAndReimport();
        }
        var sky=AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+"sky.hdr");
        if(sky){
            var shader=Shader.Find("Skybox/Panoramic");
            if(shader){
                const string path="Assets/Resources/RecoveredSky.mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);}
                mat.SetTexture("_MainTex",sky);
                EditorUtility.SetDirty(mat);
            }
        }
    }
    static void CreateMaterial(string name,string shader) {
        string path="Assets/Resources/"+name+".mat";
        if(File.Exists(path))return;
        var s=Shader.Find(shader);
        if(!s)throw new BuildFailedException("Ilha Zero: shader ausente: "+shader);
        AssetDatabase.CreateAsset(new Material(s),path);
    }
    static void BuildAnimationController() {
        const string controllerPath="Assets/Resources/OperatorController.controller";
        var clips=AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview")).ToArray();
        if(clips.Length==0){Debug.LogWarning("Sem clipes importados: verifique o glTFast. O protótipo pode usar cápsula.");return;}
        if(File.Exists(controllerPath)){Debug.Log("Controlador já existente, preservado.");return;}
        var controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        var machine=controller.layers[0].stateMachine;
        string[] desired={"idle","walk","sprint","aim_idle","crouch_walk","crouch_idle","jump_loop","reload","death"};
        foreach(var name in desired){
            var clip=clips.FirstOrDefault(c=>c.name==name)??clips.FirstOrDefault(c=>c.name.EndsWith(name));
            if(!clip){Debug.LogWarning("Clipe não encontrado: "+name);continue;}
            var state=machine.AddState(name);state.motion=clip;
            if(name=="idle")machine.defaultState=state;
        }
    }
    [MenuItem("Ilha Zero/2 - Compilar APK Android")]
    public static void BuildAndroid() {
        if(!File.Exists(ScenePath)){Debug.LogError("Prepare a cena primeiro.");return;}
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android)){Debug.LogError("Instale Android Build Support, SDK, NDK e OpenJDK pelo Unity Hub.");return;}
        if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android && !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android))return;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
        EditorUserBuildSettings.buildAppBundle=false;
        Directory.CreateDirectory("Builds");
        var report=BuildPipeline.BuildPlayer(new[]{ScenePath},"Builds/IlhaZero-0.2-arm64.apk",BuildTarget.Android,BuildOptions.None);
        Debug.Log("Resultado: "+report.summary.result+" | erros: "+report.summary.totalErrors);
        if(report.summary.result!=BuildResult.Succeeded)Debug.LogError("APK não gerado.");
    }
}
