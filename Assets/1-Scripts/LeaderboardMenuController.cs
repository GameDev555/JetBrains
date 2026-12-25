using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LeaderboardMenuController : MonoBehaviour
{
    private const string LevelSceneName = "Level";

    private Canvas menuCanvas;
    private TMP_FontAsset menuFont;
    private RectTransform leaderboardPanel;
    private RectTransform nameEntryOverlay;
    private TMP_InputField playerNameInput;
    private Button enterButton;

    private void Start()
    {
        menuCanvas = Object.FindFirstObjectByType<Canvas>();
        if (menuCanvas == null)
        {
            Debug.LogError("The Menu scene needs a Canvas to display the leaderboard.", this);
            return;
        }

        GameObject playButtonObject = GameObject.Find("PlayButton");
        if (playButtonObject == null)
        {
            Debug.LogError("The Menu scene needs a GameObject named PlayButton.", this);
            return;
        }

        TMP_Text playButtonText = playButtonObject.GetComponent<TMP_Text>();
        menuFont = TMP_Settings.defaultFontAsset;

        ClickButton sceneLoader = playButtonObject.GetComponent<ClickButton>();
        if (sceneLoader != null)
            sceneLoader.enabled = false;

        Button playButton = playButtonObject.GetComponent<Button>();
        if (playButton == null)
            playButton = playButtonObject.AddComponent<Button>();

        if (playButtonText != null)
            playButton.targetGraphic = playButtonText;

        playButton.navigation = new Navigation { mode = Navigation.Mode.None };
        playButton.onClick.RemoveListener(ShowNameEntry);
        playButton.onClick.AddListener(ShowNameEntry);

        BuildLeaderboardPanel();
        BuildNameEntryOverlay();
        RefreshLeaderboard();
    }

    private void BuildLeaderboardPanel()
    {
        leaderboardPanel = CreatePanel("TopTenLeaderboard", menuCanvas.transform, new Vector2(900f, 800f),
            new Vector2(300f, 0f), new Color(0.035f, 0.055f, 0.075f, 0.93f));

        CreateText(leaderboardPanel, "LeaderboardTitle", "TOP 10 PLAYERS", new Vector2(780f, 52f),
            new Vector2(0f, 320f), 46f, TextAlignmentOptions.Center);

        float[] columnPositions = { -366f, -250f, -54f, 88f, 220f, 350f };
        float[] columnWidths = { 52f, 205f, 90f, 110f, 110f, 105f };
        string[] columnTitles = { "#", "PLAYER", "HEALTH", "TIME", "SHOTS", "SCORE" };
        for (int i = 0; i < columnTitles.Length; i++)
        {
            CreateText(leaderboardPanel, "Column" + i, columnTitles[i], new Vector2(columnWidths[i], 38f),
                new Vector2(columnPositions[i], 267f), 30f, TextAlignmentOptions.Center, new Color(0.55f, 0.78f, 0.92f));
        }

        for (int i = 0; i < LocalLeaderboard.MaxEntries; i++)
        {
            float rowY = 222f - i * 54f;
            CreateText(leaderboardPanel, "Rank" + i, (i + 1).ToString() + "-", new Vector2(columnWidths[0], 38f),
                new Vector2(columnPositions[0], rowY), 30f, TextAlignmentOptions.Center);
            CreateText(leaderboardPanel, "Player" + i, string.Empty, new Vector2(columnWidths[1], 38f),
                new Vector2(columnPositions[1], rowY), 30f, TextAlignmentOptions.Left);
            CreateText(leaderboardPanel, "Health" + i, string.Empty, new Vector2(columnWidths[2], 38f),
                new Vector2(columnPositions[2], rowY), 30f, TextAlignmentOptions.Center);
            CreateText(leaderboardPanel, "Time" + i, string.Empty, new Vector2(columnWidths[3], 38f),
                new Vector2(columnPositions[3], rowY), 30f, TextAlignmentOptions.Center);
            CreateText(leaderboardPanel, "Shots" + i, string.Empty, new Vector2(columnWidths[4], 38f),
                new Vector2(columnPositions[4], rowY), 30f, TextAlignmentOptions.Center);
            CreateText(leaderboardPanel, "Score" + i, string.Empty, new Vector2(columnWidths[5], 38f),
                new Vector2(columnPositions[5], rowY), 30f, TextAlignmentOptions.Center);
        }
    }

    private void BuildNameEntryOverlay()
    {
        GameObject overlayObject = new GameObject("PlayerNameOverlay", typeof(RectTransform), typeof(Image));
        overlayObject.transform.SetParent(menuCanvas.transform, false);
        overlayObject.transform.SetAsLastSibling();

        RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        Image overlayImage = overlayObject.GetComponent<Image>();
        overlayImage.color = new Color(0f, 0f, 0f, 0.68f);
        overlayImage.raycastTarget = true;

        nameEntryOverlay = overlayRect;
        nameEntryOverlay.gameObject.SetActive(false);

        RectTransform promptPanel = CreatePanel("PlayerNamePanel", nameEntryOverlay, new Vector2(560f, 330f),
            Vector2.zero, new Color(0.04f, 0.065f, 0.09f, 1f));
        CreateText(promptPanel, "NamePrompt", "ENTER YOUR NAME", new Vector2(500f, 55f),
            new Vector2(0f, 112f), 30f, TextAlignmentOptions.Center);

        playerNameInput = CreateNameInput(promptPanel);
        enterButton = CreateButton(promptPanel, "EnterButton", "Enter", new Vector2(190f, 60f),
            new Vector2(0f, -92f));
        enterButton.interactable = false;
        enterButton.onClick.AddListener(SubmitPlayerName);
        playerNameInput.onValueChanged.AddListener(UpdateEnterButton);
    }

    private TMP_InputField CreateNameInput(Transform parent)
    {
        GameObject inputObject = new GameObject("PlayerNameInput", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
        inputObject.transform.SetParent(parent, false);
        RectTransform inputRect = inputObject.GetComponent<RectTransform>();
        inputRect.anchorMin = inputRect.anchorMax = new Vector2(0.5f, 0.5f);
        inputRect.pivot = new Vector2(0.5f, 0.5f);
        inputRect.anchoredPosition = new Vector2(0f, 22f);
        inputRect.sizeDelta = new Vector2(440f, 64f);

        Image inputImage = inputObject.GetComponent<Image>();
        inputImage.color = new Color(0.12f, 0.16f, 0.19f, 1f);

        GameObject viewportObject = new GameObject("TextViewport", typeof(RectTransform), typeof(RectMask2D));
        viewportObject.transform.SetParent(inputObject.transform, false);
        RectTransform viewport = viewportObject.GetComponent<RectTransform>();
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(14f, 6f);
        viewport.offsetMax = new Vector2(-14f, -6f);

        TMP_Text textComponent = CreateText(viewport, "Text", string.Empty, Vector2.zero, Vector2.zero,
            22f, TextAlignmentOptions.MidlineLeft);
        RectTransform textRect = textComponent.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TMP_Text placeholder = CreateText(viewport, "Placeholder", "Your name", Vector2.zero, Vector2.zero,
            22f, TextAlignmentOptions.MidlineLeft, new Color(0.62f, 0.67f, 0.7f, 1f));
        RectTransform placeholderRect = placeholder.rectTransform;
        placeholderRect.anchorMin = Vector2.zero;
        placeholderRect.anchorMax = Vector2.one;
        placeholderRect.offsetMin = Vector2.zero;
        placeholderRect.offsetMax = Vector2.zero;

        TMP_InputField inputField = inputObject.GetComponent<TMP_InputField>();
        inputField.targetGraphic = inputImage;
        inputField.textViewport = viewport;
        inputField.textComponent = textComponent;
        inputField.placeholder = placeholder;
        inputField.lineType = TMP_InputField.LineType.SingleLine;
        inputField.characterLimit = 12;
        inputField.caretColor = Color.white;
        inputField.selectionColor = new Color(0.2f, 0.45f, 0.65f, 0.5f);
        inputField.navigation = new Navigation { mode = Navigation.Mode.None };

        return inputField;
    }

    private Button CreateButton(Transform parent, string objectName, string label, Vector2 size, Vector2 position)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition = position;
        buttonRect.sizeDelta = size;

        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = new Color(0.1f, 0.42f, 0.58f, 1f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = buttonImage;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        CreateText(buttonObject.transform, objectName + "Label", label, size, Vector2.zero,
            23f, TextAlignmentOptions.Center);

        return button;
    }

    private RectTransform CreatePanel(string objectName, Transform parent, Vector2 size, Vector2 position, Color color)
    {
        GameObject panelObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        panelObject.transform.SetParent(parent, false);
        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = position;
        panelRect.sizeDelta = size;
        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.color = color;
        return panelRect;
    }

    private TMP_Text CreateText(Transform parent, string objectName, string value, Vector2 size,
        Vector2 position, float fontSize, TextAlignmentOptions alignment, Color? color = null)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = position;
        textRect.sizeDelta = size;

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.font = menuFont;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color ?? Color.white;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    private void ShowNameEntry()
    {
        playerNameInput.text = string.Empty;
        nameEntryOverlay.gameObject.SetActive(true);
        UpdateEnterButton(string.Empty);
        nameEntryOverlay.SetAsLastSibling();

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(playerNameInput.gameObject);

        playerNameInput.ActivateInputField();
    }

    private void UpdateEnterButton(string value)
    {
        if (enterButton != null)
            enterButton.interactable = !string.IsNullOrWhiteSpace(value);
    }

    private void SubmitPlayerName()
    {
        string playerName = playerNameInput.text.Trim();
        if (string.IsNullOrEmpty(playerName))
            return;

        PlayerPrefs.SetString(LocalLeaderboard.PendingPlayerNameKey, playerName);
        PlayerPrefs.Save();
        SceneManager.LoadScene(LevelSceneName);
    }

    private void RefreshLeaderboard()
    {
        List<LeaderboardRecord> records = LocalLeaderboard.LoadRecords();
        for (int i = 0; i < LocalLeaderboard.MaxEntries; i++)
        {
            LeaderboardRecord record = i < records.Count ? records[i] : null;
            SetText("Player" + i, record != null ? record.playerName : string.Empty);
            SetText("Health" + i, record != null ? record.healthBars.ToString() : string.Empty);
            SetText("Time" + i, record != null ? FormatTime(record.elapsedSeconds) : string.Empty);
            SetText("Shots" + i, record != null ? record.shotsFired.ToString() : string.Empty);
            SetText("Score" + i, record != null ? Mathf.RoundToInt(record.score).ToString() : string.Empty);
        }
    }

    private void SetText(string objectName, string value)
    {
        TMP_Text text = leaderboardPanel.Find(objectName)?.GetComponent<TMP_Text>();
        if (text != null)
            text.text = value;
    }

    private static string FormatTime(float elapsedSeconds)
    {
        int totalSeconds = Mathf.Max(0, Mathf.RoundToInt(elapsedSeconds));
        return (totalSeconds / 60).ToString("D2") + ":" + (totalSeconds % 60).ToString("D2");
    }
}