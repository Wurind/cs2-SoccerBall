using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Utils;

namespace SoccerBall;

public sealed partial class SoccerBallPlugin
{
    private void EnsureBallState(
        CFlashbangProjectile ball)
    {
        if (!ball.IsValid ||
            _intentionallyResting)
        {
            return;
        }

        if (ball.MoveType != MoveType_t.MOVETYPE_FLYGRAVITY ||
            ball.ActualMoveType != MoveType_t.MOVETYPE_FLYGRAVITY ||
            ball.MoveCollide != MoveCollide_t.MOVECOLLIDE_FLY_CUSTOM)
        {
            ForceNativeGrenadeMovement(ball);

            _unexpectedStopTicks =
                Math.Max(
                    _unexpectedStopTicks,
                    1
                );
        }

        /*
         * Valve is allowed to calculate the actual collision/bounce velocity.
         * We only prevent its public grenade lifecycle counters from killing
         * the soccer ball while it is still active.
         */
        ball.TicksAtZeroVelocity = 0;
        ConfigureBall(ball);
    }

    private void HandleStuckWatchdog(
        CFlashbangProjectile ball)
    {
        if (_intentionallyResting ||
            _refreshPending ||
            _controllerSteamId != 0)
        {
            _unexpectedStopTicks = 0;
            return;
        }

        var velocity = ball.AbsVelocity;

        if (velocity == null)
        {
            _unexpectedStopTicks++;
        }
        else
        {
            float speed = Length3D(velocity);

            if (speed <= Config.UnexpectedStopSpeed)
            {
                _unexpectedStopTicks++;
            }
            else
            {
                _unexpectedStopTicks = 0;
            }
        }

        if (_unexpectedStopTicks >= Config.UnexpectedStopTicks)
        {
            RefreshBallAtRest(ball);
        }
    }

    private void HandleBounceState(
        CFlashbangProjectile ball)
    {
        if (_intentionallyResting ||
            _refreshPending ||
            ball.Bounces <= 0 ||
            ball.AbsOrigin == null)
        {
            return;
        }

        var position =
            new Vector(
                ball.AbsOrigin.X,
                ball.AbsOrigin.Y,
                ball.AbsOrigin.Z
            );

        var velocity = ball.AbsVelocity;

        float speed =
            velocity == null
                ? 0.0f
                : Length3D(velocity);

        if (_lastBouncePosition != null)
        {
            float dx =
                position.X - _lastBouncePosition.X;

            float dy =
                position.Y - _lastBouncePosition.Y;

            float dz =
                position.Z - _lastBouncePosition.Z;

            float distance =
                MathF.Sqrt(
                    dx * dx +
                    dy * dy +
                    dz * dz
                );

            if (distance <= Config.SamePlaceBounceDistance)
            {
                _samePlaceBounceCount++;
            }
            else
            {
                _samePlaceBounceCount = 1;
            }
        }
        else
        {
            _samePlaceBounceCount = 1;
        }

        _lastBouncePosition =
            new Vector(
                position.X,
                position.Y,
                position.Z
            );

        if ((DateTime.UtcNow - _lastBounceSound)
                .TotalMilliseconds >=
            Config.BounceSoundCooldownMs)
        {
            PlayProximitySound(
                BallBounceSound,
                position,
                Config.SoundRadius
            );

            _lastBounceSound = DateTime.UtcNow;
        }

        /*
         * IMPORTANT:
         * Do NOT recreate the projectile here. Replacing it on every ground
         * contact creates the visible twitch/flicker and repeated contact loop.
         * Let Valve finish the bounce it has already calculated.
         */
        ball.Bounces = 0;
        ball.TicksAtZeroVelocity = 0;

        if (_samePlaceBounceCount >= Config.SamePlaceBounceLimit &&
            speed <= Config.RestSpeedThreshold)
        {
            RefreshBallAtRest(ball);
        }
    }

    private void RefreshBallAtRest(
        CFlashbangProjectile oldBall)
    {
        if (_refreshPending ||
            !oldBall.IsValid ||
            oldBall.AbsOrigin == null)
        {
            return;
        }

        _refreshPending = true;

        var position =
            new Vector(
                oldBall.AbsOrigin.X,
                oldBall.AbsOrigin.Y,
                oldBall.AbsOrigin.Z + 0.5f
            );

        var rotation =
            oldBall.AbsRotation == null
                ? new QAngle(
                    0.0f,
                    0.0f,
                    0.0f
                )
                : new QAngle(
                    oldBall.AbsRotation.X,
                    oldBall.AbsRotation.Y,
                    oldBall.AbsRotation.Z
                );

        /*
         * Create the clean resting body first so clients never receive a frame
         * where the soccer ball does not exist.
         */
        bool created =
            CreateBall(
                position,
                rotation,
                new Vector(
                    0.0f,
                    0.0f,
                    0.0f
                ),
                true
            );

        if (!created ||
            _ball == null ||
            !_ball.IsValid)
        {
            _refreshPending = false;

            if (oldBall.IsValid)
            {
                _ball = oldBall;
                oldBall.Bounces = 0;
                oldBall.TicksAtZeroVelocity = 0;
            }

            return;
        }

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

        _intentionallyResting = true;
        _controllerSteamId = 0;
        _lastBouncePosition = null;
        _samePlaceBounceCount = 0;
        _unexpectedStopTicks = 0;
        _refreshPending = false;
    }

    private void PutCurrentBallIntoRestState(
        CFlashbangProjectile ball,
        Vector position,
        QAngle angles)
    {
        if (!ball.IsValid)
        {
            return;
        }

        EnsureBallVisible(ball);
        ConfigureBall(ball);

        ball.Bounces = 0;
        ball.TicksAtZeroVelocity = 0;

        ball.Teleport(
            position,
            angles,
            new Vector(
                0.0f,
                0.0f,
                0.0f
            )
        );

        ball.MoveType =
            MoveType_t.MOVETYPE_NONE;

        ball.ActualMoveType =
            MoveType_t.MOVETYPE_NONE;

        ball.PreviouslySetMoveType =
            MoveType_t.MOVETYPE_NONE;

        _intentionallyResting = true;
        _controllerSteamId = 0;
        _lastBouncePosition = null;
        _samePlaceBounceCount = 0;
        _unexpectedStopTicks = 0;
    }
}