using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Synchronizes the paper person's visual state with movement and body state.
/// </summary>
public class PaperAnimationSync : MonoBehaviour
{
    [SerializeField] private PaperPlaneMover paperMover;
    [SerializeField] private PaperBodyState bodyState;
    [SerializeField] private Animator[] visualAnimators;
    [SerializeField] private Transform limbModelRoot;
    [SerializeField] private Transform[] headParts;
    [SerializeField] private Transform[] bodyParts;
    [SerializeField] private Transform[] armParts;
    [SerializeField] private Transform[] legParts;
    [SerializeField] private Transform[] weakLegHiddenParts;
    [SerializeField] private float walkSwingAngle = 18f;
    [SerializeField] private float walkFrequency = 8f;
    [SerializeField] private float jumpTiltAngle = 8f;
    [SerializeField] private float headRollSpeed = 220f;
    [Tooltip("头部底边与完整状态腿底之间的额外距离；正值向平台方向移动。")]
    [SerializeField] private float headOnlyContactOffset = 0f;
    [SerializeField] private Vector3 limbSwingAxis = Vector3.right;
    [SerializeField] private Vector3 jumpTiltAxis = Vector3.right;
    [Tooltip("纸面内左右滚动时使用的旋转轴；默认沿纸面法线。")]
    [SerializeField] private Vector3 headRollAxis = Vector3.up;

    private readonly List<Transform> animatedParts = new List<Transform>();
    private readonly Dictionary<Transform, Quaternion> baseLocalRotations =
        new Dictionary<Transform, Quaternion>();
    private readonly Dictionary<Transform, Vector3> baseLocalPositions =
        new Dictionary<Transform, Vector3>();
    private float headOnlyFootDelta;
    private Vector3 headOnlyFootAxisLocal;
    private bool hasHeadOnlyFootDelta;

    private void Awake()
    {
        if (paperMover == null)
        {
            paperMover = GetComponent<PaperPlaneMover>();
        }

        if (bodyState == null)
        {
            bodyState = GetComponent<PaperBodyState>();
        }

        if (visualAnimators == null || visualAnimators.Length == 0)
        {
            List<Animator> spriteAnimators = new List<Animator>();
            Animator[] childAnimators = GetComponentsInChildren<Animator>(true);
            foreach (Animator childAnimator in childAnimators)
            {
                if (childAnimator != null &&
                    childAnimator.GetComponent<SpriteRenderer>() != null)
                {
                    spriteAnimators.Add(childAnimator);
                }
            }

            visualAnimators = spriteAnimators.ToArray();
        }

        AutoBindLimbModel();
        CacheBasePose();
        CacheHeadOnlyFootDelta();
    }

    private void Update()
    {
        UpdateAnimatorSpeed();
        UpdateLimbVisibility();
        UpdateProceduralPose();
    }

    private void UpdateAnimatorSpeed()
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

    private void AutoBindLimbModel()
    {
        if (limbModelRoot == null)
        {
            Transform[] children = GetComponentsInChildren<Transform>(true);
            foreach (Transform child in children)
            {
                if (child != transform && child.name == "Visual_LimbModel")
                {
                    limbModelRoot = child;
                    break;
                }
            }
        }

        if (limbModelRoot == null)
        {
            Transform[] children = GetComponentsInChildren<Transform>(true);
            foreach (Transform child in children)
            {
                if (child == transform ||
                    child.GetComponent<MeshRenderer>() == null &&
                    child.GetComponent<SkinnedMeshRenderer>() == null)
                {
                    continue;
                }

                limbModelRoot = child;
                break;
            }
        }

        if (limbModelRoot == null)
        {
            return;
        }

        if (!IsEmpty(headParts) || !IsEmpty(bodyParts) ||
            !IsEmpty(armParts) || !IsEmpty(legParts))
        {
            return;
        }

        List<Transform> heads = new List<Transform>();
        List<Transform> bodies = new List<Transform>();
        List<Transform> arms = new List<Transform>();
        List<Transform> legs = new List<Transform>();
        List<Transform> weakLegHidden = new List<Transform>();

        Transform[] limbChildren =
            limbModelRoot.GetComponentsInChildren<Transform>(true);
        foreach (Transform child in limbChildren)
        {
            if (child == limbModelRoot)
            {
                continue;
            }

            string name = child.name.ToLowerInvariant();
            if (ContainsAny(name, "head", "tou"))
            {
                heads.Add(child);
            }
            else if (ContainsAny(name, "arm", "hand", "shou"))
            {
                arms.Add(child);
            }
            else if (ContainsAny(name, "leg", "foot", "tui", "jiao"))
            {
                legs.Add(child);
                if (ContainsAny(name, "left", "_l", ".l", " l", "zuo"))
                {
                    weakLegHidden.Add(child);
                }
            }
            else if (ContainsAny(name, "body", "torso", "shen"))
            {
                bodies.Add(child);
            }
        }

        headParts = heads.ToArray();
        bodyParts = bodies.ToArray();
        armParts = arms.ToArray();
        legParts = legs.ToArray();

        if (weakLegHidden.Count == 0 && legs.Count > 0)
        {
            weakLegHidden.Add(legs[0]);
        }

        weakLegHiddenParts = weakLegHidden.ToArray();
    }

    private void CacheBasePose()
    {
        animatedParts.Clear();
        AddAnimatedParts(headParts);
        AddAnimatedParts(bodyParts);
        AddAnimatedParts(armParts);
        AddAnimatedParts(legParts);
        AddAnimatedParts(weakLegHiddenParts);

        if (limbModelRoot != null && !animatedParts.Contains(limbModelRoot))
        {
            animatedParts.Add(limbModelRoot);
        }

        foreach (Transform part in animatedParts)
        {
            if (part == null)
            {
                continue;
            }

            baseLocalRotations[part] = part.localRotation;
            baseLocalPositions[part] = part.localPosition;
        }
    }

    private void UpdateLimbVisibility()
    {
        if (bodyState == null)
        {
            SetActive(headParts, true);
            SetActive(bodyParts, true);
            SetActive(armParts, true);
            SetActive(legParts, true);
            return;
        }

        switch (bodyState.CurrentForm)
        {
            case PaperBodyState.Form.Complete:
                SetActive(headParts, true);
                SetActive(bodyParts, true);
                SetActive(armParts, true);
                SetActive(legParts, true);
                break;
            case PaperBodyState.Form.Armless:
                SetActive(headParts, true);
                SetActive(bodyParts, true);
                SetActive(armParts, false);
                SetActive(legParts, true);
                break;
            case PaperBodyState.Form.WeakLegs:
                SetActive(headParts, true);
                SetActive(bodyParts, true);
                SetActive(armParts, false);
                SetActive(legParts, true);
                SetActive(weakLegHiddenParts, false);
                break;
            case PaperBodyState.Form.Head:
                SetActive(headParts, true);
                SetActive(bodyParts, false);
                SetActive(armParts, false);
                SetActive(legParts, false);
                break;
            case PaperBodyState.Form.Depleted:
                SetActive(headParts, false);
                SetActive(bodyParts, false);
                SetActive(armParts, false);
                SetActive(legParts, false);
                break;
        }
    }

    private void UpdateProceduralPose()
    {
        RestoreBasePose();

        if (paperMover == null)
        {
            return;
        }

        bool isMoving = paperMover.IsMoving;
        bool isGrounded = paperMover.IsGrounded;

        if (limbModelRoot != null)
        {
            Quaternion baseRotation = GetBaseRotation(limbModelRoot);
            float tilt = isGrounded ? 0f : jumpTiltAngle;
            limbModelRoot.localRotation = baseRotation *
                Quaternion.AngleAxis(tilt, GetSafeAxis(jumpTiltAxis));
        }

        if (bodyState != null &&
            bodyState.CurrentForm == PaperBodyState.Form.Head)
        {
            ApplyHeadOnlyFootAlignment();
        }

        if (isMoving && bodyState != null &&
            bodyState.CurrentForm == PaperBodyState.Form.Head)
        {
            ApplyHeadRoll();
            return;
        }

        if (!isMoving)
        {
            return;
        }

        float walkPhase = Mathf.Sin(Time.time * walkFrequency);
        ApplyAlternatingSwing(armParts, walkPhase, true);
        ApplyAlternatingSwing(legParts, walkPhase, false);
    }

    private void CacheHeadOnlyFootDelta()
    {
        if (paperMover == null || headParts == null || legParts == null)
        {
            return;
        }

        if (!TryGetCombinedBoundsCenter(headParts, out Vector3 headCenter) ||
            !TryGetCombinedBoundsCenter(legParts, out Vector3 legCenter))
        {
            return;
        }

        Vector3 verticalAxis = (headCenter - legCenter).normalized;
        if (verticalAxis.sqrMagnitude <= 0.0001f || limbModelRoot == null)
        {
            return;
        }

        headOnlyFootAxisLocal = limbModelRoot.InverseTransformDirection(
            verticalAxis
        ).normalized;
        if (!TryGetMinimumProjectedCoordinate(headParts, verticalAxis,
                out float headBottom) ||
            !TryGetMinimumProjectedCoordinate(legParts, verticalAxis,
                out float legBottom))
        {
            return;
        }

        headOnlyFootDelta = legBottom - headBottom + headOnlyContactOffset;
        hasHeadOnlyFootDelta = true;
    }

    private void ApplyHeadOnlyFootAlignment()
    {
        if (!hasHeadOnlyFootDelta || headParts == null ||
            paperMover == null)
        {
            return;
        }

        Vector3 offset = limbModelRoot != null
            ? limbModelRoot.TransformDirection(headOnlyFootAxisLocal) *
                headOnlyFootDelta
            : Vector3.zero;
        foreach (Transform head in headParts)
        {
            if (head != null && head.gameObject.activeSelf)
            {
                head.position += offset;
            }
        }
    }

    private static bool TryGetMinimumProjectedCoordinate(
        Transform[] parts,
        Vector3 axis,
        out float minimum
    )
    {
        minimum = float.PositiveInfinity;
        bool found = false;
        foreach (Transform part in parts)
        {
            if (part == null)
            {
                continue;
            }

            Renderer[] renderers = part.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null)
                {
                    continue;
                }

                Bounds bounds = renderer.bounds;
                Vector3[] corners =
                {
                    new Vector3(bounds.min.x, bounds.min.y, bounds.min.z),
                    new Vector3(bounds.min.x, bounds.min.y, bounds.max.z),
                    new Vector3(bounds.min.x, bounds.max.y, bounds.min.z),
                    new Vector3(bounds.min.x, bounds.max.y, bounds.max.z),
                    new Vector3(bounds.max.x, bounds.min.y, bounds.min.z),
                    new Vector3(bounds.max.x, bounds.min.y, bounds.max.z),
                    new Vector3(bounds.max.x, bounds.max.y, bounds.min.z),
                    new Vector3(bounds.max.x, bounds.max.y, bounds.max.z)
                };

                foreach (Vector3 corner in corners)
                {
                    minimum = Mathf.Min(minimum, Vector3.Dot(corner, axis));
                    found = true;
                }
            }
        }

        return found;
    }

    private static bool TryGetCombinedBoundsCenter(
        Transform[] parts,
        out Vector3 center
    )
    {
        center = Vector3.zero;
        Bounds combined = default;
        bool found = false;
        foreach (Transform part in parts)
        {
            if (part == null)
            {
                continue;
            }

            Renderer[] renderers = part.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null)
                {
                    continue;
                }

                if (!found)
                {
                    combined = renderer.bounds;
                    found = true;
                }
                else
                {
                    combined.Encapsulate(renderer.bounds);
                }
            }
        }

        if (found)
        {
            center = combined.center;
        }

        return found;
    }

    private void RestoreBasePose()
    {
        foreach (Transform part in animatedParts)
        {
            if (part == null)
            {
                continue;
            }

            if (baseLocalRotations.TryGetValue(part, out Quaternion rotation))
            {
                part.localRotation = rotation;
            }

            if (baseLocalPositions.TryGetValue(part, out Vector3 position))
            {
                part.localPosition = position;
            }
        }
    }

    private void ApplyAlternatingSwing(
        Transform[] parts,
        float phase,
        bool leftPositive
    )
    {
        if (parts == null)
        {
            return;
        }

        foreach (Transform part in parts)
        {
            if (part == null || !part.gameObject.activeSelf)
            {
                continue;
            }

            bool isLeft = IsLeftPart(part);
            bool isRight = IsRightPart(part);
            float direction = 1f;

            if (isLeft || isRight)
            {
                direction = isLeft == leftPositive ? 1f : -1f;
            }

            Quaternion baseRotation = GetBaseRotation(part);
            part.localRotation = baseRotation *
                Quaternion.AngleAxis(
                    phase * walkSwingAngle * direction,
                    GetSafeAxis(limbSwingAxis)
                );
        }
    }

    private void ApplyHeadRoll()
    {
        if (headParts == null)
        {
            return;
        }

        foreach (Transform head in headParts)
        {
            if (head == null || !head.gameObject.activeSelf)
            {
                continue;
            }

            Quaternion baseRotation = GetBaseRotation(head);
            Quaternion baseWorldRotation = head.parent != null
                ? head.parent.rotation * baseRotation
                : baseRotation;
            Vector3 rollAxis = head.parent != null
                ? head.parent.TransformDirection(GetSafeAxis(headRollAxis))
                : GetSafeAxis(headRollAxis);
            Quaternion worldRoll = Quaternion.AngleAxis(
                Time.time * headRollSpeed,
                rollAxis
            );
            Vector3 visualCenter = GetVisualCenter(head);
            head.position = visualCenter +
                worldRoll * (head.position - visualCenter);
            head.rotation = worldRoll * baseWorldRotation;
        }
    }

    private static Vector3 GetVisualCenter(Transform part)
    {
        Renderer[] renderers = part.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            return part.position;
        }

        Bounds bounds = renderers[0].bounds;
        for (int index = 1; index < renderers.Length; index++)
        {
            bounds.Encapsulate(renderers[index].bounds);
        }

        return bounds.center;
    }

    private Quaternion GetBaseRotation(Transform part)
    {
        return baseLocalRotations.TryGetValue(part, out Quaternion rotation)
            ? rotation
            : part.localRotation;
    }

    private void AddAnimatedParts(Transform[] parts)
    {
        if (parts == null)
        {
            return;
        }

        foreach (Transform part in parts)
        {
            if (part != null && !animatedParts.Contains(part))
            {
                animatedParts.Add(part);
            }
        }
    }

    private static bool IsEmpty(Transform[] parts)
    {
        return parts == null || parts.Length == 0;
    }

    private static void SetActive(Transform[] parts, bool active)
    {
        if (parts == null)
        {
            return;
        }

        foreach (Transform part in parts)
        {
            if (part != null)
            {
                part.gameObject.SetActive(active);
            }
        }
    }

    private static bool ContainsAny(string value, params string[] terms)
    {
        foreach (string term in terms)
        {
            if (value.Contains(term))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsLeftPart(Transform part)
    {
        return ContainsAny(
            part.name.ToLowerInvariant(),
            "left",
            "_l",
            ".l",
            " l",
            "zuo"
        );
    }

    private static bool IsRightPart(Transform part)
    {
        return ContainsAny(
            part.name.ToLowerInvariant(),
            "right",
            "_r",
            ".r",
            " r",
            "you"
        );
    }

    private static Vector3 GetSafeAxis(Vector3 axis)
    {
        return axis.sqrMagnitude > 0.0001f ? axis.normalized : Vector3.right;
    }
}
