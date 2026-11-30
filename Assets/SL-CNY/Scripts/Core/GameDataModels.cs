using System;
using System.Collections.Generic;
using System.Linq;
using Best.HTTP.SecureProtocol.Org.BouncyCastle.Asn1.Mozilla;
using Newtonsoft.Json;

#region Server Communication Models

[Serializable]
public class InitData
{
    public string id = "initData";
    public ServerGameData gameData;
    public ServerFeatures features;
    public ServerUIData uiData;
    public ServerPlayer player;
    public JackpotData jackpotData;
}

[Serializable]
public class JackpotData
{
    public JackpotValues values;//jackpotfeature

}

[Serializable]
public class JackpotValues
{
    public string miniJackpot;
    public string minorJackpot;
    public string majorJackpot;
    public string grandJackpot;
}

[Serializable]
public class JackpotSyncData
{
    public string gameId;
    public JackpotValues values;
}

[Serializable]
public class ServerGameData
{
    public List<List<int>> lines;
    public List<double> bets;
    public double creditDivisor;
    public int totalLines;
}

[Serializable]
public class ServerFeatures
{
    
    public USpinFeature uSpin; //Mark for removal
    public MoneyBagFeature moneyBag; //mark for removal
    public int betMultiplier; //mark for removal
    public int maxWinMultiplier; //mark for removal
    public int minWinMultiplier;  //mark for removal

    public FreeGamesFeature freeGames;
    public MiexedWildFeature mixedWild;
    public PickBonusFeature pickBonus;
    public List<WildRule> wildRules;
    public WildCoinMysteryFeature wildCoinMystery;
    public List<PaytableEntry> paytable;
}
[Serializable]
public class PaytableEntry
{
    public string winType;
    public string name;
    public double payoutMultiplier;
    public string betMultiplierDescription;
    public string group;
    public List<int> symbolIds;
}

[Serializable]
public class WildCoinMysteryFeature
{
    public bool enabled;
    public int maxCoins;
    public int minCoins;
    public List<CoinWeight> coinWeights;
    public int tigerSymbolId;
    public List<int> berriesSymbolIds;
    public int coinWildSymbolId;
    public double triggerProbability;
    public List<int> strawberrySymbolIds;
    public int wildBerriesSymbolId;
    public int wildStrawberrySymbolId;
}

[Serializable]
public class CoinWeight
{
    public int coins;
    public int weight;
}

[Serializable]
public class WildRule
{
    public int symbolId;
    public List<int> substituteAllExcept;
}

[Serializable]
public class PickBonusFeature
{
    public List<PickBonusAnimal> animals;
    public bool enabled;
    public int gridSize;
    public List<PickBonusWeight> pickWeights;
    public int initialPicks;
    public int triggerCount;
    public List<int> triggerSymbolIds;
}

[Serializable]
public class PickBonusWeight
{
    public int picks;
    public int weight;
}

[Serializable]
public class PickBonusAnimal
{
    public string name;
    public int weight;
    public string animalId;
    public Dictionary<string, double> multipliers;
}

[Serializable]
public class MiexedWildFeature
{
    public bool enabled;
    public Dictionary<string, double> payouts;
    public List<int> symbolIds;
}

[Serializable]
public class USpinFeature
{
    public bool enabled;
    public int minTrigger;
    public int symbolId;
    public List<USpinSegment> segments;
}

[Serializable]
public class USpinSegment
{
    public int sliceIndex;
    public string type;
    public double multiplier;
    public int freeGames;
}

[Serializable]
public class MoneyBagFeature
{
    public bool enabled;
    public int minTrigger;
    public int symbolId;
    public int bagCount;
}

[Serializable]
public class FreeGamesFeature
{
    public List<int> reels;
    public bool enabled;
    public int spinsCount;
    public int maxFreeSpins;
    public int maxRetriggers;
    public List<int> scatterSymbolIds;
    public int retriggerSpinsCount;
}

[Serializable]
public class ExtraSpinsData
{
    [JsonProperty("2")] public int _2; // Keep for safety/compatibility with UI
    [JsonProperty("3")] public int _3;
    [JsonProperty("4")] public int _4;
    [JsonProperty("5")] public int _5;
}

[Serializable]
public class ServerUIData
{
    public PaylineData paylines;
}

[Serializable]
public class PaylineData
{
    public List<ServerSymbolInfo> symbols;
}

[Serializable]
public class ServerSymbolInfo
{
    public int id;
    public string name;
    public List<double> multiplier; // Keep for fallback compatibility
    public string description;

//    public List<double> payout;
//    public int minMatch;
}


[Serializable]
public class ServerPlayer
{
    public double balance;
}

// ============================================================================
// FIXED: Server Response Models - Must match actual server JSON structure
// ============================================================================

[Serializable]
public class ServerSpinResponse
{
    public string id = "ResultData";
    public bool success;
    public List<List<string>> matrix; // Root level matrix sent by server
    public ServerPlayerBalance player;
    public ServerPayload payload;
}

[Serializable]
public class ServerPlayerBalance
{
    public double? balance; // Nullable because server sends null
}

[Serializable]
public class ServerPayload
{
    public List<List<string>> reels;        // Keep for fallback compatibility

    public double betAmountPerLine;
    public double totalBetAmount;
    public double totalWin;                  // Keep for fallback compatibility
    public int scatterCount;
    public bool scatterTriggered;
    public bool isRoundOver;                 // True when free spin round is over
    public double totalRoundWin;             // Total round win (at payload level when isRoundOver)
    
    // CNY fields
    public double winAmount;
    public double grandTotalWin;
    public double netReturnRatio;
    public List<ServerWaysWin> waysWins;
    public List<ServerLineWin> lineWins;
    [JsonProperty("wins")] public List<ServerLineWin> wins;
    [JsonProperty("linesWon")] public List<ServerLineWin> linesWon;
    public ServerWildCoinMysteryResult wildCoinMystery;
    public ServerUSpinResult uSpin;
    public ServerMoneyBagResult moneyBag;
    public ServerFreeGamesResult freeGames;
    public ServerPickBonusResult pickBonus;
}

[Serializable]
public class ServerLineWin
{
    public int lineIndex;
    public int line;
    public List<ServerPosition> matchedPositions;
    public List<int> symbolIds;
    public List<int> symbols;
    public double basePayout;
    public double winInCredits;
    public double winInCash;
    public double win;
    public double winAmount;
    public string winType;
    public int matchLength;
}

[Serializable]
public class ServerWildCoinMysteryResult
{
    public bool triggered;
    public int coinCount;
    public List<ServerPosition> positions;
    public List<List<string>> matrixBefore;
    public List<List<string>> matrixAfter;
}

[Serializable]
public class WildCoinMysteryData
{
    public bool triggered;
    public int coinCount;
    public List<ServerPosition> positions;
    public List<List<int>> matrixBefore;
    public List<List<int>> matrixAfter;
}

[Serializable]
public class ServerWaysWin
{
    public int symbolId;
    public int matchCount;
    public int waysCount;
    public List<ServerPosition> matchedPositions;
    public double basePayout;
    public double appliedMultiplier;
    public double winInCredits;
    public double winInCash;
    public string winType;
}

[Serializable]
public class ServerPosition
{
    public int row;
    public int col;
}

[Serializable]
public class ServerUSpinResult
{
    public bool triggered;
    public ServerUSpinResultDetail result;
}

[Serializable]
public class ServerUSpinResultDetail
{
    public int sliceIndex;
    public string type;
    public double multiplierAwarded;
    public int freeGamesAwarded;
    public double winInCash;
}

[Serializable]
public class ServerMoneyBagResult
{
    public bool triggered;
    public ServerMoneyBagResultDetail result;
}

[Serializable]
public class ServerMoneyBagResultDetail
{
    public int pickedIndex;
    public List<int> revealed;
    public int creditsAwarded;
    public double winInCash;
}

[Serializable]
public class ServerFreeGamesResult
{
    public bool triggered;
    public bool retriggered;
    public int spinsAwarded;
    public int maxFreeSpins;
    public bool active;
    public int spinsRemaining;
    public int totalSpins;
    public double totalWinCash;
}

[Serializable]
public class ServerPickBonusResult
{
    public bool triggered;
    public bool active;
    public int gridSize;
    public int totalPicks;
    public int picksRemaining;
    public int picksPlayed;
    public List<ServerPickBonusReveal> revealed;
    public List<ServerPickBonusReveal> pickedCells;
    public Dictionary<string, int> counts;
    public double pickWinCash;
    public double totalBonusWin;
    public bool isOver;
}

[Serializable]
public class ServerPickBonusReveal
{
    public int index;
    public string animalId;
}

// ============================================================================
// Client-Side Spin Request
// ============================================================================

[Serializable]
public class SpinRequest
{
    public string type = "SPIN";
    public SpinPayload payload;
}

[Serializable]
public class SpinPayload
{
    public int betIndex;
    public bool isFreeSpin;
}

[Serializable]
public class JackpotOpenRequest
{
    public string type = "JACKPOT_OPEN";
    public JackpotOpenPayload payload = new JackpotOpenPayload();
}

[Serializable]
public class JackpotOpenPayload
{
  public string tier;
}


#endregion

#region Game Configuration (Client Side Converted)

[Serializable]
public class GameConfig
{
    public int reelCount = 5;
    public int rowCount = 3;
    public int symbolCount = 13;
    public int paylineCount = 243;
    public List<List<int>> paylines;
    public List<double> availableBets;
    public List<SymbolInfo> symbols;

    // Wild configuration (IDs 1 Gold Coin, 16 Wild Yin Yang, 17 Wild Strawberry are Wild; ID 10 is Green Gem base symbol)
    public int wildSymbolId = 1;

    // Scatter configuration (ID 11 Red Strawberry, ID 15 Yin Yang)
    public int scatterSymbolId = 11;

    public int betMultiplier = 1;      // CNY is cash-bet based, multiplier default is 1
    public double creditDivisor = 25;  // Credit divisor sent in initData
    public int maxWinMultiplier = 10000;
    public int minWinMultiplier = 10;
    public int initialFreeSpins = 12;
    public List<int> freeGameScatterSymbolIds = new List<int>();
    public List<int> pickBonusTriggerSymbolIds = new List<int>();
    public ExtraSpinsData extraSpinsData; // Keep to avoid compilation error in UI

    // uSpin
    public List<USpinSegment> uSpinSegments;
}

[Serializable]
public class SymbolInfo
{
    public int id;
    public string name;
    public string description;
    public List<double> multipliers;
    public bool isWild;
    public bool isScatter;
    public int wildMultiplier = 1;
    public int minMatch;
}

#endregion

#region Player & Game State (Client Side)

[Serializable]
public class PlayerData
{
    public double balance;
    public int currentBetIndex;
}

[Serializable]
public class SpinResult
{
    public List<List<int>> resultMatrix;  // Client uses int matrix
    public double winAmount;
    public double grandTotalWin;
    public List<WinLine> winLines;
    public PlayerData playerData;
    public FreeSpinData freeSpinData;
    public ScatterData scatterData;
    public OverlayScatterData overlayScatterData; // Keep for safety/UI compilation
    public Dictionary<string, int> stickyWilds;  // Keep for safety/UI compilation

    // Server-authoritative free spin state
    public int serverSpinsRemaining;
    public int serverSpinsUsed;
    public int serverTotalSpins;
    public double serverTotalRoundWin;
    public bool isRoundOver;

    public WildCoinMysteryData wildCoinMysteryData;

    // Server-authoritative wheel data
    public USpinResultData uSpinData;
    public MoneyBagResultData moneyBagData;
    public PickBonusResultData pickBonusData;

    public double GetMoneyBagWin()
    {
        return (moneyBagData != null && moneyBagData.triggered) ? moneyBagData.winInCash : 0;
    }

    public double GetUSpinCashWin()
    {
        return (uSpinData != null && uSpinData.triggered && uSpinData.type == "MULTIPLIER") ? uSpinData.winInCash : 0;
    }

    public double GetTotalFeatureDeferredWins()
    {
        return GetMoneyBagWin() + GetUSpinCashWin();
    }
}

[Serializable]
public class WinLine
{
    public int lineId;
    public List<int> symbolIds;  
    public List<int> positions;  // Flat list: [row * 5 + col]
    public double winAmount;
}

[Serializable]
public class FreeSpinData
{
    public bool isTriggered;
    public int spinsAwarded;
    public int remainingSpins;
    public bool isBought;
}

[Serializable]
public class ScatterData
{
    public bool isTriggered;
    public int scatterCount;
    public double winAmount;
}

[Serializable]
public class OverlayScatterData
{
    public bool isTriggered;
    public int count;
    public int extraSpins;
    public List<List<int>> positions;
}

[Serializable]
public class USpinResultData
{
    public bool triggered;
    public int sliceIndex;
    public string type;
    public double multiplierAwarded;
    public int freeGamesAwarded;
    public double winInCash;
}

[Serializable]
public class MoneyBagResultData
{
    public bool triggered;
    public int pickedIndex;
    public List<int> revealed;
    public int creditsAwarded;
    public double winInCash;
}

[Serializable]
public class PickBonusResultData
{
    public bool triggered;
    public bool active;
    public int gridSize;
    public int totalPicks;
    public int picksRemaining;
    public int picksPlayed;
    public List<PickBonusRevealData> revealed;
    public Dictionary<string, int> counts;
    public double pickWinCash;
    public double totalBonusWin;
    public bool isOver;
}

[Serializable]
public class PickBonusRevealData
{
    public int index;
    public string animalId;
}

#endregion

#region Platform Communication

[Serializable]
public class AuthData
{
    public string token;
    public string socketURL;
    public string nameSpace;
}

#endregion

#region Enums

public enum GameState
{
    Initializing,
    Idle,
    Spinning,
    Stopping,
    ShowingWin,
    FreeSpinMode,
    PickBonusMode
}

public enum SpinSpeed
{
    Normal,
    Turbo,
    QuickSpin
}

public enum WinPopupType
{
    RegularWin,         // Normal credit win (multiplier < 500x)
    BigWin,             // Big win (multiplier >= 500x)
    FreeSpinTrigger,    // Free spins awarded from wheel
    MoneyBagCollect,    // Money bag feature collect
    FreeSpinComplete    // All free spins completed
}

#endregion

#region Helper Classes for Conversion

/// <summary>
/// Converts server data to client GameConfig
/// </summary>
public static class InitDataConverter
{
    internal static GameConfig ConvertToGameConfig(InitData serverData)
    {
        int resolvedPaylineCount = (serverData.gameData != null && serverData.gameData.totalLines > 0)
            ? serverData.gameData.totalLines
            : (serverData.gameData?.lines != null ? serverData.gameData.lines.Count : 0);

        var config = new GameConfig
        {
            reelCount = 5,
            rowCount = 3,
            symbolCount = serverData.uiData.paylines.symbols.Count,
            paylineCount = resolvedPaylineCount,
            paylines = serverData.gameData.lines,
            availableBets = serverData.gameData.bets,
            creditDivisor = (serverData.gameData != null && serverData.gameData.creditDivisor > 0)
                ? serverData.gameData.creditDivisor
                : resolvedPaylineCount,
            symbols = new List<SymbolInfo>()
        };

        foreach (var serverSymbol in serverData.uiData.paylines.symbols)
        {
            var symbolInfo = new SymbolInfo
            {
                id = serverSymbol.id,
                name = serverSymbol.name,
                description = serverSymbol.description,
                multipliers = serverSymbol.multiplier ?? new List<double>(),
                isWild = false,
                isScatter = false,
            };

            config.symbols.Add(symbolInfo);
        }

        // Identify wild symbols from backend wildRules
        if (serverData.features?.wildRules != null)
        {
            HashSet<int> wildIds = serverData.features.wildRules
                .Select(rule => rule.symbolId)
                .ToHashSet();

            foreach (var symbol in config.symbols)
            {
                symbol.isWild = wildIds.Contains(symbol.id);
            }
        }

        // Identify feature-trigger symbols

        HashSet<int> scatterIds = new HashSet<int>();

        if (serverData.features?.freeGames?.scatterSymbolIds != null)
        {
            config.freeGameScatterSymbolIds = new List<int>(serverData.features.freeGames.scatterSymbolIds);
            if (config.freeGameScatterSymbolIds.Count > 0)
            {
                config.scatterSymbolId = config.freeGameScatterSymbolIds[0];
            }
            scatterIds.UnionWith(serverData.features.freeGames.scatterSymbolIds);
        }

        if (serverData.features?.pickBonus?.triggerSymbolIds != null)
        {
            config.pickBonusTriggerSymbolIds = new List<int>(serverData.features.pickBonus.triggerSymbolIds);
            scatterIds.UnionWith(serverData.features.pickBonus.triggerSymbolIds);
        }

        if (serverData.features?.freeGames != null && serverData.features.freeGames.spinsCount > 0)
        {
            config.initialFreeSpins = serverData.features.freeGames.spinsCount;
        }

        foreach(SymbolInfo symbol in config.symbols)
        {
            symbol.isScatter = scatterIds.Contains(symbol.id);
        }

        return config;
    }

    internal static PlayerData ConvertToPlayerData(ServerPlayer serverPlayer, int defaultBetIndex = 0)
    {
        return new PlayerData
        {
            balance = serverPlayer.balance,
            currentBetIndex = defaultBetIndex
        };
    }

    /// <summary>
    /// Converts server response to client SpinResult
    /// </summary>
    internal static SpinResult ConvertServerResponseToSpinResult(ServerSpinResponse serverResponse, double currentBalance, double betAmount, GameConfig gameConfig)
    {
        double winAmount = serverResponse.payload.winAmount > 0 
            ? serverResponse.payload.winAmount 
            : (serverResponse.payload.totalWin > 0 ? serverResponse.payload.totalWin : serverResponse.payload.grandTotalWin);
        double totalBetAmount = serverResponse.payload.totalBetAmount;

        double newBalance = serverResponse.player?.balance ??
            (currentBalance - totalBetAmount + winAmount);

        // Wild Coin Mystery: only check the dedicated wildCoinMystery trigger field from payload
        var mysteryResult = serverResponse.payload?.wildCoinMystery;
        bool isMysteryTriggered = mysteryResult != null && mysteryResult.triggered;

        // When wildCoinMystery triggers, reels land on matrixBefore, NOT serverResponse.matrix (which already contains gold coins)
        var sourceMatrix = (isMysteryTriggered && mysteryResult.matrixBefore != null)
            ? mysteryResult.matrixBefore
            : serverResponse.matrix;

        WildCoinMysteryData mysteryData = null;
        if (isMysteryTriggered)
        {
            mysteryData = new WildCoinMysteryData
            {
                triggered = true,
                coinCount = mysteryResult.coinCount,
                positions = mysteryResult.positions,
                matrixBefore = ConvertReelsToMatrix(null, mysteryResult.matrixBefore, gameConfig),
                matrixAfter = ConvertReelsToMatrix(null, mysteryResult.matrixAfter, gameConfig)
            };
        }

        // Pick Bonus: convert trigger or completion payload when present
        var serverPickBonus = serverResponse.payload?.pickBonus;
        PickBonusResultData pickBonusData = null;
        if (serverPickBonus != null)
        {
            var serverReveals = serverPickBonus.pickedCells ?? serverPickBonus.revealed;
            var revealedList = new List<PickBonusRevealData>();
            if (serverReveals != null)
            {
                foreach (var entry in serverReveals)
                {
                    if (entry == null) continue;
                    revealedList.Add(new PickBonusRevealData
                    {
                        index = entry.index,
                        animalId = entry.animalId
                    });
                }
            }

            pickBonusData = new PickBonusResultData
            {
                triggered = serverPickBonus.triggered,
                active = serverPickBonus.active,
                gridSize = serverPickBonus.gridSize,
                totalPicks = serverPickBonus.totalPicks,
                picksRemaining = serverPickBonus.picksRemaining,
                picksPlayed = serverPickBonus.picksPlayed,
                revealed = revealedList,
                counts = serverPickBonus.counts ?? new Dictionary<string, int>(),
                pickWinCash = serverPickBonus.pickWinCash,
                totalBonusWin = serverPickBonus.totalBonusWin,
                isOver = serverPickBonus.isOver
            };
        }

        bool isPickBonusCompletionWithoutMatrix = pickBonusData != null && pickBonusData.isOver && (sourceMatrix == null || sourceMatrix.Count == 0);

        var serverFreeGames = serverResponse.payload?.freeGames;
        int spinsRemaining = 0;
        int spinsUsed = 0;
        int totalSpins = 0;
        double totalRoundWin = 0;
        bool isRoundOver = false;

        if (serverFreeGames != null)
        {
            totalSpins = Math.Max(0, serverFreeGames.totalSpins);
            spinsRemaining = Math.Max(0, serverFreeGames.spinsRemaining);
            spinsUsed = Math.Max(0, totalSpins - spinsRemaining);
            totalRoundWin = serverFreeGames.totalWinCash;
            isRoundOver = serverResponse.payload.isRoundOver || (!serverFreeGames.active && totalSpins > 0 && spinsRemaining <= 0);
        }
        else if (serverResponse.payload != null)
        {
            isRoundOver = serverResponse.payload.isRoundOver;
            totalRoundWin = serverResponse.payload.totalRoundWin;
        }

        SpinResult result = new SpinResult
        {
            resultMatrix = isPickBonusCompletionWithoutMatrix
                ? null
                : ConvertReelsToMatrix(
                    null,
                    sourceMatrix,
                    gameConfig),

            winAmount = winAmount,
            grandTotalWin = serverResponse.payload.grandTotalWin,

            winLines = ConvertWinningLines(serverResponse.payload.lineWins ?? serverResponse.payload.wins ?? serverResponse.payload.linesWon, serverResponse.payload.waysWins, gameConfig),

            playerData = new PlayerData
            {
                balance = newBalance,
                currentBetIndex = 0
            },

            freeSpinData = (serverFreeGames != null && serverFreeGames.triggered)
                ? new FreeSpinData
                {
                    isTriggered = true,
                    spinsAwarded = serverFreeGames.spinsAwarded,
                    remainingSpins = spinsRemaining,
                    isBought = false
                }
                : null,
            scatterData = null,
            overlayScatterData = null,
            stickyWilds = null,
            serverSpinsRemaining = spinsRemaining,
            serverSpinsUsed = spinsUsed,
            serverTotalSpins = totalSpins,
            serverTotalRoundWin = totalRoundWin,
            isRoundOver = isRoundOver,
            wildCoinMysteryData = mysteryData,
            uSpinData = null,
            moneyBagData = null,
            pickBonusData = pickBonusData,
        };

        return result;

        /*
        double winAmountVal = serverResponse.payload.winAmount > 0 ? serverResponse.payload.winAmount : serverResponse.payload.totalWin;
        double totalPay = (gameConfig != null && gameConfig.creditDivisor > 0) ? betAmount * gameConfig.creditDivisor : betAmount * 25;
        double newBalance = serverResponse.player?.balance ?? CalculateNewBalance(currentBalance, totalPay, winAmountVal);

        int spinsRemaining = 0;
        int spinsUsed = 0;
        int totalSpins = 0;
        double totalRoundWin = 0;
        bool isRoundOver = false;

        if (serverResponse.payload.freeGames != null)
        {
            spinsRemaining = serverResponse.payload.freeGames.totalAwarded - serverResponse.payload.freeGames.played;
            spinsUsed = serverResponse.payload.freeGames.played;
            totalSpins = serverResponse.payload.freeGames.totalAwarded;
            totalRoundWin = serverResponse.payload.freeGames.totalFreeGamesWin;
            isRoundOver = serverResponse.payload.freeGames.played >= serverResponse.payload.freeGames.totalAwarded && serverResponse.payload.freeGames.totalAwarded > 0;
        }
        else
        {
            isRoundOver = serverResponse.payload.isRoundOver;
            totalRoundWin = serverResponse.payload.totalRoundWin;
        }

        double grandTotalWinVal = serverResponse.payload.grandTotalWin > 0 
            ? serverResponse.payload.grandTotalWin 
            : (winAmountVal + (serverResponse.payload.moneyBag != null && serverResponse.payload.moneyBag.result != null ? serverResponse.payload.moneyBag.result.winInCash : 0) + (serverResponse.payload.uSpin != null && serverResponse.payload.uSpin.result != null ? serverResponse.payload.uSpin.result.winInCash : 0));

        var result = new SpinResult
        {
            resultMatrix = ConvertReelsToMatrix(serverResponse.payload.reels, serverResponse.matrix, gameConfig),
            winAmount = winAmountVal,
            grandTotalWin = grandTotalWinVal,
            winLines = ConvertWinningLines(serverResponse.payload.lineWins ?? serverResponse.payload.wins ?? serverResponse.payload.linesWon, serverResponse.payload.waysWins, gameConfig),

            playerData = new PlayerData
            {
                balance = newBalance,
                currentBetIndex = 0
            },

            freeSpinData = (serverResponse.payload.freeGames != null && serverResponse.payload.freeGames.triggered)
                ? new FreeSpinData
                {
                    isTriggered = true,
                    spinsAwarded = serverResponse.payload.freeGames.totalAwarded,
                    remainingSpins = serverResponse.payload.freeGames.totalAwarded - serverResponse.payload.freeGames.played,
                    isBought = false
                }
                : null,

            scatterData = serverResponse.payload.scatterTriggered
                ? new ScatterData
                {
                    isTriggered = true,
                    scatterCount = serverResponse.payload.scatterCount,
                    winAmount = 0
                }
                : null,

            overlayScatterData = null,
            stickyWilds = null,

            serverSpinsRemaining = spinsRemaining,
            serverSpinsUsed = spinsUsed,
            serverTotalSpins = totalSpins,
            serverTotalRoundWin = totalRoundWin,
            isRoundOver = isRoundOver,

            wildCoinMysteryData = serverResponse.payload.wildCoinMystery != null
                ? new WildCoinMysteryData
                {
                    triggered = serverResponse.payload.wildCoinMystery.triggered,
                    coinCount = serverResponse.payload.wildCoinMystery.coinCount,
                    positions = serverResponse.payload.wildCoinMystery.positions,
                    matrixBefore = ConvertReelsToMatrix(
                        null,
                        serverResponse.payload.wildCoinMystery.matrixBefore,
                        gameConfig
                     ),
                     matrixAfter = ConvertReelsToMatrix(
                        null,
                        serverResponse.payload.wildCoinMystery.matrixAfter,
                        gameConfig
                    )
            }
            : null,


            uSpinData = (serverResponse.payload.uSpin != null && serverResponse.payload.uSpin.triggered && serverResponse.payload.uSpin.result != null)
                ? new USpinResultData
                {
                    triggered = true,
                    sliceIndex = serverResponse.payload.uSpin.result.sliceIndex,
                    type = serverResponse.payload.uSpin.result.type,
                    multiplierAwarded = serverResponse.payload.uSpin.result.multiplierAwarded,
                    freeGamesAwarded = serverResponse.payload.uSpin.result.freeGamesAwarded,
                    winInCash = serverResponse.payload.uSpin.result.winInCash
                }
                : null,
                
            moneyBagData = (serverResponse.payload.moneyBag != null && serverResponse.payload.moneyBag.triggered && serverResponse.payload.moneyBag.result != null)
                ? new MoneyBagResultData
                {
                    triggered = true,
                    pickedIndex = serverResponse.payload.moneyBag.result.pickedIndex,
                    revealed = serverResponse.payload.moneyBag.result.revealed,
                    creditsAwarded = serverResponse.payload.moneyBag.result.creditsAwarded,
                    winInCash = serverResponse.payload.moneyBag.result.winInCash
                }
                : null
        };

        return result;
    */
    }

    private static List<List<int>> ConvertReelsToMatrix(
        List<List<string>> serverReels, 
        List<List<string>> serverMatrix, 
        GameConfig gameConfig
        )
    {
        var sourceReels = serverMatrix ?? serverReels;
        int rowCount = gameConfig != null ? gameConfig.rowCount : 3;

        if (sourceReels == null || sourceReels.Count == 0)
        {
            UnityEngine.Debug.LogError("Invalid server reels/matrix: sourceReels is null or empty");
            return GenerateDefaultMatrix(rowCount);
        }

        int totalRows = sourceReels.Count;
        int totalCols = sourceReels[0].Count;

        var matrix = new List<List<int>>();

        for (int col = 0; col < totalCols; col++)
        {
            var column = new List<int>();
            for (int row = 0; row < totalRows; row++)
            {
                if (col >= sourceReels[row].Count)
                {
                    UnityEngine.Debug.LogError($"Invalid server data at row {row}, col {col}");
                    column.Add(0);
                    continue;
                }

                string symbolStr = sourceReels[row][col];
                if (!int.TryParse(symbolStr, out int symbolId))
                {
                    UnityEngine.Debug.LogError($"Failed to parse symbol: {symbolStr}");
                    column.Add(0);
                    continue;
                }

                column.Add(symbolId);
            }
            matrix.Add(column);
        }

        return matrix;
    }

    private static List<List<int>> GenerateDefaultMatrix(int rowCount)
    {
        var matrix = new List<List<int>>();
        for (int col = 0; col < 5; col++)
        {
            var column = new List<int>();
            for (int row = 0; row < rowCount; row++)
            {
                column.Add(0);
            }
            matrix.Add(column);
        }
        return matrix;
    }

    private static List<WinLine> ConvertWinningLines(List<ServerLineWin> serverLineWins, List<ServerWaysWin> serverWaysWins, GameConfig gameConfig)
    {
        var winLines = new List<WinLine>();

        if (serverLineWins != null)
        {
            foreach (var serverWin in serverLineWins)
            {
                var flatPositions = new List<int>();
                if (serverWin.matchedPositions != null && serverWin.matchedPositions.Count > 0)
                {
                    foreach (var pos in serverWin.matchedPositions)
                    {
                        flatPositions.Add(pos.row * 5 + pos.col);
                    }
                }
                else if (gameConfig != null && gameConfig.paylines != null && serverWin.lineIndex >= 0 && serverWin.lineIndex < gameConfig.paylines.Count)
                {
                    var lineCoords = gameConfig.paylines[serverWin.lineIndex];
                    int matchCount = serverWin.matchLength > 0 ? serverWin.matchLength : (serverWin.symbolIds != null ? serverWin.symbolIds.Count : (lineCoords != null ? lineCoords.Count : 0));
                    for (int c = 0; c < matchCount && c < lineCoords.Count; c++)
                    {
                        int r = lineCoords[c];
                        flatPositions.Add(r * 5 + c);
                    }
                }

                int lineId = serverWin.lineIndex >= 0 ? serverWin.lineIndex : serverWin.line;
                double winCash = serverWin.winInCash > 0 ? serverWin.winInCash : (serverWin.win > 0 ? serverWin.win : serverWin.winAmount);
                var syms = serverWin.symbolIds ?? serverWin.symbols;

                winLines.Add(new WinLine
                {
                    lineId = lineId,
                    symbolIds = syms,
                    positions = flatPositions,
                    winAmount = winCash
                });
            }
        }

        if (serverWaysWins != null)
        {
            int index = winLines.Count;
            foreach (var waysWin in serverWaysWins)
            {
                var flatPositions = new List<int>();
                if (waysWin.matchedPositions != null)
                {
                    foreach (var pos in waysWin.matchedPositions)
                    {
                        flatPositions.Add(pos.row * 5 + pos.col);
                    }
                }

                winLines.Add(new WinLine
                {
                    lineId = index++,
                    symbolIds = new List<int> { waysWin.symbolId },
                    positions = flatPositions,
                    winAmount = waysWin.winInCash
                });
            }
        }

        return winLines;
    }

    private static double CalculateNewBalance(double currentBalance, double totalPay, double winAmount)
    {
        return currentBalance + winAmount;
    }
}

#endregion
