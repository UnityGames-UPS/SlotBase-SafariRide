using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] internal SocketIOManager socketManager;
    [SerializeField] internal UIManager uiManager;
    [SerializeField] private PopupManager popupManager;
    [SerializeField] private SlotView slotView;

    [Header("Spin Settings")]
    [SerializeField] private float normalSpinDuration = 3.5f;
    [SerializeField] private float turboSpinDuration = 2.0f;
    [SerializeField] private float quickSpinCycleDuration = 0.8f;

    [Header("Win Settings")]
    [SerializeField] private double bigWinMultiplierThreshold = 500.0;
    public double BigWinMultiplierThreshold => bigWinMultiplierThreshold;

    internal GameConfig gameConfig;
    internal PlayerData playerData;
    internal SpinResult lastResult;

    internal GameState currentState;
    internal SpinSpeed currentSpinSpeed;

    internal int currentBetIndex;
    internal double currentBetAmount;

    internal bool isAutoPlaying;
    internal int autoPlayTotalRounds;
    internal int autoPlayRemainingRounds;
    internal bool wasAutoPlayingBeforeFreeSpins;
    internal int savedAutoPlayRemainingRounds;
    internal int savedAutoPlayTotalRounds;

    internal bool isInFreeSpins;
    internal int freeSpinsRemaining;
    internal int freeSpinsUsed;
    internal int freeSpinsTotalAwarded;
    internal double freeSpinsAccumulatedWin;
    internal bool waitingForFreeSpinStart;
    internal bool isExitingFreeSpins;

    internal bool isInPickBonus;
    internal PickBonusResultData pendingPickBonusCompletion;

    internal bool isInitialized;
    internal bool initializationFailed;

    private Coroutine spinCoroutine;
    private bool stopRequested;
    private bool waitingForSpecialWin = false;
    private double freeSpinsFrozenBalance;
    private double freeSpinsPendingBalance;
    private bool hasFreeSpinsPendingBalance;
    private bool accumulatedCurrentFreeSpinWin;
    private double pickBonusPendingBalance;
    private bool hasPickBonusPendingBalance;

    #region Initialization

    private void Start()
    {
        currentState = GameState.Initializing;
        currentSpinSpeed = SpinSpeed.Normal;
        waitingForFreeSpinStart = false;
        isExitingFreeSpins = false;
        freeSpinsTotalAwarded = 0;
        isInPickBonus = false;
        pendingPickBonusCompletion = null;
        pickBonusPendingBalance = 0;
        hasPickBonusPendingBalance = false;
        isInitialized = false;
        initializationFailed = false;
    }

    internal void OnInitDataReceived(GameConfig config, PlayerData player, List<List<int>> initialMatrix)
    {
        gameConfig = config;
        playerData = player;
        currentBetIndex = playerData.currentBetIndex;
        UpdateBetAmount();

        if (initialMatrix != null && slotView != null)
        {
            slotView.SetInitialMatrix(initialMatrix);
        }

        isInitialized = true;
        currentState = GameState.Idle;

        uiManager.OnGameInitialized();
    }

    #endregion

    #region Bet Management

    internal void IncreaseBet()
    {
        if (currentState != GameState.Idle || isAutoPlaying || isInFreeSpins || isExitingFreeSpins) return;
        if (gameConfig == null || gameConfig.availableBets == null || gameConfig.availableBets.Count == 0) return;

        int maxIndex = gameConfig.availableBets.Count - 1;
        int nextIndex = currentBetIndex + 1;
        if (nextIndex > maxIndex)
        {
            nextIndex = 0;
        }

        if (nextIndex == maxIndex)
        {
            AudioManager.Instance?.PlayMaxBetReached();
        }
        else
        {
            AudioManager.Instance?.PlayBetPlusMinus();
        }

        SetBetIndex(nextIndex);
    }

    internal void DecreaseBet()
    {
        if (currentState != GameState.Idle || isAutoPlaying || isInFreeSpins || isExitingFreeSpins) return;
        if (gameConfig == null || gameConfig.availableBets == null || gameConfig.availableBets.Count == 0) return;

        int maxIndex = gameConfig.availableBets.Count - 1;
        int nextIndex = currentBetIndex - 1;
        if (nextIndex < 0)
        {
            nextIndex = maxIndex;
        }

        if (nextIndex == maxIndex)
        {
            AudioManager.Instance?.PlayMaxBetReached();
        }
        else
        {
            AudioManager.Instance?.PlayBetPlusMinus();
        }

        SetBetIndex(nextIndex);
    }

    internal void SetBetIndex(int index)
    {
        currentBetIndex = index;
        UpdateBetAmount();
        uiManager.UpdateBetDisplay();
        if (slotView != null) slotView.OnBetChanged();
    }

    private void UpdateBetAmount()
    {
        currentBetAmount = gameConfig.availableBets[currentBetIndex];
    }

    #endregion

    #region Spin Control
    
    internal void RequestSpin()
    {
        if (waitingForFreeSpinStart || isExitingFreeSpins || isInPickBonus) return;

        if (currentState != GameState.Idle) return;
        if (!socketManager.isConnected) return;

        double totalPay = GetTotalPay();
        if (!isInFreeSpins && playerData.balance < totalPay)
        {
            if (popupManager != null)
            {
                popupManager.ShowInsufficientFundsError();
            }
            return;
        }

        StartSpin();
    }

    internal void RequestStop()
    {
        if (currentState == GameState.Spinning)
        {
            if (isAutoPlaying)
            {
                StopAutoPlay();
            }
            else if (!isInFreeSpins)
            {
                stopRequested = true;
                uiManager.DisableSpinButtonDuringStop();
            }
        }
    }

    private void StartSpin()
    {
        if (lastResult != null)
        {
            ProcessSpinResult();
        }

        lastResult = null;
        accumulatedCurrentFreeSpinWin = false;
        currentState = GameState.Spinning;
        stopRequested = false;

        // Deduct total pay from balance on spin start (except in free spins)
        if (!isInFreeSpins)
        {
            playerData.balance -= GetTotalPay();
            if (playerData.balance < 0) playerData.balance = 0;
        }

        uiManager.OnSpinStarted();

        if (slotView != null)
        {
            slotView.StartSpin();
        }

        socketManager.SendSpinRequest(currentBetIndex, isInFreeSpins);

        if (spinCoroutine != null)
            StopCoroutine(spinCoroutine);
        spinCoroutine = StartCoroutine(SpinRoutine());
    }

    private IEnumerator SpinRoutine()
    {
        float spinDuration = GetSpinDuration();
        float elapsed = 0f;

        while (elapsed < spinDuration && !stopRequested)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        // Player pressed Stop manually — hold for 0.5s so the reels keep
        // spinning briefly before snapping, giving clear visual feedback.
        if (stopRequested)
        {
            yield return new WaitForSeconds(0.5f);
        }

        float waitTimeout = 30f;
        float waitElapsed = 0f;
        while (lastResult == null)
        {
            waitElapsed += Time.deltaTime;
            if (waitElapsed > waitTimeout)
            {
                Debug.LogError("[GameManager] Spin result timeout (30s) — aborting spin.");
                if (popupManager != null)
                {
                    popupManager.ShowServerError("Spin timed out. Please check your connection.");
                }
                currentState = GameState.Idle;
                uiManager?.OnSpinCompleted();
                slotView?.KillAllTweens();
                yield break;
            }
            yield return null;
        }

        currentState = GameState.Stopping;

        if (slotView != null && lastResult.resultMatrix != null)
        {
            if (currentSpinSpeed == SpinSpeed.QuickSpin || stopRequested)
            {
                slotView.QuickStop(lastResult.resultMatrix);

                // Wait for the snap animation to settle before processing result
                float quickStopWaitTime = 0.5f;
                yield return new WaitForSeconds(quickStopWaitTime);

                HandleReelsStopped();
            }
            else
            {
                slotView.StopSpin(lastResult.resultMatrix, HandleReelsStopped);
            }
        }
        else
        {
            HandleReelsStopped();
        }
    }

    private void HandleReelsStopped()
    {
        if (lastResult != null && lastResult.wildCoinMysteryData != null && lastResult.wildCoinMysteryData.triggered && slotView != null)
        {
            slotView.PlayMysteryCoinAnimation(lastResult.wildCoinMysteryData, OnReelsStoppedComplete);
        }
        else
        {
            OnReelsStoppedComplete();
        }
    }

    private void OnReelsStoppedComplete()
    {
        if (lastResult != null)
        {
            double reelStopBalance;
            if (isInFreeSpins)
            {
                RecordFreeSpinResult(lastResult);
                reelStopBalance = freeSpinsFrozenBalance;
            }
            else
            {
                reelStopBalance = lastResult.playerData != null ? lastResult.playerData.balance : 0;
                if (lastResult.pickBonusData != null && lastResult.pickBonusData.triggered && lastResult.pickBonusData.isOver)
                {
                    double bonusWin = lastResult.pickBonusData.pickWinCash > 0
                        ? lastResult.pickBonusData.pickWinCash
                        : lastResult.pickBonusData.totalBonusWin;
                    reelStopBalance = System.Math.Max(0, reelStopBalance - bonusWin);
                }
            }

            playerData = new PlayerData
            {
                balance = reelStopBalance,
                currentBetIndex = lastResult.playerData != null ? lastResult.playerData.currentBetIndex : currentBetIndex
            };
        }

        if (lastResult != null && lastResult.winAmount > 0)
        {
            if (IsBigWinResult(lastResult))
            {
                uiManager.DisableControlsDuringWinAnimation();
                currentState = GameState.Idle;
                slotView.ShowWinLineAnimation(lastResult.winLines, OnWinAnimationComplete);
                StartCoroutine(TriggerWinPopupWithDelay(1.5f, lastResult));
            }
            else
            {
                // For normal wins, trigger UI update immediately and enable controls
                uiManager.OnSpinStopping(lastResult);
                uiManager.EnableControlsAfterWinAnimation();
                uiManager.OnSpinCompleted(lastResult);
                currentState = GameState.Idle;
                slotView.ShowWinLineAnimation(lastResult.winLines, OnWinAnimationComplete);
            }
        }
        else
        {
            uiManager.OnSpinStopping(lastResult);
            currentState = GameState.Idle;
            OnWinAnimationComplete();
        }
    }

    private bool IsBigWinResult(SpinResult result)
    {
        if (result == null || bigWinMultiplierThreshold <= 0) return false;

        double effectiveWin = (result.pickBonusData != null && result.pickBonusData.triggered)
            ? UIManager.SumWinLines(result.winLines)
            : result.winAmount;
        double totalPay = GetTotalPay();
        double multiplier = totalPay > 0 ? (effectiveWin / totalPay) : 0;
        return multiplier >= bigWinMultiplierThreshold;
    }

    private IEnumerator TriggerWinPopupWithDelay(float delay, SpinResult result)
    {
        if (!IsBigWinResult(result))
        {
            waitingForSpecialWin = false;
            yield break;
        }

        waitingForSpecialWin = true;

        yield return new WaitForSeconds(delay);

        if (lastResult == result && IsBigWinResult(result))
        {
            uiManager.TriggerBigWinPopup(result, () =>
            {
                waitingForSpecialWin = false;
            });
        }
        else
        {
            waitingForSpecialWin = false;
        }
    }

    private void OnWinAnimationComplete()
    {
        if (IsBigWinResult(lastResult))
        {
            uiManager.OnSpinStopping(lastResult);
        }

        StartCoroutine(ProcessSpecialFeaturesAfterWin());
    }

    private IEnumerator ProcessSpecialFeaturesAfterWin()
    {
        // Wait for special win popup to finish before starting special features
        while (waitingForSpecialWin || uiManager.IsSpecialWinActive)
        {
            yield return null;
        }

        if (lastResult != null && lastResult.pickBonusData != null && lastResult.pickBonusData.triggered)
        {
            yield return StartCoroutine(DelayPickBonusTriggerResult());
            yield break;
        }

        if (lastResult != null && lastResult.freeSpinData != null && lastResult.freeSpinData.isTriggered && !isInFreeSpins)
        {
            yield return StartCoroutine(DelayScatterTriggerResult());
            yield break;
        }

        if (isInFreeSpins && lastResult != null)
        {
            int deltaSpins = lastResult.serverTotalSpins - freeSpinsTotalAwarded;
            bool retriggered = (lastResult.freeSpinData != null && lastResult.freeSpinData.isTriggered) || deltaSpins > 0;
            if (retriggered && deltaSpins > 0)
            {
                yield return StartCoroutine(DelayScatterRetriggerResult(deltaSpins));
                yield break;
            }
        }

        ResumeAfterSpecialFeature();
    }

    private void ResumeAfterSpecialFeature()
    {
        if (isAutoPlaying || isInFreeSpins)
        {
            StartCoroutine(DelayBeforeNextRound());
        }
        else
        {
            ProcessSpinResult();
        }
    }

    private IEnumerator DelayScatterTriggerResult()
    {
        // Play special feature trigger sound AFTER all reels have stopped
        AudioManager.Instance?.PlayFeatureTriggerLoop();

        // Start scatter animations together AFTER all reels have stopped
        // Using 4 loops to match the 6-second delay (4 * 1.5s = 6s)
        slotView.AnimateAllScatters(4);

        // Wait for scatter hit animations to play
        yield return new WaitForSeconds(3.5f);
        AudioManager.Instance?.StopFeatureTriggerLoop();
        slotView.KillWinTweens();
        ProcessSpinResult();
    }

    private IEnumerator DelayScatterRetriggerResult(int additionalSpins)
    {
        AudioManager.Instance?.PlayFeatureTriggerLoop();
        if (slotView != null)
        {
            slotView.AnimateAllScatters(4);
        }

        yield return new WaitForSeconds(2.5f);
        AudioManager.Instance?.StopFeatureTriggerLoop();

        freeSpinsTotalAwarded += additionalSpins;
        if (lastResult != null)
        {
            if (lastResult.serverTotalSpins > freeSpinsTotalAwarded)
            {
                freeSpinsTotalAwarded = lastResult.serverTotalSpins;
            }
            if (lastResult.freeSpinData != null)
            {
                lastResult.freeSpinData.isTriggered = false;
            }
        }

        bool popupDone = false;
        uiManager.OnFreeSpinsRetriggered(additionalSpins, freeSpinsUsed, freeSpinsTotalAwarded, () =>
        {
            popupDone = true;
        });

        yield return new WaitUntil(() => popupDone);
        if (slotView != null)
        {
            slotView.KillWinTweens();
        }
        ResumeAfterSpecialFeature();
    }

    internal void RequestPickBonusCompletionSpin()
    {
        if (!isInPickBonus || socketManager == null || !socketManager.isConnected) return;

        pendingPickBonusCompletion = null;
        socketManager.SendSpinRequest(currentBetIndex, isInFreeSpins);
    }

    private IEnumerator DelayPickBonusTriggerResult()
    {
        isInPickBonus = true;
        currentState = GameState.PickBonusMode;
        pendingPickBonusCompletion = null;

        AudioManager.Instance?.PlayFeatureTriggerLoop();

        if (slotView != null)
        {
            slotView.AnimatePickBonusWin();
        }

        yield return new WaitForSeconds(1.5f);

        uiManager.TriggerPickBonus(lastResult.pickBonusData, CompletePickBonus);
    }

    internal void CompletePickBonus()
    {
        if (!isInPickBonus) return;

        isInPickBonus = false;
        pendingPickBonusCompletion = null;
        pickBonusPendingBalance = 0;
        hasPickBonusPendingBalance = false;
        if (lastResult != null && lastResult.pickBonusData != null)
        {
            lastResult.pickBonusData.triggered = false;
        }
        if (slotView != null)
        {
            slotView.KillWinTweens();
        }
        ResumeAfterSpecialFeature();
    }

    private IEnumerator DelayBeforeNextRound()
    {
        float delayTime = currentSpinSpeed == SpinSpeed.QuickSpin ? 0.3f : 0.5f;
        yield return new WaitForSeconds(delayTime);

        // Wait for special win popup using the flag and active state
        while (waitingForSpecialWin || uiManager.IsSpecialWinActive)
        {
            yield return null;
        }

        ProcessSpinResult();
    }

    private float GetSpinDuration()
    {
        return currentSpinSpeed switch
        {
            SpinSpeed.Normal => normalSpinDuration,
            SpinSpeed.Turbo => turboSpinDuration,
            SpinSpeed.QuickSpin => quickSpinCycleDuration,
            _ => normalSpinDuration
        };
    }

    internal void OnSpinResultReceived(SpinResult result)
    {
        if (isInPickBonus && result != null && result.pickBonusData != null && result.pickBonusData.isOver)
        {
            pendingPickBonusCompletion = result.pickBonusData;
            lastResult = result;
            return;
        }

        lastResult = result;

        // CRITICAL FIX: Update free spin counter IMMEDIATELY when server response arrives
        // This ensures the display shows the exact server-authoritative played count without lag
        if (isInFreeSpins && result.serverSpinsRemaining >= 0)
        {
            freeSpinsRemaining = result.serverSpinsRemaining;
            freeSpinsUsed = result.serverSpinsUsed;
            int displayTotalSpins = freeSpinsTotalAwarded > 0 ? freeSpinsTotalAwarded : result.serverTotalSpins;

            uiManager.UpdateFreeSpinCount(freeSpinsUsed, displayTotalSpins);
        }

        if (result.winLines != null)
        {
            for (int i = 0; i < result.winLines.Count; i++)
            {
                var line = result.winLines[i];

            }
        }
    }

    private void ProcessSpinResult()
    {
        if (isInFreeSpins)
        {
            RecordFreeSpinResult(lastResult);
            if (playerData != null && lastResult.playerData != null)
            {
                playerData.currentBetIndex = lastResult.playerData.currentBetIndex;
            }
        }
        else
        {
            playerData = lastResult.playerData;
        }

        uiManager.OnSpinCompleted(lastResult);

        // Extract server-authoritative values before nullifying lastResult
        int serverSpinsRemaining = lastResult.serverSpinsRemaining;
        int serverSpinsUsed = lastResult.serverSpinsUsed;
        double serverTotalRoundWin = lastResult.serverTotalRoundWin;
        bool isRoundOver = lastResult.isRoundOver;

        // Note: freeSpinsRemaining already updated in OnSpinResultReceived
        // Keeping this for safety in case OnSpinResultReceived wasn't called
        if (isInFreeSpins && freeSpinsRemaining != serverSpinsRemaining)
        {
            freeSpinsRemaining = serverSpinsRemaining;
        }


        // Check if free spins were just triggered (initial trigger from base game)
        if (lastResult.freeSpinData != null && lastResult.freeSpinData.isTriggered && !isInFreeSpins)
        {
            StartFreeSpins(lastResult.freeSpinData.spinsAwarded);
            lastResult = null;
            return;
        }

        lastResult = null;

        if (isAutoPlaying && !isInFreeSpins)
        {
            if (autoPlayTotalRounds != -1)
            {
                autoPlayRemainingRounds--;
            }

            uiManager.UpdateAutoPlayCount();

            if (autoPlayTotalRounds != -1 && autoPlayRemainingRounds <= 0)
            {
                currentState = GameState.Idle;
                StopAutoPlay();
            }
            else
            {
                // Before requesting the next spin, verify the player can still afford it.
                // If not, stop autoplay (restores all UI) then show the popup.
                double totalPay = GetTotalPay();
                if (playerData.balance < totalPay)
                {
                    currentState = GameState.Idle;
                    StopAutoPlay();
                    if (popupManager != null) popupManager.ShowInsufficientFundsError();
                }
                else
                {
                    currentState = GameState.Idle;
                    RequestSpin();
                }
            }
        }
        else if (isInFreeSpins)
        {
            // Free spin counter already updated in OnSpinResultReceived
            // No need to update again here

            if (isRoundOver || freeSpinsRemaining <= 0)
            {
                // Always use server-authoritative spinsUsed
                EndFreeSpins(serverTotalRoundWin, serverSpinsUsed);
            }
            else
            {
                currentState = GameState.Idle;
                StartCoroutine(DelayBeforeNextFreeSpin());
            }
        }
        else
        {
            currentState = GameState.Idle;
        }
    }

    #endregion

    #region Spin Speed Control

    internal void SetSpinSpeed(SpinSpeed speed)
    {
        currentSpinSpeed = speed;
    }

    #endregion



    #region Auto Play

    internal void StartAutoPlay(int rounds)
    {
        if (currentState != GameState.Idle) return;

        // Check balance BEFORE locking any UI — if insufficient, show popup and bail.
        double totalPay = GetTotalPay();
        if (playerData.balance < totalPay)
        {
            if (popupManager != null) popupManager.ShowInsufficientFundsError();
            return;
        }

        isAutoPlaying = true;
        autoPlayTotalRounds = rounds;
        autoPlayRemainingRounds = rounds;
        wasAutoPlayingBeforeFreeSpins = false;

        uiManager.OnAutoPlayStarted();
        RequestSpin();
    }

    internal void StopAutoPlay()
    {
        isAutoPlaying = false;
        autoPlayRemainingRounds = 0;
        wasAutoPlayingBeforeFreeSpins = false;

        uiManager.OnAutoPlayStopped();
    }

    internal bool ShouldResumeAutoPlay()
    {
        return wasAutoPlayingBeforeFreeSpins && (savedAutoPlayTotalRounds == -1 || savedAutoPlayRemainingRounds > 0);
    }

    internal void ResumeAutoPlay()
    {
        if (!ShouldResumeAutoPlay()) return;

        int remaining = savedAutoPlayRemainingRounds;
        int total = savedAutoPlayTotalRounds;
        wasAutoPlayingBeforeFreeSpins = false;

        if (currentState != GameState.Idle) return;

        double totalPay = GetTotalPay();
        if (playerData.balance < totalPay)
        {
            if (popupManager != null) popupManager.ShowInsufficientFundsError();
            return;
        }

        isAutoPlaying = true;
        autoPlayTotalRounds = total;
        autoPlayRemainingRounds = remaining;

        uiManager.OnAutoPlayStarted();
        RequestSpin();
    }

    #endregion

    #region Free Spins

    private void StartFreeSpins(int spins)
    {
        isInFreeSpins = true;
        isExitingFreeSpins = false;
        freeSpinsRemaining = spins;
        freeSpinsUsed = 0;
        freeSpinsTotalAwarded = spins;
        freeSpinsAccumulatedWin = 0;
        freeSpinsFrozenBalance = playerData != null ? playerData.balance : 0;
        freeSpinsPendingBalance = freeSpinsFrozenBalance;
        hasFreeSpinsPendingBalance = false;
        accumulatedCurrentFreeSpinWin = false;
        waitingForFreeSpinStart = true;
        AudioManager.Instance?.PlayFreeSpinBg();

        int prevTotal = autoPlayTotalRounds;
        int prevRemaining = autoPlayRemainingRounds;

        if (isAutoPlaying)
        {
            StopAutoPlay();
            wasAutoPlayingBeforeFreeSpins = true;
            savedAutoPlayTotalRounds = prevTotal;
            savedAutoPlayRemainingRounds = (prevTotal != -1) ? (prevRemaining - 1) : -1;
        }

        uiManager.OnFreeSpinsStarted(spins);

        currentState = GameState.Idle;
    }

    internal void OnFreeGameEnvironmentReady()
    {
        currentState = GameState.Idle;
    }

    internal void StartFreeSpinsFromStartButton()
    {
        if (!waitingForFreeSpinStart) return;

        waitingForFreeSpinStart = false;
        RequestSpin();
        if (currentState != GameState.Spinning)
        {
            waitingForFreeSpinStart = true;
        }
    }

    internal void StartFirstFreeSpin()
    {
        waitingForFreeSpinStart = false;

        StartCoroutine(DelayBeforeFirstFreeSpin());
    }


    private IEnumerator DelayBeforeFirstFreeSpin()
    {
        yield return new WaitForSeconds(0.5f);
        RequestSpin();
    }

    private IEnumerator DelayBeforeNextFreeSpin()
    {
        yield return new WaitForSeconds(0.3f);

        // Wait for special win popup if it's still active or pending
        while (waitingForSpecialWin || uiManager.IsSpecialWinActive)
        {
            yield return null;
        }

        RequestSpin();
    }

    internal void DeferFreeSpinsBalanceSync(double balance)
    {
        freeSpinsPendingBalance = balance;
        hasFreeSpinsPendingBalance = true;
    }

    internal void DeferPickBonusBalanceSync(double balance)
    {
        pickBonusPendingBalance = balance;
        hasPickBonusPendingBalance = true;
    }

    internal bool TryConsumePickBonusPendingBalance(out double balance)
    {
        if (hasPickBonusPendingBalance)
        {
            balance = pickBonusPendingBalance;
            pickBonusPendingBalance = 0;
            hasPickBonusPendingBalance = false;
            return true;
        }

        balance = 0;
        return false;
    }

    internal void ApplyFreeSpinsPickBonusCompletion(SpinResult result, double bonusWin)
    {
        if (!isInFreeSpins) return;

        if (result != null && result.hasServerBalance && result.playerData != null)
        {
            freeSpinsPendingBalance = result.playerData.balance;
            hasFreeSpinsPendingBalance = true;
        }

        if (result != null && result.serverTotalRoundWin > freeSpinsAccumulatedWin)
        {
            freeSpinsAccumulatedWin = result.serverTotalRoundWin;
        }
        else if (bonusWin > 0)
        {
            freeSpinsAccumulatedWin += bonusWin;
        }
    }

    private void RecordFreeSpinResult(SpinResult result)
    {
        if (!isInFreeSpins || result == null) return;

        if (result.hasServerBalance && result.playerData != null)
        {
            freeSpinsPendingBalance = result.playerData.balance;
            hasFreeSpinsPendingBalance = true;
        }

        if (accumulatedCurrentFreeSpinWin) return;
        accumulatedCurrentFreeSpinWin = true;

        if (result.pickBonusData != null && result.pickBonusData.triggered)
        {
            double bonusWin = result.pickBonusData.isOver
                ? (result.pickBonusData.pickWinCash > 0 ? result.pickBonusData.pickWinCash : result.pickBonusData.totalBonusWin)
                : 0;
            double preBonusRoundWin = System.Math.Max(0, result.serverTotalRoundWin - bonusWin);
            if (preBonusRoundWin > freeSpinsAccumulatedWin)
            {
                freeSpinsAccumulatedWin = preBonusRoundWin;
            }
            else
            {
                freeSpinsAccumulatedWin += UIManager.SumWinLines(result.winLines);
            }
            return;
        }

        if (result.serverTotalRoundWin > freeSpinsAccumulatedWin)
        {
            freeSpinsAccumulatedWin = result.serverTotalRoundWin;
        }
        else if (result.winAmount > 0)
        {
            freeSpinsAccumulatedWin += result.winAmount;
        }
    }

    private void EndFreeSpins(double totalRoundWin, int totalSpinsUsed)
    {
        isExitingFreeSpins = true;
        freeSpinsRemaining = 0;
        double finalRoundWin = totalRoundWin > 0 ? totalRoundWin : freeSpinsAccumulatedWin;
        if (finalRoundWin > freeSpinsAccumulatedWin)
        {
            freeSpinsAccumulatedWin = finalRoundWin;
        }
        AudioManager.Instance?.PlayBgMusic();

        uiManager.OnFreeSpinsEnded(finalRoundWin, totalSpinsUsed);
    }

    internal void CompleteFreeSpinsExit()
    {
        if (playerData != null)
        {
            playerData.balance = hasFreeSpinsPendingBalance
                ? freeSpinsPendingBalance
                : (freeSpinsFrozenBalance + freeSpinsAccumulatedWin);
        }

        isInFreeSpins = false;
        isExitingFreeSpins = false;
        waitingForFreeSpinStart = false;
        freeSpinsRemaining = 0;
        freeSpinsUsed = 0;
        freeSpinsTotalAwarded = 0;
        freeSpinsAccumulatedWin = 0;
        freeSpinsFrozenBalance = 0;
        freeSpinsPendingBalance = 0;
        hasFreeSpinsPendingBalance = false;
        accumulatedCurrentFreeSpinWin = false;
        currentState = GameState.Idle;
    }

    #endregion

    #region Connection Events

    internal void OnDisconnected()
    {
        if (spinCoroutine != null)
        {
            StopCoroutine(spinCoroutine);
            spinCoroutine = null;
        }

        wasAutoPlayingBeforeFreeSpins = false;
        if (isAutoPlaying)
        {
            StopAutoPlay();
        }

        currentState = GameState.Idle;
        // Note: The disconnection popup is shown by SocketIOManager.OnSocketDisconnected()
        // to avoid duplicates. GameManager only cleans up state here.
    }

    internal void ExitGame()
    {
        socketManager.CloseSocket();

    }

    #endregion

    #region Helper Methods

    internal double GetTotalPay()
    {
        if (gameConfig == null) return 0;

        double lineCount = gameConfig.creditDivisor > 0
            ? gameConfig.creditDivisor
            : gameConfig.paylineCount;
        return currentBetAmount * lineCount;
    }

    internal bool CanAffordBet()
    {
        double totalPay = GetTotalPay();
        return playerData.balance >= totalPay;
    }

    internal bool IsSpinning()
    {
        return currentState == GameState.Spinning || currentState == GameState.Stopping;
    }

    #endregion
}