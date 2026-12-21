# gentury-chat

A customizable chat addon for s&box in English and Spanish. Everyone can send messages and share images without an admin enabling them.

## SUPERUSER prefixes

On servers using SUPERUSER, gentury-chat automatically shows the player's public prefix before their name. It uses SUPERUSER's own colors and effects. Configure the personal or rank prefix in SUPERUSER and enable a module that publishes a player tag (`ui.playerTag`). You can leave SUPERUSER's chat window disabled.

Each message keeps the prefix it had when it arrived. Copying a name or message leaves out the prefix. Without SUPERUSER or a public tag, the usual player name appears.

## Links and images

With chat open, click an underlined HTTP or HTTPS link or its image to get the s&box confirmation prompt. Click elsewhere in the row to copy the message. Right-click opens the menu. When selecting several messages, clicks on links also select rows.

Paste a direct HTTPS link to a PNG, JPG, JPEG, GIF or WebP file. Tenor `https://tenor.com/view/…-ID` links can also show a GIF. Sandbox scripts can't make HTTP requests on current s&box builds, so the chat can't read the page itself. It resolves modern Tenor IDs directly on `media.tenor.com`. For older, shorter IDs it requests the page URL with `.gif` appended, which Tenor redirects to the GIF. If a future build exposes HTTP to scripts, the chat uses the page's `og:image` first. Only the first supported image per message gets a preview. Normal chat limits and moderation still apply.

For **Klipy**, use a direct `.gif` URL from `static.klipy.com` or `static1.klipy.com`. The addon also recognizes individual `https://klipy.com/gifs/…` pages. It checks the bundled list in `Assets/gentury_chat/klipy.txt` first. Each line pairs one page URL with its verified direct GIF URL, separated by a space. On builds that expose HTTP to scripts, the addon can also check the page's public metadata. When neither source provides a GIF, the page stays clickable.

Known sources can load automatically. Other supported links show the domain and a **View** button. Loading a preview connects your device to the image host and may also request the Tenor or Klipy page. Both requests follow your image settings. Failed previews and images over 4096 pixels on either side leave the original link visible.

If s&box returns an error or a placeholder for a supported Imgur, Giphy or Tenor media link, the addon retries once within the original 15 seconds. Where available, the script's HTTP reader limits the retry to 16 MiB and Tenor metadata to 512 KiB. Otherwise the engine handles the download through `Texture.Load`.

## Personal settings

Open the gear icon in chat. Changes are saved locally in `gentury_chat/preferencias.txt`.

- **Design** — Pick a theme, font, accent color, text size, density and corner radius. Switch between light and dark without resetting other choices. Set separate background opacity for open chat and closed chat messages.
- **Images** — Choose whether to show previews, load known sources automatically and adjust preview height.
- **Chat** — Change the language, timestamps, history size and message lifetime. Set the lifetime to zero to keep messages visible. You can also keep the original chat and choose a separate key for this addon.

## Try it locally

1. Clone the repository and open `gentury-chat.sbproj` in the s&box editor.
   If the old ArGmod Chat Workshop addon is enabled, disable it for Sandbox before testing and restart the editor. Both versions create their own chat windows.
2. Open `Assets/scenes/testing_scene.scene` and start a game.
3. Send a chat message, try the emoji picker, and use the gear icon to change your theme.
4. Send two links in one message. Check both confirmation prompts, cancel each, then try copying, right-clicking and selecting a range.
5. Send a [Tenor GIF page](https://tenor.com/view/cat-looking-eyes-emoji-let%27s-take-a-look-gif-16800462008013598153), a [Tenor page with an older ID](https://tenor.com/view/stickman-hat-dance-cool-gif-14264981) and a [direct GIF](https://media1.tenor.com/m/6Sc7LwIYrckAAAAC/cat-looking.gif) separately. Check animation, manual loading, disabled previews and the original link on failure.
6. With SUPERUSER enabled, send a message as a player with a public prefix. Change the prefix and send another message. Check that each row shows its own prefix once and that copying the name still gives the Steam display name.

When upgrading, keep your local `preferencias.txt`. The addon ignores the old server settings in `ajustes.txt`.

## Contribute

[Open an issue](https://github.com/Maximiliano-Toledo/gentury-chat/issues/new) to suggest a feature or report a bug. For bugs, include steps to reproduce the problem and describe what you expected to happen.

To contribute code, fork the repository, create a branch, and submit a pull request against `main`. Explain what changed and how you tested it. Include a screenshot for visual changes.

Run the core checks with `dotnet run --project tests/ChatChecks.csproj` using the .NET 8 SDK.

To check script compatibility, copy `tests/EngineChecks.csx` into `Assets/scripts/` in a local test copy and open it in the s&box editor. Look for `gentury-chat engine checks passed` in the console. These checks run without network requests and catch calls that work in .NET but are unavailable in the game's script environment.

You'll find the scripts under `Assets/scripts/gentury_chat/`. Use English for identifiers, comments and translation keys. If you add text to the interface, update both `core/strings_en.csx` and `core/strings_es.csx`.

The preferences file and its serialized keys keep their original Spanish names so players can reuse settings saved by earlier versions.
