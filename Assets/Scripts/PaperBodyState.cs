using UnityEngine;

public class PaperBodyState : MonoBehaviour
{
    public enum Form
    {
        Complete,
        Armless,
        WeakLegs,
        Head,
        Depleted
    }

    [SerializeField] private PaperLineResource lineResource;
    [SerializeField] private PaperPlaneMover paperMover;
    [SerializeField] private GameObject completeVisual;
    [SerializeField] private GameObject armlessVisual;
    [SerializeField] private GameObject weakLegsVisual;
    [SerializeField] private GameObject headVisual;
    [SerializeField] private bool updateLegacySpriteVisuals = true;
    [SerializeField] private float weakLegSpeedMultiplier = 0.75f;
    [SerializeField] private float weakLegJumpMultiplier = 0.5f;
    [SerializeField] private float headSpeedMultiplier = 0.5f;

    public Form CurrentForm { get; private set; }
    public bool CanGrip => CurrentForm == Form.Complete;
    public bool CanJump => CurrentForm == Form.Complete ||
                           CurrentForm == Form.Armless ||
                           CurrentForm == Form.WeakLegs;
    public bool CanWalk => CurrentForm != Form.Head &&
                           CurrentForm != Form.Depleted;
    public bool CanRoll => CurrentForm == Form.Head;

    private void Awake()
    {
        if (lineResource == null)
        {
            lineResource = GetComponent<PaperLineResource>();
        }

        if (paperMover == null)
        {
            paperMover = GetComponent<PaperPlaneMover>();
        }
    }

    private void OnEnable()
    {
        if (lineResource != null)
        {
            lineResource.BodyStateChanged += ApplyResourceState;
        }
    }

    private void Start()
    {
        if (lineResource != null)
        {
            ApplyResourceState(lineResource.BodyStateIndex);
        }
    }

    private void OnDisable()
    {
        if (lineResource != null)
        {
            lineResource.BodyStateChanged -= ApplyResourceState;
        }
    }

    private void ApplyResourceState(int bodyStateIndex)
    {
        if (bodyStateIndex <= 0)
        {
            SetForm(Form.Complete, 1f, 1f, false, false);
        }
        else if (bodyStateIndex == 1)
        {
            SetForm(Form.Armless, 1f, 1f, false, false);
        }
        else if (bodyStateIndex == 2)
        {
            SetForm(
                Form.WeakLegs,
                weakLegSpeedMultiplier,
                weakLegJumpMultiplier,
                false,
                true
            );
        }
        else if (bodyStateIndex == 3)
        {
            SetForm(Form.Head, headSpeedMultiplier, 0f, false, false);
        }
        else
        {
            SetForm(Form.Depleted, 0f, 0f, true, false);
        }
    }

    private void SetForm(
        Form form,
        float speedMultiplier,
        float jumpMultiplier,
        bool locked,
        bool movementRequiresJump
    )
    {
        CurrentForm = form;

        if (paperMover != null)
        {
            paperMover.SetMovementSpeedMultiplier(speedMultiplier);
            paperMover.SetJumpMultiplier(jumpMultiplier);
            paperMover.SetResourceMovementLocked(locked);
            paperMover.SetMovementRequiresJump(movementRequiresJump);
        }

        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        if (completeVisual == null || armlessVisual == null ||
            weakLegsVisual == null || headVisual == null)
        {
            return;
        }

        if (!updateLegacySpriteVisuals)
        {
            completeVisual.SetActive(false);
            armlessVisual.SetActive(false);
            weakLegsVisual.SetActive(false);
            headVisual.SetActive(false);
            return;
        }

        completeVisual.SetActive(CurrentForm == Form.Complete);
        armlessVisual.SetActive(CurrentForm == Form.Armless);
        weakLegsVisual.SetActive(CurrentForm == Form.WeakLegs);
        headVisual.SetActive(CurrentForm == Form.Head);
    }
}
