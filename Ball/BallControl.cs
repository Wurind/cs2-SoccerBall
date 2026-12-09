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
     * POSSESSION / CONTROL
     * =========================================================================
     */

    private void HandleControl(
        CFlashbangProjectile ball)
    {
        if (ball.AbsOrigin == null ||
            _refreshPending)
        {
            return;
        }

        if (DateTime.UtcNow <
            _controlLockedUntil)
        {
            return;
        }

        if (_lastKickerSteamId !=
                0 &&
            DateTime.UtcNow >=
                _lastKickerPickupBlockedUntil)
        {
            _lastKickerSteamId =
                0;
        }

        CCSPlayerController? controller =
            FindCurrentController();

        /*
         * Existing controller can retain possession over a wider break radius.
         */
        if (controller != null)
        {
            var pawn =
                controller.PlayerPawn.Value;

            if (pawn == null ||
                pawn.AbsOrigin == null ||
                !IsWithinRange(
                    pawn.AbsOrigin,
                    ball.AbsOrigin,
                    MathF.Min(
                        Config.ControlBreakDistance,
                        95.0f
                    ),
                    MathF.Min(
                        Config.ControlBreakVerticalTolerance,
                        90.0f
                    )))
            {
                _controllerSteamId =
                    0;

                controller =
                    null;
            }
        }

        /*
         * Acquire a NEW controller only at very close range and in front.
         */
        if (controller == null)
        {
            controller =
                FindNearestPickupPlayer(
                    ball.AbsOrigin
                );

            if (controller == null)
            {
                return;
            }

            ForceBallToPlayer(
                controller,
                ball
            );

            _controllerSteamId =
                controller.SteamID;

            if (ball.AbsOrigin != null)
            {
                PlayProximitySound(
                    BallGotSound,
                    ball.AbsOrigin,
                    Config.SoundRadius
                );
            }
        }

        ApplyDribbleControl(
            controller,
            ball
        );
    }

    private void ForceBallToPlayer(
        CCSPlayerController player,
        CFlashbangProjectile ball)
    {
        var pawn =
            player.PlayerPawn.Value;

        if (pawn == null ||
            !pawn.IsValid ||
            pawn.AbsOrigin == null)
        {
            return;
        }

        var forward =
            GetFlatForwardVector(
                pawn.EyeAngles
            );

        var position =
            new Vector(
                pawn.AbsOrigin.X +
                    forward.X *
                        Config.DribbleDistance,

                pawn.AbsOrigin.Y +
                    forward.Y *
                        Config.DribbleDistance,

                pawn.AbsOrigin.Z +
                    Config.DribbleHeight
            );

        /*
         * Explicitly revive the ball.
         *
         * If the previous state was our own MOVETYPE_NONE rest state, this
         * immediately returns it to FLYGRAVITY.
         */
        _intentionallyResting =
            false;

        _refreshPending =
            false;

        _unexpectedStopTicks =
            0;

        ball.Bounces =
            0;

        ball.TicksAtZeroVelocity =
            0;

        ForceNativeGrenadeMovement(
            ball
        );

        EnsureBallVisible(
            ball
        );

        ball.Teleport(
            position,
            new QAngle(
                0.0f,
                pawn.EyeAngles.Y,
                0.0f
            ),
            new Vector(
                0.0f,
                0.0f,
                0.0f
            )
        );

        ball.AcceptInput(
            "Wake"
        );

        _lastBouncePosition =
            null;

        _samePlaceBounceCount =
            0;
    }

    private void ApplyDribbleControl(
        CCSPlayerController player,
        CFlashbangProjectile ball)
    {
        var pawn =
            player.PlayerPawn.Value;

        if (pawn == null ||
            pawn.AbsOrigin == null ||
            ball.AbsOrigin == null)
        {
            return;
        }

        _intentionallyResting =
            false;

        ForceNativeGrenadeMovement(
            ball
        );

        /*
         * Target is comfortably in front of the player.
         *
         * This is far enough not to act as a brake against the player's own
         * movement, but close enough to feel controlled.
         */
        var forward =
            GetFlatForwardVector(
                pawn.EyeAngles
            );

        var target =
            new Vector(
                pawn.AbsOrigin.X +
                    forward.X *
                        Config.DribbleDistance,

                pawn.AbsOrigin.Y +
                    forward.Y *
                        Config.DribbleDistance,

                pawn.AbsOrigin.Z +
                    Config.DribbleHeight
            );

        float dx =
            target.X -
                ball.AbsOrigin.X;

        float dy =
            target.Y -
                ball.AbsOrigin.Y;

        float dz =
            target.Z -
                ball.AbsOrigin.Z;

        float velocityX =
            dx *
                Config.ControlStrength;

        float velocityY =
            dy *
                Config.ControlStrength;

        float velocityZ =
            dz *
                (
                    Config.ControlStrength *
                        0.65f
                );

        float horizontalSpeed =
            MathF.Sqrt(
                velocityX *
                    velocityX +
                velocityY *
                    velocityY
            );

        if (horizontalSpeed >
                Config.MaxControlSpeed &&
            horizontalSpeed >
                0.001f)
        {
            float scale =
                Config.MaxControlSpeed /
                    horizontalSpeed;

            velocityX *=
                scale;

            velocityY *=
                scale;
        }

        /*
         * Carry player velocity so running with the ball does not cause the
         * ball controller to act like a brake.
         */
        if (pawn.AbsVelocity != null)
        {
            velocityX +=
                pawn.AbsVelocity.X *
                    Config.PlayerVelocityCarry;

            velocityY +=
                pawn.AbsVelocity.Y *
                    Config.PlayerVelocityCarry;
        }

        ball.Bounces =
            0;

        ball.TicksAtZeroVelocity =
            0;

        ball.Teleport(
            ball.AbsOrigin,
            new QAngle(
                0.0f,
                pawn.EyeAngles.Y,
                0.0f
            ),
            new Vector(
                velocityX,
                velocityY,
                velocityZ
            )
        );

        ball.AcceptInput(
            "Wake"
        );
    }

}
