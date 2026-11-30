using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections.Generic;
using SER494.Gameplay.CombatIntegration.Unity;

public class UsurperDialogue : Action
{
    [Header("UI References")]
    [SerializeField] private GameObject interactionPrompt;
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text dialogueText;

    [Header("Dialogue Choices")]
    [SerializeField] private Button choiceOneButton;
    [SerializeField] private Button choiceTwoButton;

    [Header("Encounter Requirements")]
    [SerializeField] private List<string> requiredEncounterIds;

    [Header("Dialogue Text")]
    [SerializeField] private string lockedDialogue = "Prove yourself worthy.";

    [SerializeField] private string unlockedDialogue = "(Your final fight is near, make sure you are ready.)";

    [Header("Choice Settings")]
    [SerializeField] private string lockedChoiceOne = "I will return.";
    [SerializeField] private string unlockedChoiceOne = "I am ready.";
    [SerializeField] private string choiceTwo = "Goodbye.";

    [Header("Scene Settings")]
    [SerializeField] private string targetSceneName;

    [SerializeField] private PlayerInteractor targetInteractor;

    private bool canTravel = false;

    private void Start()
    {
        if (interactionPrompt == null || dialoguePanel == null)
        {
            Debug.LogError("Usurper UI references are missing");
            return;
        }

        interactionPrompt.SetActive(false);
        dialoguePanel.SetActive(false);

        choiceOneButton.onClick.AddListener(ChoiceOne);
        choiceTwoButton.onClick.AddListener(ChoiceTwo);
    }

    public override void showUI(bool show)
    {
        if (interactionPrompt == null)
        {
            Debug.LogError("Interaction Prompt is not assigned");
            return;
        }

        interactionPrompt.SetActive(show && !dialoguePanel.activeSelf);
    }

    public override void action(PlayerInteractor interactor)
    {
        StartDialogue();
    }

    private void StartDialogue()
    {
        dialoguePanel.SetActive(true);
        interactionPrompt.SetActive(false);
        targetInteractor.cameraLocked = true;
        SetDialogueCursor(true);

        canTravel = CheckEncounters();

        if (canTravel)
        {
            dialogueText.text = unlockedDialogue;
            SetButtonText(choiceOneButton, unlockedChoiceOne);
        }
        else
        {
            dialogueText.text = lockedDialogue;
            SetButtonText(choiceOneButton, lockedChoiceOne);
        }

        SetButtonText(choiceTwoButton, choiceTwo);
    }

    private bool CheckEncounters()
    {
        if (!BattleSessionService.TryGetActive(out BattleSessionService service))
        {
            Debug.LogWarning("BattleSessionService is unavailable.");
            return false;
        }

        foreach (string encounterId in requiredEncounterIds)
        {
            bool defeated = service.IsEncounterDefeated(
                gameObject.scene.name,
                encounterId
            );

            if (!defeated)
            {
                Debug.Log("Encounter not defeated: " + encounterId);
                return false;
            }
        }
        return true;
    }

    private void ChoiceOne()
    {
        if (canTravel)
        {
            SetDialogueCursor(false);
            targetInteractor.cameraLocked = false;
            SceneManager.LoadScene(targetSceneName);
        }
        else
        {
            CloseDialogue();
        }
    }

    private void ChoiceTwo()
    {
        CloseDialogue();
    }

    public void CloseDialogue()
    {
        dialoguePanel.SetActive(false);
        interactionPrompt.SetActive(true);
        SetDialogueCursor(false);
        targetInteractor.cameraLocked = false;
    }

    private void SetButtonText(Button button, string message)
    {
        TMP_Text buttonText = button.GetComponentInChildren<TMP_Text>();

        if (buttonText != null)
        {
            buttonText.text = message;
        }
    }

    private void SetDialogueCursor(bool dialogueOpen)
    {
        if (dialogueOpen)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void OnDestroy()
    {
        choiceOneButton.onClick.RemoveListener(ChoiceOne);
        choiceTwoButton.onClick.RemoveListener(ChoiceTwo);
    }
}

