using UnityEditor;
using UnityEngine;

public static class SceneViewUnlitToggle
{
    private const string MenuPath = "Window/Toggle Unlit Preview";
    private static bool unlitEnabled;

    [MenuItem(MenuPath)]
    private static void Toggle()
    {
        var sv = SceneView.lastActiveSceneView;
        if (sv == null) return;

        unlitEnabled = !unlitEnabled;
        Menu.SetChecked(MenuPath, unlitEnabled);

        if (unlitEnabled)
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit != null)
                sv.SetSceneViewShaderReplace(unlit, null);
        }
        else
        {
            sv.SetSceneViewShaderReplace(null, null);
        }
        sv.Repaint();
    }
}
