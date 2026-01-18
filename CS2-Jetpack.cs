using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Utils;
using CounterStrikeSharp.API.Modules.Timers;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using CounterStrikeSharp.API.Modules.Entities;
using System.Security.Cryptography.X509Certificates;
using System.Drawing;

namespace jetpack
{
    public class Jetpack : BasePlugin
    {
        public override string ModuleAuthor => "leopaulgg";
        public override string ModuleName => "Jetpack";
        public override string ModuleVersion => "1.0";

        private Config config = new();
        private readonly ConcurrentDictionary<ulong, PlayerInfo> _players = new();

        public override void Load(bool hotReload)
        {
            LoadConfig();
            RegisterEventHandler<EventPlayerConnectFull>(OnPlayerConnect, HookMode.Post);
            RegisterEventHandler<EventPlayerDisconnect>(OnPlayerDisconnect, HookMode.Post);
            AddTimer(1/config.Tickrate, OnTick, TimerFlags.REPEAT);
            //                     BANNER displayed in the console
            Console.WriteLine("    _____             __      _______                      __       \n   |     \\           |  \\    |       \\                    |  \\      \n    \\$$$$$  ______  _| $$_   | $$$$$$$\\ ______    _______ | $$   __ \n      | $$ /      \\|   $$ \\  | $$__/ $$|      \\  /       \\| $$  /  \\\n __   | $$|  $$$$$$\\\\$$$$$$  | $$    $$ \\$$$$$$\\|  $$$$$$$| $$_/  $$\n|  \\  | $$| $$    $$ | $$ __ | $$$$$$$ /      $$| $$      | $$   $$ \n| $$__| $$| $$$$$$$$ | $$|  \\| $$     |  $$$$$$$| $$_____ | $$$$$$\\ \n \\$$    $$ \\$$     \\  \\$$  $$| $$      \\$$    $$ \\$$     \\| $$  \\$$\\\n  \\$$$$$$   \\$$$$$$$   \\$$$$  \\$$       \\$$$$$$$  \\$$$$$$$ \\$$   \\$$\n        Loaded Successfully\n");
        }

        private void LoadConfig()
        {
            var configPath = Path.Combine(ModuleDirectory, "config.json");
            if (File.Exists(configPath))
            {
                config = JsonSerializer.Deserialize<Config>(File.ReadAllText(configPath)) ?? new Config();
            }
            else
            {
                File.WriteAllText(configPath, JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true }));
            }
        }

        private HookResult OnPlayerConnect(EventPlayerConnectFull @event, GameEventInfo info)
        {
            var player = @event.Userid;
            if (player == null || !player.IsValid || player.IsBot)
                return HookResult.Continue;

            _players[player.SteamID] = new PlayerInfo
            {
                SteamID = player.SteamID,
                Fuel = config.Max
            };

            return HookResult.Continue;
        }

        private HookResult OnPlayerDisconnect(EventPlayerDisconnect @event, GameEventInfo info)
        {
            var player = @event.Userid;
            if (player != null) _players.TryRemove(player.SteamID, out _);
            return HookResult.Continue;
        }

        private System.Enum ButtonFinder()
        {
            if (config.Key == "Attack") return PlayerButtons.Attack;
            else if (config.Key == "Jump") return PlayerButtons.Jump;
            else if (config.Key == "Duck") return PlayerButtons.Duck;
            else if (config.Key == "Forward") return PlayerButtons.Forward;
            else if (config.Key == "Back") return PlayerButtons.Back;
            else if (config.Key == "Use") return PlayerButtons.Use;
            else if (config.Key == "Cancel") return PlayerButtons.Cancel;
            else if (config.Key == "Left") return PlayerButtons.Left;
            else if (config.Key == "Right") return PlayerButtons.Right;
            else if (config.Key == "Moveleft") return PlayerButtons.Moveleft;
            else if (config.Key == "Moveright") return PlayerButtons.Moveright;
            else if (config.Key == "Attack2") return PlayerButtons.Attack2;
            else if (config.Key == "Run") return PlayerButtons.Run;
            else if (config.Key == "Reload") return PlayerButtons.Reload;
            else if (config.Key == "Alt1") return PlayerButtons.Alt1;
            else if (config.Key == "Alt2") return PlayerButtons.Alt2;
            else if (config.Key == "Speed") return PlayerButtons.Speed;
            else if (config.Key == "Walk") return PlayerButtons.Walk;
            else if (config.Key == "Zoom") return PlayerButtons.Zoom;
            else if (config.Key == "Weapon1") return PlayerButtons.Weapon1;
            else if (config.Key == "Weapon2") return PlayerButtons.Weapon2;
            else if (config.Key == "Bullrush") return PlayerButtons.Bullrush;
            else if (config.Key == "Grenade1") return PlayerButtons.Grenade1;
            else if (config.Key == "Grenade2") return PlayerButtons.Grenade2;
            else if (config.Key == "Attack3") return PlayerButtons.Attack3;
            else if (config.Key == "Scoreboard") return PlayerButtons.Scoreboard;
            else if (config.Key == "Inspect") return PlayerButtons.Inspect;
            else { throw new ArgumentException($"Invalid Key Json Setting (\"{config.Key}\")"); }
        }
        private void OnTick()
        {
            foreach (var player in Utilities.GetPlayers().Where(p => p.IsValid && !p.IsBot && p.PlayerPawn.Value != null))
            {
                if (!_players.TryGetValue(player.SteamID, out var info)) continue;
                if (player?.PlayerPawn?.Value == null) continue;
                PlayerButtons buttons = player.Buttons;
                Enum button = ButtonFinder();
                bool use = buttons.HasFlag(PlayerButtons.Use);
                float fuel = info.Fuel;
                // Fuel logic
                if (use && fuel > 0)
                {
                    fuel -= config.Drain;
                    info.RegenCooldown = config.RegenCooldown;
                    ApplyJetpackForce(player);
                }
                else
                {
                    if (fuel > 0)
                        config.RegenCooldown -= IntervalJetpack;
                    else if (fuel < config.Max)
                        fuel += config.Regen;
                }

                info.Fuel = Math.Clamp(fuel, 0, config.Max);
            }
        }

        private void ApplyJetpackForce(CCSPlayerController player)
        {
            player.PlayerPawn.Value!.AbsVelocity.Z += config.Up;
        }

        private class PlayerInfo
        {
            public ulong SteamID;
            public float Fuel = 100;
            public float RegenCooldown;
        }

        private float IntervalJetpack = 1f;
        private class Config
        {
            [JsonPropertyName("Max Fuel")]
            public float Max { get; set; } = 100f;

            [JsonPropertyName("Drain Per Tick")]
            public float Drain { get; set; } = 1f;

            [JsonPropertyName("Regen Per Tick")]
            public float Regen { get; set; } = 1f;

            [JsonPropertyName("Upward Force")]
            public float Up { get; set; } = 15.0f;

            [JsonPropertyName("Key For Jetpack")]
            public string Key { get; set; } = "Use";
            
            [JsonPropertyName("Regen Cooldown")]
            public float RegenCooldown { get; set; } = 1f;

            [JsonPropertyName("Tickrate")]
            public float Tickrate { get; set; } = 128;
        }
    }
}