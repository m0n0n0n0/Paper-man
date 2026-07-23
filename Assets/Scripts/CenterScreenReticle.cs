using UnityEngine;

public class CenterScreenReticle : MonoBehaviour
{
    [SerializeField] private bool visible = true;
    [SerializeField] private float dotSize = 6f;
    [SerializeField] private Color dotColor = Color.white;

    private Texture2D dotTexture;

    private void OnGUI()
    {
        if (!visible || Event.current.type != EventType.Repaint)
        {
            return;
        }

        EnsureTexture();

        Color previousColor = GUI.color;
        GUI.color = dotColor;
        GUI.DrawTexture(
            new Rect(
                Screen.width * 0.5f - dotSize * 0.5f,
                Screen.height * 0.5f - dotSize * 0.5f,
                dotSize,
                dotSize
            ),
            dotTexture
        );
        GUI.color = previousColor;
    }

    private void EnsureTexture()
    {
        if (dotTexture != null)
        {
            return;
        }

        dotTexture = new Texture2D(1, 1);
        dotTexture.SetPixel(0, 0, Color.white);
        dotTexture.Apply();
    }

    private void OnDestroy()
    {
        if (dotTexture != null)
        {
            Destroy(dotTexture);
        }
    }
}
