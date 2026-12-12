# DiscordModule

`DiscordModule` supports Discord bots through the Gateway and REST API.

| Member | Purpose |
|---|---|
| `add(name, token, intents)` | Add and connect a bot |
| `bots()` | List configured bot names |
| `isOnline(bot)` | Check Gateway connection state |
| `restart(bot)` | Drop and resume the bot connection |
| `run(className, handler)` | Run the event loop and call a static handler |
| `every(timer, minutes)` | Register a repeating timer |
| `dailyAt(timer, hour, minute, timeZone)` | Register a daily timer |
| `register(bot, commands)` | Register slash commands |
| `send(bot, channelId, message)` | Send a message |
| `edit(...)`, `dm(...)`, `react(...)` | Edit, direct-message, and react |
| `reply(...)`, `update(...)` | Reply to or update an interaction |
| `defer(...)`, `deferPrivate(...)` | Defer an interaction |
| `showModal(...)`, `suggest(...)` | Show a modal or autocomplete choices |
| `purge(bot, channelId, limit)` | Delete recent messages |
| `api(...)` | Call any other REST endpoint |
| `presence(...)` | Set bot presence |
| `joinVoice(...)` | Join a voice channel |
| `leaveVoice(bot)` | Leave the current voice channel |

Support types include `DiscordEvent`, `Message`, `Embed`, `Command`,
`Component`, `Modal`, and `Json`.
