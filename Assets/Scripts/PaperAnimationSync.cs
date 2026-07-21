using UnityEngine;

/// <summary>
/// Pauses the supplied walk loops while the paper person is idle.
/// </summary>
public class PaperAnimationSync : MonoBehaviour
{
    [SerializeField] private PaperPlaneMover paperMover;
    [SerializeField] private Animator[] visualAnimators;

    private void Awake()
    {
        if (paperMover == null)
        {
            paperMover = GetComponent<PaperPlaneMover>();
        }

        if (visualAnimators == null || visualAnimators.Length == 0)
        {
            visualAnimators = GetComponentsInChildren<Animator>(true);
        }
    }

    private void Update()
    {
        if (paperMover == null || visualAnimators == null)
        {
            return;
        }

        float animationSpeed = paperMover.IsMoving ? 1f : 0f;
        foreach (Animator animator in visualAnimators)
        {
            if (animator != null)
            {
                animator.speed = animationSpeed;
            }
        }
    }
}
