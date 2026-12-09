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
     * RUNTIME STATE
     * =========================================================================
     */

    private CFlashbangProjectile? _ball;

    /*
     * Current player who owns/dribbles the ball.
     *
     * 0 = no controller.
     */
    private ulong _controllerSteamId;

    /*
     * Prevent immediate reacquisition after kick.
     */
    private DateTime _controlLockedUntil =
        DateTime.MinValue;

    /*
     * Bounce state.
     */
    private Vector? _lastBouncePosition;

    private int _samePlaceBounceCount;

    private DateTime _lastBounceSound =
        DateTime.MinValue;

    /*
     * True ONLY when WE intentionally put the ball into MOVETYPE_NONE.
     *
     * This is deliberately separate from checking MoveType itself because one
     * of the old stuck bugs came from Valve entering MOVETYPE_NONE and our code
     * incorrectly assuming that was an intentional rest state.
     */
    private bool _intentionallyResting;

    /*
     * Prevent double refresh scheduling.
     */
    private bool _refreshPending;

    /*
     * Watchdog counter for an unexpected zero-velocity freeze.
     */
    private int _unexpectedStopTicks;

    /*
     * Self-reacquire protection.
     */
    private ulong _lastKickerSteamId;

    private DateTime _lastKickerPickupBlockedUntil =
        DateTime.MinValue;

    /*
     * A generation number lets delayed callbacks prove they still refer to the
     * current ball instead of an entity that was removed/replaced.
     */
    private long _ballGeneration;

    /*
     * Input edge detection.
     */
    private readonly Dictionary<ulong, bool>
        _useWasDown =
            new();

    private readonly Dictionary<ulong, DateTime>
        _lastKick =
            new();

}
