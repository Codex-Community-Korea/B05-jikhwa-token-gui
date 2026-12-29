using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Browser release. Check and Build are separate so a design change can be tested without a full build.
//   Unity -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod ReleaseWeb.Build
// HERO_SITE_URL sets the public address used by link previews.
public static class ReleaseWeb {
    const string Output="Build/Web";
    const string Version="1.1.0";
    const string DefaultSite="https://codex-community-korea.github.io/B05-jikhwa-token-gui/";
    public static void Check(){
        int failed=0;
        void Run(string name,System.Action check){
            try{check();Debug.Log("CHECK_OK "+name);}
            catch(System.Exception e){failed++;Debug.LogError("CHECK_FAILED "+name+"\n"+e);}
        }
        Run("badges",BadgeCheck.Run);
        Run("achievements",AchievementCheck.All);
        Run("feedback",FeedbackCheck.Run);
        Run("golem",GolemCheck.Run);
        Run("portraits",FaceBake.Check);
        Run("story",StoryCheck.Run);
        Run("choices",ChoiceCheck.Run);
        Run("ages",AgeCheck.Run);
        if(failed>0)throw new System.Exception(failed+" check group(s) failed");
        Debug.Log("ALL_CHECKS_OK");
    }
    public static void Build(){
        Check();
        Package();
    }
    public static void Package(){
        // Desktop saves live under the product name, so the project keeps its own after a web build.
        string desktopName=PlayerSettings.productName;
        PlayerSettings.productName="빨리감기 히어로";
        PlayerSettings.companyName="HeroTeam";
        PlayerSettings.bundleVersion=Version;
        PlayerSettings.runInBackground=false;
        var web=NamedBuildTarget.WebGL;
        PlayerSettings.SetManagedStrippingLevel(web,ManagedStrippingLevel.Medium);
        PlayerSettings.SetIl2CppCodeGeneration(web,Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.WebGL.template="PROJECT:Hero";
        // Static hosts such as GitHub Pages cannot send Content-Encoding, so the loader unpacks gzip itself.
        PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback=true;
        // Content hashes let hosts cache forever while a new release is still picked up at once.
        PlayerSettings.WebGL.nameFilesAsHashes=true;
        PlayerSettings.WebGL.dataCaching=true;
        PlayerSettings.WebGL.exceptionSupport=WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        string site=System.Environment.GetEnvironmentVariable("HERO_SITE_URL");
        if(string.IsNullOrEmpty(site))site=DefaultSite;
        PlayerSettings.SetTemplateCustomValue("SITE_URL",site.TrimEnd('/')+"/");
        // Hashed names accumulate, so start from an empty folder that this method owns.
        if(System.IO.Directory.Exists(Output))System.IO.Directory.Delete(Output,true);
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{"Assets/Main.unity"},locationPathName=Output,
            target=BuildTarget.WebGL,targetGroup=BuildTargetGroup.WebGL,options=BuildOptions.None});
        PlayerSettings.productName=desktopName;
        AssetDatabase.SaveAssets();
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Web build failed");
        System.IO.File.WriteAllText(Output+"/.nojekyll","");
        Debug.Log($"WEB_OK {Version} in {report.summary.totalTime.TotalSeconds:0} s");
    }
}
