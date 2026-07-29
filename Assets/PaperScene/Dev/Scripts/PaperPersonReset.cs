using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// R 键重置纸人位置到初始位置，与 WorldLineDrawer 共用 R 键。
/// 同时恢复线条资源（如果 PaperLineResource 存在）。
/// </summary>
public class PaperPersonReset : MonoBehaviour
{
    [SerializeField] private Transform paperPerson;
    [SerializeField] private PaperLineResource lineResource;

    private Vector3 initialLocalPosition;
    private Transform initialParent;

    private void Start()
    {
        if (paperPerson == null)
        {
            PaperPlaneMover mover = FindFirstObjectByType<PaperPlaneMover>();
            if (mover != null) paperPerson = mover.transform;
        }

        if (paperPerson != null)
        {
            initialLocalPosition = paperPerson.localPosition;
            initialParent = paperPerson.parent;
        }
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.rKey.wasPressedThisFrame)
            return;

        ResetPosition();

        if (lineResource != null)
            lineResource.Refill();
    }

    /// <summary>
    /// 将纸人恢复到初始父节点和初始局部位置。
    /// </summary>
    public void ResetPosition()
    {
        if (paperPerson == null) return;

        paperPerson.SetParent(initialParent, false);
        paperPerson.localPosition = initialLocalPosition;
        paperPerson.localRotation = Quaternion.identity;
    }
}