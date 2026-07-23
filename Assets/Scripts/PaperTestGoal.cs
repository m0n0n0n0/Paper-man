using UnityEngine;
using UnityEngine.InputSystem;

public class PaperTestGoal : MonoBehaviour
{
    [SerializeField] private Vector2 minimum = new Vector2(0.57f, 0.65f);
    [SerializeField] private Vector2 maximum = new Vector2(1.05f, 0.95f);
    [SerializeField] private Color inactiveColor = Color.yellow;
    [SerializeField] private Color reachedColor = Color.green;

    private PaperPlaneMover paperMover;
    private PaperLinePlatform platform;
    private bool reached;

    public void Configure(Vector2 minimumBounds, Vector2 maximumBounds)
    {
        minimum = minimumBounds;
        maximum = maximumBounds;
    }

    private void Start()
    {
        Transform root = transform.parent;
        if (root != null)
        {
            paperMover = root.GetComponentInChildren<PaperPlaneMover>();
        }

        platform = GetComponent<PaperLinePlatform>();
        if (platform != null)
        {
            platform.SetLineColor(inactiveColor);
        }
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            reached = false;
            if (platform != null)
            {
                platform.SetLineColor(inactiveColor);
            }
        }

        if (reached || paperMover == null)
        {
            return;
        }

        Vector3 paperLocalPosition = paperMover.transform.localPosition;
        Vector2 paperPosition = new Vector2(
            paperLocalPosition.x,
            paperLocalPosition.z
        );
        if (paperPosition.x < minimum.x || paperPosition.x > maximum.x ||
            paperPosition.y < minimum.y || paperPosition.y > maximum.y)
        {
            return;
        }

        reached = true;
        if (platform != null)
        {
            platform.SetLineColor(reachedColor);
        }

        Debug.Log("Level A1 resource test complete.");
    }
}
