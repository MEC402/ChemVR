
using UnityEngine;

public class ClipboardController : MonoBehaviour
{
    // Singleton instance
    public static ClipboardController Instance { get; private set; }

    [Header("Question Options")]
    [SerializeField] private ClipboardOption[] options;

    [Header("Correct Answer")]
    [SerializeField] private int correctOptionIndex = 0;
    [Header("How Many Active Options")]
    [SerializeField] private int activeOptions = 2;

    [Header("TESTING VARIABLES (check script comments)")]
    //These variables are only necessary for if you want to see how the SetNewOptions method
        //changes the values and options on the clipboard during runtime. Ideally,
        //that function should be called by something else with some sort of 
        //scriptable object that holds these three variables. These are just here
        //so I could test that it actually works. No need to use these, unless you
        //want the default options on the cliboard to be different than the 
        //prefab is by default, which likely shouldn't.
    [SerializeField] private string[] newOptionsTestText;
    [SerializeField] private int optionsToTest;
    [SerializeField] private int testCorrectOption;

    private bool hasAnswered = false;

    private void Awake()
    {
        // Establish singleton instance
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        InitializeOptions();
        //SetNewOptions(newOptionsTestText, optionsToTest, testCorrectOption);
    }

    private void InitializeOptions()
    {
        int optionsToActivate = 0;
        for (int i = 0; i < options.Length; i++)
        {
            if (options[i] == null)
                continue;

            if (optionsToActivate < activeOptions)
            { //Allows us to adjust how many options a question has, in case we need something more complex than just "Physical or Chemical"?
                bool isCorrect = i == correctOptionIndex;

                options[i].Initialize(this, isCorrect, true);
                optionsToActivate++;
            }
            else
            {
                options[i].Initialize(this, false, false);
            }


        }
    }

    //Use this for SPECIFICALLY changing the questions on the clipboard. If we just want to ask the same question, use Reset and SelectCorrectAnswer.
    private void SetNewOptions(string[] newText, int newOptionsAmount, int newCorrectOptionIndex)
    {
        activeOptions = newOptionsAmount;
        correctOptionIndex = newCorrectOptionIndex;
        for (int i = 0; i < options.Length; i++)
        {
            if(options[i] != null && i < newText.Length)
                options[i].SetText(newText[i]);
            else
            {//This should only happen if there are less new options than are currently. Basically, set any extra options to blank.
                options[i].SetText("");
            }
        }
        InitializeOptions();

    }

    public void SelectOption(ClipboardOption selectedOption)
    {
        if (hasAnswered || selectedOption == null)
            return;

        hasAnswered = true;
        foreach (ClipboardOption option in options)
        {
            option.ShowResult();
        }
    }

    public void ResetQuestion()
    {
        hasAnswered = false;

        foreach (ClipboardOption option in options)
        {
            if (option == null)
                continue;

            option.ResetOption();
        }
    }

    //Use this when just resetting the question and changing the correct answer. Use the other method for changing the entire clipboard.
    public void SetCorrectAnswer(int index)
    { 
        if (index < 0 || index >= options.Length)
        {
            Debug.LogWarning("Invalid correct answer index!");
            return;
        }

        correctOptionIndex = index;
        hasAnswered = false;

        InitializeOptions();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
