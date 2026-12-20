// The gear opens the settings panel beside the chat window. Changes apply immediately and persist on this
// device.
public sealed class GenturyChatSettingsPanel : Sandbox.UI.Panel
{
	public const float Width = 440f;
	public const float Height = 560f;

	private static readonly string[] TextSizes = { "settings_text_small", "settings_text_normal", "settings_text_large" };
	private static readonly string[] Languages = { "settings_language_auto", "settings_language_es", "settings_language_en" };
	// Follow the order of GenturyChatPreferences.ChatKeys.
	private static readonly string[] ChatKeys = { "key_j", "key_o", "key_i" };
	private static readonly string[] Densities = { "settings_density_comfortable", "settings_density_compact" };

	public bool IsOpen { get; private set; }
	public string ActiveTab { get; private set; }

	private GenturyChatWindow window;
	private GenturyChatSystem chatSystem;
	private Sandbox.UI.Label title;
	private Sandbox.UI.Panel closeButton;
	private Sandbox.UI.Panel tabs;
	private Sandbox.UI.Panel body;
	private string renderedLanguage = "";
	private int buildCount;
	private string builtTab = "";
	// Stable button keys let the panel restore keyboard focus after a rebuild.
	private readonly Dictionary<string, GenturyChatButton> buttons = new Dictionary<string, GenturyChatButton>();
	private readonly List<GenturyChatButton> orderedButtons = new List<GenturyChatButton>();
	// Update the selection during a slider drag without rebuilding the panel.
	private readonly List<Sandbox.UI.Panel> presets = new List<Sandbox.UI.Panel>();

	public void Bind( GenturyChatWindow window, GenturyChatSystem chatSystem )
	{
		this.window = window;
		this.chatSystem = chatSystem;
		ActiveTab = "design";
		Sandbox.UI.Panel header = AddChild<Sandbox.UI.Panel>( "genturychat-settings-header" );
		title = header.AddChild<Sandbox.UI.Label>( "genturychat-settings-title" );
		GenturyChatButton close = header.AddChild<GenturyChatButton>( "genturychat-button genturychat-settings-close" );
		close.Bind( () => Close() );
		closeButton = close;
		Sandbox.UI.IconPanel closeIcon = closeButton.AddChild<Sandbox.UI.IconPanel>( "genturychat-button-icon" );
		closeIcon.Text = "close";
		tabs = AddChild<Sandbox.UI.Panel>( "genturychat-settings-tabs" );
		body = AddChild<Sandbox.UI.Panel>( "genturychat-settings-body" );
	}

	private string Language()
	{
		return chatSystem != null ? chatSystem.Language() : "en";
	}

	private string Translate( string key )
	{
		return GenturyChatStrings.Translate( Language(), key );
	}

	public void Toggle()
	{
		if ( IsOpen ) Close();
		else Open();
	}

	public void Open()
	{
		if ( IsOpen || window == null ) return;
		IsOpen = true;
		BuildSettings();
	}

	public void Close()
	{
		try
		{
			if ( !IsOpen ) return;
			IsOpen = false;
			ReleaseFocus();
			if ( window != null ) window.ReleaseSettingsFocus( this );
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Could not close settings. " + e.Message );
		}
	}

	// Transfer focus to the input before deleting a focused panel. If the window is closing, simply release focus.
	private void ReleaseFocus()
	{
		if ( !GenturyChatWindow.ContainsFocus( this ) ) return;
		if ( window != null && window.IsOpen )
		{
			window.InputBox.Focus();
			return;
		}
		ReleaseKeyboard();
	}

	// Release focus before the window deletes a failed settings panel.
	public void ReleaseKeyboard()
	{
		foreach ( Sandbox.UI.Panel p in Descendants )
		{
			if ( p.HasFocus ) p.Blur();
		}
		if ( HasFocus ) Blur();
	}

	public void Rebuild()
	{
		if ( !IsOpen ) return;
		if ( Language() == renderedLanguage ) return;
		BuildSettings();
	}

	public void SelectTab( string tab )
	{
		try
		{
			if ( tab == ActiveTab ) return;
			ActiveTab = tab;
			BuildSettings();
		}
		catch ( Exception e )
		{
			OnSettingsError( "switching tabs", e );
		}
	}

	private void BuildSettings()
	{
		string previousTab = builtTab;
		Vector2 scrollOffset = body.ScrollOffset;
		string button = FocusedButton();
		if ( button.Length == 0 ) ReleaseFocus();
		buttons.Clear();
		orderedButtons.Clear();
		presets.Clear();
		// Retire the focused button until its replacement takes focus. See GenturyChatWindow.Retire.
		ClearContent( tabs );
		ClearContent( body );
		renderedLanguage = Language();
		buildCount++;
		title.Text = Translate( "settings_title" );
		closeButton.Tooltip = Translate( "settings_close" );
		AddTabButton( "design", "settings_design" );
		AddTabButton( "images", "settings_images" );
		AddTabButton( "chat", "title" );
		GenturyChatPreferences p = chatSystem != null ? chatSystem.Preferences : new GenturyChatPreferences();
		if ( ActiveTab == "images" ) BuildImages( p );
		else if ( ActiveTab == "chat" ) BuildChat( p );
		else BuildAppearance( p );
		// Preserve scroll position when rebuilding the same tab. Start new tabs at the top.
		builtTab = ActiveTab;
		body.ScrollOffset = previousTab == ActiveTab ? scrollOffset : Vector2.Zero;
		if ( button.Length > 0 ) FocusButton( button );
	}

	// Delete children directly when there is no window. The caller handles errors during a partial rebuild.
	private void ClearContent( Sandbox.UI.Panel p )
	{
		if ( window != null && p != null ) window.RetireChildren( p );
		else p.DeleteChildren( true );
	}

	// Register each new button by key. Persistent header buttons are built separately.
	private GenturyChatButton AddButton( Sandbox.UI.Panel parent, string classes, string key, Action onPress )
	{
		GenturyChatButton button = parent.AddChild<GenturyChatButton>( classes );
		button.Bind( onPress );
		buttons[key] = button;
		orderedButtons.Add( button );
		return button;
	}

	private string FocusedButton()
	{
		foreach ( KeyValuePair<string, GenturyChatButton> pair in buttons )
		{
			if ( GenturyChatWindow.ContainsFocus( pair.Value ) ) return pair.Key;
		}
		return "";
	}

	// Focus the matching control or the first available control if the tab changed.
	private void FocusButton( string key )
	{
		GenturyChatButton button;
		if ( !buttons.TryGetValue( key, out button ) ) button = orderedButtons.Count > 0 ? orderedButtons[0] : null;
		if ( button != null ) button.Focus();
		else if ( window != null ) window.FocusInput();
	}

	// Move keyboard focus to the first control when opening from the keyboard.
	public void FocusFirst()
	{
		if ( orderedButtons.Count > 0 ) orderedButtons[0].Focus();
		else if ( closeButton != null ) closeButton.Focus();
	}

	private void OnSettingsError( string parent, Exception e )
	{
		Log.Warning( "[gentury-chat] " + parent + ": " + e.Message );
		if ( window != null ) window.OnSettingsFailed();
	}

	private void AddTabButton( string tab, string key )
	{
		GenturyChatButton button = AddButton( tabs, tab == ActiveTab ? "genturychat-tab genturychat-active-tab" : "genturychat-tab", "tab:" + tab, () => SelectTab( tab ) );
		Sandbox.UI.Label text = button.AddChild<Sandbox.UI.Label>( "genturychat-tab-text" );
		text.Text = Translate( key );
	}

	// Settings controls

	private Sandbox.UI.Panel AddGroup( string caption )
	{
		Sandbox.UI.Panel group = body.AddChild<Sandbox.UI.Panel>( "genturychat-settings-group" );
		if ( caption.Length > 0 ) AddLabel( group, "genturychat-settings-label", caption );
		return group;
	}

	private static Sandbox.UI.Label AddLabel( Sandbox.UI.Panel parent, string className, string text )
	{
		Sandbox.UI.Label label = parent.AddChild<Sandbox.UI.Label>( className );
		label.Text = text;
		return label;
	}

	// Arrange options in rows of up to perRow items.
	private void Options( Sandbox.UI.Panel parent, string[] keys, int selectedIndex, int perRow, Action<int> onSelect )
	{
		List<GenturyChatButton> options = UnlabeledOptions( parent, keys, selectedIndex, perRow, onSelect );
		for ( int i = 0; i < options.Count; i++ ) AddLabel( options[i], "genturychat-option-text", Translate( keys[i] ) );
	}

	// Create empty buttons for the caller to populate. Use stable keys to preserve focus.
	private List<GenturyChatButton> UnlabeledOptions( Sandbox.UI.Panel parent, string[] keys, int selectedIndex, int perRow, Action<int> onSelect )
	{
		List<GenturyChatButton> result = new List<GenturyChatButton>();
		Sandbox.UI.Panel framePanel = parent.AddChild<Sandbox.UI.Panel>( perRow == 1 ? "genturychat-options genturychat-options-list" : "genturychat-options" );
		Sandbox.UI.Panel row = null;
		for ( int i = 0; i < keys.Length; i++ )
		{
			if ( i % perRow == 0 ) row = framePanel.AddChild<Sandbox.UI.Panel>( "genturychat-options-row" );
			int index = i;
			result.Add( AddButton( row, i == selectedIndex ? "genturychat-option genturychat-selected" : "genturychat-option", "option:" + keys[i], () => Choose( onSelect, index ) ) );
		}
		return result;
	}

	private void Choose( Action<int> onSelect, int index )
	{
		try
		{
			Action<int> invoke = onSelect;
			invoke( index );
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Settings option failed. " + e.Message );
		}
	}

	// The callback applies the change and returns the checkbox's new state.
	private void AddCheckbox( Sandbox.UI.Panel parent, string className, string text, string note, bool checkedState, Func<bool> onPress )
	{
		GenturyChatButton checkbox = AddButton( parent, "genturychat-checkbox " + className + ( checkedState ? " genturychat-marked" : "" ), "checkbox:" + className, null );
		checkbox.Bind( () => SetSelected( checkbox, onPress ) );
		Sandbox.UI.Panel inputBox = checkbox.AddChild<Sandbox.UI.Panel>( "genturychat-checkbox-box" );
		Sandbox.UI.IconPanel checkmark = inputBox.AddChild<Sandbox.UI.IconPanel>( "genturychat-checkbox-mark" );
		checkmark.Text = "check";
		Sandbox.UI.Panel labels = checkbox.AddChild<Sandbox.UI.Panel>( "genturychat-checkbox-labels" );
		AddLabel( labels, "genturychat-checkbox-text", text );
		if ( note.Length > 0 ) AddLabel( labels, "genturychat-settings-note", note );
	}

	private void SetSelected( Sandbox.UI.Panel checkbox, Func<bool> onPress )
	{
		try
		{
			Func<bool> invoke = onPress;
			bool checkedState = invoke();
			if ( checkbox.IsValid() ) checkbox.SetClass( "genturychat-marked", checkedState );
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Settings checkbox failed. " + e.Message );
		}
	}

	private void Press( Action onPress )
	{
		try
		{
			Action invoke = onPress;
			invoke();
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Settings button failed. " + e.Message );
		}
	}

	// Preview theme changes while dragging and save them on release.
	private void AddSlider( string key, int min, int max, int step, int current, string unit, Action<int> change, bool theme )
	{
		Sandbox.UI.Panel row = AddGroup( Translate( key ) ).AddChild<Sandbox.UI.Panel>( "genturychat-slider" );
		GenturyChatSlider control = row.AddChild<GenturyChatSlider>( "genturychat-slider-track" );
		Sandbox.UI.Label value = AddLabel( row, "genturychat-slider-value", current + unit );
		control.Bind( min, max, step, current, v =>
		{
			value.Text = v + unit;
			if ( !theme || chatSystem == null ) return;
			change( v );
			window.UpdateTheme();
			HighlightTheme();
		}, v =>
		{
			if ( chatSystem == null ) return;
			change( v );
			value.Text = v + unit;
			if ( theme )
			{
				window.UpdateTheme();
				HighlightTheme();
				chatSystem.SavePreferences();
			}
			else Apply();
		} );
	}

	private void BuildImages( GenturyChatPreferences p )
	{
		Sandbox.UI.Panel checkboxes = AddGroup( "" );
		AddLabel( checkboxes, "genturychat-settings-note", Translate( "settings_sharing" ) );
		AddCheckbox( checkboxes, "genturychat-settings-show-images", Translate( "settings_show_images" ), Translate( "settings_show_images_note" ), p.ShowImages, () => ToggleImages() );
		AddCheckbox( checkboxes, "genturychat-settings-auto-load", Translate( "settings_auto_load" ), Translate( "settings_auto_load_note" ), p.AutoLoadImages, () =>
		{
			p.AutoLoadImages = !p.AutoLoadImages;
			Apply();
			return p.AutoLoadImages;
		} );
		AddSlider( "settings_preview_height", 80, 240, 10, p.ImageHeight, " px", v => p.ImageHeight = v, false );
	}

	private void BuildChat( GenturyChatPreferences p )
	{
		Sandbox.UI.Panel mode = AddGroup( "" );
		AddCheckbox( mode, "genturychat-settings-replace", Translate( "settings_replace_chat" ), "", p.ReplaceDefaultChat, () =>
		{
			p.ReplaceDefaultChat = !p.ReplaceDefaultChat;
			ApplyAndSelect();
			return p.ReplaceDefaultChat;
		} );
		if ( !p.ReplaceDefaultChat ) BuildKeyOptions( p );
		Sandbox.UI.Panel checkboxes = AddGroup( "" );
		AddCheckbox( checkboxes, "genturychat-settings-timestamps", Translate( "settings_timestamps" ), "", p.ShowTimestamps, () => ToggleTimestamps() );
		AddSlider( "settings_fade_seconds", 0, 60, 1, p.FadeSeconds, " s", v => p.FadeSeconds = v, false );
		AddSlider( "settings_history", 50, 500, 10, p.HistoryLimit, "", v =>
		{
			p.HistoryLimit = v;
			chatSystem.History.SetLimit( v );
		}, false );
		int language = p.Language == "es" ? 1 : ( p.Language == "en" ? 2 : 0 );
		Options( AddGroup( Translate( "settings_language" ) ), Languages, language, 3, i => ChangeLanguage( i ) );
		Sandbox.UI.Panel spaceLeft = AddGroup( "" );
		GenturyChatButton restore = AddButton( spaceLeft, "genturychat-action genturychat-settings-reset", "reset", () => Press( () => ResetToDefaults() ) );
		AddLabel( restore, "genturychat-action-text", Translate( "settings_reset_layout" ) );
	}

	private void BuildAppearance( GenturyChatPreferences p )
	{
		GenturyChatTheme t = PreviewTheme();
		// Show each preset with its background and accent colors.
		string[] keys = new string[GenturyChatTheme.Ids.Length];
		for ( int i = 0; i < keys.Length; i++ ) keys[i] = "theme_" + GenturyChatTheme.Ids[i];
		Sandbox.UI.Panel themeGroup = AddGroup( Translate( "settings_theme" ) );
		List<GenturyChatButton> themes = UnlabeledOptions( themeGroup, keys, t.PresetIndex(), 4, i => ChooseTheme( i ) );
		themes[0].Parent.Parent.AddClass( "genturychat-themes" );
		for ( int i = 0; i < themes.Count; i++ )
		{
			GenturyChatTheme preset = GenturyChatTheme.Preset( GenturyChatTheme.Ids[i] );
			Sandbox.UI.Panel swatch = themes[i].AddChild<Sandbox.UI.Panel>( "genturychat-theme-swatch" );
			// Include opacity so Glass and Dark look distinct.
			Color background = Color.Parse( preset.BackgroundColor() ) ?? Color.Black;
			swatch.Style.BackgroundColor = background.WithAlpha( preset.BackgroundOpacity / 100f );
			Sandbox.UI.Panel text = swatch.AddChild<Sandbox.UI.Panel>( "genturychat-theme-dot" );
			text.Style.BackgroundColor = Color.Parse( preset.TextColor() );
			Sandbox.UI.Panel accent = swatch.AddChild<Sandbox.UI.Panel>( "genturychat-theme-dot" );
			accent.Style.BackgroundColor = Color.Parse( preset.AccentColor() );
			AddLabel( themes[i], "genturychat-option-text", Translate( keys[i] ) );
			presets.Add( themes[i] );
		}

		Options( AddGroup( Translate( "settings_color_mode" ) ), new string[] { "mode_dark", "mode_light" }, t.Base, 2, i =>
		{
			if ( chatSystem == null ) return;
			p.Theme.Base = i;
			ApplyTheme();
		} );
		AddSlider( "settings_background_opacity", GenturyChatTheme.MinOpacity, GenturyChatTheme.MaxOpacity, GenturyChatTheme.OpacityStep, t.BackgroundOpacity, "%", v => p.Theme.BackgroundOpacity = v, true );
		AddSlider( "settings_row_opacity", 0, 100, 1, t.EffectiveRowOpacity(), "%", v => p.Theme.RowOpacity = v, true );
		AddSlider( "settings_radius", 0, 20, 1, t.Radius, " px", v => p.Theme.Radius = v, true );

		// Show one swatch per accent with its name on hover.
		Sandbox.UI.Panel swatches = AddGroup( Translate( "settings_color" ) ).AddChild<Sandbox.UI.Panel>( "genturychat-swatches" );
		for ( int i = 0; i < GenturyChatTheme.Accents.Length; i++ )
		{
			int index = i;
			GenturyChatButton button = AddButton( swatches, i == t.Accent ? "genturychat-swatch genturychat-selected" : "genturychat-swatch", "accent:" + i, () => Press( () => ChooseAccent( index ) ) );
			string name = "accent_" + GenturyChatTheme.Accents[i];
			button.Tooltip = Translate( name );
			Sandbox.UI.Panel color = button.AddChild<Sandbox.UI.Panel>( "genturychat-swatch-color" );
			color.Style.BackgroundColor = Color.Parse( t.Swatch( i ) );
			Sandbox.UI.IconPanel checkmark = button.AddChild<Sandbox.UI.IconPanel>( "genturychat-swatch-mark" );
			checkmark.Text = "check";
		}

		// Render each font option in its own typeface.
		string[] fonts = new string[GenturyChatTheme.Fonts.Length];
		for ( int i = 0; i < fonts.Length; i++ ) fonts[i] = "font_" + i;
		List<GenturyChatButton> useFont = UnlabeledOptions( AddGroup( Translate( "settings_font" ) ), fonts, t.Font, 2, i => ChooseFont( i ) );
		useFont[0].Parent.Parent.AddClass( "genturychat-fonts" );
		for ( int i = 0; i < useFont.Count; i++ )
		{
			Sandbox.UI.Label name = AddLabel( useFont[i], "genturychat-option-text", GenturyChatTheme.Fonts[i] );
			name.Style.FontFamily = GenturyChatTheme.Fonts[i];
		}

		Options( AddGroup( Translate( "settings_text_size" ) ), TextSizes, p.TextSize, 3, i => ChangeTextSize( i ) );
		Options( AddGroup( Translate( "settings_density" ) ), Densities, t.Density, 2, i => ChooseDensity( i ) );
		Sandbox.UI.Panel appearance = AddGroup( "" );
		AddCheckbox( appearance, "genturychat-settings-avatars", Translate( "settings_avatars" ), "", p.ShowAvatars, () => ToggleAvatars() );
		GenturyChatButton resetButton = AddButton( appearance, "genturychat-action genturychat-settings-reset genturychat-settings-appearance", "appearance", () => Press( () => ResetAppearance() ) );
		AddLabel( resetButton, "genturychat-action-text", Translate( "settings_reset_appearance" ) );
	}

	// Return the theme currently on display.
	private GenturyChatTheme PreviewTheme()
	{
		if ( chatSystem == null ) return new GenturyChatTheme();
		GenturyChatTheme t = chatSystem.Preferences.Theme.Copy();
		t.Clamp();
		return t;
	}

	// Save the change, update the window stylesheet and refresh the selected controls.
	private void ApplyTheme()
	{
		chatSystem.SavePreferences();
		if ( window != null ) window.UpdateTheme();
		BuildSettings();
	}

	private void ChooseTheme( int index )
	{
		if ( chatSystem == null || index < 0 || index >= GenturyChatTheme.Ids.Length ) return;
		chatSystem.Preferences.Theme = GenturyChatTheme.Preset( GenturyChatTheme.Ids[index] );
		ApplyTheme();
	}

	private void ChooseAccent( int index )
	{
		if ( chatSystem == null || index < 0 || index >= GenturyChatTheme.Accents.Length ) return;
		chatSystem.Preferences.Theme.Accent = index;
		ApplyTheme();
	}

	private void ChooseFont( int index )
	{
		if ( chatSystem == null || index < 0 || index >= GenturyChatTheme.Fonts.Length ) return;
		chatSystem.Preferences.Theme.Font = index;
		ApplyTheme();
	}

	private void ChooseDensity( int index )
	{
		if ( chatSystem == null ) return;
		chatSystem.Preferences.Theme.Density = index == 1 ? 1 : 0;
		ApplyTheme();
	}

	private void HighlightTheme()
	{
		int selected = PreviewTheme().PresetIndex();
		for ( int i = 0; i < presets.Count; i++ )
		{
			if ( presets[i].IsValid() ) presets[i].SetClass( "genturychat-selected", i == selected );
		}
	}

	private bool ToggleAvatars()
	{
		if ( chatSystem == null ) return true;
		chatSystem.Preferences.ShowAvatars = !chatSystem.Preferences.ShowAvatars;
		Apply();
		return chatSystem.Preferences.ShowAvatars;
	}

	private void ResetAppearance()
	{
		if ( chatSystem == null ) return;
		chatSystem.Preferences.ResetAppearance();
		ApplyAndSelect();
	}

	private void BuildKeyOptions( GenturyChatPreferences p )
	{
		string key = GenturyChatPreferences.ValidKey( p.ChatKey );
		int selectedIndex = 0;
		for ( int i = 0; i < GenturyChatPreferences.ChatKeys.Length; i++ )
		{
			if ( GenturyChatPreferences.ChatKeys[i] == key ) selectedIndex = i;
		}
		Sandbox.UI.Panel keyGroup = AddGroup( Translate( "settings_chat_key" ) );
		Options( keyGroup, ChatKeys, selectedIndex, 3, i => ChangeChatKey( i ) );
		AddLabel( keyGroup, "genturychat-settings-note", Translate( "settings_chat_key_note" ) );
	}

	private void ChangeChatKey( int index )
	{
		if ( chatSystem == null || index < 0 || index >= GenturyChatPreferences.ChatKeys.Length ) return;
		chatSystem.Preferences.ChatKey = GenturyChatPreferences.ChatKeys[index];
		ApplyAndSelect();
	}

	// Save each preference and apply it to the window immediately.
	private void Apply()
	{
		if ( chatSystem == null ) return;
		chatSystem.SavePreferences();
		if ( window != null ) window.Rebuild();
	}

	// Rebuild the panel to show the new selection unless the window already did so after a language change.
	private void ApplyAndSelect()
	{
		int before = buildCount;
		Apply();
		if ( buildCount == before ) BuildSettings();
	}

	// Apply the choice and rebuild the controls in the current language.
	private void ChangeTextSize( int textSize )
	{
		if ( chatSystem == null ) return;
		chatSystem.Preferences.TextSize = textSize;
		ApplyAndSelect();
	}

	private void ResetToDefaults()
	{
		if ( window != null ) window.ResetLayout();
	}

	private void ChangeLanguage( int index )
	{
		if ( chatSystem == null ) return;
		chatSystem.Preferences.Language = index == 1 ? "es" : ( index == 2 ? "en" : "auto" );
		ApplyAndSelect();
	}

	private bool ToggleTimestamps()
	{
		if ( chatSystem == null ) return false;
		chatSystem.Preferences.ShowTimestamps = !chatSystem.Preferences.ShowTimestamps;
		Apply();
		return chatSystem.Preferences.ShowTimestamps;
	}

	// Disabling images restores the original links.
	private bool ToggleImages()
	{
		if ( chatSystem == null ) return true;
		if ( chatSystem.Preferences.ShowImages )
		{
			chatSystem.DisableImages();
			return false;
		}
		chatSystem.Preferences.ShowImages = true;
		Apply();
		return true;
	}

}
