using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SymbolInfoCard : MonoBehaviour
{
    [Header("UI Component References")]
    [SerializeField] private Image cardBgImage;
    [SerializeField] private TMP_Text infoText;

    [Header("Pointer Sprites")]
    [Tooltip("Sprite used when card is on the RIGHT side of symbol (1st & 2nd reel - pointer points left)")]
    [SerializeField] private Sprite rightSideCardSprite;
    [Tooltip("Sprite used when card is on the LEFT side of symbol (3rd, 4th, 5th reel - pointer points right)")]
    [SerializeField] private Sprite leftSideCardSprite;

    [Tooltip("Alternative inspector alias for pointer pointing left (used for right side placement)")]
    [SerializeField] private Sprite leftPointSprite;
    [Tooltip("Alternative inspector alias for pointer pointing right (used for left side placement)")]
    [SerializeField] private Sprite rightPointSprite;

    [Header("Layout & Auto-Close Settings")]
    [Tooltip("Horizontal spacing from symbol center")]
    [SerializeField] private float xSpacing = 160f;
    [Tooltip("Vertical offset adjustment")]
    [SerializeField] private float yOffset = 0f;
    [Tooltip("Auto close duration in seconds")]
    [SerializeField] private float autoCloseDuration = 1.5f;

    private static readonly Dictionary<int, string> SpecialSymbolDescriptions = new Dictionary<int, string>
    {
        { 0, "Substitution of all sybols except scatter symbol and bonus and scatterWild and bonusWild" },
        { 1, "bonusWild can replace all icons except Scatter and ScatterWild" },
        { 11, "Three in any position, reward selection function" },
        { 12, "Scatter wild can replace all icons except bonus and bonusWild" },
        { 13, "Three scatter trigger 10 Free Games" },
        { 14, "Coins can replace any icon except wild and scatter and bonus and scatterWild and bonusWild" }
    };

    private RectTransform rectTransform;
    private int activeCol = -1;
    private int activeRow = -1;
    private int activeSymbolId = -1;
    private GameManager cachedGameManager;
    private Coroutine autoCloseCoroutine;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    private Sprite GetRightSideSprite()
    {
        if (rightSideCardSprite != null) return rightSideCardSprite;
        if (leftPointSprite != null) return leftPointSprite;
        return null;
    }

    private Sprite GetLeftSideSprite()
    {
        if (leftSideCardSprite != null) return leftSideCardSprite;
        if (rightPointSprite != null) return rightPointSprite;
        return null;
    }

    public void ShowCard(int symbolId, int colIndex, int rowIndex, RectTransform symbolRect, GameManager gameManager)
    {
        // Toggle hide if clicking the exact same symbol position while visible
        if (gameObject.activeSelf && activeCol == colIndex && activeRow == rowIndex)
        {
            HideCard();
            return;
        }

        // Cancel any active auto-close timer
        if (autoCloseCoroutine != null)
        {
            StopCoroutine(autoCloseCoroutine);
            autoCloseCoroutine = null;
        }

        activeCol = colIndex;
        activeRow = rowIndex;
        activeSymbolId = symbolId;
        cachedGameManager = gameManager;

        if (rectTransform == null)
            rectTransform = GetComponent<RectTransform>();

        // 1. Position Card based on Reel / Slot Column Index
        // Columns 0 & 1 (1st and 2nd slot): RIGHT side of symbol
        // Columns 2, 3, 4 (3rd, 4th, 5th slot): LEFT side of symbol
        Vector3 symbolWorldPos = symbolRect != null ? symbolRect.position : transform.position;
        Vector3 localPos = transform.parent != null ? transform.parent.InverseTransformPoint(symbolWorldPos) : symbolWorldPos;

        float offsetDir = (colIndex < 2) ? Mathf.Abs(xSpacing) : -Mathf.Abs(xSpacing);
        rectTransform.localPosition = new Vector3(localPos.x + offsetDir, localPos.y + yOffset, localPos.z);

        // 2. Change Sprite Based on Side
        if (cardBgImage != null)
        {
            Sprite targetSprite = (colIndex < 2) ? GetRightSideSprite() : GetLeftSideSprite();
            if (targetSprite != null)
            {
                cardBgImage.sprite = targetSprite;
            }
        }

        // 3. Setup Info Text Content & TextMeshPro Alignment Settings
        SetupCardContent(symbolId, gameManager);

        gameObject.SetActive(true);

        // 4. Start 1.5s Auto Close Timer
        autoCloseCoroutine = StartCoroutine(AutoCloseTimer(autoCloseDuration));
    }

    private IEnumerator AutoCloseTimer(float duration)
    {
        yield return new WaitForSeconds(duration);
        HideCard();
    }

    public void RefreshCard(GameManager gameManager = null)
    {
        if (!gameObject.activeSelf || activeSymbolId < 0) return;
        if (gameManager != null) cachedGameManager = gameManager;
        SetupCardContent(activeSymbolId, cachedGameManager);

        // Reset auto close timer on refresh
        if (autoCloseCoroutine != null)
        {
            StopCoroutine(autoCloseCoroutine);
        }
        autoCloseCoroutine = StartCoroutine(AutoCloseTimer(autoCloseDuration));
    }

    private void SetupCardContent(int symbolId, GameManager gameManager)
    {
        if (infoText == null) return;

        if (SpecialSymbolDescriptions.TryGetValue(symbolId, out string specialDescription))
        {
            infoText.alignment = TextAlignmentOptions.Center;
            infoText.enableWordWrapping = true;
            infoText.text = specialDescription;
            return;
        }

        SymbolInfo symbolInfo = null;
        if (gameManager != null && gameManager.gameConfig != null && gameManager.gameConfig.symbols != null)
        {
            symbolInfo = gameManager.gameConfig.symbols.Find(s => s.id == symbolId);
        }

        string symbolNameLower = symbolInfo != null ? (symbolInfo.name ?? "").ToLower() : "";
        string symbolDescription = symbolInfo != null ? symbolInfo.description : null;
        GameConfig config = gameManager != null ? gameManager.gameConfig : null;

        // Current Safari Ride symbol IDs:
        // Wilds: ID 1 (Coin), ID 12 (Gold Strawberry), ID 14 (Gold Berries), plus any wildRules from game:init (e.g., ID 0 Tiger if configured)
        bool isWild = (symbolInfo != null && symbolInfo.isWild) ||
                      symbolId == 1 || symbolId == 12 || symbolId == 14 ||
                      (symbolNameLower.Contains("wild") && symbolId != 10);

        // Free Spins Scatter: ID 15 (Yin Yang) or configured freeGameScatterSymbolIds
        bool isFreeSpinScatter = (config != null && config.freeGameScatterSymbolIds != null && config.freeGameScatterSymbolIds.Contains(symbolId)) ||
                                 symbolId == 15 ||
                                 (symbolNameLower.Contains("scatter") && symbolId != 11);

        // Pick Bonus: ID 11 (Red Strawberry) or configured pickBonusTriggerSymbolIds (excluding pure wilds handled above)
        bool isPickBonus = (config != null && config.pickBonusTriggerSymbolIds != null && config.pickBonusTriggerSymbolIds.Contains(symbolId)) ||
                           symbolId == 11 ||
                           symbolNameLower.Contains("bonus");

        bool hasMultipliers = symbolInfo != null && symbolInfo.multipliers != null && symbolInfo.multipliers.Count > 0;
        bool isSpecialWithDescriptionOnly = !hasMultipliers && !string.IsNullOrEmpty(symbolDescription);

        if (isWild || isFreeSpinScatter || isPickBonus || isSpecialWithDescriptionOnly)
        {
            // SPECIAL SYMBOL: Text alignment CENTER
            infoText.alignment = TextAlignmentOptions.Center;
            infoText.enableWordWrapping = true;

            if (!string.IsNullOrEmpty(symbolDescription))
            {
                infoText.text = symbolDescription;
            }
            else if (isWild)
            {
                infoText.text = "Substitutes for all symbols except Scatter.";
            }
            else if (isFreeSpinScatter)
            {
                infoText.text = "3 or more Scatter symbols trigger the Free Spins feature.";
            }
            else if (isPickBonus)
            {
                infoText.text = "3 or more Strawberry symbols trigger the Pick Bonus feature.";
            }
        }
        else
        {
            // NORMAL SYMBOL: Text alignment FLUSH
            infoText.alignment = TextAlignmentOptions.Flush;
            infoText.enableWordWrapping = false;

            double betFactor = 1.0;
            if (gameManager != null)
            {
                if (gameManager.currentBetAmount > 0)
                {
                    betFactor = gameManager.currentBetAmount;
                }
                else if (gameManager.gameConfig != null && gameManager.gameConfig.availableBets != null &&
                         gameManager.gameConfig.availableBets.Count > gameManager.currentBetIndex &&
                         gameManager.currentBetIndex >= 0)
                {
                    betFactor = gameManager.gameConfig.availableBets[gameManager.currentBetIndex];
                }
                else
                {
                    betFactor = gameManager.currentBetIndex + 1;
                }
            }

            if (symbolInfo != null && symbolInfo.multipliers != null && symbolInfo.multipliers.Count > 0)
            {
                List<string> lines = new List<string>();
                int currentMatch = 5;

                for (int m = 0; m < symbolInfo.multipliers.Count; m++)
                {
                    double payout = symbolInfo.multipliers[m] * betFactor;
                    lines.Add($"<color=#FFC700>X{currentMatch}</color>   {payout.ToString("0.###")}");
                    currentMatch--;
                }

                infoText.text = string.Join("\n", lines);
            }
            else
            {
                infoText.text = "";
            }
        }
    }

    public void HideCard()
    {
        if (autoCloseCoroutine != null)
        {
            StopCoroutine(autoCloseCoroutine);
            autoCloseCoroutine = null;
        }

        activeCol = -1;
        activeRow = -1;
        activeSymbolId = -1;

        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (autoCloseCoroutine != null)
        {
            StopCoroutine(autoCloseCoroutine);
            autoCloseCoroutine = null;
        }
    }
}
