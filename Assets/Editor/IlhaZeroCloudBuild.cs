using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class IlhaZeroCloudBuild {
    public static void Run() {
        const string apk = "Builds/IlhaZero-0.2-arm64.apk";
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new InvalidOperationException("Start Unity with -buildTarget Android.");
        if (File.Exists(apk)) File.Delete(apk);
        IlhaZeroSetup.Prepare();
        IlhaZeroSetup.BuildAndroid();
        if (!File.Exists(apk) || new FileInfo(apk).Length == 0)
            throw new InvalidOperationException("Android APK was not generated.");
        Debug.Log("APK generated: " + apk);
    }
}
