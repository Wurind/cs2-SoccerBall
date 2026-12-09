using CounterStrikeSharp.API.Core;

namespace SoccerBall;

public sealed partial class SoccerBallPlugin
{
    private void OnTick()
    {
        if (!TryGetCurrentBall(out var ball))
        {
            return;
        }

        EnsureBallState(ball);

        if (!TryGetCurrentBall(out ball))
        {
            return;
        }

        HandleBounceState(ball);

        if (!TryGetCurrentBall(out ball))
        {
            return;
        }

        HandleStuckWatchdog(ball);

        if (!TryGetCurrentBall(out ball))
        {
            return;
        }

        HandleKickInput(ball);

        if (!TryGetCurrentBall(out ball))
        {
            return;
        }

        HandleControl(ball);
    }

    private bool TryGetCurrentBall(
        out CFlashbangProjectile ball)
    {
        ball = null!;

        if (!BallExists() ||
            _ball == null ||
            !_ball.IsValid ||
            _ball.AbsOrigin == null)
        {
            return false;
        }

        ball = _ball;
        return true;
    }
}
