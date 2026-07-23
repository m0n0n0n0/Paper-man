using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class InteractionFeedback : MonoBehaviour
{
    [SerializeField] private Text messageText;
    [SerializeField] private float displayDuration = 2f;

    private Coroutine hideRoutine;

    private void Awake()
    {
        Hide();
    }

    public void Show(string message)
    {
        if (messageText == null)
        {
            return;
        }

        messageText.text = message;
        messageText.gameObject.SetActive(true);

        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
        }

        hideRoutine = StartCoroutine(HideAfterDelay());
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(displayDuration);
        Hide();
        hideRoutine = null;
    }

    private void Hide()
    {
        if (messageText != null)
        {
            messageText.gameObject.SetActive(false);
        }
    }
}
