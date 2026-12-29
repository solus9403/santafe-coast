using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public class Export{
 public static void Run(){
 EditorUserBuildSettings.SetPlatformSettings("Standalone", "OSXUniversal", "Architecture", "x64arm64");
 EditorUserBuildSettings.SetPlatformSettings("Standalone", "OSXStandalone", "Architecture", "x64arm64");
 foreach(string file in new[]{"hideN","pavementN"}){var imp=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/"+file+".jpg");if(imp.textureType!=TextureImporterType.NormalMap){imp.textureType=TextureImporterType.NormalMap;imp.SaveAndReimport();}}
 var normal=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/ShadowN.png");normal.textureType=TextureImporterType.NormalMap;normal.SaveAndReimport();
 var mr=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/ShadowMR.png");mr.sRGBTexture=false;mr.SaveAndReimport();
 var s=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
 var d=new GameObject("Santa Fe").AddComponent<Drive>();
 d.shader=Shader.Find("Standard");
 d.sky=Shader.Find("Skybox/Panoramic");
 EditorSceneManager.SaveScene(s,"Assets/Coast.unity");
 EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Coast.unity",true)};
 PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
 PlayerSettings.productName="Santa Fe Coast";
 var r=BuildPipeline.BuildPlayer(new[]{"Assets/Coast.unity"},"Builds/SantaFe.app",BuildTarget.StandaloneOSX,BuildOptions.None);
 if(r.summary.totalErrors>0||r.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new System.Exception("Build failed");
 }}
