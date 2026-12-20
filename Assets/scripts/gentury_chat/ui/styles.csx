// Use genturychat- selectors with pixels and percentages. Keep the header and footer in place while fading the
// window in over 250 ms and out over 150 ms. Closed chat ignores mouse input. Only loading placeholders pulse.
// GenturyChatWindow supplies the actual bounds. GenturyChatTheme fills the color and font tokens. Window
// classes control compact spacing and text shadows.
public static class GenturyChatStyles
{
	public const string Hud = @"
.genturychat-hud { position: absolute; left: 0px; top: 0px; width: 100%; height: 100%; pointer-events: none; }
";

	public const string Sheet = @"
.genturychat { position: absolute; left: 64px; bottom: 20%; width: 600px; height: 446px; flex-direction: column; padding: 12px; gap: 8px; border: 1px solid rgba( 44, 55, 67, 0 ); border-radius: {radius}; background-color: rgba( {background_rgb}, 0 ); font-family: {font}; font-size: 15px; font-weight: 400; color: {text}; pointer-events: none; transition: background-color 0.15s ease-out, border-color 0.15s ease-out; }
.genturychat.genturychat-text-size0 { font-size: 13px; }
.genturychat.genturychat-text-size2 { font-size: 18px; }
.genturychat.genturychat-open { pointer-events: all; background-color: {window_background}; border-color: {border}; box-shadow: 0px 8px 24px rgba( 0, 0, 0, 0.45 ); transition: background-color 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ), border-color 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ); }

.genturychat-header { flex-direction: row; align-items: center; flex-shrink: 0; height: 40px; margin: -12px -12px 0px -12px; padding: 12px 12px 0px 10px; gap: 4px; cursor: move; opacity: 0; transition: opacity 0.15s ease-out; }
.genturychat-open .genturychat-header { opacity: 1; transition: opacity 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ); }
.genturychat-header-move { flex-shrink: 0; font-size: 16px; color: {muted}; transition: color 0.15s ease-out; }
.genturychat-header:hover .genturychat-header-move { color: {text2}; }
.genturychat-title { flex-grow: 1; font-size: 12px; font-weight: 600; letter-spacing: 1px; color: {text3}; }

.genturychat-corner { position: absolute; width: 20px; height: 20px; opacity: 0; transition: opacity 0.15s ease-out; }
.genturychat-open .genturychat-corner { opacity: 1; transition: opacity 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ); }
.genturychat-corner-mark { position: absolute; width: 14px; height: 14px; border: 0px solid {text3}; transition: border-color 0.15s ease-out; }
.genturychat-corner:hover .genturychat-corner-mark { border-color: {accent}; }
.genturychat-corner:active .genturychat-corner-mark { border-color: {soft_accent}; }
.genturychat-pos0 .genturychat-corner { right: -7px; top: -7px; cursor: nesw-resize; }
.genturychat-pos1 .genturychat-corner { right: -7px; bottom: -7px; cursor: nwse-resize; }
.genturychat-pos2 .genturychat-corner { left: -7px; top: -7px; cursor: nwse-resize; }
.genturychat-pos3 .genturychat-corner { left: -7px; bottom: -7px; cursor: nesw-resize; }
.genturychat-pos0 .genturychat-corner-mark { right: 10px; top: 10px; border-top-width: 3px; border-right-width: 3px; border-top-right-radius: 6px; }
.genturychat-pos1 .genturychat-corner-mark { right: 10px; bottom: 10px; border-bottom-width: 3px; border-right-width: 3px; border-bottom-right-radius: 6px; }
.genturychat-pos2 .genturychat-corner-mark { left: 10px; top: 10px; border-top-width: 3px; border-left-width: 3px; border-top-left-radius: 6px; }
.genturychat-pos3 .genturychat-corner-mark { left: 10px; bottom: 10px; border-bottom-width: 3px; border-left-width: 3px; border-bottom-left-radius: 6px; }

.genturychat-middle { flex-direction: column; flex-grow: 1; flex-shrink: 1; flex-basis: 0px; min-height: 0px; justify-content: flex-end; }
.genturychat-pos1 .genturychat-middle { justify-content: flex-start; }
.genturychat-pos3 .genturychat-middle { justify-content: flex-start; }
.genturychat-list { flex-direction: column; flex-shrink: 1; min-height: 0px; max-height: 100%; gap: 2px; overflow-y: scroll; }
.genturychat-keep-default .genturychat-list { opacity: 0; }
.genturychat-open.genturychat-keep-default .genturychat-list { opacity: 1; }

.genturychat-row { flex-direction: row; flex-shrink: 0; align-items: flex-start; align-self: flex-start; max-width: 100%; gap: 8px; padding: 4px 8px; border-radius: {inner_radius}; background-color: {row_background}; opacity: 1; transition: opacity 0.35s ease-out, background-color 0.15s ease-out, transform 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ); }
.genturychat-row:intro { opacity: 0; transform: translateY( 8px ); }
.genturychat-row.genturychat-faded { opacity: 0; }
.genturychat-open .genturychat-row { align-self: stretch; background-color: rgba( {background_rgb}, 0 ); }
.genturychat-open .genturychat-row.genturychat-faded { opacity: 1; }
.genturychat-open .genturychat-row { cursor: pointer; }
.genturychat-open .genturychat-row:hover { background-color: rgba( {accent_rgb}, 0.10 ); }
.genturychat-open .genturychat-row.genturychat-marked { background-color: rgba( {accent_rgb}, 0.22 ); }
.genturychat-open .genturychat-row.genturychat-marked:hover { background-color: rgba( {accent_rgb}, 0.28 ); }

.genturychat-avatar { flex-shrink: 0; width: 22px; height: 22px; border-radius: {inner_radius}; background-color: {border}; background-size: cover; }
.genturychat-text-size0 .genturychat-avatar { width: 20px; height: 20px; }
.genturychat-text-size2 .genturychat-avatar { width: 26px; height: 26px; }
.genturychat-icon { flex-shrink: 0; width: 22px; height: 22px; justify-content: center; align-items: center; font-size: 18px; color: {text3}; }
.genturychat-chip { flex-shrink: 0; height: 22px; padding: 0px 7px; align-items: center; border-radius: 5px; background-color: {accent}; font-size: 12px; font-weight: 700; letter-spacing: 0.5px; color: {on_accent}; }
.genturychat-text-size2 .genturychat-icon { height: 26px; }
.genturychat-text-size2 .genturychat-chip { height: 26px; }

.genturychat-content { flex-direction: column; flex-grow: 1; flex-shrink: 1; min-width: 0px; gap: 4px; }
.genturychat-author { flex-direction: row; align-items: center; gap: 5px; min-width: 0px; max-width: 100%; }
.genturychat-author .genturychat-prefix { max-width: 44%; flex-shrink: 1; overflow: hidden; pointer-events: none; }
.genturychat-author .genturychat-timestamp { flex-shrink: 0; }
.genturychat-author .genturychat-name { min-width: 0px; white-space: normal; word-break: break-word; }
.genturychat-body { display: block; flex-shrink: 0; white-space: normal; word-break: break-word; }
.genturychat-in { display: inline; white-space: normal; word-break: break-word; }
.genturychat-name { font-weight: 600; color: {accent}; }
.genturychat-timestamp { color: {text4}; }
.genturychat-link { color: {soft_accent}; text-decoration: underline; }
.genturychat-open .genturychat-link, .genturychat-open .genturychat-image-photo { pointer-events: all; cursor: pointer; }
.genturychat-notice .genturychat-segment { font-weight: 500; color: {text3}; }

.genturychat-new-messages { position: absolute; right: 8px; bottom: 6px; flex-direction: row; align-items: center; gap: 4px; height: 28px; padding: 0px 10px 0px 6px; border-radius: 14px; background-color: {accent}; font-size: 12px; font-weight: 600; color: {on_accent}; opacity: 0; pointer-events: none; transform: translateY( 4px ); transition: opacity 0.15s ease-out, transform 0.15s ease-out, background-color 0.15s ease-out; }
.genturychat-open .genturychat-new-messages.genturychat-visible { opacity: 1; pointer-events: all; transform: translateY( 0px ); transition: opacity 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ), transform 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ), background-color 0.15s ease-out; }
.genturychat-open .genturychat-new-messages.genturychat-visible:hover { background-color: {soft_accent}; }
.genturychat-new-messages-icon { font-size: 16px; color: {on_accent}; }

.genturychat-toast { position: absolute; left: 0px; bottom: 6px; width: 100%; flex-direction: row; justify-content: center; opacity: 0; pointer-events: none; transform: translateY( 8px ); transition: opacity 0.15s ease-out, transform 0.15s ease-out; }
.genturychat-toast.genturychat-visible { opacity: 1; transform: translateY( 0px ); transition: opacity 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ), transform 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ); }
.genturychat-toast-text { max-width: 90%; padding: 5px 12px; border: 1px solid {accent}; border-radius: 6px; background-color: {surface}; box-shadow: 0px 4px 12px rgba( 0, 0, 0, 0.4 ); font-size: 13px; font-weight: 500; color: {text}; }

.genturychat-footer { flex-direction: row; align-items: center; flex-shrink: 0; min-height: 36px; gap: 6px; opacity: 0; transition: opacity 0.15s ease-out; }
.genturychat-open .genturychat-footer { opacity: 1; transition: opacity 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ); }

.genturychat-field { flex-grow: 1; flex-shrink: 1; min-width: 0px; height: 36px; padding: 0px 10px; align-items: center; border: 1px solid {border}; border-radius: {inner_radius}; background-color: {input_background}; font-family: {font}; font-size: 15px; font-weight: 400; color: {text}; caret-color: {accent}; transition: border-color 0.15s ease-out; }
.genturychat-field:hover { border-color: {strong_border}; }
.genturychat-field:focus { border-color: {accent}; }
.genturychat-field .placeholder { color: {text4}; }
.genturychat-counter { flex-shrink: 0; width: 30px; justify-content: flex-end; font-size: 13px; font-weight: 500; color: {text3}; display: none; }
.genturychat-counter.genturychat-visible { display: flex; }
.genturychat-counter.genturychat-at-limit { color: {danger}; }
.genturychat-button { flex-shrink: 0; width: 36px; height: 36px; justify-content: center; align-items: center; border: 1px solid rgba( 44, 55, 67, 0 ); border-radius: {inner_radius}; background-color: rgba( {accent_rgb}, 0 ); transition: background-color 0.15s ease-out, border-color 0.15s ease-out; }
.genturychat-button:hover { background-color: rgba( {accent_rgb}, 0.12 ); }
.genturychat-button:active { background-color: rgba( {accent_rgb}, 0.22 ); }
.genturychat-button.genturychat-active { background-color: rgba( {accent_rgb}, 0.18 ); border-color: {accent}; }
.genturychat-button-icon { font-size: 20px; color: {text2}; }
.genturychat-button:hover .genturychat-button-icon { color: {text}; }
.genturychat-button.genturychat-active .genturychat-button-icon { color: {soft_accent}; }

.genturychat-suggestions { position: absolute; left: 0px; bottom: 6px; width: 280px; max-width: 100%; flex-direction: column; gap: 2px; padding: 4px; border: 1px solid {border}; border-radius: 8px; background-color: {surface}; box-shadow: 0px 4px 12px rgba( 0, 0, 0, 0.4 ); display: none; }
.genturychat-open .genturychat-suggestions.genturychat-visible { display: flex; }
.genturychat-suggestion { flex-direction: row; align-items: center; flex-shrink: 0; gap: 8px; height: 30px; padding: 0px 8px; border-radius: 5px; background-color: rgba( {accent_rgb}, 0 ); transition: background-color 0.15s ease-out; }
.genturychat-suggestion:hover { background-color: rgba( {accent_rgb}, 0.12 ); }
.genturychat-suggestion.genturychat-first { background-color: rgba( {accent_rgb}, 0.18 ); }
.genturychat-suggestion-glyph { font-size: 17px; }
.genturychat-suggestion-name { font-size: 13px; font-weight: 500; color: {text2}; }
.genturychat-suggestions-hint { position: absolute; right: 10px; top: 9px; height: 20px; padding: 0px 6px; align-items: center; border: 1px solid {strong_border}; border-radius: 4px; font-size: 12px; font-weight: 600; color: {text3}; }

.genturychat-emojis { position: absolute; width: 336px; height: 388px; flex-direction: column; gap: 8px; padding: 12px; border: 1px solid {border}; border-radius: {radius}; background-color: rgba( {background_rgb}, 0.97 ); box-shadow: 0px 8px 24px rgba( 0, 0, 0, 0.45 ); opacity: 0; pointer-events: none; transform: scale( 0.99 ); transition: opacity 0.15s ease-out, transform 0.15s ease-out; }
.genturychat-pos0 .genturychat-emojis { transform-origin: 0% 100%; }
.genturychat-pos1 .genturychat-emojis { transform-origin: 0% 0%; }
.genturychat-pos2 .genturychat-emojis { transform-origin: 100% 100%; }
.genturychat-pos3 .genturychat-emojis { transform-origin: 100% 0%; }
.genturychat-open .genturychat-emojis.genturychat-visible { opacity: 1; pointer-events: all; transform: scale( 1 ); transition: opacity 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ), transform 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ); }
.genturychat-emojis-search { flex-grow: 0; flex-shrink: 0; }
.genturychat-emojis-label { flex-shrink: 0; font-size: 12px; font-weight: 600; letter-spacing: 1px; color: {text3}; }
.genturychat-emojis-recent { flex-direction: row; flex-wrap: wrap; flex-shrink: 0; max-height: 76px; overflow: hidden; }
.genturychat-emojis-grid { flex-direction: row; flex-wrap: wrap; align-content: flex-start; flex-grow: 1; flex-shrink: 1; min-height: 0px; overflow-y: scroll; }
.genturychat-emoji { flex-shrink: 0; width: 38px; height: 38px; justify-content: center; align-items: center; border-radius: 6px; background-color: rgba( {accent_rgb}, 0 ); font-size: 22px; transition: background-color 0.15s ease-out; }
.genturychat-emoji:hover { background-color: rgba( {accent_rgb}, 0.16 ); }
.genturychat-emoji:active { background-color: rgba( {accent_rgb}, 0.28 ); }
.genturychat-emojis-empty { flex-shrink: 0; font-size: 13px; color: {text2}; display: none; }
.genturychat-emojis-empty.genturychat-visible { display: flex; }
.genturychat-hidden { display: none; }
.genturychat-retired { display: none; }

.genturychat-selection { flex-direction: row; align-items: center; flex-shrink: 0; gap: 6px; margin-top: 6px; padding: 5px 5px 5px 12px; border: 1px solid {border}; border-radius: 8px; background-color: {surface}; }
.genturychat-selection-hint { flex-grow: 1; flex-shrink: 1; min-width: 0px; font-size: 13px; font-weight: 500; color: {text3}; }
.genturychat-action { flex-shrink: 0; height: 30px; padding: 0px 12px; align-items: center; border-radius: {inner_radius}; background-color: rgba( {accent_rgb}, 0 ); font-size: 13px; font-weight: 600; color: {text2}; transition: background-color 0.15s ease-out; }
.genturychat-action:hover { background-color: rgba( {accent_rgb}, 0.12 ); color: {text}; }
.genturychat-action.genturychat-primary { background-color: {accent}; color: {on_accent}; }
.genturychat-action.genturychat-primary:hover { background-color: {soft_accent}; color: {on_accent}; }
.genturychat-selecting .genturychat-new-messages { bottom: 54px; }
.genturychat-selecting .genturychat-toast { bottom: 54px; }
.genturychat-selecting .genturychat-suggestions { bottom: 54px; }

.genturychat-image { flex-direction: column; flex-shrink: 0; align-self: flex-start; max-width: 100%; gap: 6px; padding: 6px 6px 6px 10px; border: 1px solid {border}; border-radius: 8px; background-color: {surface}; font-size: 13px; font-weight: 400; color: {text2}; }
.genturychat-image.genturychat-image-disabled { background-color: rgba( {surface_rgb}, 0.55 ); }
.genturychat-image-row { flex-direction: row; align-items: center; gap: 10px; min-width: 0px; }
.genturychat-image-icon { flex-shrink: 0; font-size: 20px; color: {soft_accent}; }
.genturychat-image-disabled .genturychat-image-icon { color: {text3}; }
.genturychat-image-labels { flex-direction: column; flex-grow: 1; flex-shrink: 1; min-width: 0px; }
.genturychat-image-title { font-weight: 600; color: {text}; white-space: normal; word-break: break-word; }
.genturychat-image-text { color: {text2}; white-space: normal; word-break: break-word; }
.genturychat-image-site { font-size: 12px; font-weight: 500; color: {text3}; white-space: normal; word-break: break-word; }
.genturychat-image.genturychat-image-standalone { padding: 0px; border-width: 0px; background-color: rgba( {surface_rgb}, 0 ); }
.genturychat-image-frame { flex-shrink: 0; justify-content: center; align-items: center; border-radius: {inner_radius}; background-color: {input_background}; overflow: hidden; }
.genturychat-image-placeholder { position: absolute; left: 0px; top: 0px; width: 100%; height: 100%; justify-content: center; align-items: center; font-size: 28px; color: {muted}; animation-name: genturychat-pulse; animation-duration: 1s; animation-iteration-count: infinite; animation-timing-function: linear; transition: opacity 0.4s ease-in-out; }
.genturychat-loaded .genturychat-image-placeholder { opacity: 0; animation-name: none; }
@keyframes genturychat-pulse { 0% { opacity: 1; } 50% { opacity: 0.5; } 100% { opacity: 1; } }
.genturychat-image-photo { flex-shrink: 0; background-size: contain; background-repeat: no-repeat; background-position: center; opacity: 1; filter: blur( 0px ); transition: opacity 0.4s ease-in-out, filter 0.4s ease-in-out; }
.genturychat-image-photo:intro { opacity: 0; filter: blur( 2px ); }

.genturychat-menu { position: absolute; left: 0px; top: 0px; width: 100%; height: 100%; font-family: {font}; font-size: 14px; font-weight: 400; color: {text}; opacity: 0; pointer-events: none; transition: opacity 0.15s ease-out; }
.genturychat-menu.genturychat-visible { opacity: 1; pointer-events: all; transition: opacity 0.2s cubic-bezier( 0.22, 1, 0.36, 1 ); }
.genturychat-menu-list { position: absolute; width: 280px; flex-direction: column; padding: 4px; border: 1px solid {border}; border-radius: 8px; background-color: {surface}; box-shadow: 0px 8px 24px rgba( 0, 0, 0, 0.45 ); transform: scale( 0.97 ); transform-origin: 0% 0%; transition: transform 0.15s ease-out; }
.genturychat-menu.genturychat-visible .genturychat-menu-list { transform: scale( 1 ); transition: transform 0.2s cubic-bezier( 0.22, 1, 0.36, 1 ); }
.genturychat-menu-option { flex-direction: row; align-items: center; flex-shrink: 0; height: 32px; gap: 10px; padding: 0px 10px; border-radius: 5px; background-color: rgba( {accent_rgb}, 0 ); cursor: pointer; transition: background-color 0.15s ease-out; }
.genturychat-menu-option:hover { background-color: rgba( {accent_rgb}, 0.14 ); }
.genturychat-menu-option.genturychat-focused { background-color: rgba( {accent_rgb}, 0.20 ); }
.genturychat-menu-icon { flex-shrink: 0; font-size: 18px; color: {text3}; }
.genturychat-menu-text { flex-shrink: 1; min-width: 0px; white-space: nowrap; }
.genturychat-menu-option.genturychat-danger .genturychat-menu-text { color: {danger}; }
.genturychat-menu-option.genturychat-danger .genturychat-menu-icon { color: {danger}; }
.genturychat-menu-separator { flex-shrink: 0; height: 1px; margin: 4px 6px; background-color: {border}; }

.genturychat-header .genturychat-button { width: 28px; height: 28px; cursor: pointer; }
.genturychat-header .genturychat-button-icon { font-size: 18px; }

.genturychat-settings { position: absolute; width: 440px; height: 560px; flex-direction: column; border: 1px solid {border}; border-radius: {radius}; background-color: rgba( {background_rgb}, 0.97 ); box-shadow: 0px 8px 24px rgba( 0, 0, 0, 0.45 ); font-size: 14px; font-weight: 400; color: {text}; pointer-events: all; opacity: 1; transform: scale( 1 ); transition: opacity 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ), transform 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ); }
.genturychat-settings:intro { opacity: 0; transform: scale( 0.99 ); }
.genturychat-pos0 .genturychat-settings { transform-origin: 0% 100%; }
.genturychat-pos1 .genturychat-settings { transform-origin: 0% 0%; }
.genturychat-pos2 .genturychat-settings { transform-origin: 100% 100%; }
.genturychat-pos3 .genturychat-settings { transform-origin: 100% 0%; }
.genturychat-text-size0 .genturychat-settings { font-size: 13px; }
.genturychat-text-size2 .genturychat-settings { font-size: 17px; }
.genturychat-settings-header { flex-direction: row; align-items: center; flex-shrink: 0; gap: 6px; padding: 10px 10px 0px 16px; }
.genturychat-settings-title { flex-grow: 1; flex-shrink: 1; min-width: 0px; font-size: 15px; font-weight: 600; color: {text}; }
.genturychat-settings-header .genturychat-button { width: 30px; height: 30px; }
.genturychat-settings-tabs { flex-direction: row; flex-shrink: 0; gap: 4px; padding: 4px 12px 0px 12px; border-bottom: 1px solid {border}; }
.genturychat-tab { flex-shrink: 0; height: 36px; padding: 0px 10px; align-items: center; border-bottom: 2px solid rgba( {accent_rgb}, 0 ); font-weight: 600; color: {text3}; cursor: pointer; transition: color 0.15s ease-out, border-color 0.15s ease-out; }
.genturychat-tab:hover { color: {text}; }
.genturychat-tab.genturychat-active-tab { color: {text}; border-bottom-color: {accent}; }
.genturychat-settings-body { flex-direction: column; flex-grow: 1; flex-shrink: 1; min-height: 0px; gap: 18px; padding: 14px 16px 16px 16px; overflow-y: scroll; }
.genturychat-settings-group { flex-direction: column; flex-shrink: 0; gap: 6px; }
.genturychat-settings-label { flex-shrink: 0; font-weight: 600; color: {text2}; white-space: normal; }
.genturychat-settings-note { flex-shrink: 0; font-size: 13px; font-weight: 400; color: {text3}; white-space: normal; word-break: break-word; }
.genturychat-text-size0 .genturychat-settings-note { font-size: 12px; }
.genturychat-text-size2 .genturychat-settings-note { font-size: 15px; }
.genturychat-options { flex-direction: column; flex-shrink: 0; gap: 3px; padding: 3px; border: 1px solid {border}; border-radius: 8px; background-color: {input_background}; }
.genturychat-options-row { flex-direction: row; gap: 3px; }
.genturychat-option { flex-grow: 1; flex-shrink: 1; flex-basis: 0px; min-width: 0px; min-height: 32px; padding: 4px 6px; justify-content: center; align-items: center; border: 1px solid rgba( {accent_rgb}, 0 ); border-radius: {inner_radius}; background-color: rgba( {accent_rgb}, 0 ); font-weight: 500; color: {text2}; text-align: center; white-space: normal; cursor: pointer; transition: background-color 0.15s ease-out, border-color 0.15s ease-out; }
.genturychat-option:hover { background-color: rgba( {accent_rgb}, 0.12 ); color: {text}; }
.genturychat-options-list .genturychat-option { justify-content: flex-start; padding: 4px 12px; text-align: left; }
.genturychat-option.genturychat-selected { background-color: rgba( {accent_rgb}, 0.18 ); border-color: {accent}; color: {text}; }
.genturychat-checkbox { flex-direction: row; flex-shrink: 0; align-items: flex-start; gap: 10px; padding: 2px 0px; cursor: pointer; }
.genturychat-checkbox:hover .genturychat-checkbox-box { border-color: {muted}; }
.genturychat-checkbox-box { flex-shrink: 0; width: 20px; height: 20px; margin-top: 1px; justify-content: center; align-items: center; border: 2px solid {strong_border}; border-radius: 5px; background-color: {input_background}; transition: background-color 0.15s ease-out, border-color 0.15s ease-out; }
.genturychat-checkbox-mark { font-size: 16px; color: {on_accent}; opacity: 0; }
.genturychat-checkbox.genturychat-marked .genturychat-checkbox-box { border-color: {accent}; background-color: {accent}; }
.genturychat-checkbox.genturychat-marked .genturychat-checkbox-mark { opacity: 1; }
.genturychat-checkbox-labels { flex-direction: column; flex-grow: 1; flex-shrink: 1; min-width: 0px; gap: 3px; }
.genturychat-checkbox-text { font-weight: 500; color: {text}; white-space: normal; }
.genturychat-settings-reset { align-self: flex-start; border: 1px solid {strong_border}; cursor: pointer; }
.genturychat-button:focus, .genturychat-action:focus, .genturychat-option:focus, .genturychat-tab:focus, .genturychat-new-messages:focus { outline: 2px solid {soft_accent}; }
.genturychat-checkbox:focus .genturychat-checkbox-box { outline: 2px solid {soft_accent}; }
.genturychat-emojis-grid:focus .genturychat-emoji.genturychat-marked, .genturychat-emojis-recent:focus .genturychat-emoji.genturychat-marked { background-color: rgba( {accent_rgb}, 0.22 ); outline: 2px solid {soft_accent}; }
.genturychat-open .genturychat-list:focus .genturychat-row.genturychat-focused { background-color: rgba( {accent_rgb}, 0.14 ); outline: 2px solid {soft_accent}; }

.genturychat-compact .genturychat-list { gap: 0px; }
.genturychat-compact .genturychat-row { gap: 6px; padding: 1px 8px; }
.genturychat-compact .genturychat-content { gap: 2px; }
.genturychat-compact .genturychat-avatar { width: 18px; height: 18px; }
.genturychat-compact .genturychat-icon { width: 18px; height: 18px; font-size: 15px; }
.genturychat-compact .genturychat-chip { height: 18px; padding: 0px 5px; font-size: 11px; }
.genturychat-text-size2.genturychat-compact .genturychat-avatar { width: 22px; height: 22px; }
.genturychat-text-size2.genturychat-compact .genturychat-icon { height: 22px; }
.genturychat-text-size2.genturychat-compact .genturychat-chip { height: 22px; }
.genturychat-shadow .genturychat-in, .genturychat-shadow .genturychat-icon, .genturychat-shadow .genturychat-title, .genturychat-shadow .genturychat-counter, .genturychat-shadow .genturychat-header-move, .genturychat-shadow .genturychat-header .genturychat-button-icon, .genturychat-shadow .genturychat-footer .genturychat-button-icon { text-shadow: {shadow}; }

.genturychat-themes .genturychat-option { flex-direction: column; gap: 4px; padding: 6px 4px; }
.genturychat-fonts .genturychat-option { height: 36px; min-height: 36px; padding: 0px 6px; }
.genturychat-theme-swatch { flex-direction: row; flex-shrink: 0; width: 44px; height: 16px; padding: 3px; gap: 3px; border: 1px solid {strong_border}; border-radius: 4px; }
.genturychat-theme-dot { flex-grow: 1; border-radius: 2px; }
.genturychat-swatches { flex-direction: row; flex-wrap: wrap; flex-shrink: 0; gap: 6px; }
.genturychat-swatch { flex-shrink: 0; width: 34px; height: 34px; justify-content: center; align-items: center; border: 2px solid rgba( {accent_rgb}, 0 ); border-radius: 17px; cursor: pointer; transition: border-color 0.15s ease-out; }
.genturychat-swatch:hover { border-color: {strong_border}; }
.genturychat-swatch.genturychat-selected { border-color: {text}; }
.genturychat-swatch-color { width: 22px; height: 22px; border-radius: 11px; }
.genturychat-swatch-mark { font-size: 16px; color: {on_accent}; opacity: 0; }
.genturychat-swatch.genturychat-selected .genturychat-swatch-mark { opacity: 1; }
.genturychat-slider { flex-direction: row; flex-shrink: 0; align-items: center; gap: 12px; }
.genturychat-slider-track { flex-grow: 1; flex-shrink: 1; height: 28px; justify-content: center; cursor: pointer; }
.genturychat-slider-rail { position: absolute; left: 0px; top: 11px; width: 100%; height: 6px; border-radius: 3px; background-color: {border}; }
.genturychat-slider-fill { position: absolute; left: 0px; top: 11px; height: 6px; border-radius: 3px; background-color: {accent}; }
.genturychat-slider-thumb { position: absolute; top: 5px; width: 18px; height: 18px; margin-left: -9px; border: 2px solid {accent}; border-radius: 9px; background-color: {text}; transition: border-color 0.15s ease-out; }
.genturychat-slider-track:hover .genturychat-slider-thumb { border-color: {soft_accent}; }
.genturychat-slider-value { flex-shrink: 0; width: 72px; justify-content: flex-end; font-weight: 600; color: {text2}; }
.genturychat-slider-track:focus .genturychat-slider-thumb { outline: 2px solid {soft_accent}; }
.genturychat-swatch:focus { outline: 2px solid {soft_accent}; }
";

	// Replace the stylesheet tokens with values from the selected theme.
	public static string ForTheme( GenturyChatTheme theme )
	{
		StringBuilder sb = new StringBuilder( Sheet );
		foreach ( KeyValuePair<string, string> pair in theme.Values() ) sb.Replace( "{" + pair.Key + "}", pair.Value );
		return sb.ToString();
	}
}

// Share one stylesheet per theme between the window and menu. Build the new sheet before removing the old one
// so a failure preserves the current appearance.
public sealed class GenturyChatThemeSheet
{
	private Sandbox.UI.StyleSheet sheet;
	public string Signature { get; private set; }

	public void ApplyTo( Sandbox.UI.Panel panel, GenturyChatTheme theme )
	{
		string signature = theme.Signature();
		if ( sheet != null && signature == Signature ) return;
		Sandbox.UI.StyleSheet nextSheet = Sandbox.UI.StyleSheet.FromInline( GenturyChatStyles.ForTheme( theme ), signature );
		if ( nextSheet == null ) return;
		if ( sheet != null ) panel.StyleSheet.Remove( sheet );
		panel.StyleSheet.Add( nextSheet );
		sheet = nextSheet;
		Signature = signature;
	}
}
