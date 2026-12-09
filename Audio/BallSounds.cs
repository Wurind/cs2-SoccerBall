using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Core.Capabilities;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Timers;
using CounterStrikeSharp.API.Modules.Utils;

namespace SoccerBall;

public sealed partial class SoccerBallPlugin
{
    /*
     * =========================================================================
     * CUSTOM PROXIMITY SOUND
     * =========================================================================
     */

    private static void PlaySoundForPlayer(
        CCSPlayerController player,
        string sound)
    {
        try
        {
            if (!player.IsValid)
            {
                return;
            }

            player.ExecuteClientCommand(
                $"play \"{sound}\""
            );
        }
        catch
        {
        }
    }

    private void PlayProximitySound(
        string sound,
        Vector origin,
        float radius)
    {
        if (!Config.EnableSounds)
        {
            return;
        }

        float radiusSquared =
            radius *
                radius;

        foreach (
            var player in
            Utilities.GetPlayers())
        {
            if (!player.IsValid ||
                player.IsBot ||
                player.IsHLTV)
            {
                continue;
            }

            var pawn =
                player.PlayerPawn.Value;

            if (pawn == null ||
                !pawn.IsValid ||
                pawn.AbsOrigin == null)
            {
                continue;
            }

            float dx =
                pawn.AbsOrigin.X -
                    origin.X;

            float dy =
                pawn.AbsOrigin.Y -
                    origin.Y;

            float dz =
                pawn.AbsOrigin.Z -
                    origin.Z;

            float distanceSquared =
                dx * dx +
                dy * dy +
                dz * dz;

            if (distanceSquared <=
                radiusSquared)
            {
                PlaySoundForPlayer(
                    player,
                    sound
                );
            }
        }
    }
}
