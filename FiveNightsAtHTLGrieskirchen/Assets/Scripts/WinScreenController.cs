using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class WinScreenController : MonoBehaviour
{
    #region References
    public GameObject winPanel;
    public RectTransform digit5Rect;
    public RectTransform digit6Rect;
    #endregion

    #region Timings
    public float fadeInDuration = 0.7f;
    public float hold5Duration = 1.0f;
    public float scrollDuration = 1.2f;
    public float scrollDistance = 0f;
    public float hold6Duration = 3.5f;
    public string nextSceneName = "MainMenuScene";
    #endregion

    #region State
    private CanvasGroup winCanvasGroup;
    private Vector2 baseDigitPosition;
    private bool hasStoredPosition;
    private bool isPlaying;
    #endregion

    #region Unity Lifecycle
    private void Awake()
    {
        if (winPanel != null)
        {
            winCanvasGroup = winPanel.GetComponent<CanvasGroup>();
            winPanel.SetActive(false);
        }

        if (digit5Rect != null)
        {
            baseDigitPosition = digit5Rect.anchoredPosition;
            hasStoredPosition = true;
        }
    }
    #endregion

    #region Actions
    public void PlayWinSequence()
    {
        if (isPlaying) return;
        isPlaying = true;
        StartCoroutine(WinRoutine());
    }

    private IEnumerator WinRoutine()
    {
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);

        if (winPanel != null)
        {
            winPanel.SetActive(true);
            if (winCanvasGroup == null)
            {
                winCanvasGroup = winPanel.GetComponent<CanvasGroup>();
            }
        }

        if (!hasStoredPosition && digit5Rect != null)
        {
            baseDigitPosition = digit5Rect.anchoredPosition;
            hasStoredPosition = true;
        }

        float distance = scrollDistance > 0f
            ? scrollDistance
            : (digit5Rect != null ? digit5Rect.rect.height : 120f);

        Vector2 startPos5 = baseDigitPosition;
        Vector2 endPos5 = baseDigitPosition + new Vector2(0f, distance);
        Vector2 startPos6 = baseDigitPosition - new Vector2(0f, distance);
        Vector2 endPos6 = baseDigitPosition;

        if (digit5Rect != null) digit5Rect.anchoredPosition = startPos5;
        if (digit6Rect != null) digit6Rect.anchoredPosition = startPos6;

        if (winCanvasGroup != null)
        {
            winCanvasGroup.alpha = 0f;
            float elapsed = 0f;

            while (elapsed < fadeInDuration)
            {
                elapsed += Time.deltaTime;
                winCanvasGroup.alpha = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, fadeInDuration));
                yield return null;
            }

            winCanvasGroup.alpha = 1f;
        }

        yield return new WaitForSeconds(hold5Duration);

        float scrollElapsed = 0f;
        float duration = Mathf.Max(0.05f, scrollDuration);

        while (scrollElapsed < duration)
        {
            scrollElapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(scrollElapsed / duration));

            if (digit5Rect != null)
            {
                digit5Rect.anchoredPosition = Vector2.Lerp(startPos5, endPos5, t);
            }

            if (digit6Rect != null)
            {
                digit6Rect.anchoredPosition = Vector2.Lerp(startPos6, endPos6, t);
            }

            yield return null;
        }

        if (digit5Rect != null) digit5Rect.anchoredPosition = endPos5;
        if (digit6Rect != null) digit6Rect.anchoredPosition = endPos6;

        yield return new WaitForSeconds(hold6Duration);

        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }
    #endregion
}