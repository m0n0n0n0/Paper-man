using System.Text;
using UnityEngine;

public class PaperResourceHUD : MonoBehaviour
{
    [SerializeField] private PaperLineResource lineResource;
    [SerializeField] private string emptyLineIcon = "[]";
    [SerializeField] private Vector2 screenPosition = new Vector2(16f, 16f);
    [SerializeField] private Vector2 panelSize = new Vector2(240f, 70f);

    private GUIStyle labelStyle;
    private GUIStyle boxStyle;

    public void SetLineResource(PaperLineResource resource)
    {
        lineResource = resource;
    }

    private void Awake()
    {
        if (lineResource == null)
        {
            lineResource = FindFirstObjectByType<PaperLineResource>();
        }
    }

    private void OnGUI()
    {
        if (lineResource == null)
        {
            lineResource = FindFirstObjectByType<PaperLineResource>();
        }

        if (lineResource == null)
        {
            return;
        }

        // 只在纸人模式下显示 HUD
        var paperMover = lineResource.GetComponentInParent<PaperPlaneMover>();
        if (paperMover == null || !paperMover.InputEnabled)
        {
            return;
        }

        EnsureStyles();

        GUI.Box(new Rect(screenPosition, panelSize), GUIContent.none, boxStyle);
        GUI.Label(
            new Rect(screenPosition.x + 12f, screenPosition.y + 10f, 210f, 24f),
            $"Body: {lineResource.BodyStateLabel}",
            labelStyle
        );
        GUI.Label(
            new Rect(screenPosition.x + 12f, screenPosition.y + 38f, 210f, 24f),
            $"Line: {lineResource.CurrentLength * lineResource.StateDisplayScale:0.0} / " +
            $"{lineResource.MaximumAvailableLength * lineResource.StateDisplayScale:0.0}  " +
            $"{BuildLineIcons()}",
            labelStyle
        );
    }

    private string BuildLineIcons()
    {
        int iconCount = lineResource.CurrentLineUnitCount;

        if (iconCount <= 0)
        {
            return "-";
        }

        string icon = string.IsNullOrEmpty(emptyLineIcon)
            ? "[]"
            : emptyLineIcon;
        StringBuilder builder = new StringBuilder();

        for (int index = 0; index < iconCount; index++)
        {
            builder.Append(icon);
        }

        return builder.ToString();
    }

    private void EnsureStyles()
    {
        if (labelStyle != null && boxStyle != null)
        {
            return;
        }

        labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            normal = { textColor = Color.black }
        };
        boxStyle = new GUIStyle(GUI.skin.box);
        boxStyle.normal.background = Texture2D.whiteTexture;
        boxStyle.normal.textColor = Color.black;
    }
}
