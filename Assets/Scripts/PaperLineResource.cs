using UnityEngine;

public class PaperLineResource : MonoBehaviour
{
    [SerializeField] private float maximumLength = 3f;
    [SerializeField] private float currentLength = 3f;

    public float MaximumLength => maximumLength;
    public float CurrentLength => currentLength;

    private void Awake()
    {
        Refill();
    }

    public float ConsumeUpTo(float requestedLength)
    {
        if (requestedLength <= 0f || currentLength <= 0f)
        {
            return 0f;
        }

        float consumedLength = Mathf.Min(requestedLength, currentLength);
        currentLength -= consumedLength;
        return consumedLength;
    }

    public void Refill()
    {
        currentLength = Mathf.Max(0f, maximumLength);
    }
}
