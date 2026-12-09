using System.Text.Json.Serialization;
using CounterStrikeSharp.API.Core;

namespace SoccerBall;

public sealed class SoccerBallConfig : BasePluginConfig
{
    // Disable built-in commands for API-only integration.
    [JsonPropertyName("EnableCommands")]
    public bool EnableCommands { get; set; } = true;

    // Empty permission allows all human players; root-only by default.
    [JsonPropertyName("UseCommandsFlag")]
    public string? UseCommandsFlag { get; set; } = "@css/root";

    // Enable only after the custom sounds are installed and distributed.
    [JsonPropertyName("EnableSounds")]
    public bool EnableSounds { get; set; } = false;

    /*
     * ------------------------------------------------------------------------
     * KICK
     * ------------------------------------------------------------------------
     */

    [JsonPropertyName("KickForce")]
    public float KickForce { get; set; } = 900.0f;

    [JsonPropertyName("MaxHorizontalKickSpeed")]
    public float MaxHorizontalKickSpeed { get; set; } = 950.0f;

    [JsonPropertyName("MaxUpwardKickSpeed")]
    public float MaxUpwardKickSpeed { get; set; } = 240.0f;

    [JsonPropertyName("MaxDownwardKickSpeed")]
    public float MaxDownwardKickSpeed { get; set; } = 560.0f;

    [JsonPropertyName("StraightKickUpSpeed")]
    public float StraightKickUpSpeed { get; set; } = 70.0f;

    [JsonPropertyName("PitchLimit")]
    public float PitchLimit { get; set; } = 75.0f;

    [JsonPropertyName("AimPitchScale")]
    public float AimPitchScale { get; set; } = 0.62f;

    [JsonPropertyName("LowKickStartPitch")]
    public float LowKickStartPitch { get; set; } = 36.0f;

    [JsonPropertyName("LowKickDownwardScale")]
    public float LowKickDownwardScale { get; set; } = 1.05f;

    /*
     * Looking upward should create a controlled lob rather than adding
     * excessive overall power.
     */

    [JsonPropertyName("LookUpHorizontalStart")]
    public float LookUpHorizontalStart { get; set; } = 0.90f;

    [JsonPropertyName("LookUpHorizontalEnd")]
    public float LookUpHorizontalEnd { get; set; } = 0.68f;

    [JsonPropertyName("LookUpVerticalStart")]
    public float LookUpVerticalStart { get; set; } = 55.0f;

    [JsonPropertyName("LookUpVerticalEnd")]
    public float LookUpVerticalEnd { get; set; } = 150.0f;

    [JsonPropertyName("StraightVerticalForce")]
    public float StraightVerticalForce { get; set; } = 75.0f;

    [JsonPropertyName("NearLowKickVerticalForce")]
    public float NearLowKickVerticalForce { get; set; } = 25.0f;

    /*
     * Jumping should not turn an upward kick into a super-powered shot.
     */

    [JsonPropertyName("JumpKickHorizontalMultiplier")]
    public float JumpKickHorizontalMultiplier { get; set; } = 0.95f;

    [JsonPropertyName("JumpKickVerticalMultiplier")]
    public float JumpKickVerticalMultiplier { get; set; } = 0.90f;

    /*
     * ------------------------------------------------------------------------
     * PLAYER MOVEMENT INFLUENCE
     * ------------------------------------------------------------------------
     */

    [JsonPropertyName("PlayerSpeedReference")]
    public float PlayerSpeedReference { get; set; } = 250.0f;

    /*
     * Running/bhopping has only a very small influence on kick strength.
     */

    [JsonPropertyName("PlayerSpeedMinKickMultiplier")]
    public float PlayerSpeedMinKickMultiplier { get; set; } = 0.98f;

    [JsonPropertyName("PlayerSpeedMaxKickMultiplier")]
    public float PlayerSpeedMaxKickMultiplier { get; set; } = 1.03f;

    [JsonPropertyName("PlayerHorizontalVelocityCarry")]
    public float PlayerHorizontalVelocityCarry { get; set; } = 0.05f;

    [JsonPropertyName("PlayerVerticalVelocityCarry")]
    public float PlayerVerticalVelocityCarry { get; set; } = 0.02f;

    [JsonPropertyName("KickRange")]
    public float KickRange { get; set; } = 150.0f;

    [JsonPropertyName("KickVerticalTolerance")]
    public float KickVerticalTolerance { get; set; } = 120.0f;

    /*
     * ------------------------------------------------------------------------
     * KICK / PICKUP DELAYS
     * ------------------------------------------------------------------------
     */

    [JsonPropertyName("KickCooldownMs")]
    public double KickCooldownMs { get; set; } = 100.0;

    /*
     * Very short global delay. Stops the ball being grabbed on effectively
     * the same tick it was kicked.
     */

    [JsonPropertyName("ControlAfterKickDelayMs")]
    public double ControlAfterKickDelayMs { get; set; } = 100.0;

    /*
     * Kicker can reacquire quickly once the ball has actually moved away
     * and comes back into pickup range.
     */

    [JsonPropertyName("KickerPickupBlockMs")]
    public double KickerPickupBlockMs { get; set; } = 220.0;

    [JsonPropertyName("LowKickPickupBlockMs")]
    public double LowKickPickupBlockMs { get; set; } = 280.0;

    /*
     * ------------------------------------------------------------------------
     * CONTROL / PICKUP
     * ------------------------------------------------------------------------
     */

    /*
     * Previous value was 70. Doubled as requested.
     */

    [JsonPropertyName("ControlRadius")]
    public float ControlRadius { get; set; } = 140.0f;

    [JsonPropertyName("ControlVerticalTolerance")]
    public float ControlVerticalTolerance { get; set; } = 90.0f;

    [JsonPropertyName("PickupFacingDot")]
    public float PickupFacingDot { get; set; } = 0.35f;

    [JsonPropertyName("ControlBreakDistance")]
    public float ControlBreakDistance { get; set; } = 190.0f;

    [JsonPropertyName("ControlBreakVerticalTolerance")]
    public float ControlBreakVerticalTolerance { get; set; } = 150.0f;

    /*
     * Keep dribbling unchanged for this test so we only judge the requested
     * kick/pickup changes.
     */

    [JsonPropertyName("DribbleDistance")]
    public float DribbleDistance { get; set; } = 68.0f;

    [JsonPropertyName("DribbleHeight")]
    public float DribbleHeight { get; set; } = 20.0f;

    [JsonPropertyName("ControlStrength")]
    public float ControlStrength { get; set; } = 18.0f;

    [JsonPropertyName("MaxControlSpeed")]
    public float MaxControlSpeed { get; set; } = 1140.0f;

    [JsonPropertyName("PlayerVelocityCarry")]
    public float PlayerVelocityCarry { get; set; } = 0.45f;

    /*
     * ------------------------------------------------------------------------
     * BALL PHYSICS
     * ------------------------------------------------------------------------
     *
     * Leave these unchanged for this test. First determine whether the new
     * kick trajectory/speed feels correct before changing bounce behaviour.
     */

    [JsonPropertyName("BallElasticity")]
    public float BallElasticity { get; set; } = 0.62f;

    [JsonPropertyName("BallFriction")]
    public float BallFriction { get; set; } = 0.045f;

    [JsonPropertyName("GravityScale")]
    public float GravityScale { get; set; } = 1.0f;

    [JsonPropertyName("SamePlaceBounceLimit")]
    public int SamePlaceBounceLimit { get; set; } = 6;

    [JsonPropertyName("SamePlaceBounceDistance")]
    public float SamePlaceBounceDistance { get; set; } = 28.0f;

    [JsonPropertyName("RestSpeedThreshold")]
    public float RestSpeedThreshold { get; set; } = 24.0f;

    /*
     * ------------------------------------------------------------------------
     * ANTI-STUCK
     * ------------------------------------------------------------------------
     *
     * Do not tune these for feel. They protect the working anti-stuck system.
     */

    [JsonPropertyName("UnexpectedStopSpeed")]
    public float UnexpectedStopSpeed { get; set; } = 8.0f;

    [JsonPropertyName("UnexpectedStopTicks")]
    public int UnexpectedStopTicks { get; set; } = 6;

    /*
     * ------------------------------------------------------------------------
     * SOUND
     * ------------------------------------------------------------------------
     */

    [JsonPropertyName("SoundRadius")]
    public float SoundRadius { get; set; } = 950.0f;

    [JsonPropertyName("BounceSoundCooldownMs")]
    public double BounceSoundCooldownMs { get; set; } = 85.0;
}