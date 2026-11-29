using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class NSCSRechargeButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    #region References
    public NightManager nightManager;
    public Image buttonImage;
    public Image circleImage;
    #endregion

    #region Visuals
    public Sprite inactiveButtonSprite;
    public Sprite activeButtonSprite;
    public Color inactiveButtonColor = new Color(0.75f, 0.75f, 0.75f, 1f);
    public Color activeButtonColor = new Color(0.45f, 1f, 0.45f, 1f);
    public Sprite[] circleSprites;
    #endregion

    #region Settings
    public float rechargeRatePerSecond = 10f;
    public float hideCircleThresholdMB = 3f;
    public int circleSteps = 21;
    #endregion

    #region State
    private bool isHolding;
    #endregion

    #region Unity Lifecycle
    private void Awake()
    {
        if (nightManager == null)
        {
            nightManager = FindFirstObjectByType<NightManager>();
        }

        if (buttonImage == null)
        {
            buttonImage = GetComponent<Image>();
        }
    }

    private void OnEnable()
    {
        isHolding = false;
        UpdateButtonVisual();
        UpdateCircleVisual();
    }

    private void OnDisable()
    {
        isHolding = false;
        UpdateButtonVisual();
    }

    private void Update()
    {
        if (nightManager == null) return;

        if (nightManager.isOutOfData || !nightManager.isNightRunning)
        {
            if (isHolding)
            {
                isHolding = false;
                UpdateButtonVisual();
            }
        }
        else if (isHolding)
        {
            nightManager.RechargeData(rechargeRatePerSecond * Time.deltaTime, false);
        }

        UpdateCircleVisual();
    }
    #endregion

    #region Pointer Events
    public void OnPointerDown(PointerEventData eventData)
    {
        if (nightManager == null || nightManager.isOutOfData || !nightManager.isNightRunning) return;

        isHolding = true;
        UpdateButtonVisual();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isHolding) return;

        isHolding = false;
        UpdateButtonVisual();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isHolding) return;

        isHolding = false;
        UpdateButtonVisual();
    }
    #endregion

    #region Visual Updates
    private void UpdateButtonVisual()
    {
        if (buttonImage == null) return;

        if (activeButtonSprite != null && inactiveButtonSprite != null)
        {
            buttonImage.sprite = isHolding ? activeButtonSprite : inactiveButtonSprite;
            buttonImage.color = Color.white;
        }
        else
        {
            buttonImage.color = isHolding ? activeButtonColor : inactiveButtonColor;
        }
    }

    private void UpdateCircleVisual()
    {
        if (circleImage == null || nightManager == null) return;

        if (nightManager.currentDataMB <= hideCircleThresholdMB)
        {
            circleImage.enabled = false;
            return;
        }

        float normalized = Mathf.InverseLerp(hideCircleThresholdMB, nightManager.maxDataMB, nightManager.currentDataMB);

        if (circleImage.type == Image.Type.Filled)
        {
            circleImage.enabled = true;

            if (circleSteps > 0)
            {
                int step = Mathf.Clamp(Mathf.CeilToInt(normalized * circleSteps), 1, circleSteps);
                circleImage.fillAmount = (float)step / circleSteps;
            }
            else
            {
                circleImage.fillAmount = normalized;
            }

            return;
        }

        if (circleSprites == null || circleSprites.Length == 0)
        {
            circleImage.enabled = false;
            return;
        }

        circleImage.enabled = true;
        int index = Mathf.Clamp(Mathf.FloorToInt(normalized * circleSprites.Length), 0, circleSprites.Length - 1);
        circleImage.sprite = circleSprites[index];
    }
    #endregion
}