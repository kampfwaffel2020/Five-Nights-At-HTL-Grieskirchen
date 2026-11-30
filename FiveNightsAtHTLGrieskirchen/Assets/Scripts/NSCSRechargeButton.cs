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
    public Color struggleButtonTint = new Color(1f, 0.55f, 0.25f, 1f);
    public Sprite[] circleSprites;
    #endregion

    #region Settings
    public float rechargeRatePerSecond = 10f;
    public int struggleStartLevel = 3;
    public float level3RechargeMultiplier = 0.25f;
    public float level4PlusRechargeMultiplier = 0.1f;
    public float struggleFlickerSpeed = 14f;
    public float hideCircleThresholdMB = 3f;
    public int circleSteps = 21;
    #endregion

    #region State
    public float currentEffectiveRechargeRate;
    private bool isHolding;
    private bool isStruggling;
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
        isStruggling = false;
        currentEffectiveRechargeRate = 0f;
        UpdateButtonVisual();
        UpdateCircleVisual();
    }

    private void OnDisable()
    {
        isHolding = false;
        isStruggling = false;
        currentEffectiveRechargeRate = 0f;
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
                isStruggling = false;
                currentEffectiveRechargeRate = 0f;
                UpdateButtonVisual();
            }
        }
        else if (isHolding)
        {
            int level = nightManager.rawTrafficLevel;
            float multiplier = GetRechargeMultiplier(level);
            isStruggling = level >= struggleStartLevel;
            currentEffectiveRechargeRate = rechargeRatePerSecond * multiplier;

            nightManager.RechargeData(currentEffectiveRechargeRate * Time.deltaTime, false);
            UpdateButtonVisual();
        }
        else
        {
            isStruggling = false;
            currentEffectiveRechargeRate = 0f;
        }

        UpdateCircleVisual();
    }
    #endregion

    #region Pointer Events
    public void OnPointerDown(PointerEventData eventData)
    {
        if (nightManager == null || nightManager.isOutOfData || !nightManager.isNightRunning) return;

        isHolding = true;
        isStruggling = nightManager.rawTrafficLevel >= struggleStartLevel;
        UpdateButtonVisual();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isHolding) return;

        isHolding = false;
        isStruggling = false;
        currentEffectiveRechargeRate = 0f;
        UpdateButtonVisual();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isHolding) return;

        isHolding = false;
        isStruggling = false;
        currentEffectiveRechargeRate = 0f;
        UpdateButtonVisual();
    }
    #endregion

    #region Helpers & Visuals
    private float GetRechargeMultiplier(int trafficLevel)
    {
        if (trafficLevel < struggleStartLevel)
        {
            return 1f;
        }

        if (trafficLevel == struggleStartLevel)
        {
            return level3RechargeMultiplier;
        }

        return level4PlusRechargeMultiplier;
    }

    private void UpdateButtonVisual()
    {
        if (buttonImage == null) return;

        if (activeButtonSprite != null && inactiveButtonSprite != null)
        {
            buttonImage.sprite = isHolding ? activeButtonSprite : inactiveButtonSprite;

            if (isHolding && isStruggling)
            {
                float t = Mathf.PingPong(Time.time * struggleFlickerSpeed, 1f);
                buttonImage.color = Color.Lerp(Color.white, struggleButtonTint, t);
            }
            else
            {
                buttonImage.color = Color.white;
            }
        }
        else
        {
            if (isHolding && isStruggling)
            {
                float t = Mathf.PingPong(Time.time * struggleFlickerSpeed, 1f);
                buttonImage.color = Color.Lerp(activeButtonColor, struggleButtonTint, t);
            }
            else
            {
                buttonImage.color = isHolding ? activeButtonColor : inactiveButtonColor;
            }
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