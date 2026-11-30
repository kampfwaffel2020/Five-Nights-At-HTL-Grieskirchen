using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class NightManager : MonoBehaviour
{
    #region External References
    public OfficeController officeController;
    public ScreenManager screenManager;
    public CameraSystem cameraSystem;
    public WinScreenController winScreenController;
    #endregion

    #region Time & Night HUD
    public int currentNight = 1;
    public float secondsPerHour = 45f;
    public int hoursPerNight = 6;
    public Image hourImage;
    public Sprite[] hourSprites;
    public Image nightImage;
    public Sprite[] nightSprites;
    #endregion

    #region Data & Internet Traffic
    public float maxDataMB = 100f;
    public float currentDataMB = 100f;
    public float baseDrainPerSecond = 0.455f;
    public float extraDrainPerLevel = 0.25f;
    public float doorDrainMultiplier = 1.35f;
    public float lowDataWarningThreshold = 20f;
    public float criticalWarningThreshold = 2.5f;
    public float slowWarningBlinkInterval = 0.35f;
    public float fastWarningBlinkInterval = 0.07f;
    public float hableTriggerThreshold = 5f;
    public float emergencyRecoveryMB = 10f;
    public string dataPrefix = "Data: ";
    public string dataSuffix = " MB";
    public TMP_Text dataText;
    public Image trafficBarImage;
    public Sprite[] trafficBarSprites;
    public GameObject lowDataWarningIcon;
    public GameObject blackoutOverlay;
    public GameObject camBlackoutOverlay;
    public GameObject visualBlackoutImage;
    #endregion

    #region Active Tool HUD
    public Image activeToolIcon;
    public Sprite[] toolIconSprites;
    public int activeToolIndex = -1;
    #endregion

    #region Temperature HUD
    public float currentTempF = 65f;
    public float baseAmbientTempF = 65f;
    public float heatGainPerSecond = 0.8f;
    public float passiveCoolPerSecond = 0.5f;
    public float minTempF = 45f;
    public float maxTempF = 120f;
    public float highTempThreshold = 90f;
    public float lowTempThreshold = 60f;
    public string tempSuffix = "°";
    public TMP_Text tempText;
    public Image tempStateIcon;
    public Sprite heatIconSprite;
    public Sprite coldIconSprite;
    public Color normalTempColor = Color.white;
    public Color highTempColor = new Color(1f, 0.25f, 0.25f, 1f);
    public Color lowTempColor = new Color(0.45f, 0.85f, 1f, 1f);
    #endregion

    #region State
    public int currentHour;
    public int rawTrafficLevel = 1;
    public int currentTrafficLevel = 1;
    public float currentDrainPerSecond;
    public float elapsedNightSeconds;
    public bool isNightRunning = true;
    public bool isOutOfData;
    public bool isHableTriggered;
    public bool isRepairActive;
    public bool isPhoneOpen;

    private float warningBlinkTimer;
    private bool warningVisible;
    #endregion

    #region Unity Lifecycle
    private void Awake()
    {
        if (officeController == null)
        {
            officeController = FindFirstObjectByType<OfficeController>();
        }

        if (screenManager == null)
        {
            screenManager = FindFirstObjectByType<ScreenManager>();
        }

        if (cameraSystem == null)
        {
            cameraSystem = FindFirstObjectByType<CameraSystem>(FindObjectsInactive.Include);
        }
    }

    private void Start()
    {
        currentDataMB = maxDataMB;
        currentTempF = baseAmbientTempF;
        currentHour = 0;
        elapsedNightSeconds = 0f;
        isNightRunning = true;
        isOutOfData = false;
        isHableTriggered = false;
        isRepairActive = false;
        isPhoneOpen = false;

        if (lowDataWarningIcon != null)
        {
            lowDataWarningIcon.SetActive(false);
        }

        ApplyOutageVisuals();
        UpdateNightSprite();
        UpdateHourSprite();
        UpdateToolVisual();
        UpdateDataVisual();
        UpdateTempVisual();
    }

    private void Update()
    {
        if (!isNightRunning) return;

        UpdateClock();
        UpdateTrafficAndData();
        UpdateTemperature();
        UpdateWarningBlink();
    }
    #endregion

    #region Public Actions
    public void SetActiveTool(int toolIndex)
    {
        if (isOutOfData) return;

        activeToolIndex = toolIndex;
        UpdateToolVisual();
    }

    public void ClearActiveTool()
    {
        activeToolIndex = -1;
        UpdateToolVisual();
    }

    public void SetRepairActive(bool active)
    {
        if (isOutOfData && active) return;

        isRepairActive = active;
    }

    public void RechargeData(float amountMB, bool isEmergencyReserve = false)
    {
        if (!isNightRunning) return;

        if (isEmergencyReserve)
        {
            if (!isOutOfData) return;

            float targetCap = Mathf.Min(emergencyRecoveryMB, maxDataMB);
            currentDataMB = Mathf.Clamp(currentDataMB + amountMB, 0f, targetCap);

            if (currentDataMB >= targetCap)
            {
                EndDataOutage();
            }
        }
        else
        {
            if (isOutOfData) return;

            currentDataMB = Mathf.Clamp(currentDataMB + amountMB, 0f, maxDataMB);
        }

        UpdateDataVisual();
    }
    #endregion

    #region Night Loop Updates
    private void UpdateClock()
    {
        elapsedNightSeconds += Time.deltaTime;
        int calculatedHour = Mathf.FloorToInt(elapsedNightSeconds / Mathf.Max(0.1f, secondsPerHour));

        if (calculatedHour >= hoursPerNight)
        {
            currentHour = hoursPerNight;
            isNightRunning = false;

            if (lowDataWarningIcon != null)
            {
                lowDataWarningIcon.SetActive(false);
            }

            if (winScreenController != null)
            {
                winScreenController.PlayWinSequence();
            }

            return;
        }

        if (calculatedHour != currentHour)
        {
            currentHour = calculatedHour;
            UpdateHourSprite();
        }
    }

    private void UpdateTrafficAndData()
    {
        int level = 1;

        if (officeController != null)
        {
            if (officeController.isDoorClosed) level++;
            if (officeController.isLightOn) level++;
        }

        bool isMonitorOrPhoneOpen = (screenManager != null && screenManager.currentScreen == GameScreen.PC) || isPhoneOpen;
        if (isMonitorOrPhoneOpen) level++;
        if (isRepairActive) level++;
        if (activeToolIndex >= 0) level++;

        rawTrafficLevel = Mathf.Clamp(level, 1, 6);

        int maxDisplayLevel = trafficBarSprites != null && trafficBarSprites.Length > 0
            ? trafficBarSprites.Length
            : 5;

        currentTrafficLevel = Mathf.Clamp(rawTrafficLevel, 1, maxDisplayLevel);

        if (!isOutOfData)
        {
            float drain = baseDrainPerSecond + (rawTrafficLevel - 1) * extraDrainPerLevel;

            if (officeController != null && officeController.isDoorClosed)
            {
                drain *= doorDrainMultiplier;
            }

            currentDrainPerSecond = drain;
            currentDataMB = Mathf.Max(0f, currentDataMB - drain * Time.deltaTime);

            if (!isHableTriggered && currentDataMB < hableTriggerThreshold)
            {
                isHableTriggered = true;
            }

            if (currentDataMB <= 0f)
            {
                TriggerDataOutage();
            }
        }
        else
        {
            currentDrainPerSecond = 0f;
        }

        UpdateDataVisual();
    }

    private void UpdateTemperature()
    {
        bool generatingHeat = false;

        if (officeController != null && officeController.isDoorClosed)
        {
            generatingHeat = true;
        }

        if (screenManager != null && screenManager.currentScreen == GameScreen.PC)
        {
            generatingHeat = true;
        }

        if (generatingHeat)
        {
            currentTempF = Mathf.Min(maxTempF, currentTempF + heatGainPerSecond * Time.deltaTime);
        }
        else if (currentTempF > baseAmbientTempF)
        {
            currentTempF = Mathf.Max(baseAmbientTempF, currentTempF - passiveCoolPerSecond * Time.deltaTime);
        }

        currentTempF = Mathf.Clamp(currentTempF, minTempF, maxTempF);
        UpdateTempVisual();
    }

    private void UpdateWarningBlink()
    {
        if (lowDataWarningIcon == null) return;

        bool shouldWarn = !isOutOfData && currentDataMB > 0f && currentDataMB <= lowDataWarningThreshold;

        if (!shouldWarn)
        {
            warningVisible = false;
            warningBlinkTimer = 0f;
            lowDataWarningIcon.SetActive(false);
            return;
        }

        float normalized = Mathf.InverseLerp(criticalWarningThreshold, lowDataWarningThreshold, currentDataMB);
        float currentInterval = Mathf.Lerp(fastWarningBlinkInterval, slowWarningBlinkInterval, Mathf.Sqrt(normalized));

        warningBlinkTimer += Time.deltaTime;
        if (warningBlinkTimer >= currentInterval)
        {
            warningBlinkTimer = 0f;
            warningVisible = !warningVisible;
            lowDataWarningIcon.SetActive(warningVisible);
        }
    }

    private void TriggerDataOutage()
    {
        isOutOfData = true;
        isRepairActive = false;
        ClearActiveTool();
        ApplyOutageVisuals();
    }

    private void EndDataOutage()
    {
        isOutOfData = false;
        ApplyOutageVisuals();
    }

    private void ApplyOutageVisuals()
    {
        if (blackoutOverlay != null)
        {
            blackoutOverlay.SetActive(isOutOfData);
        }

        if (camBlackoutOverlay != null)
        {
            camBlackoutOverlay.SetActive(isOutOfData);
        }

        if (visualBlackoutImage != null)
        {
            visualBlackoutImage.SetActive(isOutOfData);
        }

        if (officeController != null)
        {
            officeController.SetPowerLocked(isOutOfData);
        }

        if (cameraSystem != null)
        {
            cameraSystem.SetBlackoutState(isOutOfData);
        }
    }
    #endregion

    #region HUD Visuals
    private void UpdateHourSprite()
    {
        if (hourImage == null || hourSprites == null || hourSprites.Length == 0) return;

        int index = Mathf.Clamp(currentHour, 0, hourSprites.Length - 1);
        hourImage.sprite = hourSprites[index];
    }

    private void UpdateNightSprite()
    {
        if (nightImage == null || nightSprites == null || nightSprites.Length == 0) return;

        int index = Mathf.Clamp(currentNight - 1, 0, nightSprites.Length - 1);
        nightImage.sprite = nightSprites[index];
    }

    private void UpdateDataVisual()
    {
        if (dataText != null)
        {
            dataText.text = dataPrefix + Mathf.CeilToInt(currentDataMB) + dataSuffix;
        }

        if (trafficBarImage != null && trafficBarSprites != null && trafficBarSprites.Length > 0)
        {
            int index = Mathf.Clamp(currentTrafficLevel - 1, 0, trafficBarSprites.Length - 1);
            trafficBarImage.sprite = trafficBarSprites[index];
        }
    }

    private void UpdateToolVisual()
    {
        if (activeToolIcon == null) return;

        bool hasValidTool = toolIconSprites != null
            && activeToolIndex >= 0
            && activeToolIndex < toolIconSprites.Length
            && toolIconSprites[activeToolIndex] != null;

        activeToolIcon.gameObject.SetActive(hasValidTool);

        if (hasValidTool)
        {
            activeToolIcon.sprite = toolIconSprites[activeToolIndex];
        }
    }

    private void UpdateTempVisual()
    {
        if (tempText != null)
        {
            tempText.text = Mathf.RoundToInt(currentTempF) + tempSuffix;
        }

        if (currentTempF >= highTempThreshold)
        {
            if (tempText != null) tempText.color = highTempColor;
            SetTempIcon(heatIconSprite);
        }
        else if (currentTempF <= lowTempThreshold)
        {
            if (tempText != null) tempText.color = lowTempColor;
            SetTempIcon(coldIconSprite);
        }
        else
        {
            if (tempText != null) tempText.color = normalTempColor;
            SetTempIcon(null);
        }
    }

    private void SetTempIcon(Sprite iconSprite)
    {
        if (tempStateIcon == null) return;

        bool show = iconSprite != null;
        tempStateIcon.gameObject.SetActive(show);

        if (show)
        {
            tempStateIcon.sprite = iconSprite;
        }
    }
    #endregion
}