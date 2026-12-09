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

[MinimumApiVersion(381)]
public sealed partial class SoccerBallPlugin :
    BasePlugin,
    IPluginConfig<SoccerBallConfig>
{
    /*
     * =========================================================================
     * PUBLIC API / METADATA
     * =========================================================================
     */

    public static PluginCapability<Dictionary<string, Delegate>>
        SoccerBallCapability { get; } =
            new("massa:soccerball");

    public override string ModuleName =>
        "SoccerBall";

    public override string ModuleVersion =>
        "1.0.0";

    public override string ModuleAuthor =>
        "Wurind";

    public override string ModuleDescription =>
        "Interactive soccer ball with grenade-based physics for CS2.";

    /*
     * =========================================================================
     * ASSETS
     * =========================================================================
     */

    private const string BallModel =
        "models/props/de_dust/hr_dust/dust_soccerball/dust_soccer_ball001.vmdl";

    private const string BallKickedSound =
        "sounds/ballkicked.vsnd_c";

    private const string BallGotSound =
        "sounds/ballgot.vsnd_c";

    private const string BallBounceSound =
        "sounds/ballbounce.vsnd_c";

    private const ulong ButtonUse =
        0x20;

    /*
     * =========================================================================
     * CONFIG
     * =========================================================================
     */

    public SoccerBallConfig Config { get; set; } =
        new();

    public void OnConfigParsed(
        SoccerBallConfig config)
    {
        Config =
            config;
    }

    /*
     * =========================================================================
     * PLUGIN LIFECYCLE
     * =========================================================================
     */

    public override void Load(
        bool hotReload)
    {
        /*
         * Stable inter-plugin contract.
         *
         * SimonMenu should never need to reference SoccerBall.dll directly.
         */
        Capabilities.RegisterPluginCapability(
            SoccerBallCapability,
            () =>
                new Dictionary<string, Delegate>
                {
                    ["IsSpawned"] =
                        new Func<bool>(
                            BallExists
                        ),

                    ["SpawnForPlayer"] =
                        new Func<
                            CCSPlayerController,
                            bool>(
                            SpawnBallForPlayer
                        ),

                    ["Remove"] =
                        new Action(
                            RemoveBall
                        ),

                    // Permission-checked entry points for player-facing menus.
                    ["CanSpawn"] = new Func<CCSPlayerController, bool>(CanSpawnBall),
                    ["CanRemove"] = new Func<CCSPlayerController, bool>(CanRemoveBall),
                    ["TrySpawnForPlayer"] = new Func<CCSPlayerController, bool>(TrySpawnForPlayer),
                    ["TryRemoveForPlayer"] = new Func<CCSPlayerController, bool>(TryRemoveForPlayer)
                }
        );

        RegisterBallCommands();

        RegisterListener<
            Listeners.OnServerPrecacheResources>(
            manifest =>
            {
                manifest.AddResource(
                    BallModel
                );

                if (Config.EnableSounds)
                {
                    manifest.AddResource(BallKickedSound);
                    manifest.AddResource(BallGotSound);
                    manifest.AddResource(BallBounceSound);
                }
            }
        );

        RegisterListener<
            Listeners.OnMapStart>(
            OnMapStart
        );

        RegisterListener<
            Listeners.OnMapEnd>(
            OnMapEnd
        );

        RegisterListener<
            Listeners.OnTick>(
            OnTick
        );

        RegisterListener<
            Listeners.OnClientDisconnect>(
            OnClientDisconnect
        );

        Console.WriteLine(
            "[SoccerBall] v1.0.0 loaded."
        );
    }

    public override void Unload(
        bool hotReload)
    {
        RemoveBall();

        _useWasDown.Clear();

        _lastKick.Clear();
    }

    private void OnMapStart(
        string mapName)
    {
        RemoveBall();

        _useWasDown.Clear();

        _lastKick.Clear();
    }

    private void OnMapEnd()
    {
        RemoveBall();

        _useWasDown.Clear();

        _lastKick.Clear();
    }

    private void OnClientDisconnect(
        int slot)
    {
        foreach (
            var player in
            Utilities.GetPlayers())
        {
            if (!player.IsValid ||
                player.Slot != slot)
            {
                continue;
            }

            ulong steamId =
                player.SteamID;

            _useWasDown.Remove(
                steamId
            );

            _lastKick.Remove(
                steamId
            );

            if (_controllerSteamId ==
                steamId)
            {
                _controllerSteamId =
                    0;
            }

            break;
        }
    }

}
