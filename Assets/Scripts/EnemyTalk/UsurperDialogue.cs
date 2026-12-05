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
        FindSceneUI();

        if (interactionPrompt == null || dialoguePanel == null)
        {
            Debug.LogError("Usurper UI references are missing: prompt=" + (interactionPrompt != null) + " panel=" + (dialoguePanel != null));
            return;
        }

        interactionPrompt.SetActive(false);
        dialoguePanel.SetActive(false);

        choiceOneButton.onClick.AddListener(ChoiceOne);
        choiceTwoButton.onClick.AddListener(ChoiceTwo);
    }

    // The Usurper is spawned from a room prefab, which cannot link to the
    // dialogue UI saved in the scene, so look the UI up by name instead.
    private void FindSceneUI()
    {
        if (dialoguePanel == null)
            dialoguePanel = FindInScene("UsupPanel");

        if (interactionPrompt == null)
            interactionPrompt = FindInScene("InteractionPrompt");

        // The prompt saved in the scene sits on the scene's player HUD, which is
        // deleted when the player from the earlier floors carries over.
        if (interactionPrompt == null && dialoguePanel != null)
            interactionPrompt = MakePrompt(dialoguePanel.transform.parent);

        if (dialoguePanel != null)
        {
            if (dialogueText == null)
                dialogueText = dialoguePanel.transform.Find("DialogueText").GetComponent<TMP_Text>();
            if (choiceOneButton == null)
                choiceOneButton = dialoguePanel.transform.Find("Challenge").GetComponent<Button>();
            if (choiceTwoButton == null)
                choiceTwoButton = dialoguePanel.transform.Find("Flee").GetComponent<Button>();
        }

        if (targetInteractor == null)
            targetInteractor = FindAnyObjectByType<PlayerInteractor>();
    }

    private GameObject MakePrompt(Transform canvas)
    {
        GameObject prompt = new GameObject("InteractionPrompt", typeof(RectTransform));
        prompt.transform.SetParent(canvas, false);

        RectTransform rect = prompt.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 160f);
        rect.sizeDelta = new Vector2(400f, 60f);

        TextMeshProUGUI text = prompt.AddComponent<TextMeshProUGUI>();
        text.text = "Press E to talk";
        text.fontSize = 32;
        text.alignment = TextAlignmentOptions.Center;
        return prompt;
    }

    private GameObject FindInScene(string objectName)
    {
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == objectName)
                    return child.gameObject;
            }
        }
        return null;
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
        // The fight unlocks once every enemy in this room is beaten.
        foreach (ExplorationBattleTrigger enemy in FindObjectsByType<ExplorationBattleTrigger>(FindObjectsSortMode.None))
        {
            if (enemy.gameObject.scene == gameObject.scene)
                return false;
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
        if (choiceOneButton == null || choiceTwoButton == null)
            return;

        choiceOneButton.onClick.RemoveListener(ChoiceOne);
        choiceTwoButton.onClick.RemoveListener(ChoiceTwo);
    }
}

