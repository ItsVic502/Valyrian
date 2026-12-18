using System;
using System.Threading.Tasks;
using Discord;
using Discord.WebSocket;

namespace Valyrian.Packages.DiscordPkg
{
    public class ValyrianBot
    {
        private readonly DiscordSocketClient _client;

        public ValyrianBot()
        {
            var config = new DiscordSocketConfig
            {
                GatewayIntents = GatewayIntents.AllUnprivileged | GatewayIntents.MessageContent
            };
            _client = new DiscordSocketClient(config);
        }

        public async Task StartAsync(string token)
        {
            _client.Log += logMessage => {
                Console.WriteLine($"[Discord Log] {logMessage}");
                return Task.CompletedTask;
            };

            await _client.LoginAsync(Discord.TokenType.Bot, token);
            await _client.StartAsync();
        }

        public async Task SendMessageAsync(ulong channelId, string message)
        {
            if (_client.GetChannel(channelId) is IMessageChannel channel)
            {
                await channel.SendMessageAsync(message);
            }
        }

        public async Task StopAsync()
        {
            await _client.StopAsync();
            await _client.DisposeAsync();
        }

        public async Task SetStatusAsync(string status)
        {
            await _client.SetGameAsync(status);
        }
    }
}