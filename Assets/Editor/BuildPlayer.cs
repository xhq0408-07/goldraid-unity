using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

namespace GoldRaid
{
    // 编辑器内一键构建：Unity 里挂菜单 GoldRaid > Build Android APK，
    // 或被 CI 用 -executeMethod GoldRaid.BuildPlayer.BuildAndroid 调用。
    public static class BuildPlayer
    {
        [MenuItem("GoldRaid/Build Android APK", false, 100)]
        public static void BuildAndroid()
        {
            BuildCore();
        }

        public static void BuildCore()
        {
            // 包名
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.yg.goldraid");
            PlayerSettings.Android.bundleVersionCode = "1";
            PlayerSettings.Android.bundleVersionName = "8.5";
            // 最低 API 24
            EditorUserBuildSettings.AndroidMinSdkVersion = AndroidMinSdkVersion.api24;

            var opts = new BuildPlayerOptions();
            opts.scenes = new[] { "Assets/Scenes/Boot.unity" };
            opts.TargetGroup = BuildTargetGroup.Android;
            opts.LocationPathName = "GoldRaid.apk";
            opts.Target = BuildTarget.Android;

            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[GoldRaid] Build result: " + report.summary.totalSize + " bytes, error: " + report.summary.Error);
        }
    }
}
