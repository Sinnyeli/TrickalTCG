using System;
using UnityEngine;

public class TurnManager : MonoBehaviour
{
    [Header("Turn Settings")]
    [SerializeField]
    private int maxMana = 10;

    [SerializeField, Min(1f)]
    private float turnDurationSeconds = 75f;
    private float remainingTurnSeconds;
    private bool timerRunning;
    private bool endingTurn;

    // Second-player compensation: the side that did not go first gets +1 mana (this turn only)
    // on each of its first turns. Balance simulation: Design/SampleDecks/README.md.
    public const int SecondPlayerBonusTurns = 3;
    private PlayerSide firstSide = PlayerSide.Player;
    private int secondSideTurnsStarted;

    public PlayerSide FirstSide => firstSide;

    // Turns to skip per side (for example "레비의 졸업식": skip the opponent's next turn).
    private int playerSkippedTurns;
    private int opponentSkippedTurns;

    /// <summary>The next turn of <paramref name="side"/> is skipped: the other side plays again instead.</summary>
    public void SkipNextTurn(PlayerSide side)
    {
        if (side == PlayerSide.Player)
            playerSkippedTurns++;
        else
            opponentSkippedTurns++;
    }

    public int SkippedTurns(PlayerSide side) =>
        side == PlayerSide.Player ? playerSkippedTurns : opponentSkippedTurns;

    private bool ConsumeSkippedTurn(PlayerSide side)
    {
        if (side == PlayerSide.Player && playerSkippedTurns > 0)
        {
            playerSkippedTurns--;
            return true;
        }
        if (side == PlayerSide.Opponent && opponentSkippedTurns > 0)
        {
            opponentSkippedTurns--;
            return true;
        }
        return false;
    }
    public float RemainingTurnSeconds => remainingTurnSeconds;
    public float TurnDurationSeconds => turnDurationSeconds;
    public bool CanPlayerEndTurn =>
        timerRunning
        && !endingTurn
        && currentSide == PlayerSide.Player
        && GameManager.Instance != null
        && !GameManager.Instance.IsGameOver;

    private void Update()
    {
        if (UnityRemoteMatch.IsGuest)
            return;
        if (!timerRunning || GameManager.Instance == null)
            return;
        if (GameManager.Instance.IsGameOver)
        {
            timerRunning = false;
            return;
        }
        remainingTurnSeconds = Mathf.Max(0f, remainingTurnSeconds - Time.deltaTime);
        if (remainingTurnSeconds <= 0f)
            EndTurn();
    }

    // Only the local player's UI may call this entry point.
    public void EndPlayerTurn()
    {
        if (CanPlayerEndTurn)
            BattleActions.Submit(PlayerSide.Player, BattleActionKind.EndTurn);
    }

    private PlayerSide currentSide;
    private int turnNumber;

    private int playerMana;
    private int opponentMana;

    private int playerMaxMana;
    private int opponentMaxMana;

    public PlayerSide CurrentSide => currentSide;
    public int TurnNumber => turnNumber;

    public int PlayerMana => playerMana;
    public int OpponentMana => opponentMana;

    public int PlayerMaxMana => playerMaxMana;
    public int OpponentMaxMana => opponentMaxMana;

    [SerializeField]
    public event Action<PlayerSide> OnTurnStarted;

    private void Start()
    {
        if (BattleSession.OpponentType == BattleOpponentType.RemotePlayer)
            return;
        Initialize();
    }

    public void ApplyRemoteTurn(RemoteBattleState state)
    {
        currentSide = state.active;
        turnNumber = state.turn;
        playerMana = state.ownMana;
        playerMaxMana = state.ownMaxMana;
        opponentMana = state.enemyMana;
        opponentMaxMana = state.enemyMaxMana;
        remainingTurnSeconds = state.seconds;
        timerRunning = !state.over;
    }

    public void Initialize()
    {
        timerRunning = false;
        endingTurn = false;
        turnNumber = 1;

        playerMaxMana = 0;
        opponentMaxMana = 0;

        playerMana = 0;
        opponentMana = 0;
        currentSide = PlayerSide.Player;
        firstSide = currentSide;
        secondSideTurnsStarted = 0;
        StartTurn();

        /*        Debug.Log(
                    $"Turn {turnNumber} started. " +
                    $"Current Side: {currentSide}. " +
                    $"Mana: {playerMana}");*/
    }

    public void StartTurn()
    {
        if (GameManager.Instance.IsGameOver)
            return;
        DescribedSpellState.StartTurn(currentSide);
        if (currentSide == PlayerSide.Player)
        {
            playerMaxMana = Mathf.Min(playerMaxMana + 1, maxMana);

            playerMana = playerMaxMana;
            GameManager.Instance.PlayerBattlefieldManager.RefreshAttackers(PlayerSide.Player);
        }
        else
        {
            opponentMaxMana = Mathf.Min(opponentMaxMana + 1, maxMana);

            opponentMana = opponentMaxMana;
            GameManager.Instance.OpponentBattlefieldManager.RefreshAttackers(PlayerSide.Opponent);
        }

        // The second player's first turns: +1 mana for this turn only (it does not raise max mana).
        if (currentSide != firstSide && secondSideTurnsStarted++ < SecondPlayerBonusTurns)
        {
            if (currentSide == PlayerSide.Player)
                playerMana++;
            else
                opponentMana++;
        }

        GameManager.Instance.EffectManager.TriggerTurnStart(currentSide);

        if (GameManager.Instance.IsGameOver)
            return;
        // =========================================
        // AI TURN
        // =========================================
        GameManager.Instance.DrawCard(currentSide);
        if (GameManager.Instance.IsGameOver)
            return;
        remainingTurnSeconds = Mathf.Max(1f, turnDurationSeconds);
        timerRunning = true;
        OnTurnStarted?.Invoke(currentSide);
    }

    public void EndTurn()
    {
        if (!timerRunning || endingTurn || GameManager.Instance.IsGameOver)
            return;
        timerRunning = false;
        endingTurn = true;
        try
        {
            if (EffectTargetManager.Instance != null)
                EffectTargetManager.Instance.CancelTargetSelection();
            if (GameManager.Instance.CombatManager != null)
                GameManager.Instance.CombatManager.ClearSelection();
            Debug.Log($"{currentSide} ended their turn.");

            BattleChoiceRequests.Clear();
            if (EffectTargetManager.Instance != null)
                EffectTargetManager.Instance.CancelTargetSelection();
            GameManager.Instance.EffectManager.TriggerTurnEnd(currentSide);
            GameManager.Instance.ExpireTemporaryNextCardDiscount(currentSide);

            foreach (PlayerSide side in new[] { PlayerSide.Player, PlayerSide.Opponent })
            {
                var field = GameManager.Instance.GetBattlefield(side);
                if (field == null)
                    continue;
                foreach (
                    var unit in new System.Collections.Generic.List<RuntimeCard>(field.Minions)
                )
                {
                    unit.FinishAbilityTurn(currentSide);
                    field.RefreshMinionView(unit);
                    GameManager.Instance.CombatManager.CheckDeath(unit);
                }
            }

            if (GameManager.Instance.IsGameOver)
                return;

            PlayerSide ending = currentSide;
            PlayerSide next =
                ending == PlayerSide.Player ? PlayerSide.Opponent : PlayerSide.Player;

            // A skipped turn passes straight back to the side that just ended its turn.
            if (ConsumeSkippedTurn(next))
            {
                Debug.Log($"{next}'s turn is skipped.");
                next = ending;
            }

            // The turn number advances once per round: whenever the Opponent's turn ends,
            // or the Player's turn starts again after the Opponent's was skipped.
            if (ending == PlayerSide.Opponent || next == PlayerSide.Player)
                turnNumber++;

            currentSide = next;
        }
        finally
        {
            endingTurn = false;
        }
        StartTurn();
    }

    public bool IsMyTurn(PlayerSide side)
    {
        return currentSide == side;
    }

    public int GetCurrentMana()
    {
        if (currentSide == PlayerSide.Player)
            return playerMana;

        return opponentMana;
    }

    public int GetMaxMana(PlayerSide side)
    {
        if (side == PlayerSide.Player)
            return playerMaxMana;

        return opponentMaxMana;
    }

    public bool CanSpendMana(PlayerSide side, int amount)
    {
        if (amount < 0)
            return false;

        if (side == PlayerSide.Player)
            return playerMana >= amount;

        return opponentMana >= amount;
    }

    public bool SpendMana(PlayerSide side, int amount)
    {
        if (!CanSpendMana(side, amount))
            return false;

        if (side == PlayerSide.Player)
        {
            playerMana -= amount;
        }
        else
        {
            opponentMana -= amount;
        }

        Debug.Log($"{side} spent {amount} mana. " + $"Remaining: {GetMana(side)}");

        return true;
    }

    public int GetMana(PlayerSide side)
    {
        if (side == PlayerSide.Player)
            return playerMana;

        return opponentMana;
    }

    /// <summary>Returns mana spent on an action that could not complete. Not capped, unlike RestoreMana.</summary>
    public void RefundMana(PlayerSide side, int amount)
    {
        if (amount <= 0)
            return;
        if (side == PlayerSide.Player)
            playerMana += amount;
        else
            opponentMana += amount;
    }

    /// <summary>Restores available mana, capped at this side's current maximum.</summary>
    public int RestoreMana(PlayerSide side, int amount)
    {
        if (amount <= 0)
            return 0;
        int before = GetMana(side);
        int restored = Mathf.Min(amount, Mathf.Max(0, GetMaxMana(side) - before));
        if (side == PlayerSide.Player)
            playerMana += restored;
        else
            opponentMana += restored;
        return restored;
    }

    public void IncreaseMaxMana(PlayerSide side, int amount, bool refillAddedMana = true)
    {
        Debug.Log(
            $"IncreaseMaxMana CALLED: {side}, "
                + $"Amount={amount}, "
                + $"Before={GetMaxMana(side)}"
        );

        if (amount <= 0)
            return;

        if (side == PlayerSide.Player)
        {
            int oldMaxMana = playerMaxMana;

            playerMaxMana = Mathf.Min(playerMaxMana + amount, maxMana);

            if (refillAddedMana)
            {
                int actualIncrease = playerMaxMana - oldMaxMana;

                playerMana = Mathf.Min(playerMana + actualIncrease, playerMaxMana);
            }
        }
        else
        {
            int oldMaxMana = opponentMaxMana;

            opponentMaxMana = Mathf.Min(opponentMaxMana + amount, maxMana);

            if (refillAddedMana)
            {
                int actualIncrease = opponentMaxMana - oldMaxMana;

                opponentMana = Mathf.Min(opponentMana + actualIncrease, opponentMaxMana);
            }
        }

        Debug.Log($"IncreaseMaxMana FINISHED: {side}, " + $"After={GetMaxMana(side)}");
    }
}
