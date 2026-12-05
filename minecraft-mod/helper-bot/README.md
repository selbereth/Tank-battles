# Helper Bot (Minecraft mod, NeoForge 1.21.1)

A friendly bot that sounds happy for its first 3 minutes. Then it switches to a sneaky voice and plays harmless pranks (a few seconds of slowness, never damage). It uses sounds only, no chat text.

Built for **Minecraft 1.21.1 with NeoForge** and **Java 21**, the newest setup for TaCZ (Timeless and Classics Zero, 1.2.0-hotfix). It doesn't need TaCZ to run.

## How to try it
1. Install Minecraft Java 1.21.1 and NeoForge 21.1.77 or newer.
2. Put `helperbot-1.0.0.jar` in your `mods` folder, alongside TaCZ if you want.
3. Start a world with cheats on, then type `/summon helperbot:helper_bot`.
4. Click the bot to chat. Wait 3 minutes and watch it change.

The jar is built automatically. Open the **Actions** tab on GitHub and download the `helper-bot-jar` artifact.

## Adding real voice clips
Right now the bot uses built-in Minecraft sounds as placeholders. To use your own voice:
1. Record short clips (for example, `nice1.ogg`, `evil1.ogg`) and save them as `.ogg` files.
2. Put them in `src/main/resources/assets/helperbot/sounds/`.
3. Add a `src/main/resources/assets/helperbot/sounds.json` that names each clip, then point the bot's `NICE_VOICE` and `EVIL_VOICE` at those names in `BotEntity.java`.
