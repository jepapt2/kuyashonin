using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

public sealed class AndroidVoskBuild : BuildPlayerProcessor, IPostGenerateGradleAndroidProject
{
    private const string ModelArchive = "vosk-model-small-ja-0.22.zip";
    private const string Dependency = "com.alphacephei:vosk-android:0.3.46";

    public override int callbackOrder => 0;

    public override void PrepareForBuild(BuildPlayerContext context)
    {
        if (context.BuildPlayerOptions.target != BuildTarget.Android)
            return;

        string archive = Path.GetFullPath(Path.Combine(Application.dataPath, "../Models", ModelArchive));
        if (!File.Exists(archive))
            throw new BuildFailedException("Vosk model archive is missing: " + archive);

        context.AddAdditionalPathToStreamingAssets(archive, ModelArchive);
    }

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string gradle = Path.Combine(path, "build.gradle");
        if (!File.ReadAllText(gradle).Contains(Dependency))
            File.AppendAllText(gradle, "\ndependencies { implementation '" + Dependency + "' }\n");
    }
}
