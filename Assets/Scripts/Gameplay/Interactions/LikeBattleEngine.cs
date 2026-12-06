using System;
using System.Collections.Generic;
using UnityEngine;

public class LikeBattleEngine : MonoBehaviour
{
    private int likesPerStrongAttack = 5;

    public enum Team
    {
        None,
        TeamLeft,
        TeamRight
    }

    [Serializable]
    public class BattleCommand
    {
        public Team team;
        public string command;
        public string username;
        public int likes;

        public BattleCommand(
            Team team,
            string command,
            string username)
        {
            this.team = team;
            this.command = command;
            this.username = username;
            likes = 0;
        }
    }

    // =========================================================
    // STATE
    // =========================================================

    private readonly List<BattleCommand> commandHistory =
        new List<BattleCommand>();

    // Cada usuário possui seu próprio time/comando
    private readonly Dictionary<string, BattleCommand> userCommands =
        new Dictionary<string, BattleCommand>();

    // Mantido para compatibilidade com outros scripts
    // Representa o último usuário que selecionou um time.
    private BattleCommand currentCommand;

    // =========================================================
    // EVENTS
    // =========================================================

    public event Action<Team> OnTeamSelected;

    public event Action<Team, int, string> OnStrongAttack;

    // =========================================================
    // COMMAND
    // =========================================================

    public void ProcessComment(
    string comment,
    string username,
    string leftCommand,
    string rightCommand)
    {
        if (inputLocked)
            return;

        if (string.IsNullOrWhiteSpace(comment))
            return;

        if (string.IsNullOrWhiteSpace(username))
            return;

        string normalized =
            comment.Trim().ToLowerInvariant();

        string left =
            (leftCommand ?? string.Empty)
                .Trim()
                .ToLowerInvariant();

        string right =
            (rightCommand ?? string.Empty)
                .Trim()
                .ToLowerInvariant();

        Team selectedTeam = Team.None;

        if (!string.IsNullOrEmpty(left) &&
            normalized == left)
        {
            selectedTeam = Team.TeamLeft;
        }
        else if (!string.IsNullOrEmpty(right) &&
                 normalized == right)
        {
            selectedTeam = Team.TeamRight;
        }

        if (selectedTeam == Team.None)
        {
            Debug.Log(
                $"LIKE ENGINE → COMMENT IGNORED → " +
                $"USER=@{username} → {comment}"
            );

            return;
        }

        SelectTeam(
            selectedTeam,
            normalized,
            username,
            username.Trim().ToLowerInvariant()
        );
    }

    private void SelectTeam(
    Team team,
    string command,
    string username,
    string userKey)
    {
        // Usuário já possui um time
        if (userCommands.TryGetValue(
            userKey,
            out BattleCommand existingCommand))
        {
            // Já está nesse mesmo time.
            // Não cria outro comando e NÃO zera os likes.
            if (existingCommand.team == team)
            {
                Debug.Log(
                    $"LIKE ENGINE → TEAM ALREADY SELECTED → " +
                    $"USER=@{username} → " +
                    $"TEAM={team}"
                );

                return;
            }
        }

        // Usuário não possui time ou mudou de time.
        // Cria um novo comando.
        BattleCommand battleCommand =
            new BattleCommand(
                team,
                command,
                username
            );

        userCommands[userKey] = battleCommand;

        commandHistory.Add(battleCommand);

        currentCommand = battleCommand;

        Debug.Log(
            $"LIKE ENGINE → TEAM SELECTED → " +
            $"USER=@{username} → " +
            $"TEAM={team} → " +
            $"{command}"
        );

        OnTeamSelected?.Invoke(team);
    }

    public void AddLikes(
        int amount,
        string username)
    {
        if (inputLocked)
            return;

        if (amount <= 0)
            return;

        if (string.IsNullOrWhiteSpace(username))
            return;

        string userKey =
            username.Trim().ToLowerInvariant();

        // =====================================================
        // IMPORTANT:
        // O usuário precisa ter escolhido um time primeiro.
        // =====================================================

        if (!userCommands.TryGetValue(
            userKey,
            out BattleCommand command))
        {
            Debug.LogWarning(
                $"LIKE ENGINE → LIKE IGNORED → " +
                $"USER HAS NO TEAM → " +
                $"@{username} → " +
                $"AMOUNT={amount}"
            );

            return;
        }

        command.likes += amount;

        Debug.Log(
            $"LIKE ENGINE → LIKES ADDED → " +
            $"USER=@{username} → " +
            $"TEAM={command.team} → " +
            $"AMOUNT={amount} → " +
            $"TOTAL={command.likes}"
        );

        ProcessStrongAttacks(
            command,
            username
        );
    }

    private bool inputLocked;

    public void SetInputLocked(bool locked)
    {
        inputLocked = locked;

        if (locked)
        {
            // Muito importante:
            // descarta likes acumulados durante vitória/pre-battle.
            foreach (BattleCommand command in userCommands.Values)
            {
                command.likes = 0;
            }
        }
    }

    public void ResetBattleState()
    {
        // =====================================================
        // RESET DE SELEÇÃO DE TIMES
        // =====================================================

        userCommands.Clear();

        commandHistory.Clear();

        currentCommand = null;

        Debug.Log(
            "LIKE ENGINE → BATTLE RESET → " +
            "ALL TEAM SELECTIONS CLEARED"
        );
    }

    // =========================================================
    // STRONG ATTACK
    // =========================================================

    private void ProcessStrongAttacks(
        BattleCommand command,
        string username)
    {
        int attackCount =
            command.likes /
            likesPerStrongAttack;

        if (attackCount <= 0)
            return;

        command.likes -=
            attackCount * likesPerStrongAttack;

        for (int i = 0; i < attackCount; i++)
        {
            Debug.Log(
                $"LIKE ENGINE → STRONG ATTACK → " +
                $"TEAM={command.team} → " +
                $"USER=@{username} → " +
                $"ATTACK {i + 1}/{attackCount}"
            );

            OnStrongAttack?.Invoke(
                command.team,
                1,
                username
            );
        }
    }

    // =========================================================
    // DEBUG / STATE
    // =========================================================

    public Team CurrentTeam
    {
        get
        {
            if (currentCommand == null)
                return Team.None;

            return currentCommand.team;
        }
    }

    public int CurrentLikes
    {
        get
        {
            if (currentCommand == null)
                return 0;

            return currentCommand.likes;
        }
    }

    public int CommandCount =>
        commandHistory.Count;

    public BattleCommand CurrentCommand =>
        currentCommand;

    public IReadOnlyList<BattleCommand> CommandHistory =>
        commandHistory;
}