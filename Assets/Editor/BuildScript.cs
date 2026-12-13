using UnityEditor;
using System.Linq;

public class BuildScript
{
    public static void BuildIos()
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        BuildPipeline.BuildPlayer(scenes, "build/ios", BuildTarget.iOS, BuildOptions.None);
    }
}
