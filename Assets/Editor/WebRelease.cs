using UnityEditor;
using UnityEngine;
public static class WebRelease {
 public static void Build(){
  PlayerSettings.stripEngineCode=false;
  PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.WebGL,ManagedStrippingLevel.Minimal);
  PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Gzip;
  PlayerSettings.WebGL.decompressionFallback=true;
  PlayerSettings.WebGL.initialMemorySize=512;
  PlayerSettings.WebGL.maximumMemorySize=2048;
  var r=BuildPipeline.BuildPlayer(new[]{"Assets/Coast.unity"},"Web",BuildTarget.WebGL,BuildOptions.None);
  if(r.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new System.Exception("WebGL build failed");
 }
}
