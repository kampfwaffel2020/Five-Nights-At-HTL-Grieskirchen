using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class ToolMenuEntry : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    #region Settings
    public int toolIndex = -1;
    public string baseLabel;
    #endregion

    #region References
    public GameObject hoverBorder;
    public TMP_Text labelText;
    #endregion

    #region State
    private PCToolsController controller;
    #endregion

    #region Unity Lifecycle
    private void Awake()
    {
        EnsureReferences();

        if (hoverBorder != null)
        {
            hoverBorder.SetActive(false);
        }
    }

    private void OnDisable()
    {
        if (hoverBorder != null)
        {
            hoverBorder.SetActive(false);
        }
    }
    #endregion

    #region Public API
    public void Initialize(PCToolsController owner)
    {
        controller = owner;
        EnsureReferences();

        if (hoverBorder != null)
        {
            hoverBorder.SetActive(false);
        }
    }

    public void SetSelected(bool isSelected, Color normalColor, Color activeColor)
    {
        EnsureReferences();
        if (labelText == null) return;

        labelText.text = isSelected ? ">> " + baseLabel : baseLabel;
        labelText.enableVertexGradient = false;
        labelText.overrideColorTags = true;
        labelText.color = isSelected ? activeColor : normalColor;
        labelText.ForceMeshUpdate();
    }
    #endregion

    #region Pointer Events
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (hoverBorder != null)
        {
            hoverBorder.SetActive(true);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (hoverBorder != null)
        {
            hoverBorder.SetActive(false);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (controller != null)
        {
            controller.SelectTool(toolIndex);
        }
    }
    #endregion

    #region Helpers
    private void EnsureReferences()
    {
        if (labelText == null)
        {
            labelText = GetComponentInChildren<TMP_Text>(true);
        }

        if (string.IsNullOrEmpty(baseLabel) && labelText != null)
        {
            baseLabel = labelText.text.Replace(">> ", "").Trim();
        }

        if (hoverBorder == null)
        {
            Transform border = transform.Find("Img_HoverBorder");
            if (border != null)
            {
                hoverBorder = border.gameObject;
            }
        }
    }
    #endregion
}