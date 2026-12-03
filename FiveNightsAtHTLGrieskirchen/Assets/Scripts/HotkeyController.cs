using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class HotkeyController : MonoBehaviour
{
    #region References
    public NightManager nightManager;
    public ScreenManager screenManager;
    public PCToolsController toolsController;
    public GameObject doorButtonObject;
    public GameObject monitorToggleObject;
    public GameObject floorToggleObject;
    #endregion

    #region Custom Events
    public UnityEvent onToggleDoor;
    public UnityEvent onToggleMonitor;
    public UnityEvent onToggleFloor;
    #endregion

    #region Unity Lifecycle
    private void Awake()
    {
        if (nightManager == null)
        {
            nightManager = FindFirstObjectByType<NightManager>();
        }

        if (screenManager == null)
        {
            screenManager = FindFirstObjectByType<ScreenManager>();
        }

        if (toolsController == null)
        {
            toolsController = FindFirstObjectByType<PCToolsController>(FindObjectsInactive.Include);
        }
    }

    private void Update()
    {
        if (nightManager == null || !nightManager.isNightRunning || nightManager.isPassedOut) return;

        if (WasSpacePressed())
        {
            TriggerAction(onToggleMonitor, monitorToggleObject, true);
            return;
        }

        bool isPC = screenManager != null && screenManager.currentScreen == GameScreen.PC;

        if (!isPC)
        {
            if (nightManager.isOutOfData) return;

            if (WasXPressed())
            {
                TriggerAction(onToggleDoor, doorButtonObject, false);
            }

            if (WasDigitPressed(1))
            {
                nightManager.SetActiveTool(0);
            }
            else if (WasDigitPressed(2))
            {
                nightManager.SetActiveTool(1);
            }
            else if (WasDigitPressed(3))
            {
                nightManager.SetActiveTool(2);
            }
            else if (WasDigitPressed(4))
            {
                nightManager.SetActiveTool(3);
            }
            else if (WasDigitPressed(5))
            {
                nightManager.ClearActiveTool();
            }
        }
        else
        {
            bool isCamTab = toolsController == null || !toolsController.isToolsTabOpen;
            if (!nightManager.isOutOfData && isCamTab && (WasLeftArrowPressed() || WasRightArrowPressed()))
            {
                TriggerAction(onToggleFloor, floorToggleObject, true);
            }
        }
    }
    #endregion

    #region Action Trigger
    private void TriggerAction(UnityEvent customEvent, GameObject targetObject, bool preferHover)
    {
        if (customEvent != null && customEvent.GetPersistentEventCount() > 0)
        {
            customEvent.Invoke();
            return;
        }

        if (targetObject == null) return;

        Button btn = targetObject.GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.Invoke();
            return;
        }

        if (EventSystem.current == null) return;

        PointerEventData pointerData = new PointerEventData(EventSystem.current)
        {
            button = PointerEventData.InputButton.Left
        };

        if (preferHover)
        {
            ExecuteEvents.Execute(targetObject, pointerData, ExecuteEvents.pointerEnterHandler);
            ExecuteEvents.Execute(targetObject, pointerData, ExecuteEvents.pointerExitHandler);
        }
        else
        {
            ExecuteEvents.Execute(targetObject, pointerData, ExecuteEvents.pointerClickHandler);
        }
    }
    #endregion

    #region Input Helpers
    private bool WasSpacePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Space);
#endif
    }

    private bool WasXPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.xKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.X);
#endif
    }

    private bool WasLeftArrowPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.leftArrowKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.LeftArrow);
#endif
    }

    private bool WasRightArrowPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.rightArrowKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.RightArrow);
#endif
    }

    private bool WasDigitPressed(int digit)
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current == null) return false;
        switch (digit)
        {
            case 1: return Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame;
            case 2: return Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame;
            case 3: return Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame;
            case 4: return Keyboard.current.digit4Key.wasPressedThisFrame || Keyboard.current.numpad4Key.wasPressedThisFrame;
            case 5: return Keyboard.current.digit5Key.wasPressedThisFrame || Keyboard.current.numpad5Key.wasPressedThisFrame;
            default: return false;
        }
#else
        switch (digit)
        {
            case 1: return Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1);
            case 2: return Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2);
            case 3: return Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3);
            case 4: return Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4);
            case 5: return Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.Keypad5);
            default: return false;
        }
#endif
    }
    #endregion
}