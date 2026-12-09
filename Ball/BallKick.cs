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
     * INPUT / KICK
     * =========================================================================
     */

    private void HandleKickInput(
        CFlashbangProjectile ball)
    {
        if (ball.AbsOrigin == null)
        {
            return;
        }

        DateTime now =
            DateTime.UtcNow;

        foreach (
            var player in
            Utilities.GetPlayers())
        {
            if (!IsAliveHuman(
                    player))
            {
                continue;
            }

            ulong steamId =
                player.SteamID;

            bool useDown =
                (((ulong)player.Buttons) &
                    ButtonUse) != 0;

            bool wasDown =
                _useWasDown.TryGetValue(
                    steamId,
                    out bool old) &&
                old;

            _useWasDown[
                steamId
            ] =
                useDown;

            if (!useDown ||
                wasDown)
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

            if (!IsWithinRange(
                    pawn.AbsOrigin,
                    ball.AbsOrigin,
                    Config.KickRange,
                    Config.KickVerticalTolerance))
            {
                continue;
            }

            /*
             * The kick itself still requires actual close range.
             *
             * No automatic across-wall kick magnet.
             */
            if (!IsBallInFrontOfPlayer(
                    player,
                    ball.AbsOrigin,
                    -0.20f
                ))
            {
                continue;
            }

            if (_lastKick.TryGetValue(
                    steamId,
                    out DateTime lastKick) &&
                (now - lastKick)
                    .TotalMilliseconds <
                Config.KickCooldownMs)
            {
                continue;
            }

            KickBall(
                player,
                ball
            );

            _lastKick[
                steamId
            ] =
                now;

            break;
        }
    }

    private void KickBall(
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

        ForceBallToPlayer(
            player,
            ball
        );

        if (ball.AbsOrigin == null)
        {
            return;
        }

        float pitch =
            Math.Clamp(
                NormalizePitch(
                    pawn.EyeAngles.X
                ),
                -Config.PitchLimit,
                Config.PitchLimit
            );

        float yaw =
            pawn.EyeAngles.Y;

        bool lowKick =
            pitch >=
            Config.LowKickStartPitch;

        /*
         * 1.6 SoccerJam principle:
         *
         * velocity_by_aim uses ONE kick speed and lets the crosshair vector
         * distribute that speed between horizontal and vertical components.
         *
         * That naturally means:
         * - higher aim = more vertical, less horizontal distance
         * - straight aim = mostly forward
         * - downward aim = real floor shot
         */
        float trajectoryPitch;

        if (pitch < 0.0f)
        {
            /*
             * Looking up must NOT map 1:1 to the ball angle.
             *
             * At maximum player look-up, the ball only receives about a
             * 28-degree upward launch. This keeps it a useful lob instead of
             * a vertical cannon shot.
             */
            float upT =
                Math.Clamp(
                    -pitch /
                        Config.PitchLimit,
                    0.0f,
                    1.0f
                );

            trajectoryPitch =
                -Lerp(
                    5.0f,
                    28.0f,
                    upT
                );
        }
        else if (!lowKick)
        {
            /*
             * Slightly looking down still gives the requested small rising
             * pass instead of immediately driving the ball into the ground.
             */
            float downT =
                Math.Clamp(
                    pitch /
                        Config.LowKickStartPitch,
                    0.0f,
                    1.0f
                );

            trajectoryPitch =
                Lerp(
                    -5.0f,
                    -0.5f,
                    downT
                );
        }
        else
        {
            /*
             * Deliberate floor kick is sharper than the literal view angle.
             * This makes jump/strafe + aim down produce a proper floor bounce.
             */
            float downT =
                Math.Clamp(
                    (
                        pitch -
                        Config.LowKickStartPitch
                    ) /
                    MathF.Max(
                        1.0f,
                        Config.PitchLimit -
                        Config.LowKickStartPitch
                    ),
                    0.0f,
                    1.0f
                );

            trajectoryPitch =
                Lerp(
                    48.0f,
                    75.0f,
                    downT
                );
        }

        var aimDirection =
            GetAimVector(
                new QAngle(
                    trajectoryPitch,
                    yaw,
                    0.0f
                )
            );

        float playerHorizontalSpeed =
            0.0f;

        float forwardCarry =
            0.0f;

        if (pawn.AbsVelocity != null)
        {
            playerHorizontalSpeed =
                MathF.Sqrt(
                    pawn.AbsVelocity.X *
                        pawn.AbsVelocity.X +
                    pawn.AbsVelocity.Y *
                        pawn.AbsVelocity.Y
                );

            var flatForward =
                GetFlatForwardVector(
                    pawn.EyeAngles
                );

            float velocityAlongAim =
                pawn.AbsVelocity.X *
                    flatForward.X +
                pawn.AbsVelocity.Y *
                    flatForward.Y;

            forwardCarry =
                MathF.Max(
                    0.0f,
                    velocityAlongAim
                ) *
                Config.PlayerHorizontalVelocityCarry;
        }

        float speedRatio =
            Config.PlayerSpeedReference >
                0.001f
                ? playerHorizontalSpeed /
                    Config.PlayerSpeedReference
                : 1.0f;

        /*
         * Keep the movement influence modest so the classic ~650 power is
         * still the dominant factor.
         */
        float movementMultiplier =
            Math.Clamp(
                0.94f +
                    speedRatio *
                    0.06f,
                Config.PlayerSpeedMinKickMultiplier,
                Config.PlayerSpeedMaxKickMultiplier
            );

        float kickSpeed =
            Config.KickForce *
                movementMultiplier +
            forwardCarry;

        kickSpeed =
            Math.Min(
                kickSpeed,
                Config.MaxHorizontalKickSpeed
            );

        /*
         * Unlike the previous versions there is NO jump multiplier here.
         *
         * Classic velocity_by_aim does not turn jumping into a second power
         * multiplier, which is exactly what caused the intercontinental shots.
         */
        var velocity =
            new Vector(
                aimDirection.X *
                    kickSpeed,

                aimDirection.Y *
                    kickSpeed,

                aimDirection.Z *
                    kickSpeed
            );

        /*
         * Final hard safety caps.
         */
        float horizontalSpeed =
            MathF.Sqrt(
                velocity.X *
                    velocity.X +
                velocity.Y *
                    velocity.Y
            );

        if (horizontalSpeed >
                Config.MaxHorizontalKickSpeed &&
            horizontalSpeed >
                0.001f)
        {
            float scale =
                Config.MaxHorizontalKickSpeed /
                    horizontalSpeed;

            velocity.X *=
                scale;

            velocity.Y *=
                scale;
        }

        velocity.Z =
            Math.Clamp(
                velocity.Z,
                -Config.MaxDownwardKickSpeed,
                Config.MaxUpwardKickSpeed
            );

        var kickPosition =
            new Vector(
                ball.AbsOrigin.X,
                ball.AbsOrigin.Y,
                ball.AbsOrigin.Z +
                    2.0f
            );

        /*
         * Start every kick with a completely fresh grenade projectile.
         * This clears Valve's hidden grenade lifecycle state between kicks,
         * without recreating the entity on every bounce.
         */
        var oldBall = ball;

        bool created =
            CreateBall(
                kickPosition,
                new QAngle(
                    0.0f,
                    yaw,
                    0.0f
                ),
                velocity,
                false
            );

        if (!created ||
            _ball == null ||
            !_ball.IsValid)
        {
            /*
             * Creation failed: keep the current ball alive and kick it using
             * the fallback path rather than losing the ball entirely.
             */
            _ball = oldBall;
            _intentionallyResting = false;
            _refreshPending = false;
            _unexpectedStopTicks = 0;
            _lastBouncePosition = null;
            _samePlaceBounceCount = 0;

            oldBall.Bounces = 0;
            oldBall.TicksAtZeroVelocity = 0;

            ForceNativeGrenadeMovement(
                oldBall
            );

            EnsureBallVisible(
                oldBall
            );

            oldBall.Teleport(
                kickPosition,
                new QAngle(
                    0.0f,
                    yaw,
                    0.0f
                ),
                velocity
            );

            oldBall.AcceptInput(
                "Wake"
            );
        }
        else
        {
            try
            {
                if (oldBall.IsValid)
                {
                    oldBall.Remove();
                }
            }
            catch
            {
            }

            _intentionallyResting = false;
            _refreshPending = false;
            _unexpectedStopTicks = 0;
            _lastBouncePosition = null;
            _samePlaceBounceCount = 0;
        }

        _controllerSteamId =
            0;

        _controlLockedUntil =
            DateTime.UtcNow
                .AddMilliseconds(
                    Config.ControlAfterKickDelayMs
                );

        _lastKickerSteamId =
            player.SteamID;

        _lastKickerPickupBlockedUntil =
            DateTime.UtcNow
                .AddMilliseconds(
                    lowKick
                        ? Config.LowKickPickupBlockMs
                        : Config.KickerPickupBlockMs
                );

        PlayProximitySound(
            BallKickedSound,
            kickPosition,
            Config.SoundRadius
        );
    }

}
