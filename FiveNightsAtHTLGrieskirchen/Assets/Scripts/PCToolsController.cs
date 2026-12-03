using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PCToolsController : MonoBehaviour
{
    #region References
    public NightManager nightManager;
    public CameraSystem cameraSystem;
    public CamStaticBars staticBars;
    public GameObject toolsPanel;
    public Button camTabButton;
    public Button toolsTabButton;
    public ToolMenuEntry[] toolEntries;
    #endregion

    #region Tab Visuals
    public Sprite inactiveTabSprite;
    public Sprite activeTabSprite;
    public Color inactiveTabColor = new Color(0.75f, 0.75f, 0.75f, 1f);
    public Color activeTabColor = new Color(0.45f, 1f, 0.45f, 1f);
    #endregion

    #region Entry Visuals
    public Color normalEntryColor = Color.white;
    public Color selectedToolTextColor = new Color(0.45f, 1f, 0.55f, 1f);
    #endregion

    #region State
    public bool isToolsTabOpen;
    private int lastSyncedToolIndex = int.MinValue;
    #endregion

    #region Unity Lifecycle
    private void Awake()
    {
        if (nightManager == null)
        {
            nightManager = FindFirstObjectByType<NightManager>();
        }

        if (cameraSystem == null)
        {
            cameraSystem = FindFirstObjectByType<CameraSystem>(FindObjectsInactive.Include);
        }

        if (staticBars == null)
        {
            staticBars = FindFirstObjectByType<CamStaticBars>(FindObjectsInactive.Include);
        }

        if (camTabButton != null)
        {
            camTabButton.onClick.AddListener(ShowCamTab);
        }

        if (toolsTabButton != null)
        {
            toolsTabButton.onClick.AddListener(ShowToolsTab);
        }

        if ((toolEntries == null || toolEntries.Length == 0) && toolsPanel != null)
        {
            toolEntries = toolsPanel.GetComponentsInChildren<ToolMenuEntry>(true);
        }

        if (toolEntries != null)
        {
            for (int i = 0; i < toolEntries.Length; i++)
            {
                if (toolEntries[i] != null)
                {
                    toolEntries[i].Initialize(this);
                }
            }
        }

        EnsureToolsPanelOpaque();
        ApplyTabVisuals();
        RefreshToolEntries();
    }

    private void OnEnable()
    {
        EnsureToolsPanelOpaque();
        ApplyTabVisuals();
        RefreshToolEntries();
    }

    private void Update()
    {
        if (nightManager == null) return;

        if (nightManager.activeToolIndex != lastSyncedToolIndex)
        {
            RefreshToolEntries();
        }

        if (!nightManager.isNightRunning || nightManager.isOutOfData || nightManager.isPassedOut) return;

        if (WasTabKeyPressed())
        {
            ToggleTab();
        }
        else if (WasDownArrowPressed())
        {
            if (isToolsTabOpen)
            {
                StepTool(1);
            }
            else if (cameraSystem != null)
            {
                cameraSystem.StepCamera(1);
            }
        }
        else if (WasUpArrowPressed())
        {
            if (isToolsTabOpen)
            {
                StepTool(-1);
            }
            else if (cameraSystem != null)
            {
                cameraSystem.StepCamera(-1);
            }
        }
    }
    #endregion

    #region Actions
    public void ToggleTab()
    {
        if (isToolsTabOpen)
        {
            ShowCamTab();
        }
        else
        {
            ShowToolsTab();
        }
    }

    public void ShowCamTab()
    {
        if (nightManager != null && (nightManager.isOutOfData || nightManager.isPassedOut)) return;
        if (!isToolsTabOpen) return;

        isToolsTabOpen = false;
        ApplyTabVisuals();

        if (staticBars != null)
        {
            staticBars.TriggerSwitchFlash();
        }
    }

    public void ShowToolsTab()
    {
        if (nightManager != null && (nightManager.isOutOfData || nightManager.isPassedOut)) return;
        if (isToolsTabOpen) return;

        isToolsTabOpen = true;
        EnsureToolsPanelOpaque();
        ApplyTabVisuals();
        RefreshToolEntries();

        if (staticBars != null)
        {
            staticBars.TriggerSwitchFlash();
        }
    }

    public void StepTool(int delta)
    {
        if (nightManager == null || nightManager.isOutOfData || nightManager.isPassedOut) return;
        if (toolEntries == null || toolEntries.Length == 0) return;

        int currentListIndex = -1;
        for (int i = 0; i < toolEntries.Length; i++)
        {
            if (toolEntries[i] != null && toolEntries[i].toolIndex == nightManager.activeToolIndex)
            {
                currentListIndex = i;
                break;
            }
        }

        int nextListIndex;
        if (currentListIndex < 0)
        {
            nextListIndex = delta > 0 ? 0 : toolEntries.Length - 1;
        }
        else
        {
            nextListIndex = (currentListIndex + delta) % toolEntries.Length;
            if (nextListIndex < 0)
            {
                nextListIndex += toolEntries.Length;
            }
        }

        if (toolEntries[nextListIndex] != null)
        {
            SelectTool(toolEntries[nextListIndex].toolIndex);
        }
    }

    public void SelectTool(int toolIndex)
    {
        if (nightManager == null || nightManager.isOutOfData || nightManager.isPassedOut) return;

        if (toolIndex < 0)
        {
            nightManager.ClearActiveTool();
        }
        else
        {
            nightManager.SetActiveTool(toolIndex);
        }

        RefreshToolEntries();
    }
    #endregion

    #region Input Helpers
    private bool WasTabKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.C);
#endif
    }

    private bool WasUpArrowPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.upArrowKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.UpArrow);
#endif
    }

    private bool WasDownArrowPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.downArrowKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.DownArrow);
#endif
    }
    #endregion

    #region Visuals
    private void EnsureToolsPanelOpaque()
    {
        if (toolsPanel == null) return;

        Image panelImage = toolsPanel.GetComponent<Image>();
        if (panelImage != null)
        {
            Color c = panelImage.color;
            c.a = 1f;
            panelImage.color = c;
        }
    }

    private void ApplyTabVisuals()
    {
        if (toolsPanel != null)
        {
            toolsPanel.SetActive(isToolsTabOpen);
        }

        ApplyTabButtonVisual(camTabButton, !isToolsTabOpen);
        ApplyTabButtonVisual(toolsTabButton, isToolsTabOpen);
    }

    private void ApplyTabButtonVisual(Button tabButton, bool isSelected)
    {
        if (tabButton == null) return;

        Image img = tabButton.GetComponent<Image>();
        if (img == null) return;

        if (activeTabSprite != null && inactiveTabSprite != null)
        {
            img.sprite = isSelected ? activeTabSprite : inactiveTabSprite;
            img.color = Color.white;
        }
        else
        {
            img.color = isSelected ? activeTabColor : inactiveTabColor;
        }
    }

    private void RefreshToolEntries()
    {
        if (toolEntries == null) return;

        int activeIndex = nightManager != null ? nightManager.activeToolIndex : -1;
        lastSyncedToolIndex = activeIndex;

        for (int i = 0; i < toolEntries.Length; i++)
        {
            if (toolEntries[i] == null) continue;

            bool isSelected = toolEntries[i].toolIndex == activeIndex;
            toolEntries[i].SetSelected(isSelected, normalEntryColor, selectedToolTextColor);
        }
    }
    #endregion
}