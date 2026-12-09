using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;

namespace SoccerBall;

public sealed partial class SoccerBallPlugin
{
    private static bool HasBallPermission(CCSPlayerController player, string? permission)
    {
        if (!player.IsValid || player.IsBot || player.IsHLTV)
            return false;

        // An empty or null flag allows all human players.
        permission = permission?.Trim() ?? string.Empty;
        return permission.Length == 0 || AdminManager.PlayerHasPermissions(player, permission);
    }

    public bool CanSpawnBall(CCSPlayerController player) =>
        HasBallPermission(player, Config.UseCommandsFlag);

    public bool CanRemoveBall(CCSPlayerController player) =>
        HasBallPermission(player, Config.UseCommandsFlag);

    public bool TrySpawnForPlayer(CCSPlayerController player) =>
        CanSpawnBall(player) && IsAliveHuman(player) && SpawnBallForPlayer(player);

    public bool TryRemoveForPlayer(CCSPlayerController player)
    {
        if (!CanRemoveBall(player) || !BallExists())
            return false;

        RemoveBall();
        return true;
    }

    private void RegisterBallCommands()
    {
        if (!Config.EnableCommands)
            return;

        AddCommand("css_ball", "Spawn the soccer ball in front of you.", OnBallCommand);
        AddCommand("css_ballremove", "Remove the soccer ball.", OnBallRemoveCommand);
    }

    private void OnBallCommand(CCSPlayerController? player, CommandInfo command)
    {
        if (Config.EnableCommands && player is { IsValid: true })
            SpawnWithFeedback(player);
    }

    private void OnBallRemoveCommand(CCSPlayerController? player, CommandInfo command)
    {
        if (Config.EnableCommands && player is { IsValid: true })
            RemoveWithFeedback(player);
    }

    private void SpawnWithFeedback(CCSPlayerController player)
    {
        if (!player.IsValid)
            return;
        if (!CanSpawnBall(player))
            player.PrintToChat(" [SoccerBall] You do not have permission to spawn the ball.");
        else if (!IsAliveHuman(player))
            player.PrintToChat(" [SoccerBall] You must be alive to spawn the ball.");
        else
            player.PrintToChat(TrySpawnForPlayer(player)
                ? " [SoccerBall] Ball spawned."
                : " [SoccerBall] Could not spawn the ball.");
    }

    private void RemoveWithFeedback(CCSPlayerController player)
    {
        if (!player.IsValid)
            return;
        if (!CanRemoveBall(player))
            player.PrintToChat(" [SoccerBall] You do not have permission to remove the ball.");
        else
            player.PrintToChat(TryRemoveForPlayer(player)
                ? " [SoccerBall] Ball removed."
                : " [SoccerBall] No ball is currently spawned.");
    }
}
