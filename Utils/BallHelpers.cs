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
     * HELPERS
     * =========================================================================
     */

    private bool BallExists()
    {
        return
            _ball != null &&
            _ball.IsValid;
    }

    private static bool IsAliveHuman(
        CCSPlayerController player)
    {
        if (!player.IsValid ||
            player.IsBot ||
            player.IsHLTV)
        {
            return false;
        }

        var pawn =
            player.PlayerPawn.Value;

        return
            pawn != null &&
            pawn.IsValid &&
            pawn.LifeState ==
                (byte)
                LifeState_t.LIFE_ALIVE;
    }

    private static bool IsWithinRange(
        Vector playerPosition,
        Vector ballPosition,
        float horizontalRadius,
        float verticalTolerance)
    {
        float verticalDistance =
            MathF.Abs(
                playerPosition.Z -
                    ballPosition.Z
            );

        if (verticalDistance >
            verticalTolerance)
        {
            return false;
        }

        return
            Distance2D(
                playerPosition,
                ballPosition
            ) <=
            horizontalRadius;
    }

    private static float Distance2D(
        Vector a,
        Vector b)
    {
        float dx =
            a.X -
                b.X;

        float dy =
            a.Y -
                b.Y;

        return
            MathF.Sqrt(
                dx * dx +
                dy * dy
            );
    }

    private static float Length3D(
        Vector value)
    {
        return
            MathF.Sqrt(
                value.X *
                    value.X +
                value.Y *
                    value.Y +
                value.Z *
                    value.Z
            );
    }

    private static float Lerp(
        float a,
        float b,
        float t)
    {
        return
            a +
            (
                b -
                a
            ) *
            t;
    }

    private static float NormalizePitch(
        float pitch)
    {
        while (pitch >
            180.0f)
        {
            pitch -=
                360.0f;
        }

        while (pitch <
            -180.0f)
        {
            pitch +=
                360.0f;
        }

        return
            Math.Clamp(
                pitch,
                -89.0f,
                89.0f
            );
    }

    private static Vector GetAimVector(
        QAngle angles)
    {
        float pitch =
            angles.X *
            (
                MathF.PI /
                180.0f
            );

        float yaw =
            angles.Y *
            (
                MathF.PI /
                180.0f
            );

        float cosPitch =
            MathF.Cos(
                pitch
            );

        return
            new Vector(
                cosPitch *
                    MathF.Cos(
                        yaw
                    ),

                cosPitch *
                    MathF.Sin(
                        yaw
                    ),

                -MathF.Sin(
                    pitch
                )
            );
    }

    private static Vector
        GetFlatForwardVector(
            QAngle angles)
    {
        float yaw =
            angles.Y *
            (
                MathF.PI /
                180.0f
            );

        return
            new Vector(
                MathF.Cos(
                    yaw
                ),

                MathF.Sin(
                    yaw
                ),

                0.0f
            );
    }

}
