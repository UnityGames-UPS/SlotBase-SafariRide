using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

internal class SymbolInfoCard : MonoBehaviour
{
    [Header("UI Component References")]
    [SerializeField] private RectTransform rectTransform;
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

    private readonly StringBuilder payoutTextBuilder = new StringBuilder(128);
    private WaitForSeconds waitAutoClose;
    private int activeCol = -1;
    private int activeRow = -1;
    private int activeSymbolId = -1;
    private GameManager cachedGameManager;
    private Coroutine autoCloseCoroutine;

    private void Awake()
    {
        waitAutoClose = new WaitForSeconds(autoCloseDuration);
    }

    private static Sprite ResolveSideSprite(Sprite primary, Sprite fallback)
    {
        return primary != null ? primary : fallback;
    }

    internal void ShowCard(int symbolId, int colIndex, int rowIndex, RectTransform symbolRect, GameManager gameManager)
    {
        // Toggle hide if clicking the exact same symbol position while visible
        if (gameObject.activeSelf && activeCol == colIndex && activeRow == rowIndex)
        {
            HideCard();
            return;
        }

        StopAutoCloseTimer();

        activeCol = colIndex;
        activeRow = rowIndex;
        activeSymbolId = symbolId;
        cachedGameManager = gameManager;

        // 1. Position Card based on Reel / Slot Column Index
        // Columns 0 & 1 (1st and 2nd slot): RIGHT side of symbol
        // Columns 2, 3, 4 (3rd, 4th, 5th slot): LEFT side of symbol
        if (rectTransform != null)
        {
            Vector3 symbolWorldPos = symbolRect != null ? symbolRect.position : transform.position;
            Vector3 localPos = transform.parent != null ? transform.parent.InverseTransformPoint(symbolWorldPos) : symbolWorldPos;

            float offsetDir = (colIndex < 2) ? Mathf.Abs(xSpacing) : -Mathf.Abs(xSpacing);
            rectTransform.localPosition = new Vector3(localPos.x + offsetDir, localPos.y + yOffset, localPos.z);
        }

        // 2. Change Sprite Based on Side
        if (cardBgImage != null)
        {
            Sprite targetSprite = (colIndex < 2)
                ? ResolveSideSprite(rightSideCardSprite, leftPointSprite)
                : ResolveSideSprite(leftSideCardSprite, rightPointSprite);
            if (targetSprite != null)
            {
                cardBgImage.sprite = targetSprite;
            }
        }

        // 3. Setup Info Text Content & TextMeshPro Alignment Settings
        SetupCardContent(symbolId, gameManager);

        gameObject.SetActive(true);

        // 4. Start 1.5s Auto Close Timer
        RestartAutoCloseTimer();
    }

    private IEnumerator AutoCloseTimer()
    {
        yield return waitAutoClose;
        HideCard();
    }

    private void RestartAutoCloseTimer()
    {
        StopAutoCloseTimer();
        autoCloseCoroutine = StartCoroutine(AutoCloseTimer());
    }

    private void StopAutoCloseTimer()
    {
        if (autoCloseCoroutine != null)
        {
            StopCoroutine(autoCloseCoroutine);
            autoCloseCoroutine = null;
        }
    }

    internal void RefreshCard(GameManager gameManager = null)
    {
        if (!gameObject.activeSelf || activeSymbolId < 0) return;
        if (gameManager != null) cachedGameManager = gameManager;
        SetupCardContent(activeSymbolId, cachedGameManager);

        // Reset auto close timer on refresh
        RestartAutoCloseTimer();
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

        string symbolName = symbolInfo != null ? symbolInfo.name : null;
        string symbolDescription = symbolInfo != null ? symbolInfo.description : null;
        GameConfig config = gameManager != null ? gameManager.gameConfig : null;

        bool isWild = (symbolInfo != null && symbolInfo.isWild) ||
                      (ContainsIgnoreCase(symbolName, "wild") && symbolId != 10);

        bool isFreeSpinScatter = (config != null && config.freeGameScatterSymbolIds != null && config.freeGameScatterSymbolIds.Contains(symbolId)) ||
                                 (ContainsIgnoreCase(symbolName, "scatter") && symbolId != 11);

        bool isPickBonus = (config != null && config.pickBonusTriggerSymbolIds != null && config.pickBonusTriggerSymbolIds.Contains(symbolId)) ||
                           ContainsIgnoreCase(symbolName, "bonus");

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
                payoutTextBuilder.Clear();
                int currentMatch = 5;

                for (int m = 0; m < symbolInfo.multipliers.Count; m++)
                {
                    if (m > 0)
                    {
                        payoutTextBuilder.Append('\n');
                    }

                    double payout = symbolInfo.multipliers[m] * betFactor;
                    payoutTextBuilder.Append("<color=#FFC700>X")
                        .Append(currentMatch)
                        .Append("</color>   ")
                        .Append(payout.ToString("0.###"));
                    currentMatch--;
                }

                infoText.text = payoutTextBuilder.ToString();
            }
            else
            {
                infoText.text = "";
            }
        }
    }

    private static bool ContainsIgnoreCase(string source, string value)
    {
        return !string.IsNullOrEmpty(source) && source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    internal void HideCard()
    {
        StopAutoCloseTimer();

        activeCol = -1;
        activeRow = -1;
        activeSymbolId = -1;

        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        StopAutoCloseTimer();
    }
}
