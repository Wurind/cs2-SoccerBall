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
     * PUBLIC BALL API
     * =========================================================================
     */

    public bool IsBallSpawned()
    {
        return
            BallExists();
    }

    public bool SpawnBallForPlayer(
        CCSPlayerController player)
    {
        /*
         * Always enforce one ball.
         */
        RemoveBall();

        return
            SpawnBallInFrontOfPlayer(
                player
            );
    }

    public bool SpawnBallInFrontOfPlayer(
        CCSPlayerController player)
    {
        if (BallExists())
        {
            return false;
        }

        var pawn =
            player.PlayerPawn.Value;

        if (pawn == null ||
            !pawn.IsValid ||
            pawn.AbsOrigin == null)
        {
            return false;
        }

        /*
         * Simon/test spawn now follows the crosshair direction instead of
         * dropping the ball at the player's feet.
         *
         * Without a world trace API in this plugin, we project the crosshair
         * forward and intersect it with approximately the player's ground
         * plane. If the player is not looking downward enough to produce a
         * useful intersection, use a fixed forward distance.
         */
        var aim =
            GetAimVector(
                pawn.EyeAngles
            );

        float spawnDistance =
            420.0f;

        if (aim.Z < -0.08f)
        {
            /*
             * Eye height is roughly 64 units above the ground. Solve the ray
             * distance needed to reach the player's floor plane.
             */
            float floorDistance =
                64.0f /
                    -aim.Z;

            spawnDistance =
                Math.Clamp(
                    floorDistance,
                    100.0f,
                    850.0f
                );
        }

        float horizontalLength =
            MathF.Sqrt(
                aim.X * aim.X +
                aim.Y * aim.Y
            );

        float nx;
        float ny;

        if (horizontalLength >
            0.001f)
        {
            nx =
                aim.X /
                    horizontalLength;

            ny =
                aim.Y /
                    horizontalLength;
        }
        else
        {
            var flat =
                GetFlatForwardVector(
                    pawn.EyeAngles
                );

            nx =
                flat.X;

            ny =
                flat.Y;
        }

        var position =
            new Vector(
                pawn.AbsOrigin.X +
                    nx *
                    spawnDistance,

                pawn.AbsOrigin.Y +
                    ny *
                    spawnDistance,

                pawn.AbsOrigin.Z +
                    10.0f
            );

        return
            SpawnBallAt(
                position,
                new QAngle(
                    0.0f,
                    pawn.EyeAngles.Y,
                    0.0f
                )
            );
    }

    public bool SpawnBallAt(
        Vector position,
        QAngle angles)
    {
        if (BallExists())
        {
            return false;
        }

        /*
         * Never create the initial visible ball directly as a stationary
         * grenade. Give it a small real drop so Source 2 networks the
         * projectile/model as an active entity before it settles.
         */
        return
            CreateBall(
                position,
                angles,
                new Vector(
                    0.0f,
                    0.0f,
                    -90.0f
                ),
                false
            );
    }

    /*
     * =========================================================================
     * ENTITY CREATION
     * =========================================================================
     */

    private bool CreateBall(
        Vector position,
        QAngle angles,
        Vector velocity,
        bool startResting)
    {
        CFlashbangProjectile? ball =
            null;

        try
        {
            /*
             * Use the known-working grenade projectile body.
             */
            ball =
                Utilities.CreateEntityByName<
                    CFlashbangProjectile>(
                    "flashbang_projectile"
                );

            if (ball == null ||
                !ball.IsValid)
            {
                return false;
            }

            /*
             * IMPORTANT:
             *
             * Apply the soccer model BEFORE DispatchSpawn.
             *
             * This was part of the working v3.8.x behaviour and avoids a
             * network frame where the entity exists only as the default
             * grenade model.
             */
            ball.SetModel(
                BallModel
            );

            ball.RenderMode =
                RenderMode_t.kRenderNormal;

            ball.Render =
                System.Drawing.Color.FromArgb(
                    255,
                    255,
                    255,
                    255
                );

            ConfigureBall(
                ball
            );

            ball.DispatchSpawn();

            if (!ball.IsValid)
            {
                return false;
            }

            /*
             * Reapply after DispatchSpawn because Source 2 can write spawn
             * defaults over model/render state.
             */
            EnsureBallVisible(
                ball
            );

            ConfigureBall(
                ball
            );

            ForceNativeGrenadeMovement(
                ball
            );

            ball.Bounces =
                0;

            ball.TicksAtZeroVelocity =
                0;

            var initialVelocity =
                startResting
                    ? new Vector(
                        0.0f,
                        0.0f,
                        0.0f
                    )
                    : (
                        MathF.Abs(velocity.X) <
                            0.001f &&
                        MathF.Abs(velocity.Y) <
                            0.001f &&
                        MathF.Abs(velocity.Z) <
                            0.001f
                            ? new Vector(
                                0.0f,
                                0.0f,
                                -12.0f
                            )
                            : velocity
                    );

            ball.Teleport(
                position,
                angles,
                initialVelocity
            );

            ball.AcceptInput(
                "EnableMotion"
            );

            ball.AcceptInput(
                "Wake"
            );

            _ball =
                ball;

            _ballGeneration++;

            _controllerSteamId =
                0;

            _controlLockedUntil =
                DateTime.MinValue;

            _lastBouncePosition =
                null;

            _samePlaceBounceCount =
                0;

            _unexpectedStopTicks =
                0;

            _refreshPending =
                false;

            _intentionallyResting =
                startResting;

            if (startResting)
            {
                PutCurrentBallIntoRestState(
                    ball,
                    position,
                    angles
                );
            }
            else
            {
                /*
                 * Some clients can receive the projectile before the custom
                 * model state settles. Reassert only for the first few frames
                 * after spawn. This is NOT done on every tick/bounce.
                 */
                var spawnedBall =
                    ball;

                long spawnedGeneration =
                    _ballGeneration;

                void ReassertSpawnVisibility()
                {
                    if (!spawnedBall.IsValid ||
                        _ballGeneration !=
                            spawnedGeneration ||
                        !ReferenceEquals(
                            _ball,
                            spawnedBall
                        ))
                    {
                        return;
                    }

                    EnsureBallVisible(
                        spawnedBall
                    );

                    ConfigureBall(
                        spawnedBall
                    );

                    spawnedBall.AcceptInput(
                        "EnableMotion"
                    );

                    spawnedBall.AcceptInput(
                        "Wake"
                    );
                }

                /*
                 * Source 2 can briefly network the projectile before the custom
                 * model/render state has propagated to every client.
                 *
                 * Reassert visibility over several early frames only. This does
                 * not run during normal movement or bouncing.
                 */
                Server.NextFrame(
                    ReassertSpawnVisibility
                );

                AddTimer(
                    0.03f,
                    ReassertSpawnVisibility,
                    TimerFlags.STOP_ON_MAPCHANGE
                );

                AddTimer(
                    0.08f,
                    ReassertSpawnVisibility,
                    TimerFlags.STOP_ON_MAPCHANGE
                );

                AddTimer(
                    0.15f,
                    ReassertSpawnVisibility,
                    TimerFlags.STOP_ON_MAPCHANGE
                );

                AddTimer(
                    0.30f,
                    ReassertSpawnVisibility,
                    TimerFlags.STOP_ON_MAPCHANGE
                );
            }

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"[SoccerBall] Spawn error: {ex}"
            );

            try
            {
                if (ball != null &&
                    ball.IsValid)
                {
                    ball.Remove();
                }
            }
            catch
            {
            }

            if (ReferenceEquals(
                    _ball,
                    ball))
            {
                _ball =
                    null;
            }

            return false;
        }
    }

    private static void EnsureBallVisible(
        CFlashbangProjectile ball)
    {
        if (!ball.IsValid)
        {
            return;
        }

        /*
         * No transparent proxy.
         * No hidden grenade body.
         * The actual physics body is the visible soccer ball.
         */
        ball.SetModel(
            BallModel
        );

        ball.RenderMode =
            RenderMode_t.kRenderNormal;

        ball.Render =
            System.Drawing.Color.FromArgb(
                255,
                255,
                255,
                255
            );
    }

    private void ConfigureBall(
        CFlashbangProjectile ball)
    {
        /*
         * Disable grenade gameplay behaviour.
         */
        ball.Damage =
            0.0f;

        ball.DmgRadius =
            0.0f;

        ball.DamageDetonating =
            false;

        ball.IsLive =
            false;

        ball.DetonateTime =
            float.MaxValue;

        /*
         * Suppress normal grenade bounce/explosion sound strings.
         *
         * Our custom proximity sound is played from HandleBounceState.
         */
        ball.BounceSound =
            string.Empty;

        ball.ExplosionSound =
            string.Empty;

        ball.LastBounceSoundTime =
            float.MaxValue;

        /*
         * Physics tuning.
         */
        ball.Elasticity =
            Config.BallElasticity;

        ball.Friction =
            Config.BallFriction;

        ball.GravityScale =
            Config.GravityScale;
    }

    private static void ForceNativeGrenadeMovement(
        CFlashbangProjectile ball)
    {
        /*
         * Restore the known working grenade movement mode.
         */
        ball.MoveType =
            MoveType_t.MOVETYPE_FLYGRAVITY;

        ball.ActualMoveType =
            MoveType_t.MOVETYPE_FLYGRAVITY;

        ball.PreviouslySetMoveType =
            MoveType_t.MOVETYPE_FLYGRAVITY;

        ball.MoveCollide =
            MoveCollide_t.MOVECOLLIDE_FLY_CUSTOM;

        ball.TicksAtZeroVelocity =
            0;

        ball.AcceptInput(
            "EnableMotion"
        );

        ball.AcceptInput(
            "Wake"
        );
    }

    /*
     * =========================================================================
     * BALL REMOVAL
     * =========================================================================
     */

    public void RemoveBall()
    {
        /*
         * Invalidate delayed callbacks first.
         */
        _ballGeneration++;

        try
        {
            if (_ball != null &&
                _ball.IsValid)
            {
                _ball.Remove();
            }
        }
        catch
        {
        }

        _ball =
            null;

        _controllerSteamId =
            0;

        _controlLockedUntil =
            DateTime.MinValue;

        _lastBouncePosition =
            null;

        _samePlaceBounceCount =
            0;

        _intentionallyResting =
            false;

        _refreshPending =
            false;

        _unexpectedStopTicks =
            0;

        _lastKickerSteamId =
            0;

        _lastKickerPickupBlockedUntil =
            DateTime.MinValue;
    }

}
