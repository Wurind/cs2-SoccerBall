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
     * PICKUP SEARCH
     * =========================================================================
     */

    private CCSPlayerController?
        FindCurrentController()
    {
        if (_controllerSteamId ==
            0)
        {
            return null;
        }

        foreach (
            var player in
            Utilities.GetPlayers())
        {
            if (!IsAliveHuman(
                    player))
            {
                continue;
            }

            if (player.SteamID ==
                _controllerSteamId)
            {
                return player;
            }
        }

        return null;
    }

    private CCSPlayerController?
        FindNearestPickupPlayer(
            Vector ballPosition)
    {
        CCSPlayerController? nearest =
            null;

        /*
         * Acquisition is intentionally contact-range only. Existing configs
         * from older versions may still contain a much larger ControlRadius,
         * so clamp it here as a safety ceiling.
         */
        float nearestDistance =
            MathF.Min(
                Config.ControlRadius,
                32.0f
            );

        foreach (
            var player in
            Utilities.GetPlayers())
        {
            if (!IsAliveHuman(
                    player))
            {
                continue;
            }

            /*
             * Do not instantly hand the ball back to the player who just
             * kicked it. This is especially important for floor kicks.
             */
            if (player.SteamID ==
                    _lastKickerSteamId &&
                DateTime.UtcNow <
                    _lastKickerPickupBlockedUntil)
            {
                continue;
            }

            var pawn =
                player.PlayerPawn.Value;

            if (pawn == null ||
                pawn.AbsOrigin == null)
            {
                continue;
            }

            float verticalDistance =
                MathF.Abs(
                    pawn.AbsOrigin.Z -
                        ballPosition.Z
                );

            if (verticalDistance >
                MathF.Min(
                    Config.ControlVerticalTolerance,
                    42.0f
                ))
            {
                continue;
            }

            float dx =
                ballPosition.X -
                    pawn.AbsOrigin.X;

            float dy =
                ballPosition.Y -
                    pawn.AbsOrigin.Y;

            float distance =
                MathF.Sqrt(
                    dx * dx +
                    dy * dy
                );

            if (distance <=
                    0.001f ||
                distance >
                    nearestDistance)
            {
                continue;
            }

            /*
             * Facing test.
             *
             * The player must have the ball roughly in front of them.
             */
            var forward =
                GetFlatForwardVector(
                    pawn.EyeAngles
                );

            float nx =
                dx /
                    distance;

            float ny =
                dy /
                    distance;

            float facingDot =
                forward.X *
                    nx +
                forward.Y *
                    ny;

            if (facingDot <
                Config.PickupFacingDot)
            {
                continue;
            }

            nearestDistance =
                distance;

            nearest =
                player;
        }

        return nearest;
    }

    private bool IsBallInFrontOfPlayer(
        CCSPlayerController player,
        Vector ballPosition,
        float minimumDot)
    {
        var pawn =
            player.PlayerPawn.Value;

        if (pawn == null ||
            pawn.AbsOrigin == null)
        {
            return false;
        }

        float dx =
            ballPosition.X -
                pawn.AbsOrigin.X;

        float dy =
            ballPosition.Y -
                pawn.AbsOrigin.Y;

        float distance =
            MathF.Sqrt(
                dx * dx +
                dy * dy
            );

        if (distance <=
            0.001f)
        {
            return true;
        }

        var forward =
            GetFlatForwardVector(
                pawn.EyeAngles
            );

        float dot =
            forward.X *
                (
                    dx /
                        distance
                ) +
            forward.Y *
                (
                    dy /
                        distance
                );

        return
            dot >=
                minimumDot;
    }

}
