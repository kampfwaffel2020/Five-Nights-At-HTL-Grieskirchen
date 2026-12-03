using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class EscapeToMenuController : MonoBehaviour
{
    #region References
    public TMP_Text closingText;
    public Image staticFlashOverlay;
    public Sprite[] staticSprites;
    #endregion

    #region Settings
    public string mainMenuSceneName = "MainMenu";
    public float appearDelay = 1f;
    public float holdToExitDuration = 3.5f;
    public float textFadeInDuration = 0.8f;
    public float textFadeOutDuration = 0.3f;
    public float staticFlashDuration = 0.35f;
    public float staticFrameInterval = 0.04f;
    #endregion

    #region State
    private CanvasGroup textCanvasGroup;
    private float holdTimer;
    private float currentTextAlpha;
    private bool isExiting;
    #endregion

    #region Unity Lifecycle
    private void Awake()
    {
        EnsureCanvasGroup();
    }

    private void Start()
    {
        EnsureCanvasGroup();

        holdTimer = 0f;
        currentTextAlpha = 0f;
        isExiting = false;

        if (closingText != null)
        {
            closingText.gameObject.SetActive(true);
        }

        ApplyTextAlpha(0f);

        if (staticFlashOverlay != null)
        {
            staticFlashOverlay.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (isExiting) return;

        if (IsEscapeHeld())
        {
            holdTimer += Time.unscaledDeltaTime;

            if (holdTimer >= appearDelay)
            {
                float fadeSpeed = 1f / Mathf.Max(0.01f, textFadeInDuration);
                currentTextAlpha = Mathf.MoveTowards(currentTextAlpha, 1f, fadeSpeed * Time.unscaledDeltaTime);
            }

            if (holdTimer >= holdToExitDuration)
            {
                StartCoroutine(ExitWithStaticFlash());
            }
        }
        else
        {
            holdTimer = 0f;
            float fadeSpeed = 1f / Mathf.Max(0.01f, textFadeOutDuration);
            currentTextAlpha = Mathf.MoveTowards(currentTextAlpha, 0f, fadeSpeed * Time.unscaledDeltaTime);
        }

        ApplyTextAlpha(currentTextAlpha);
    }
    #endregion

    #region Exit Sequence
    private IEnumerator ExitWithStaticFlash()
    {
        isExiting = true;

        if (staticFlashOverlay != null)
        {
            staticFlashOverlay.gameObject.SetActive(true);
            staticFlashOverlay.raycastTarget = true;
            staticFlashOverlay.color = Color.white;

            float elapsed = 0f;
            float frameTimer = 0f;
            int spriteIndex = 0;

            if (staticSprites != null && staticSprites.Length > 0)
            {
                staticFlashOverlay.sprite = staticSprites[0];
            }

            while (elapsed < staticFlashDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                frameTimer += Time.unscaledDeltaTime;

                if (frameTimer >= staticFrameInterval)
                {
                    frameTimer = 0f;

                    if (staticSprites != null && staticSprites.Length > 0)
                    {
                        spriteIndex = (spriteIndex + 1) % staticSprites.Length;
                        staticFlashOverlay.sprite = staticSprites[spriteIndex];
                    }

                    float flipX = Random.value > 0.5f ? 1f : -1f;
                    float flipY = Random.value > 0.5f ? 1f : -1f;
                    staticFlashOverlay.rectTransform.localScale = new Vector3(flipX, flipY, 1f);
                }

                yield return null;
            }
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }
    #endregion

    #region Helpers
    private void EnsureCanvasGroup()
    {
        if (closingText == null || textCanvasGroup != null) return;

        textCanvasGroup = closingText.GetComponent<CanvasGroup>();
        if (textCanvasGroup == null)
        {
            textCanvasGroup = closingText.gameObject.AddComponent<CanvasGroup>();
        }

        textCanvasGroup.interactable = false;
        textCanvasGroup.blocksRaycasts = false;
    }

    private void ApplyTextAlpha(float alpha)
    {
        if (closingText == null) return;

        EnsureCanvasGroup();

        if (textCanvasGroup != null)
        {
            textCanvasGroup.alpha = alpha;
        }
    }

    private bool IsEscapeHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.isPressed;
#else
        return Input.GetKey(KeyCode.Escape);
#endif
    }
    #endregion
}