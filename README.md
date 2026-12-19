# gentury-chat

A customizable chat addon for s&box, available in English and Spanish. Players can move and resize the chat window, choose a theme, and search for emojis in either language. Server admins control which sites can supply images.

## Try it locally

1. Clone the repository and open `gentury-chat.sbproj` in the s&box editor.
2. Open `Assets/scenes/testing_scene.scene` and start a game.
3. Send a chat message, try the emoji picker, and use the gear icon to change your theme.

If you're upgrading from the previous version, copy `ajustes.txt` on the server and `preferencias.txt` on each client from the old data folder into `gentury_chat` to keep your settings.

## Contribute

[Open an issue](https://github.com/Maximiliano-Toledo/gentury-chat/issues/new) to suggest a feature or report a bug. For bugs, include steps to reproduce the problem and describe what you expected to happen.

To contribute code, fork the repository, create a branch, and submit a pull request against `main`. Explain what changed and how you tested it. Include a screenshot for visual changes.

You'll find the scripts under `Assets/scripts/gentury_chat/`. If you add text to the interface, update both `core/textos_en.csx` and `core/textos_es.csx`.
