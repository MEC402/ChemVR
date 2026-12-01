
using UnityEngine;
using TMPro;

public class ClipboardOption : MonoBehaviour
{
    [Header("Option Components")]
    [SerializeField] private TMP_Text optionText;
    [SerializeField] private GameObject checkboxObject;
    [SerializeField] private Renderer checkboxRenderer;

    [Header("Checkbox Materials")]
    [SerializeField] private Material defaultMaterial;
    [SerializeField] private Material correctMaterial;
    [SerializeField] private Material incorrectMaterial;

    private bool optionActive;

    private ClipboardController clipboard;
    private bool isCorrect;

    private void OnEnable()
    {
        GameEventsManager.instance.webGLEvents.OnInteractPressed += WebGLOptionPress;
    }
    private void OnDisable()
    {
        GameEventsManager.instance.webGLEvents.OnInteractPressed -= WebGLOptionPress;
    }

    // Called by the ClipboardController during initialization.
    public void Initialize(ClipboardController controller, bool correct, bool isActive)
    {
        clipboard = controller;
        isCorrect = correct;
        optionActive = isActive;

        ResetOption();
    }

    // Called when the option is selected.
    public void Select()
    {
        //Debug.Log("Attempting to select!");
        if (clipboard == null || !optionActive)
            return;

        clipboard.SelectOption(this);
    }

    // Changes the checkbox based on whether this is correct.
    public void ShowResult()
    {
        if (checkboxRenderer == null || !optionActive)
            return;

        checkboxRenderer.material = isCorrect
            ? correctMaterial
            : incorrectMaterial;
    }

    // Restores the checkbox to its default appearance.
    public void ResetOption()
    {
        if (checkboxRenderer == null)
            return;

        checkboxRenderer.material = defaultMaterial;
    }

    public void SetText(string text)
    {
        if (optionText != null)
            optionText.text = text;
    }

    public void WebGLOptionPress(GameObject obj)
    {

        if(obj == checkboxObject)
        {
            Select();
        }
    }
}
