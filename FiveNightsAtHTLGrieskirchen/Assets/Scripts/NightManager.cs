using System.Collections;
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
    public GameObject monitorToggleBar;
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
    public float[] drainPerTrafficLevel = new float[]
    {
        0.455f,
        0.72f,
        1.10f,
        1.95f,
        2.90f,
        4.00f
    };
    public float doorDrainMultiplier = 1.35f;
    public float vpnDrainMultiplier = 0.45f;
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
    public float currentTempF = 78f;
    public float baseAmbientTempF = 78f;
    public float openDoorHeatGainPerSecond = 0.35f;
    public float doorHeatGainPerSecond = 1.1f;
    public float heaterHeatGainPerSecond = 2.8f;
    public float coolerCoolPerSecond = 3.0f;
    public float minTempF = 59f;
    public float maxTempF = 121f;
    public float highTempThreshold = 90f;
    public float lowTempThreshold = 72f;
    public float shutdownWarningSeconds = 8f;
    public float tempWarningBlinkInterval = 0.16f;
    public float prePassOutMaxAlpha = 0.45f;
    public float prePassOutFadeOutSpeed = 1.5f;
    public string tempSuffix = "°";
    public TMP_Text tempText;
    public Image tempStateIcon;
    public Sprite heatIconSprite;
    public Sprite coldIconSprite;
    public bool tintIconByState = true;
    public Color normalTempColor = new Color(0.65f, 0.65f, 0.65f, 1f);
    public Color highTempColor = new Color(1f, 0.25f, 0.25f, 1f);
    public Color lowTempColor = new Color(0.35f, 0.78f, 1f, 1f);
    public Image tempPassOutOverlay;
    public Color heatFlashColor = new Color(1f, 0.12f, 0.12f, 0.95f);
    public Color heatDarkColor = new Color(0.32f, 0.02f, 0.02f, 0.88f);
    public Color coldFlashColor = new Color(0.15f, 0.55f, 1f, 0.95f);
    public Color coldDarkColor = new Color(0.02f, 0.08f, 0.35f, 0.88f);
    public float passOutFlashDuration = 0.08f;
    public float passOutDarkFadeDuration = 0.45f;
    public float passOutBlackFadeDuration = 1.4f;
    #endregion

    #region State
    public int currentHour;
    public int rawTrafficLevel = 1;
    public int currentTrafficLevel = 1;
    public float currentDrainPerSecond;
    public float currentTempRatePerSecond;
    public float elapsedNightSeconds;
    public bool isNightRunning = true;
    public bool isOutOfData;
    public bool isHableTriggered;
    public bool isRepairActive;
    public bool isPhoneOpen;
    public bool isVpnOn;
    public bool isHeaterOn;
    public bool isCoolerOn;
    public bool isMotionDetectorOn;
    public bool isPassedOut;

    private float warningBlinkTimer;
    private bool warningVisible;
    private float tempWarningBlinkTimer;
    private bool tempWarningBlinkPhase = true;
    private Coroutine passOutCoroutine;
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
        isPassedOut = false;
        activeToolIndex = -1;
        SyncToolStates();

        if (lowDataWarningIcon != null)
        {
            lowDataWarningIcon.SetActive(false);
        }

        if (tempPassOutOverlay != null)
        {
            tempPassOutOverlay.raycastTarget = false;
            tempPassOutOverlay.color = new Color(0f, 0f, 0f, 0f);
            tempPassOutOverlay.gameObject.SetActive(false);
        }

        if (monitorToggleBar != null)
        {
            monitorToggleBar.SetActive(true);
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
        if (isOutOfData || isPassedOut) return;

        activeToolIndex = toolIndex;
        SyncToolStates();
        UpdateToolVisual();
    }

    public void ClearActiveTool()
    {
        activeToolIndex = -1;
        SyncToolStates();
        UpdateToolVisual();
    }

    public void SetRepairActive(bool active)
    {
        if ((isOutOfData || isPassedOut) && active) return;

        isRepairActive = active;
    }

    public void SetHeaterActive(bool active)
    {
        if (active)
        {
            SetActiveTool(1);
        }
        else if (activeToolIndex == 1)
        {
            ClearActiveTool();
        }
    }

    public void SetCoolerActive(bool active)
    {
        if (active)
        {
            SetActiveTool(2);
        }
        else if (activeToolIndex == 2)
        {
            ClearActiveTool();
        }
    }

    public void RechargeData(float amountMB, bool isEmergencyReserve = false)
    {
        if (!isNightRunning || isPassedOut) return;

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
    private void SyncToolStates()
    {
        isVpnOn = activeToolIndex == 0;
        isHeaterOn = activeToolIndex == 1;
        isCoolerOn = activeToolIndex == 2;
        isMotionDetectorOn = activeToolIndex == 3;
    }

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

            if (tempPassOutOverlay != null && !isPassedOut)
            {
                tempPassOutOverlay.gameObject.SetActive(false);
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
            float drain;
            if (drainPerTrafficLevel != null && drainPerTrafficLevel.Length > 0)
            {
                int drainIndex = Mathf.Clamp(rawTrafficLevel - 1, 0, drainPerTrafficLevel.Length - 1);
                drain = drainPerTrafficLevel[drainIndex];
            }
            else
            {
                drain = baseDrainPerSecond + (rawTrafficLevel - 1) * extraDrainPerLevel;
            }

            if (officeController != null && officeController.isDoorClosed)
            {
                drain *= doorDrainMultiplier;
            }

            if (isVpnOn)
            {
                drain *= vpnDrainMultiplier;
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
        if (isPassedOut)
        {
            currentTempRatePerSecond = 0f;
            UpdateTempVisual();
            return;
        }

        bool doorClosed = officeController != null && officeController.isDoorClosed;
        float rate = doorClosed ? doorHeatGainPerSecond : openDoorHeatGainPerSecond;

        if (isHeaterOn)
        {
            rate += heaterHeatGainPerSecond;
        }

        if (isCoolerOn)
        {
            rate -= coolerCoolPerSecond;
        }

        currentTempRatePerSecond = rate;
        currentTempF = Mathf.Clamp(currentTempF + rate * Time.deltaTime, minTempF, maxTempF);

        if (currentTempF >= maxTempF)
        {
            TriggerTempPassOut(true);
        }
        else if (currentTempF <= minTempF)
        {
            TriggerTempPassOut(false);
        }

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

    private void TriggerTempPassOut(bool isHeat)
    {
        if (isPassedOut) return;

        isPassedOut = true;
        isRepairActive = false;
        isPhoneOpen = false;
        ClearActiveTool();

        if (officeController != null)
        {
            officeController.SetPowerLocked(true);
        }

        if (cameraSystem != null)
        {
            cameraSystem.SetBlackoutState(true);
        }

        if (monitorToggleBar != null)
        {
            monitorToggleBar.SetActive(false);
        }

        if (passOutCoroutine != null)
        {
            StopCoroutine(passOutCoroutine);
        }

        passOutCoroutine = StartCoroutine(PlayTempPassOutSequence(isHeat));
    }

    private IEnumerator PlayTempPassOutSequence(bool isHeat)
    {
        if (tempPassOutOverlay == null) yield break;

        Color flashColor = isHeat ? heatFlashColor : coldFlashColor;
        Color darkColor = isHeat ? heatDarkColor : coldDarkColor;
        Color blackColor = new Color(0f, 0f, 0f, 1f);

        Color startColor = tempPassOutOverlay.gameObject.activeSelf
            ? tempPassOutOverlay.color
            : new Color(flashColor.r, flashColor.g, flashColor.b, 0f);

        tempPassOutOverlay.gameObject.SetActive(true);
        tempPassOutOverlay.raycastTarget = true;

        float elapsed = 0f;
        while (elapsed < passOutFlashDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, passOutFlashDuration));
            tempPassOutOverlay.color = Color.Lerp(startColor, flashColor, t);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < passOutDarkFadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, passOutDarkFadeDuration));
            tempPassOutOverlay.color = Color.Lerp(flashColor, darkColor, t);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < passOutBlackFadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, passOutBlackFadeDuration));
            tempPassOutOverlay.color = Color.Lerp(darkColor, blackColor, t);
            yield return null;
        }

        tempPassOutOverlay.color = blackColor;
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
            officeController.SetPowerLocked(isOutOfData || isPassedOut);
        }

        if (cameraSystem != null)
        {
            cameraSystem.SetBlackoutState(isOutOfData || isPassedOut);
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

        float timeToHeatLimit = currentTempRatePerSecond > 0.001f
            ? (maxTempF - currentTempF) / currentTempRatePerSecond
            : float.PositiveInfinity;

        float timeToColdLimit = currentTempRatePerSecond < -0.001f
            ? (currentTempF - minTempF) / Mathf.Abs(currentTempRatePerSecond)
            : float.PositiveInfinity;

        bool isHeatCritical = !isPassedOut && timeToHeatLimit <= shutdownWarningSeconds;
        bool isColdCritical = !isPassedOut && timeToColdLimit <= shutdownWarningSeconds;
        bool isCriticalWarning = isHeatCritical || isColdCritical;

        UpdatePrePassOutOverlay(isHeatCritical, isColdCritical, isHeatCritical ? timeToHeatLimit : timeToColdLimit);

        if (isCriticalWarning)
        {
            tempWarningBlinkTimer += Time.deltaTime;
            if (tempWarningBlinkTimer >= tempWarningBlinkInterval)
            {
                tempWarningBlinkTimer = 0f;
                tempWarningBlinkPhase = !tempWarningBlinkPhase;
            }
        }
        else
        {
            tempWarningBlinkTimer = 0f;
            tempWarningBlinkPhase = true;
        }

        bool isHot = currentTempF >= highTempThreshold;
        bool isCold = !isHot && currentTempF <= lowTempThreshold;

        Color stateColor = normalTempColor;
        Sprite activeSprite = null;

        if (isHot)
        {
            stateColor = highTempColor;
            activeSprite = heatIconSprite;
        }
        else if (isCold)
        {
            stateColor = lowTempColor;
            activeSprite = coldIconSprite;
        }

        if (isCriticalWarning)
        {
            activeSprite = isHeatCritical ? heatIconSprite : coldIconSprite;
            stateColor = isHeatCritical ? highTempColor : lowTempColor;

            Color textColor = tempWarningBlinkPhase
                ? stateColor
                : new Color(stateColor.r, stateColor.g, stateColor.b, 0f);

            ApplyTempTextColor(textColor);
            SetTempIcon(activeSprite, tintIconByState ? stateColor : Color.white);
            return;
        }

        ApplyTempTextColor(stateColor);
        SetTempIcon(activeSprite, tintIconByState ? stateColor : Color.white);
    }

    private void UpdatePrePassOutOverlay(bool isHeatCritical, bool isColdCritical, float timeToLimit)
    {
        if (tempPassOutOverlay == null || isPassedOut) return;

        if (isHeatCritical || isColdCritical)
        {
            float progress = 1f - Mathf.Clamp01(timeToLimit / Mathf.Max(0.01f, shutdownWarningSeconds));
            float targetAlpha = progress * prePassOutMaxAlpha;
            Color baseColor = isHeatCritical ? heatFlashColor : coldFlashColor;

            if (!tempPassOutOverlay.gameObject.activeSelf)
            {
                tempPassOutOverlay.gameObject.SetActive(true);
            }

            tempPassOutOverlay.raycastTarget = false;
            tempPassOutOverlay.color = new Color(baseColor.r, baseColor.g, baseColor.b, targetAlpha);
        }
        else if (tempPassOutOverlay.gameObject.activeSelf)
        {
            Color c = tempPassOutOverlay.color;
            c.a = Mathf.MoveTowards(c.a, 0f, prePassOutFadeOutSpeed * Time.deltaTime);
            tempPassOutOverlay.color = c;

            if (c.a <= 0.001f)
            {
                tempPassOutOverlay.gameObject.SetActive(false);
            }
        }
    }

    private void ApplyTempTextColor(Color color)
    {
        if (tempText == null) return;

        tempText.overrideColorTags = true;
        tempText.color = color;
    }

    private void SetTempIcon(Sprite iconSprite, Color iconColor)
    {
        if (tempStateIcon == null) return;

        bool show = iconSprite != null;
        tempStateIcon.gameObject.SetActive(show);

        if (show)
        {
            tempStateIcon.sprite = iconSprite;
            tempStateIcon.color = iconColor;
        }
    }
    #endregion
}