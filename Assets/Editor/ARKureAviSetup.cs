using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ARKureAvi.EditorTools
{
    /// <summary>
    /// AR Küre Avı kurulum menüsü. Proje boş açıldığında sırayla 1, 2, 3 adımlarını çalıştır.
    /// Bu dosya hiçbir AR paketine bağlı değil; paketler kurulmadan da derlenir.
    /// </summary>
    public static class ARKureAviSetup
    {
        const string Menu = "AR Kure Avi/";
        const string ScenePath = "Assets/Scenes/ARKureAvi.unity";

        static AddAndRemoveRequest packageRequest;

        // ------------------------------------------------------------ 1) paketler

        [MenuItem(Menu + "1) Paketleri Kur (AR Foundation + ARCore)", priority = 1)]
        static void InstallPackages()
        {
            if (packageRequest != null && !packageRequest.IsCompleted)
            {
                Debug.Log("[AR Kure Avi] Paket kurulumu zaten sürüyor.");
                return;
            }

            SetInputHandlerBoth();

            // Sürüm yazmıyoruz: Unity bu Editor'e uygun önerilen sürümü seçer.
            packageRequest = Client.AddAndRemove(new[]
            {
                "com.unity.xr.arfoundation",
                "com.unity.xr.arcore",
                "com.unity.inputsystem",
            });
            EditorApplication.update += PollPackages;
            Debug.Log("[AR Kure Avi] Paketler kuruluyor, bekle...");
        }

        static void PollPackages()
        {
            if (packageRequest == null || !packageRequest.IsCompleted) return;
            EditorApplication.update -= PollPackages;

            if (packageRequest.Status == StatusCode.Success)
                Debug.Log("[AR Kure Avi] Paketler kuruldu. Unity yeniden derleyecek; bitince 2. adıma geç. Editor yeniden başlatma isterse Evet de.");
            else
                Debug.LogError("[AR Kure Avi] Paket kurulumu başarısız: " + packageRequest.Error?.message);

            packageRequest = null;
        }

        // Dokunma girdisi için eski Input Manager'ı da açık tutuyoruz (Both).
        static void SetInputHandlerBoth()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;

            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop != null && prop.intValue != 2)
            {
                prop.intValue = 2; // 0 = eski, 1 = yeni, 2 = ikisi
                so.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
                Debug.Log("[AR Kure Avi] Active Input Handling = Both yapıldı (Editor yeniden başlatma isteyebilir).");
            }
        }

        // ------------------------------------------------------------ 2) Android + sahne

        [MenuItem(Menu + "2) Android Ayarlarını Yap + AR Sahnesini Kur", priority = 2)]
        static void SetupAndroidAndScene()
        {
            BuildScene();
            ApplyAndroidSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("AR Küre Avı",
                "Sahne ve Android ayarları hazır.\n\nSon adım: 3) menüsüyle XR Plug-in Management'ı aç, " +
                "Android sekmesinde ARCore kutusunu işaretle.", "Tamam");
        }

        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            bool session = Exec("GameObject/XR/AR Session");
            bool origin = Exec("GameObject/XR/XR Origin (Mobile AR)") || Exec("GameObject/XR/XR Origin (AR)");

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.None;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            if (!session || !origin)
            {
                Debug.LogWarning("[AR Kure Avi] AR Session / XR Origin otomatik eklenemedi (paketler kurulu mu?). " +
                                 "Elle ekle: Hierarchy'de sağ tık > XR > AR Session, ardından XR > XR Origin (Mobile AR). Sonra sahneyi kaydet.");
            }
        }

        static void ApplyAndroidSettings()
        {
            PlayerSettings.companyName = "SefBlood";
            PlayerSettings.productName = "AR Kure Avi";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.sefblood.arkureavi");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

            if (BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }
            else
            {
                Debug.LogWarning("[AR Kure Avi] Android Build Support kurulu değil. Unity Hub > Installs > bu Editor > Add modules > " +
                                 "Android Build Support (OpenJDK + SDK & NDK dahil) kur.");
            }
        }

        static bool Exec(string menuPath)
        {
            try { return EditorApplication.ExecuteMenuItem(menuPath); }
            catch (System.Exception e) { Debug.LogWarning("[AR Kure Avi] " + menuPath + ": " + e.Message); return false; }
        }

        // ------------------------------------------------------------ 3) ARCore + build

        [MenuItem(Menu + "3) XR Plug-in Management'ı Aç (ARCore'u işaretle)", priority = 3)]
        static void OpenXRSettings()
        {
            SettingsService.OpenProjectSettings("Project/XR Plug-in Management");
        }

        [MenuItem(Menu + "4) Android APK Derle (Builds/ARKureAvi.apk)", priority = 4)]
        static void BuildApk()
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogError("[AR Kure Avi] Önce 2) adımını çalıştır; sahne yok.");
                return;
            }

            Directory.CreateDirectory("Builds");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/ARKureAvi.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
                Debug.Log("[AR Kure Avi] APK hazır: Builds/ARKureAvi.apk (" + report.summary.totalSize / (1024 * 1024) + " MB)");
            else
                Debug.LogError("[AR Kure Avi] Derleme başarısız: " + report.summary.result);
        }
    }
}
