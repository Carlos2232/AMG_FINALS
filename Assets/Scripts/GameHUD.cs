using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameHUD : MonoBehaviour
{
    [Header("References")]
    public EnhancedMeshGenerator gameGenerator;

    [Header("Optional Manual UI Text (Auto-created if left empty)")]
    public TMP_Text hpText;
    public TMP_Text timerText;
    public TMP_Text statusText;

    private float elapsedTime = 0f;

    void Start()
    {
        if (gameGenerator == null)
        {
            gameGenerator = FindFirstObjectByType<EnhancedMeshGenerator>();
        }

        if (hpText == null || timerText == null || statusText == null)
        {
            CreateDefaultHUD();
        }
    }

    void Update()
    {
        if (gameGenerator == null || gameGenerator.Player == null) return;

        PlayerController player = gameGenerator.Player;

        if (!player.HasWon)
        {
            elapsedTime += Time.deltaTime;
        }

        // Update HP & Lives UI
        int hpDisplay = Mathf.CeilToInt(player.CurrentHP);
        int maxHpDisplay = Mathf.CeilToInt(player.MaxHP);
        hpText.text = $"HP: {hpDisplay}/{maxHpDisplay}   |   LIVES: {player.Lives}";

        // Update Timer UI
        int minutes = Mathf.FloorToInt(elapsedTime / 60f);
        float seconds = elapsedTime % 60f;
        timerText.text = $"TIME: {minutes:00}:{seconds:00.0}";

        // Active Powerup / Win Status
        if (player.HasWon)
        {
            statusText.text = $"COURSE CLEAR! Final Time: {minutes:00}:{seconds:00.0}";
            statusText.color = Color.green;
        }
        else if (player.IsInvincible)
        {
            statusText.text = "SUPER STAR ACTIVE! (INVINCIBLE)";
            statusText.color = Color.cyan;
        }
        else if (player.HasFirePower)
        {
            statusText.text = "FIRE POWER ACTIVE! (Press F or Left-Click)";
            statusText.color = new Color(1f, 0.5f, 0f);
        }
        else
        {
            statusText.text = "Controls: A/D Move | Space Jump | Stomp Enemies | Hit '?' Blocks";
            statusText.color = Color.white;
        }
    }

    private void CreateDefaultHUD()
    {
        GameObject canvasObj = new GameObject("GameHUDCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObj.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObj.AddComponent<GraphicRaycaster>();

        hpText = CreateTextElement(canvasObj.transform, "HPText", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -20f), TextAlignmentOptions.TopLeft, 28);
        timerText = CreateTextElement(canvasObj.transform, "TimerText", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -20f), TextAlignmentOptions.TopRight, 28);
        statusText = CreateTextElement(canvasObj.transform, "StatusText", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -65f), TextAlignmentOptions.Top, 22);
    }

    private TMP_Text CreateTextElement(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, TextAlignmentOptions align, float fontSize)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = anchorMin;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(650f, 60f);

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.alignment = align;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        return tmp;
    }
}