using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

internal class PickBonusController : MonoBehaviour
{
    [Header("Phase 1 - Tree Trunk Screen")]
    [SerializeField] private GameObject phase1Screen;
    [SerializeField] private List<Button> treeFlowerButtons = new List<Button>();
    [SerializeField] private List<ImageAnimation> treeFlowerAnimations = new List<ImageAnimation>();
    [SerializeField] private List<TMP_Text> treeFlowerPicksTexts = new List<TMP_Text>();
    [SerializeField] private TMP_Text phase1PicksPopupText;
    [SerializeField] private float phase1OpenAnimDelay = 0.6f;
    [SerializeField] private float phase1PostRevealDelay = 1.5f;

    [Header("Orientation")]
    [SerializeField] private OrientationChange orientationChange;

    [Header("Phase 2 - Grid Reveal Screen")]
    [SerializeField] private GameObject phase2Screen;
    [SerializeField] private List<Button> gridFlowerButtons = new List<Button>();
    [SerializeField] private List<ImageAnimation> gridFlowerOpenAnimations = new List<ImageAnimation>();
    [SerializeField] private List<Image> gridCellDarkOverlays = new List<Image>();
    [SerializeField] private Color openedDarkOverlayColor = new Color(0.25f, 0.25f, 0.28f, 0.15f);
    [SerializeField] private Sprite closedFlowerSprite;
    [SerializeField] private TMP_Text picksRemainingText;
    [SerializeField] private TMP_Text picksPlayedText;
    [SerializeField] private float gridOpenAnimDelay = 0.25f;
    [SerializeField] private float postAllRevealsDelay = 1.2f;
    [SerializeField] private float animalRevealSoundLeadTime = 0.3f;

    private const float ImageAnimationIdealFrameRate = 0.0416666679f;

    [Header("Animal On Flower Sprites")]
    [SerializeField] private Sprite bunnySprite;
    [SerializeField] private Sprite foxSprite;
    [SerializeField] private Sprite bullSprite;
    [SerializeField] private Sprite horseSprite;
    [SerializeField] private Sprite lionSprite;

    [Header("Phase 2 - Animal Combo Highlights (index 0 = 2-match, 1 = 3-match, etc.)")]
    [SerializeField] private List<GameObject> bunnyHighlights = new List<GameObject>();
    [SerializeField] private List<GameObject> foxHighlights = new List<GameObject>();
    [SerializeField] private List<GameObject> bullHighlights = new List<GameObject>();
    [SerializeField] private List<GameObject> horseHighlights = new List<GameObject>();
    [SerializeField] private List<GameObject> lionHighlights = new List<GameObject>();

    [Header("Phase 2 - Animal Combo Panels (Whole Banner Objects)")]
    [SerializeField] private Transform bunnyComboPanel;
    [SerializeField] private Transform foxComboPanel;
    [SerializeField] private Transform bullComboPanel;
    [SerializeField] private Transform horseComboPanel;
    [SerializeField] private Transform lionComboPanel;

    [Header("Phase 2 - End Combo Pulse Animation")]
    [SerializeField] private float comboPulseShrinkScale = 0.9f;
    [SerializeField] private float comboPulseExpandScale = 1.1f;
    [SerializeField] private float comboPulseStepDuration = 0.25f;

    [Header("Phase 2 - Portrait Grid Reveal Screen")]
    [SerializeField] private Phase2ViewRefs portraitPhase2 = new Phase2ViewRefs();

    [Serializable]
    private sealed class Phase2ViewRefs
    {
        [SerializeField] private GameObject screen;
        [SerializeField] private List<Button> gridFlowerButtons = new List<Button>();
        [SerializeField] private List<ImageAnimation> gridFlowerOpenAnimations = new List<ImageAnimation>();
        [SerializeField] private List<Image> gridCellDarkOverlays = new List<Image>();
        [SerializeField] private TMP_Text picksRemainingText;
        [SerializeField] private TMP_Text picksPlayedText;

        [Header("Animal Combo Highlights (index 0 = 2-match, 1 = 3-match, etc.)")]
        [SerializeField] private List<GameObject> bunnyHighlights = new List<GameObject>();
        [SerializeField] private List<GameObject> foxHighlights = new List<GameObject>();
        [SerializeField] private List<GameObject> bullHighlights = new List<GameObject>();
        [SerializeField] private List<GameObject> horseHighlights = new List<GameObject>();
        [SerializeField] private List<GameObject> lionHighlights = new List<GameObject>();

        [Header("Animal Combo Panels (Whole Banner Objects)")]
        [SerializeField] private Transform bunnyComboPanel;
        [SerializeField] private Transform foxComboPanel;
        [SerializeField] private Transform bullComboPanel;
        [SerializeField] private Transform horseComboPanel;
        [SerializeField] private Transform lionComboPanel;

        internal GameObject Screen => screen;
        internal List<Button> GridFlowerButtons => gridFlowerButtons;
        internal List<ImageAnimation> GridFlowerOpenAnimations => gridFlowerOpenAnimations;
        internal List<Image> GridCellDarkOverlays => gridCellDarkOverlays;
        internal TMP_Text PicksRemainingText => picksRemainingText;
        internal TMP_Text PicksPlayedText => picksPlayedText;
        internal List<GameObject> BunnyHighlights => bunnyHighlights;
        internal List<GameObject> FoxHighlights => foxHighlights;
        internal List<GameObject> BullHighlights => bullHighlights;
        internal List<GameObject> HorseHighlights => horseHighlights;
        internal List<GameObject> LionHighlights => lionHighlights;
        internal Transform BunnyComboPanel => bunnyComboPanel;
        internal Transform FoxComboPanel => foxComboPanel;
        internal Transform BullComboPanel => bullComboPanel;
        internal Transform HorseComboPanel => horseComboPanel;
        internal Transform LionComboPanel => lionComboPanel;
        internal List<Color> InitialDarkOverlayColors { get; } = new List<Color>();

        internal void SetReferences(
            GameObject screenObj,
            List<Button> flowerButtons,
            List<ImageAnimation> flowerOpenAnimations,
            List<Image> cellDarkOverlays,
            TMP_Text remainingText,
            TMP_Text playedText,
            List<GameObject> bunny,
            List<GameObject> fox,
            List<GameObject> bull,
            List<GameObject> horse,
            List<GameObject> lion,
            Transform bunnyPanel,
            Transform foxPanel,
            Transform bullPanel,
            Transform horsePanel,
            Transform lionPanel)
        {
            screen = screenObj;
            gridFlowerButtons = flowerButtons;
            gridFlowerOpenAnimations = flowerOpenAnimations;
            gridCellDarkOverlays = cellDarkOverlays;
            picksRemainingText = remainingText;
            picksPlayedText = playedText;
            bunnyHighlights = bunny;
            foxHighlights = fox;
            bullHighlights = bull;
            horseHighlights = horse;
            lionHighlights = lion;
            bunnyComboPanel = bunnyPanel;
            foxComboPanel = foxPanel;
            bullComboPanel = bullPanel;
            horseComboPanel = horsePanel;
            lionComboPanel = lionPanel;
        }
    }

    private static readonly int[] Phase1PickOptions = { 5, 8, 10, 12, 15 };

    // Hook for left/right animal combo banner highlighting (next step)
    internal event Action<string, int> OnAnimalRevealed;

    private Dictionary<string, int> runningAnimalCounts = new Dictionary<string, int>();
    private readonly Dictionary<Transform, Vector3> initialComboPanelScales = new Dictionary<Transform, Vector3>();
    private readonly List<Tween> comboPanelTweens = new List<Tween>();

    private bool phase1Picked;
    private int phase1AwardedPicks;
    private Action onPhase1PickedCallback;
    private Action onPhase1CompleteCallback;

    private readonly List<PickBonusRevealData> sortedReveals = new List<PickBonusRevealData>();
    private readonly List<int> phase1OtherPicks = new List<int>(4);
    private readonly HashSet<int> openedGridCells = new HashSet<int>();
    private readonly Phase2ViewRefs landscapePhase2 = new Phase2ViewRefs();
    private Phase2ViewRefs activePhase2;
    private Phase2ViewRefs ActivePhase2 => activePhase2 ?? landscapePhase2;
    private readonly List<int> remainingCellIndices = new List<int>();
    private readonly List<ImageAnimation> pendingRemainingAnims = new List<ImageAnimation>();
    private readonly Dictionary<ImageAnimation, Action<int>> activeAnimHandlers = new Dictionary<ImageAnimation, Action<int>>();
    private readonly List<Sprite> animalSpritePool = new List<Sprite>(5);
    private WaitForSeconds waitPhase1OpenAnim;
    private WaitForSeconds waitPhase1PostReveal;
    private WaitForSeconds waitGridOpenAnim;
    private WaitForSeconds waitPostAllReveals;
    private int currentRevealStep;
    private bool isPhase2Active;
    private bool isRevealingStep;
    private bool pendingAnimalRevealSound;
    private Action onPhase2CompleteCallback;

    private void Awake()
    {
        InitializeLandscapePhase2Refs();
        CacheWaitTimers();
        BindButtons();
        CacheDarkOverlayColors();
        CacheComboPanelScales();
        CacheAnimalSpritePool();
    }

    private void InitializeLandscapePhase2Refs()
    {
        landscapePhase2.SetReferences(
            phase2Screen,
            gridFlowerButtons,
            gridFlowerOpenAnimations,
            gridCellDarkOverlays,
            picksRemainingText,
            picksPlayedText,
            bunnyHighlights,
            foxHighlights,
            bullHighlights,
            horseHighlights,
            lionHighlights,
            bunnyComboPanel,
            foxComboPanel,
            bullComboPanel,
            horseComboPanel,
            lionComboPanel);
    }

    private void OnValidate()
    {
        CacheWaitTimers();
    }

    private void CacheAnimalSpritePool()
    {
        animalSpritePool.Clear();
        if (bunnySprite != null) animalSpritePool.Add(bunnySprite);
        if (foxSprite != null) animalSpritePool.Add(foxSprite);
        if (bullSprite != null) animalSpritePool.Add(bullSprite);
        if (horseSprite != null) animalSpritePool.Add(horseSprite);
        if (lionSprite != null) animalSpritePool.Add(lionSprite);
    }

    private void CacheWaitTimers()
    {
        waitPhase1OpenAnim = new WaitForSeconds(phase1OpenAnimDelay);
        waitPhase1PostReveal = new WaitForSeconds(phase1PostRevealDelay);
        waitGridOpenAnim = new WaitForSeconds(gridOpenAnimDelay);
        waitPostAllReveals = new WaitForSeconds(postAllRevealsDelay);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        CancelInvoke(nameof(PlayPendingAnimalRevealSound));
        pendingAnimalRevealSound = false;
        CleanupPendingAnimHandlers();
        StopComboPanelAnimations();
    }

    private void CacheComboPanelScales()
    {
        CacheComboPanelScalesForView(landscapePhase2);
        CacheComboPanelScalesForView(portraitPhase2);
    }

    private void CacheComboPanelScalesForView(Phase2ViewRefs view)
    {
        if (view == null) return;
        CacheComboPanelScale(view.BunnyComboPanel);
        CacheComboPanelScale(view.FoxComboPanel);
        CacheComboPanelScale(view.BullComboPanel);
        CacheComboPanelScale(view.HorseComboPanel);
        CacheComboPanelScale(view.LionComboPanel);
    }

    private void CacheComboPanelScale(Transform panel)
    {
        if (panel != null && !initialComboPanelScales.ContainsKey(panel))
        {
            initialComboPanelScales[panel] = panel.localScale;
        }
    }

    private void CacheDarkOverlayColors()
    {
        CacheDarkOverlayColorsForView(landscapePhase2);
        CacheDarkOverlayColorsForView(portraitPhase2);
    }

    private static void CacheDarkOverlayColorsForView(Phase2ViewRefs view)
    {
        if (view == null) return;
        view.InitialDarkOverlayColors.Clear();
        for (int i = 0; i < view.GridCellDarkOverlays.Count; i++)
        {
            view.InitialDarkOverlayColors.Add(view.GridCellDarkOverlays[i] != null ? view.GridCellDarkOverlays[i].color : Color.clear);
        }
    }

    private void BindButtons()
    {
        BindIndexedButtons(treeFlowerButtons, OnTreeFlowerClicked);
        BindIndexedButtons(landscapePhase2.GridFlowerButtons, OnGridFlowerClicked);
        if (portraitPhase2 != null)
        {
            BindIndexedButtons(portraitPhase2.GridFlowerButtons, OnGridFlowerClicked);
        }
    }

    private static void BindIndexedButtons(List<Button> buttons, Action<int> onClicked)
    {
        for (int i = 0; i < buttons.Count; i++)
        {
            int index = i;
            if (buttons[i] != null)
            {
                buttons[i].onClick.AddListener(() => onClicked(index));
            }
        }
    }

    #region Phase 1 - Tree Trunk

    internal void StartPhase1(int awardedPicks, Action onTreeFlowerPicked, Action onPhase1Complete)
    {
        StopAllCoroutines();
        CleanupPendingAnimHandlers();
        CacheWaitTimers();

        phase1AwardedPicks = awardedPicks;
        onPhase1PickedCallback = onTreeFlowerPicked;
        onPhase1CompleteCallback = onPhase1Complete;
        phase1Picked = false;
        isPhase2Active = false;

        if (landscapePhase2.Screen != null) landscapePhase2.Screen.SetActive(false);
        if (portraitPhase2 != null && portraitPhase2.Screen != null) portraitPhase2.Screen.SetActive(false);
        if (phase1PicksPopupText != null) phase1PicksPopupText.gameObject.SetActive(false);

        for (int i = 0; i < treeFlowerAnimations.Count; i++)
        {
            if (treeFlowerAnimations[i] != null)
            {
                treeFlowerAnimations[i].StopAnimation();
                if (treeFlowerAnimations[i].rendererDelegate != null
                    && treeFlowerAnimations[i].textureArray != null
                    && treeFlowerAnimations[i].textureArray.Count > 0)
                {
                    treeFlowerAnimations[i].RevertToInitialState();
                }
            }
        }

        for (int i = 0; i < treeFlowerButtons.Count; i++)
        {
            if (treeFlowerButtons[i] != null)
            {
                treeFlowerButtons[i].interactable = true;
                treeFlowerButtons[i].gameObject.SetActive(true);
            }
        }

        for (int i = 0; i < treeFlowerPicksTexts.Count; i++)
        {
            if (treeFlowerPicksTexts[i] != null)
            {
                treeFlowerPicksTexts[i].gameObject.SetActive(false);
            }
        }

        if (phase1Screen != null) phase1Screen.SetActive(true);
        gameObject.SetActive(true);
    }

    private void OnTreeFlowerClicked(int pickedIndex)
    {
        if (phase1Picked) return;
        phase1Picked = true;
        AudioManager.Instance?.PlayFlowerTap();

        foreach (var btn in treeFlowerButtons)
        {
            if (btn != null) btn.interactable = false;
        }

        onPhase1PickedCallback?.Invoke();
        StartCoroutine(Phase1RevealRoutine(pickedIndex));
    }

    private IEnumerator Phase1RevealRoutine(int pickedIndex)
    {
        ImageAnimation pickedAnim = (pickedIndex >= 0 && pickedIndex < treeFlowerAnimations.Count)
            ? treeFlowerAnimations[pickedIndex]
            : null;
        if (pickedAnim != null)
        {
            yield return PlayFlowerOpenAnimation(pickedAnim);
        }
        else if (phase1OpenAnimDelay > 0f)
        {
            yield return waitPhase1OpenAnim;
        }

        if (pickedIndex >= 0 && pickedIndex < treeFlowerPicksTexts.Count && treeFlowerPicksTexts[pickedIndex] != null)
        {
            treeFlowerPicksTexts[pickedIndex].text = phase1AwardedPicks.ToString();
            treeFlowerPicksTexts[pickedIndex].gameObject.SetActive(true);
        }

        if (phase1PicksPopupText != null)
        {
            phase1PicksPopupText.text = $"You won {phase1AwardedPicks} picks!";
            phase1PicksPopupText.gameObject.SetActive(true);
        }

        if (pickedAnim != null && phase1OpenAnimDelay > 0f)
        {
            yield return waitPhase1OpenAnim;
        }

        remainingCellIndices.Clear();
        for (int i = 0; i < treeFlowerButtons.Count; i++)
        {
            if (i != pickedIndex)
            {
                remainingCellIndices.Add(i);
            }
        }

        yield return PlayFlowerOpenAnimationsRoutine(remainingCellIndices, treeFlowerAnimations);

        PopulateOtherPhase1PickOptions(phase1AwardedPicks);
        int otherCount = phase1OtherPicks.Count;
        int otherIndex = 0;

        for (int i = 0; i < remainingCellIndices.Count; i++)
        {
            int index = remainingCellIndices[i];
            if (index < treeFlowerPicksTexts.Count && treeFlowerPicksTexts[index] != null && otherCount > 0)
            {
                int cosmeticValue = phase1OtherPicks[otherIndex % otherCount];
                otherIndex++;
                treeFlowerPicksTexts[index].text = cosmeticValue.ToString();
                treeFlowerPicksTexts[index].gameObject.SetActive(true);
            }
        }

        yield return waitPhase1PostReveal;

        onPhase1CompleteCallback?.Invoke();
    }

    private void PopulateOtherPhase1PickOptions(int awarded)
    {
        phase1OtherPicks.Clear();
        for (int i = 0; i < Phase1PickOptions.Length; i++)
        {
            int option = Phase1PickOptions[i];
            if (option != awarded)
            {
                phase1OtherPicks.Add(option);
            }
        }

        if (phase1OtherPicks.Count >= 2)
        {
            int first = phase1OtherPicks[0];
            int last = phase1OtherPicks[phase1OtherPicks.Count - 1];
            phase1OtherPicks.Clear();
            phase1OtherPicks.Add(first);
            phase1OtherPicks.Add(last);
        }
        else
        {
            phase1OtherPicks.Clear();
            phase1OtherPicks.Add(Mathf.Max(1, awarded + 2));
            phase1OtherPicks.Add(Mathf.Max(1, awarded - 2));
        }
    }

    #endregion

    #region Phase 2 - Grid Reveal

    internal void StartPhase2(PickBonusResultData completionData, Action onPhase2Complete)
    {
        StopAllCoroutines();
        CancelInvoke(nameof(PlayPendingAnimalRevealSound));
        pendingAnimalRevealSound = false;
        CleanupPendingAnimHandlers();
        onPhase2CompleteCallback = onPhase2Complete;
        currentRevealStep = 0;
        isRevealingStep = false;
        isPhase2Active = true;
        runningAnimalCounts.Clear();
        openedGridCells.Clear();

        bool usePortrait = orientationChange != null
            && orientationChange.CurrentMode == OrientationChange.OrientationMode.MobilePortrait;
        activePhase2 = usePortrait ? portraitPhase2 : landscapePhase2;
        Phase2ViewRefs inactivePhase2 = usePortrait ? landscapePhase2 : portraitPhase2;

        if (phase1Screen != null) phase1Screen.SetActive(false);
        if (inactivePhase2 != null && inactivePhase2.Screen != null) inactivePhase2.Screen.SetActive(false);
        if (ActivePhase2.Screen != null) ActivePhase2.Screen.SetActive(true);

        sortedReveals.Clear();
        if (completionData != null && completionData.revealed != null)
        {
            sortedReveals.AddRange(completionData.revealed);
            sortedReveals.Sort((a, b) => a.index.CompareTo(b.index));
        }

        List<Button> buttons = ActivePhase2.GridFlowerButtons;
        List<ImageAnimation> openAnims = ActivePhase2.GridFlowerOpenAnimations;
        List<Image> darkOverlays = ActivePhase2.GridCellDarkOverlays;
        List<Color> initialOverlayColors = ActivePhase2.InitialDarkOverlayColors;

        for (int i = 0; i < buttons.Count; i++)
        {
            if (i < openAnims.Count && openAnims[i] != null)
            {
                openAnims[i].StopAnimation();
            }

            if (i < darkOverlays.Count && darkOverlays[i] != null && i < initialOverlayColors.Count)
            {
                darkOverlays[i].color = initialOverlayColors[i];
            }

            if (buttons[i] != null)
            {
                buttons[i].interactable = true;
                buttons[i].gameObject.SetActive(true);

                Image cellImage = GetCellImage(i);
                if (cellImage != null && closedFlowerSprite != null)
                {
                    cellImage.sprite = closedFlowerSprite;
                }
            }
        }

        UpdatePhase2Counters();
        HideAllAnimalHighlights();
        StopComboPanelAnimations();
        gameObject.SetActive(true);
    }

    private void OnGridFlowerClicked(int clickedIndex)
    {
        if (!isPhase2Active || isRevealingStep) return;
        if (currentRevealStep >= sortedReveals.Count) return;
        if (clickedIndex < 0 || clickedIndex >= ActivePhase2.GridFlowerButtons.Count) return;
        if (openedGridCells.Contains(clickedIndex)) return;

        AudioManager.Instance?.PlayFlowerTap();
        StartCoroutine(RevealNextGridEntryRoutine(clickedIndex));
    }

    private IEnumerator RevealNextGridEntryRoutine(int cellIndex)
    {
        isRevealingStep = true;
        openedGridCells.Add(cellIndex);

        PickBonusRevealData entry = sortedReveals[currentRevealStep];
        currentRevealStep++;
        UpdatePhase2Counters();

        List<Button> buttons = ActivePhase2.GridFlowerButtons;
        List<Image> darkOverlays = ActivePhase2.GridCellDarkOverlays;
        List<ImageAnimation> openAnims = ActivePhase2.GridFlowerOpenAnimations;

        if (cellIndex >= 0 && cellIndex < buttons.Count && buttons[cellIndex] != null)
        {
            buttons[cellIndex].interactable = false;
        }

        if (cellIndex >= 0 && cellIndex < darkOverlays.Count && darkOverlays[cellIndex] != null)
        {
            darkOverlays[cellIndex].color = openedDarkOverlayColor;
        }

        ImageAnimation cellAnim = (cellIndex >= 0 && cellIndex < openAnims.Count)
            ? openAnims[cellIndex]
            : null;
        bool revealSoundPlayed = false;
        CancelInvoke(nameof(PlayPendingAnimalRevealSound));
        pendingAnimalRevealSound = false;

        float animDuration = GetFlowerAnimationDuration(cellAnim);
        if (animalRevealSoundLeadTime > 0f && animDuration > 0f)
        {
            float soundDelay = Mathf.Max(0f, animDuration - animalRevealSoundLeadTime);
            if (soundDelay <= 0f)
            {
                AudioManager.Instance?.PlayPickBonusAnimalReveal();
                revealSoundPlayed = true;
            }
            else
            {
                pendingAnimalRevealSound = true;
                Invoke(nameof(PlayPendingAnimalRevealSound), soundDelay);
            }
        }

        if (cellAnim != null)
        {
            yield return PlayFlowerOpenAnimation(cellAnim);
        }
        else
        {
            yield return waitGridOpenAnim;
        }

        CancelInvoke(nameof(PlayPendingAnimalRevealSound));
        if (!revealSoundPlayed && (animalRevealSoundLeadTime <= 0f || pendingAnimalRevealSound))
        {
            pendingAnimalRevealSound = false;
            AudioManager.Instance?.PlayPickBonusAnimalReveal();
        }

        Image cellImage = GetCellImage(cellIndex);
        Sprite animalSprite = GetAnimalSprite(entry.animalId);
        if (cellImage != null && animalSprite != null)
        {
            cellImage.sprite = animalSprite;
        }

        if (!string.IsNullOrEmpty(entry.animalId))
        {
            runningAnimalCounts.TryGetValue(entry.animalId, out int count);
            count++;
            runningAnimalCounts[entry.animalId] = count;
            UpdateAnimalHighlight(entry.animalId, count);
            OnAnimalRevealed?.Invoke(entry.animalId, count);
        }

        isRevealingStep = false;

        if (currentRevealStep >= sortedReveals.Count)
        {
            isPhase2Active = false;
            foreach (var btn in buttons)
            {
                if (btn != null) btn.interactable = false;
            }

            AnimateValidComboPanels();
            yield return RevealRemainingGridCellsRoutine();
            yield return waitPostAllReveals;
            onPhase2CompleteCallback?.Invoke();
        }
    }

    private float GetFlowerAnimationDuration(ImageAnimation anim)
    {
        if (anim == null || anim.textureArray == null || anim.textureArray.Count == 0 || anim.AnimationSpeed <= 0f)
        {
            return gridOpenAnimDelay;
        }

        float frameDelay = ImageAnimationIdealFrameRate * anim.textureArray.Count / anim.AnimationSpeed;
        return frameDelay * anim.textureArray.Count;
    }

    private void PlayPendingAnimalRevealSound()
    {
        if (!pendingAnimalRevealSound) return;
        pendingAnimalRevealSound = false;
        AudioManager.Instance?.PlayPickBonusAnimalReveal();
    }

    private IEnumerator PlayFlowerOpenAnimation(ImageAnimation anim)
    {
        bool loopCompleted = false;
        RegisterAnimationCompletion(anim, _ => loopCompleted = true);
        anim.StartAnimation();

        if (anim.currentAnimationState == ImageAnimation.ImageState.PLAYING)
        {
            yield return new WaitUntil(() => loopCompleted || anim.currentAnimationState == ImageAnimation.ImageState.NONE);
        }

        UnregisterAnimationCompletion(anim);

        if (anim.currentAnimationState != ImageAnimation.ImageState.NONE)
        {
            anim.StopAnimation();
        }
    }

    private IEnumerator RevealRemainingGridCellsRoutine()
    {
        remainingCellIndices.Clear();
        List<Button> buttons = ActivePhase2.GridFlowerButtons;
        List<ImageAnimation> openAnims = ActivePhase2.GridFlowerOpenAnimations;

        for (int i = 0; i < buttons.Count; i++)
        {
            if (!openedGridCells.Contains(i))
            {
                remainingCellIndices.Add(i);
            }
        }

        if (remainingCellIndices.Count == 0)
        {
            yield break;
        }

        AudioManager.Instance?.PlayPickBonusAllReveal();
        yield return PlayFlowerOpenAnimationsRoutine(remainingCellIndices, openAnims);

        for (int i = 0; i < remainingCellIndices.Count; i++)
        {
            int cellIndex = remainingCellIndices[i];
            Image cellImage = GetCellImage(cellIndex);
            Sprite randomAnimalSprite = GetRandomAnimalSprite();
            if (cellImage != null && randomAnimalSprite != null)
            {
                cellImage.sprite = randomAnimalSprite;
            }
        }
    }

    private IEnumerator PlayFlowerOpenAnimationsRoutine(List<int> cellIndices, List<ImageAnimation> animations)
    {
        pendingRemainingAnims.Clear();
        if (cellIndices == null || animations == null || cellIndices.Count == 0)
        {
            yield break;
        }

        for (int i = 0; i < cellIndices.Count; i++)
        {
            int cellIndex = cellIndices[i];
            ImageAnimation anim = (cellIndex >= 0 && cellIndex < animations.Count) ? animations[cellIndex] : null;
            if (anim == null) continue;

            pendingRemainingAnims.Add(anim);
            RegisterAnimationCompletion(anim, _ =>
            {
                UnregisterAnimationCompletion(anim);
                pendingRemainingAnims.Remove(anim);
            });
            anim.StartAnimation();

            if (anim.currentAnimationState != ImageAnimation.ImageState.PLAYING)
            {
                UnregisterAnimationCompletion(anim);
                pendingRemainingAnims.Remove(anim);
            }
        }

        if (pendingRemainingAnims.Count > 0)
        {
            yield return new WaitUntil(AreAllRemainingAnimationsFinished);
        }

        for (int i = 0; i < cellIndices.Count; i++)
        {
            int cellIndex = cellIndices[i];
            ImageAnimation anim = (cellIndex >= 0 && cellIndex < animations.Count) ? animations[cellIndex] : null;
            if (anim == null) continue;

            UnregisterAnimationCompletion(anim);
            if (anim.currentAnimationState != ImageAnimation.ImageState.NONE)
            {
                anim.StopAnimation();
            }
        }
    }

    private bool AreAllRemainingAnimationsFinished()
    {
        for (int i = 0; i < pendingRemainingAnims.Count; i++)
        {
            ImageAnimation anim = pendingRemainingAnims[i];
            if (anim != null && anim.currentAnimationState == ImageAnimation.ImageState.PLAYING)
            {
                return false;
            }
        }

        return true;
    }

    private void RegisterAnimationCompletion(ImageAnimation anim, Action<int> handler)
    {
        if (anim == null || handler == null) return;

        UnregisterAnimationCompletion(anim);
        activeAnimHandlers[anim] = handler;
        anim.onLoopComplete += handler;
    }

    private void UnregisterAnimationCompletion(ImageAnimation anim)
    {
        if (anim == null) return;

        if (activeAnimHandlers.TryGetValue(anim, out Action<int> handler))
        {
            anim.onLoopComplete -= handler;
            activeAnimHandlers.Remove(anim);
        }
    }

    private void CleanupPendingAnimHandlers()
    {
        foreach (var kvp in activeAnimHandlers)
        {
            if (kvp.Key != null)
            {
                kvp.Key.onLoopComplete -= kvp.Value;
            }
        }

        activeAnimHandlers.Clear();
        pendingRemainingAnims.Clear();
    }

    private Sprite GetRandomAnimalSprite()
    {
        if (animalSpritePool.Count == 0) return null;
        return animalSpritePool[UnityEngine.Random.Range(0, animalSpritePool.Count)];
    }

    private Image GetCellImage(int cellIndex)
    {
        List<ImageAnimation> openAnims = ActivePhase2.GridFlowerOpenAnimations;
        List<Button> buttons = ActivePhase2.GridFlowerButtons;

        if (cellIndex >= 0 && cellIndex < openAnims.Count && openAnims[cellIndex] != null && openAnims[cellIndex].rendererDelegate != null)
        {
            return openAnims[cellIndex].rendererDelegate;
        }

        if (cellIndex >= 0 && cellIndex < buttons.Count && buttons[cellIndex] != null)
        {
            return buttons[cellIndex].image;
        }

        return null;
    }

    private Sprite GetAnimalSprite(string animalId)
    {
        if (string.IsNullOrEmpty(animalId)) return null;

        if (string.Equals(animalId, "rabbit", StringComparison.OrdinalIgnoreCase)) return bunnySprite;
        if (string.Equals(animalId, "fox", StringComparison.OrdinalIgnoreCase)) return foxSprite;
        if (string.Equals(animalId, "buffalo", StringComparison.OrdinalIgnoreCase)) return bullSprite;
        if (string.Equals(animalId, "horse", StringComparison.OrdinalIgnoreCase)) return horseSprite;
        if (string.Equals(animalId, "lion", StringComparison.OrdinalIgnoreCase)) return lionSprite;
        return null;
    }

    private void UpdatePhase2Counters()
    {
        int remaining = Mathf.Max(0, sortedReveals.Count - currentRevealStep);
        if (ActivePhase2.PicksRemainingText != null) ActivePhase2.PicksRemainingText.text = remaining.ToString();
        if (ActivePhase2.PicksPlayedText != null) ActivePhase2.PicksPlayedText.text = currentRevealStep.ToString();
    }

    private void HideAllAnimalHighlights()
    {
        SetHighlightListActive(ActivePhase2.BunnyHighlights, -1);
        SetHighlightListActive(ActivePhase2.FoxHighlights, -1);
        SetHighlightListActive(ActivePhase2.BullHighlights, -1);
        SetHighlightListActive(ActivePhase2.HorseHighlights, -1);
        SetHighlightListActive(ActivePhase2.LionHighlights, -1);
    }

    private void UpdateAnimalHighlight(string animalId, int count)
    {
        List<GameObject> highlights = GetAnimalHighlightList(animalId);
        if (highlights == null || highlights.Count == 0) return;

        int targetIndex = count >= 2 ? Mathf.Min(count - 2, highlights.Count - 1) : -1;
        SetHighlightListActive(highlights, targetIndex);
    }

    private static void SetHighlightListActive(List<GameObject> highlights, int activeIndex)
    {
        for (int i = 0; i < highlights.Count; i++)
        {
            if (highlights[i] != null)
            {
                highlights[i].SetActive(i == activeIndex);
            }
        }
    }

    private List<GameObject> GetAnimalHighlightList(string animalId)
    {
        if (string.IsNullOrEmpty(animalId)) return null;

        if (string.Equals(animalId, "rabbit", StringComparison.OrdinalIgnoreCase)) return ActivePhase2.BunnyHighlights;
        if (string.Equals(animalId, "fox", StringComparison.OrdinalIgnoreCase)) return ActivePhase2.FoxHighlights;
        if (string.Equals(animalId, "buffalo", StringComparison.OrdinalIgnoreCase)) return ActivePhase2.BullHighlights;
        if (string.Equals(animalId, "horse", StringComparison.OrdinalIgnoreCase)) return ActivePhase2.HorseHighlights;
        if (string.Equals(animalId, "lion", StringComparison.OrdinalIgnoreCase)) return ActivePhase2.LionHighlights;
        return null;
    }

    private void AnimateValidComboPanels()
    {
        StopComboPanelAnimations();

        TryAnimateComboPanel(ActivePhase2.BunnyHighlights, ActivePhase2.BunnyComboPanel);
        TryAnimateComboPanel(ActivePhase2.FoxHighlights, ActivePhase2.FoxComboPanel);
        TryAnimateComboPanel(ActivePhase2.BullHighlights, ActivePhase2.BullComboPanel);
        TryAnimateComboPanel(ActivePhase2.HorseHighlights, ActivePhase2.HorseComboPanel);
        TryAnimateComboPanel(ActivePhase2.LionHighlights, ActivePhase2.LionComboPanel);
    }

    private void TryAnimateComboPanel(List<GameObject> highlights, Transform panel)
    {
        if (panel == null || !HasActiveHighlight(highlights)) return;

        if (!initialComboPanelScales.TryGetValue(panel, out Vector3 baseScale))
        {
            baseScale = panel.localScale;
            initialComboPanelScales[panel] = baseScale;
        }

        panel.DOKill();
        panel.localScale = baseScale;

        Sequence pulseSeq = DOTween.Sequence();
        pulseSeq.Append(panel.DOScale(baseScale * comboPulseShrinkScale, comboPulseStepDuration).SetEase(Ease.InOutSine));
        pulseSeq.Append(panel.DOScale(baseScale * comboPulseExpandScale, comboPulseStepDuration).SetEase(Ease.InOutSine));
        pulseSeq.Append(panel.DOScale(baseScale, comboPulseStepDuration).SetEase(Ease.InOutSine));
        pulseSeq.SetLoops(-1, LoopType.Restart);
        comboPanelTweens.Add(pulseSeq);
    }

    private static bool HasActiveHighlight(List<GameObject> highlights)
    {
        if (highlights == null) return false;
        for (int i = 0; i < highlights.Count; i++)
        {
            if (highlights[i] != null && highlights[i].activeSelf)
            {
                return true;
            }
        }
        return false;
    }

    private void StopComboPanelAnimations()
    {
        for (int i = 0; i < comboPanelTweens.Count; i++)
        {
            if (comboPanelTweens[i] != null && comboPanelTweens[i].IsActive())
            {
                comboPanelTweens[i].Kill();
            }
        }
        comboPanelTweens.Clear();

        foreach (var kvp in initialComboPanelScales)
        {
            if (kvp.Key != null)
            {
                kvp.Key.DOKill();
                kvp.Key.localScale = kvp.Value;
            }
        }
    }

    #endregion
}
