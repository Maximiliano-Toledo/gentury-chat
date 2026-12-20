// Closed chat shows recent messages briefly and ignores mouse input. Open chat shows scrollable history,
// selection, links, copying and the context menu. The header moves the window and its gear opens settings. Drag
// the corner toward the screen center to resize. Escape and focus loss close chat.
public sealed class GenturyChatWindow : Sandbox.UI.Panel
{
	private const float ToastDuration = 1.6f;
	private const float LongToastDuration = 7f;
	// Keep copied text available for Ctrl+C this long if the game clipboard action is unavailable.
	private const float PendingCopyTimeout = 6f;

	// Intercept messages and the chat key only after the window has been built successfully.
	public bool IsReady { get; private set; }
	public bool IsOpen { get; private set; }
	public GenturyChatSystem ChatSystem { get; private set; }
	public GenturyChatInput InputBox { get; private set; }
	// Create the emoji picker the first time it opens.
	public GenturyChatEmojiPanel Emojis { get; private set; }
	// Create the context menu above the window on first use.
	public GenturyChatMenu Menu { get; private set; }
	// The settings panel exists only while open.
	public GenturyChatSettingsPanel SettingsPanel { get; private set; }

	// Tests use reflection to inspect the last copy request and simulate an unavailable clipboard action.
	private string testCopiedText;
	private bool testNoClipboardBridge;

	private Sandbox.UI.Label title;
	private GenturyChatDragHandle header;
	private GenturyChatMessageList list;
	private Sandbox.UI.Panel newMessages;
	private Sandbox.UI.Label newMessagesLabel;
	private Sandbox.UI.Panel toast;
	private Sandbox.UI.Label toastLabel;
	private Sandbox.UI.Panel suggestions;
	private Sandbox.UI.Label counter;
	private Sandbox.UI.Panel emojiButton;
	private Sandbox.UI.Panel settingsButton;
	private Sandbox.UI.Panel middle;
	// Create the selection bar on first selection and remove it when selection ends.
	private Sandbox.UI.Panel selection;
	private Sandbox.UI.Label copySelection;
	private readonly List<GenturyChatRow> rows = new List<GenturyChatRow>();
	// A nonempty set of selected message numbers activates selection mode.
	private readonly List<int> selectedIds = new List<int>();
	private int lastSelected;
	private readonly List<Sandbox.UI.Panel> suggestionPanels = new List<Sandbox.UI.Panel>();
	// Keep retired controls hidden until the engine transfers focus. See Retire.
	private readonly List<Sandbox.UI.Panel> retired = new List<Sandbox.UI.Panel>();
	private readonly List<string> suggestedGlyphs = new List<string>();
	private int suggestionIndex;
	private string pendingCopy = "";
	private float pendingCopyUntil;
	private int unreadCount;
	private float toastUntil;
	private float openedAt;
	private int openFrame;
	private bool hadFocus;
	// Escape can reach two controls through separate engine paths. Share the last handled time and frame across
	// the window.
	private float lastEscape = -1f;
	private int escapeFrame = -1;
	private float inputRequestedAt = -100f;
	private const float FocusRequestTimeout = 0.3f;
	private const int FocusGraceFrames = 3;

	// Bounds in design pixels and the screen corner used as the anchor. See GenturyChatLayout.
	public GenturyChatBounds WindowBounds { get; private set; }
	public int Corner { get; private set; }
	public bool IsDragging { get; private set; }
	private float screenWidth;
	private float screenHeight;
	private bool resizing;
	private Vector2 dragOrigin;
	private GenturyChatBounds initialBounds;
	// The active stylesheet for this theme.
	private readonly GenturyChatThemeSheet themeSheet = new GenturyChatThemeSheet();
	// Limit concurrent previews to GenturyChatImages.MaxConcurrentLoads.
	private readonly List<GenturyChatImage> loads = new List<GenturyChatImage>();

	public GenturyChatWindow()
	{
		try
		{
			Build();
			IsReady = true;
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Could not build the chat window (" + e.Message + "). Keeping the default chat." );
		}
	}

	private void Build()
	{
		themeSheet.ApplyTo( this, new GenturyChatTheme() );
		AddClass( "genturychat" );
		// Take keyboard focus only to wait for Ctrl+C. Tab skips this panel.
		AcceptsFocus = true;
		TabIndex = -1;

		WindowBounds = new GenturyChatBounds( 0f, 0f, GenturyChatLayout.DefaultWidth, GenturyChatLayout.DefaultHeight );
		header = AddChild<GenturyChatDragHandle>( "genturychat-header" );
		Sandbox.UI.IconPanel move = header.AddChild<Sandbox.UI.IconPanel>( "genturychat-header-move" );
		move.Text = "drag_indicator";
		title = header.AddChild<Sandbox.UI.Label>( "genturychat-title" );
		settingsButton = AddButton( header, "genturychat-button-settings", "settings", () => ToggleSettings() );
		header.Bind( this, false, settingsButton );

		middle = AddChild<Sandbox.UI.Panel>( "genturychat-middle" );
		list = middle.AddChild<GenturyChatMessageList>( "genturychat-list" );
		list.PreferScrollToBottom = true;
		list.Bind( this );

		GenturyChatButton newMessagesButton = middle.AddChild<GenturyChatButton>( "genturychat-new-messages" );
		newMessagesButton.Bind( () => ScrollToLatest() );
		newMessages = newMessagesButton;
		// Skip transparent controls during keyboard navigation.
		newMessages.TabIndex = -1;
		Sandbox.UI.IconPanel arrow = newMessages.AddChild<Sandbox.UI.IconPanel>( "genturychat-new-messages-icon" );
		arrow.Text = "arrow_downward";
		newMessagesLabel = newMessages.AddChild<Sandbox.UI.Label>( "genturychat-new-messages-text" );

		toast = middle.AddChild<Sandbox.UI.Panel>( "genturychat-toast" );
		toastLabel = toast.AddChild<Sandbox.UI.Label>( "genturychat-toast-text" );

		suggestions = middle.AddChild<Sandbox.UI.Panel>( "genturychat-suggestions" );

		Sandbox.UI.Panel footer = AddChild<Sandbox.UI.Panel>( "genturychat-footer" );
		InputBox = footer.AddChild<GenturyChatInput>( "genturychat-field genturychat-box" );
		InputBox.Bind( this, null );
		counter = footer.AddChild<Sandbox.UI.Label>( "genturychat-counter" );
		emojiButton = AddButton( footer, "genturychat-button-emojis", "mood", () => ToggleEmojis() );

		GenturyChatDragHandle corner = AddChild<GenturyChatDragHandle>( "genturychat-corner" );
		corner.AddChild<Sandbox.UI.Panel>( "genturychat-corner-mark" );
		corner.Bind( this, true, null );
		SetCorner( 0 );
		Apply();
	}

	// Build icon buttons consistently across the window.
	private static Sandbox.UI.Panel AddButton( Sandbox.UI.Panel parent, string className, string icon, Action onPress )
	{
		GenturyChatButton button = parent.AddChild<GenturyChatButton>( "genturychat-button " + className );
		button.Bind( onPress );
		Sandbox.UI.IconPanel drawing = button.AddChild<Sandbox.UI.IconPanel>( "genturychat-button-icon" );
		drawing.Text = icon;
		return button;
	}

	public void Bind( GenturyChatSystem chatSystem )
	{
		ChatSystem = chatSystem;
		InputBox.Bind( this, chatSystem );
		if ( chatSystem != null ) chatSystem.ConnectWindow( this );
		Rebuild();
	}

	public string Language()
	{
		return ChatSystem != null ? ChatSystem.Language() : "en";
	}

	// Apply the position, text size, theme and translated labels from preferences.
	private void Apply()
	{
		int textSize = ChatSystem != null ? ChatSystem.Preferences.TextSize : 1;
		PositionPanel( true );
		for ( int i = 0; i < 3; i++ ) SetClass( "genturychat-text-size" + i, i == textSize );
		UpdateTheme();
		SetClass( "genturychat-keep-default", ChatSystem != null && !ChatSystem.Preferences.ReplaceDefaultChat );
		string language = Language();
		title.Text = GenturyChatStrings.Translate( language, "title" );
		newMessagesLabel.Text = GenturyChatStrings.Translate( language, "new_messages" );
		InputBox.Placeholder = GenturyChatStrings.Translate( language, "type_message" );
		emojiButton.Tooltip = GenturyChatStrings.Translate( language, "emojis" );
		settingsButton.Tooltip = GenturyChatStrings.Translate( language, "settings_title" );
		// Refresh a visible selection bar with the new language.
		if ( selection != null )
		{
			DeleteSelectionBar();
			RenderSelection();
		}
		if ( Emojis != null ) Emojis.Rebuild();
		if ( SettingsPanel != null ) RebuildSettings();
	}

	// Change the stylesheet, density and shadow classes without rebuilding rows during an opacity drag. Update an
	// existing menu at the same time.
	public GenturyChatTheme Theme { get; private set; }

	public void UpdateTheme()
	{
		GenturyChatTheme theme = ChatSystem != null ? ChatSystem.Preferences.Theme.Copy() : new GenturyChatTheme();
		theme.Clamp();
		themeSheet.ApplyTo( this, theme );
		SetClass( "genturychat-compact", theme.Density == 1 );
		SetClass( "genturychat-light", theme.Base == 1 );
		SetClass( "genturychat-shadow", theme.NeedsShadow() );
		Theme = theme;
		if ( Menu != null && Menu.IsValid() ) Menu.UpdateTheme( theme );
	}

	// Position and size

	// Apply saved bounds when preferences, resolution or display scale change. Keep the window on screen.
	private void PositionPanel( bool force )
	{
		if ( Parent == null ) return;
		float scale = Parent.ScaleFromScreen;
		float width = Parent.Box.Rect.Width * scale;
		float height = Parent.Box.Rect.Height * scale;
		// Wait for a nonzero screen size before applying bounds.
		if ( width < 1f || height < 1f ) return;
		bool second = MathF.Abs( width - screenWidth ) > 0.5f || MathF.Abs( height - screenHeight ) > 0.5f;
		if ( !second && ( !force || IsDragging ) ) return;
		EndDrag();
		screenWidth = width;
		screenHeight = height;
		ApplyBounds( GenturyChatLayout.GetWindowBounds( ChatSystem != null ? ChatSystem.Preferences : new GenturyChatPreferences(), width, height ) );
		SetCorner( GenturyChatLayout.Corner( WindowBounds, width, height ) );
	}

	private void ApplyBounds( GenturyChatBounds m )
	{
		WindowBounds = m;
		Style.Left = Sandbox.UI.Length.Pixels( m.X );
		Style.Top = Sandbox.UI.Length.Pixels( m.Y );
		Style.Width = Sandbox.UI.Length.Pixels( m.Width );
		Style.Height = Sandbox.UI.Length.Pixels( m.Height );
		PositionSidePanel( Emojis, GenturyChatEmojiPanel.Width, GenturyChatEmojiPanel.Height );
		PositionSidePanel( SettingsPanel, GenturyChatSettingsPanel.Width, GenturyChatSettingsPanel.Height );
	}

	// Choose the row alignment, resize handle and side panel direction.
	private void SetCorner( int corner )
	{
		Corner = corner;
		for ( int i = 0; i < 4; i++ ) SetClass( "genturychat-pos" + i, i == corner );
	}

	// Keep the side panel visible and position it relative to the window's inner edge.
	private void PositionSidePanel( Sandbox.UI.Panel panel, float width, float height )
	{
		if ( panel == null || !panel.IsValid() || screenWidth < 1f ) return;
		GenturyChatBounds c = GenturyChatLayout.SidePanel( WindowBounds, GenturyChatLayout.Corner( WindowBounds, screenWidth, screenHeight ), width, height, screenWidth, screenHeight );
		panel.Style.Left = Sandbox.UI.Length.Pixels( c.X - WindowBounds.X - 1f );
		panel.Style.Top = Sandbox.UI.Length.Pixels( c.Y - WindowBounds.Y - 1f );
		panel.Style.Width = Sandbox.UI.Length.Pixels( c.Width );
		panel.Style.Height = Sandbox.UI.Length.Pixels( c.Height );
	}

	// Use the pointer position at drag start to avoid a jump after the engine's five-pixel drag threshold.
	public void StartDrag( bool resize, Vector2 cursor )
	{
		if ( !IsReady || !IsOpen || IsDragging || screenWidth < 1f ) return;
		IsDragging = true;
		resizing = resize;
		dragOrigin = cursor;
		initialBounds = WindowBounds;
	}

	public void ContinueDrag( Vector2 cursor )
	{
		if ( !IsDragging ) return;
		float scale = Parent != null ? Parent.ScaleFromScreen : 1f;
		float dx = ( cursor.x - dragOrigin.x ) * scale;
		float dy = ( cursor.y - dragOrigin.y ) * scale;
		if ( resizing ) ApplyBounds( GenturyChatLayout.Resize( initialBounds, Corner, dx, dy, screenWidth, screenHeight ) );
		else ApplyBounds( GenturyChatLayout.Move( initialBounds, dx, dy, screenWidth, screenHeight ) );
	}

	// Save the final bounds on release, loss of mouse capture or chat closure.
	public void EndDrag()
	{
		if ( !IsDragging ) return;
		IsDragging = false;
		SetCorner( GenturyChatLayout.Corner( WindowBounds, screenWidth, screenHeight ) );
		if ( ChatSystem == null ) return;
		GenturyChatLayout.Save( ChatSystem.Preferences, WindowBounds, resizing, screenWidth, screenHeight );
		ChatSystem.SavePreferences();
	}

	// Double-clicking the header or using the reset button restores the default bounds.
	public void ResetLayout()
	{
		if ( !IsReady || ChatSystem == null ) return;
		EndDrag();
		GenturyChatLayout.Reset( ChatSystem.Preferences );
		ChatSystem.SavePreferences();
		PositionPanel( true );
	}

	// Image previews

	// Reserve room for text when calculating preview height.
	public float ImageHeightLimit()
	{
		return GenturyChatLayout.ImageHeightLimit( WindowBounds.Height );
	}

	// Exclude borders, padding, the avatar and the scrollbar from the available width.
	public float ImageWidth()
	{
		return WindowBounds.Width - 88f;
	}

	// Skip faded rows while chat is closed.
	public bool IsRowVisible( GenturyChatRow row )
	{
		if ( row == null || !row.IsValid() ) return false;
		if ( !IsOpen && ( row.IsFaded || HasClass( "genturychat-keep-default" ) ) ) return false;
		Rect a = row.Box.Rect;
		Rect b = list.Box.Rect;
		return a.Height > 0f && a.Bottom > b.Top && a.Top < b.Bottom;
	}

	// Reserve a download slot only if one is available.
	public bool TryStartLoad( GenturyChatImage imageView )
	{
		for ( int i = loads.Count - 1; i >= 0; i-- )
		{
			if ( loads[i] == null || !loads[i].IsValid() || !loads[i].IsLoading || loads[i] == imageView ) loads.RemoveAt( i );
		}
		if ( loads.Count >= GenturyChatImages.MaxConcurrentLoads ) return false;
		loads.Add( imageView );
		return true;
	}

	public void HideImage( GenturyChatMessage m )
	{
		if ( m == null || string.IsNullOrEmpty( m.ImageUrl ) || m.ImageState > 2 ) return;
		m.ImageHidden = true;
		m.ImageRequested = false;
		m.ImageState = 0;
		RefreshImage( m );
	}

	public void ShowImage( GenturyChatMessage m )
	{
		if ( m == null || string.IsNullOrEmpty( m.ImageUrl ) || !m.ImageHidden ) return;
		m.ImageHidden = false;
		m.ImageRequested = ChatSystem != null;
		RefreshImage( m );
	}

	// Keep rebuilding the chat even if the settings panel fails to refresh.
	private void RebuildSettings()
	{
		try
		{
			SettingsPanel.Rebuild();
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Could not rebuild settings. " + e.Message );
			CloseBrokenSettings( "settings_panel_failed" );
		}
	}

	// Close a partially built settings panel, return focus to the input and notify the player.
	public void OnSettingsFailed()
	{
		CloseBrokenSettings( "settings_panel_failed" );
	}

	private void CloseBrokenSettings( string key )
	{
		try
		{
			GenturyChatSettingsPanel panel = SettingsPanel;
			if ( panel != null ) ReleaseSettingsFocus( panel );
			ShowToast( GenturyChatStrings.Translate( Language(), key ), LongToastDuration );
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Could not close the failed settings panel. " + e.Message );
			SettingsPanel = null;
		}
	}

	// Rebuild rows when text size, timestamps, language or the history limit changes.
	public void Rebuild()
	{
		if ( !IsReady ) return;
		try
		{
			Apply();
			ClearContent( list );
			rows.Clear();
			unreadCount = 0;
			if ( ChatSystem == null || ChatSystem.History == null ) return;
			for ( int i = selectedIds.Count - 1; i >= 0; i-- )
			{
				if ( ChatSystem.History.ByNumber( selectedIds[i] ) == null ) selectedIds.RemoveAt( i );
			}
			for ( int i = 0; i < ChatSystem.History.Count; i++ )
			{
				GenturyChatRow row = AddRow( ChatSystem.History.At( i ) );
				if ( ChatSystem.Preferences.FadeSeconds > 0 && RealTime.Now - row.ReceivedAt > ChatSystem.Preferences.FadeSeconds ) row.FadeOut();
			}
			RenderSelection();
			list.TryScrollToBottom();
		}
		catch ( Exception e )
		{
			if ( ChatSystem != null ) ChatSystem.Fail( "window rebuild", e.Message );
		}
	}

	private GenturyChatRow AddRow( GenturyChatMessage m )
	{
		GenturyChatRow row = list.AddChild<GenturyChatRow>( "genturychat-row" );
		row.Show( m, ChatSystem, this );
		if ( selectedIds.Contains( m.Number ) ) row.SetSelected( true );
		rows.Add( row );
		int limit = ChatSystem != null ? ChatSystem.Preferences.HistoryLimit : 200;
		while ( rows.Count > limit && rows.Count > 1 )
		{
			GenturyChatRow extra = rows[0];
			rows.RemoveAt( 0 );
			if ( extra.Message != null && selectedIds.Remove( extra.Message.Number ) ) RenderSelection();
			DeletePanel( extra );
		}
		return row;
	}

	// Let display failures propagate so the system can leave the message in the default chat.
	public void AddMessage( GenturyChatMessage m )
	{
		if ( !IsReady || m == null ) return;
		bool readingHistory = IsOpen && rows.Count > 0 && !list.IsScrollAtBottom;
		AddRow( m );
		if ( readingHistory ) unreadCount++;
	}

	public void Open()
	{
		if ( !IsReady || IsOpen ) return;
		IsOpen = true;
		openedAt = RealTime.Now;
		openFrame = ChatSystem != null ? ChatSystem.FrameNumber : 0;
		hadFocus = false;
		unreadCount = 0;
		SetClass( "genturychat-open", true );
		list.TryScrollToBottom();
		OnInputChanged();
		// Record the held Enter key immediately, before the next frame delivers focus.
		InputBox.IsStaleEnter();
		InputBox.Focus();
	}

	public void Close()
	{
		if ( !IsOpen ) return;
		EndDrag();
		IsOpen = false;
		SetClass( "genturychat-open", false );
		newMessages.SetClass( "genturychat-visible", false );
		newMessages.TabIndex = -1;
		unreadCount = 0;
		CloseEmojis();
		CloseSettings();
		if ( Menu != null ) Menu.Close();
		CancelSelection();
		ClearPendingCopy();
		InputBox.Blur();
		Blur();
		list.TryScrollToBottom();
	}

	// Input, suggestions and emoji

	// Refresh the active shortcode suggestions and remaining character count after each edit.
	public void OnInputChanged()
	{
		if ( !IsReady ) return;
		try
		{
			suggestions.DeleteChildren( true );
			suggestionPanels.Clear();
			suggestedGlyphs.Clear();
			suggestionIndex = 0;
			List<GenturyChatEmoji> list = InputBox.Suggestions();
			string language = Language();
			for ( int i = 0; i < list.Count; i++ )
			{
				Sandbox.UI.Panel suggestionPanel = suggestions.AddChild<Sandbox.UI.Panel>( i == 0 ? "genturychat-suggestion genturychat-first" : "genturychat-suggestion" );
				suggestionPanels.Add( suggestionPanel );
				suggestedGlyphs.Add( list[i].Glyph );
				Sandbox.UI.Label glyph = suggestionPanel.AddChild<Sandbox.UI.Label>( "genturychat-suggestion-glyph" );
				glyph.Text = list[i].Glyph;
				Sandbox.UI.Label name = suggestionPanel.AddChild<Sandbox.UI.Label>( "genturychat-suggestion-name" );
				name.Text = ":" + GenturyChatEmojis.Name( list[i], language ) + ":";
				string chosen = list[i].Glyph;
				suggestionPanel.AddEventListener( "onclick", () => ChooseSuggestion( chosen ) );
			}
			if ( list.Count > 0 )
			{
				Sandbox.UI.Label hint = suggestions.AddChild<Sandbox.UI.Label>( "genturychat-suggestions-hint" );
				hint.Text = "Tab";
			}
			suggestions.SetClass( "genturychat-visible", list.Count > 0 );

			int remaining = InputBox.MaxMessageLength - ( InputBox.Text ?? "" ).Length;
			counter.Text = "" + remaining;
			counter.SetClass( "genturychat-visible", remaining <= 40 );
			counter.SetClass( "genturychat-at-limit", remaining <= 0 );
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Emoji suggestions failed. " + e.Message );
		}
	}

	// Arrows change the selection and Tab inserts the highlighted suggestion.
	public bool HasSuggestions()
	{
		return suggestedGlyphs.Count > 0;
	}

	public void MoveSuggestion( int step )
	{
		if ( suggestedGlyphs.Count == 0 ) return;
		suggestionIndex = ( suggestionIndex + step + suggestedGlyphs.Count ) % suggestedGlyphs.Count;
		for ( int i = 0; i < suggestionPanels.Count; i++ ) suggestionPanels[i].SetClass( "genturychat-first", i == suggestionIndex );
	}

	public void CompleteSuggestion()
	{
		if ( suggestionIndex < suggestedGlyphs.Count ) InputBox.Complete( suggestedGlyphs[suggestionIndex] );
	}

	private void ChooseSuggestion( string glyph )
	{
		try
		{
			InputBox.Complete( glyph );
			InputBox.Focus();
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Could not select an emoji suggestion. " + e.Message );
		}
	}

	public void ToggleEmojis()
	{
		if ( !IsReady || !IsOpen ) return;
		try
		{
			if ( Emojis == null )
			{
				Emojis = AddChild<GenturyChatEmojiPanel>( "genturychat-emojis genturychat-floating" );
				Emojis.Bind( InputBox, ChatSystem );
				PositionSidePanel( Emojis, GenturyChatEmojiPanel.Width, GenturyChatEmojiPanel.Height );
			}
			// The emoji picker and settings panel share space. Opening one closes the other.
			if ( !Emojis.IsOpen ) CloseSettings();
			Emojis.Toggle();
			emojiButton.SetClass( "genturychat-active", Emojis.IsOpen );
			if ( !Emojis.IsOpen ) InputBox.Focus();
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Could not open the emoji picker. " + e.Message );
		}
	}

	private void CloseEmojis()
	{
		if ( Emojis == null ) return;
		Emojis.Close();
		emojiButton.SetClass( "genturychat-active", false );
	}

	// Create settings when the gear opens and delete them when it closes.
	public void ToggleSettings()
	{
		if ( !IsReady || !IsOpen ) return;
		bool opening = false;
		try
		{
			if ( SettingsPanel != null && SettingsPanel.IsValid() )
			{
				SettingsPanel.Toggle();
				return;
			}
			opening = true;
			CloseEmojis();
			SettingsPanel = AddChild<GenturyChatSettingsPanel>( "genturychat-settings genturychat-floating" );
			SettingsPanel.Bind( this, ChatSystem );
			PositionSidePanel( SettingsPanel, GenturyChatSettingsPanel.Width, GenturyChatSettingsPanel.Height );
			bool keyboard = ContainsFocus( settingsButton );
			SettingsPanel.Toggle();
			settingsButton.SetClass( "genturychat-active", true );
			if ( keyboard ) SettingsPanel.FocusFirst();
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Settings button failed. " + e.Message );
			CloseBrokenSettings( opening ? "settings_open_failed" : "settings_panel_failed" );
		}
	}

	private void CloseSettings()
	{
		if ( SettingsPanel != null ) SettingsPanel.Close();
	}

	// Release the closed settings panel and return focus to the input.
	public void ReleaseSettingsFocus( GenturyChatSettingsPanel panel )
	{
		if ( panel == null || panel != SettingsPanel ) return;
		SettingsPanel = null;
		settingsButton.SetClass( "genturychat-active", false );
		// Release focus before deletion while closing. Otherwise restore focus to the input afterward.
		if ( !IsOpen )
		{
			try
			{
				panel.ReleaseKeyboard();
			}
			catch ( Exception e )
			{
				Log.Warning( "[gentury-chat] Could not release keyboard focus from settings. " + e.Message );
			}
		}
		DeletePanel( panel );
		FocusInput();
	}

	// Deduplicate Escape events across controls by timestamp and frame. Ignore repeats within 0.1 seconds or the
	// same frame. Limit frame checks to one second in case the counter stalls while the clock advances.
	public void HandleEscape()
	{
		float now = RealTime.Now;
		int frame = ChatSystem != null ? ChatSystem.FrameNumber : -1;
		if ( now - lastEscape < 0.1f ) return;
		if ( frame >= 0 && frame == escapeFrame && now - lastEscape < 1f ) return;
		lastEscape = now;
		escapeFrame = frame;
		OnEscapePressed();
	}

	// Buttons, lists and grids lose focus on Escape. Forward the key to the window before that happens.
	public static bool HandleEscapeFrom( Sandbox.UI.Panel origin )
	{
		for ( Sandbox.UI.Panel q = origin; q != null; q = q.Parent )
		{
			GenturyChatWindow window = q as GenturyChatWindow;
			if ( window == null ) continue;
			window.HandleEscape();
			return true;
		}
		return false;
	}

	// Close the topmost overlay first. Close chat only after all overlays are gone.
	public void OnEscapePressed()
	{
		if ( Menu != null && Menu.IsOpen )
		{
			Menu.Close();
			return;
		}
		if ( SettingsPanel != null )
		{
			CloseSettings();
			return;
		}
		if ( Emojis != null && Emojis.IsOpen )
		{
			CloseEmojis();
			InputBox.Focus();
			return;
		}
		if ( selectedIds.Count > 0 )
		{
			CancelSelection();
			return;
		}
		Close();
	}

	// Show short feedback for copy actions and errors.
	public void Notify( string text )
	{
		ShowToast( text, ToastDuration );
	}

	// Give longer explanations such as preview failures extra reading time.
	public void ShowNotification( string text )
	{
		ShowToast( text, LongToastDuration );
	}

	// Return the visible row for a message or null.
	public GenturyChatRow FindRow( int number )
	{
		for ( int i = rows.Count - 1; i >= 0; i-- )
		{
			if ( rows[i].Message != null && rows[i].Message.Number == number ) return rows[i];
		}
		return null;
	}

	// Refresh only the affected preview when a message receives a new image state.
	public void RefreshImage( GenturyChatMessage m )
	{
		if ( !IsReady || m == null ) return;
		GenturyChatRow row = FindRow( m.Number );
		if ( row != null ) row.UpdateImage();
	}

	private void ShowToast( string text, float seconds )
	{
		if ( !IsReady ) return;
		toastLabel.Text = text ?? "";
		toast.SetClass( "genturychat-visible", true );
		toastUntil = RealTime.Now + seconds;
	}

	// Clipboard

	// Try the game's clipboard action first. If unavailable, keep the text and take focus so the engine can call
	// GetClipboardValue on Ctrl+C.
	public void CopyToClipboard( string text )
	{
		if ( !IsReady || string.IsNullOrEmpty( text ) ) return;
		testCopiedText = text;
		string language = Language();
		if ( !testNoClipboardBridge && GenturyChatIntegrations.CopyToClipboard( text ) )
		{
			ClearPendingCopy();
			Notify( GenturyChatStrings.Translate( language, "copied" ) );
			return;
		}
		pendingCopy = text;
		pendingCopyUntil = RealTime.Now + PendingCopyTimeout;
		Focus();
		ShowToast( GenturyChatStrings.Translate( language, "copy_shortcut" ), PendingCopyTimeout );
	}

	private void ClearPendingCopy()
	{
		pendingCopy = "";
		pendingCopyUntil = 0f;
	}

	// Consume pending text once. Otherwise use normal clipboard behavior.
	public override string GetClipboardValue( bool cut )
	{
		try
		{
			if ( string.IsNullOrEmpty( pendingCopy ) ) return base.GetClipboardValue( cut );
			string text = pendingCopy;
			ClearPendingCopy();
			Notify( GenturyChatStrings.Translate( Language(), "copied" ) );
			return text;
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Could not provide clipboard contents. " + e.Message );
			return base.GetClipboardValue( cut );
		}
	}

	// Selection takes priority even when clicking a link or preview.
	public void OnRowClick( GenturyChatMessage m, bool shift, string url )
	{
		if ( !IsReady || !IsOpen || m == null ) return;
		if ( selectedIds.Count == 0 )
		{
			if ( GenturyChatLinks.CanOpen( url ) ) Game.Overlay.OpenUrl( url );
			else CopyToClipboard( m.Text );
			return;
		}
		if ( shift ) ExtendSelection( m.Number );
		else ToggleSelection( m.Number );
	}

	public void OpenMenu( GenturyChatMessage m )
	{
		if ( !IsReady || !IsOpen || m == null ) return;
		BuildMenu();
		Menu.Open( this, m, GenturyChatIntegrations.IsAdmin( Connection.Local ) );
	}

	private void BuildMenu()
	{
		if ( Menu != null && Menu.IsValid() ) return;
		// Attach the menu above the window so it can cover the screen without clipping.
		Sandbox.UI.Panel layer = Parent != null ? Parent : this;
		Menu = layer.AddChild<GenturyChatMenu>();
		Menu.UpdateTheme( Theme ?? new GenturyChatTheme() );
	}

	// Enter selects the row when selecting or holding Shift. Otherwise open its menu below the row and restore
	// list focus on close.
	public void OnRowKey( GenturyChatMessage m, bool shift )
	{
		if ( !IsReady || !IsOpen || m == null ) return;
		if ( selectedIds.Count > 0 || shift )
		{
			if ( shift ) ExtendSelection( m.Number );
			else ToggleSelection( m.Number );
			return;
		}
		GenturyChatRow row = FindRow( m.Number );
		Vector2 point = row != null ? new Vector2( row.Box.Rect.Left + 24f, row.Box.Rect.Bottom ) : Vector2.Zero;
		BuildMenu();
		Menu.OpenAt( this, m, GenturyChatIntegrations.IsAdmin( Connection.Local ), list, point, true );
	}

	// Ask the host to remove an image for everyone. The host checks the caller's permission again.
	public void RemoveImage( GenturyChatMessage m )
	{
		if ( m == null || m.ImageId < 1 || ChatSystem == null ) return;
		GenturyChatNetwork network = GenturyChatNetwork.Find( ChatSystem.Scene );
		if ( network != null ) network.RequestImageRemoval( m.ImageId );
	}

	// Multiple selection

	private bool InHistory( int number )
	{
		return ChatSystem != null && ChatSystem.History != null && ChatSystem.History.ByNumber( number ) != null;
	}

	public void StartSelection( int number )
	{
		if ( !IsReady ) return;
		selectedIds.Clear();
		if ( InHistory( number ) )
		{
			selectedIds.Add( number );
			lastSelected = number;
		}
		RenderSelection();
	}

	// Deselecting the final row ends selection mode.
	public void ToggleSelection( int number )
	{
		if ( !IsReady ) return;
		if ( selectedIds.Contains( number ) ) selectedIds.Remove( number );
		else if ( InHistory( number ) )
		{
			selectedIds.Add( number );
			lastSelected = number;
		}
		RenderSelection();
	}

	// Select the inclusive range starting at the last selected message.
	public void ExtendSelection( int number )
	{
		if ( !IsReady ) return;
		if ( selectedIds.Count == 0 )
		{
			StartSelection( number );
			return;
		}
		if ( !InHistory( number ) ) return;
		// If the anchor left the history or was deselected, use the last remaining selection.
		if ( !selectedIds.Contains( lastSelected ) || !InHistory( lastSelected ) ) lastSelected = selectedIds[selectedIds.Count - 1];
		List<GenturyChatMessage> segment = ChatSystem.History.Between( lastSelected, number );
		for ( int i = 0; i < segment.Count; i++ )
		{
			if ( !selectedIds.Contains( segment[i].Number ) ) selectedIds.Add( segment[i].Number );
		}
		lastSelected = number;
		RenderSelection();
	}

	// Copy selected messages in arrival order with timestamps and end selection. The selection bar also calls this
	// handler.
	public void CopySelection()
	{
		try
		{
			if ( !IsReady || selectedIds.Count == 0 || ChatSystem == null || ChatSystem.History == null ) return;
			List<GenturyChatMessage> chosenRows = new List<GenturyChatMessage>();
			for ( int i = 0; i < ChatSystem.History.Count; i++ )
			{
				GenturyChatMessage m = ChatSystem.History.At( i );
				if ( selectedIds.Contains( m.Number ) ) chosenRows.Add( m );
			}
			CancelSelection();
			if ( chosenRows.Count > 0 ) CopyToClipboard( GenturyChatHistory.FormatLines( chosenRows ) );
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Could not copy selected messages. " + e.Message );
		}
	}

	// The selection bar's Cancel button calls this handler too.
	public void CancelSelection()
	{
		try
		{
			if ( !IsReady ) return;
			selectedIds.Clear();
			RenderSelection();
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Could not cancel selection. " + e.Message );
		}
	}

	private void RenderSelection()
	{
		if ( !IsReady ) return;
		bool anySelected = selectedIds.Count > 0;
		for ( int i = 0; i < rows.Count; i++ )
		{
			GenturyChatRow row = rows[i];
			row.SetSelected( anySelected && row.Message != null && selectedIds.Contains( row.Message.Number ) );
		}
		SetClass( "genturychat-selecting", anySelected );
		if ( !anySelected )
		{
			DeleteSelectionBar();
			return;
		}
		if ( selection == null )
		{
			try
			{
				BuildSelectionBar();
			}
			catch ( Exception )
			{
				// Discard partial controls so the next update can rebuild the bar.
				DeleteSelectionBar();
				throw;
			}
		}
		copySelection.Text = GenturyChatStrings.Format( Language(), "selection_copy", "" + selectedIds.Count );
	}

	// Place the hint, Copy count and Cancel button between the list and footer.
	private void BuildSelectionBar()
	{
		string language = Language();
		selection = middle.AddChild<Sandbox.UI.Panel>( "genturychat-selection" );
		Sandbox.UI.Label hint = selection.AddChild<Sandbox.UI.Label>( "genturychat-selection-hint" );
		hint.Text = GenturyChatStrings.Translate( language, "selection_hint" );
		GenturyChatButton copyOption = selection.AddChild<GenturyChatButton>( "genturychat-action genturychat-primary" );
		copySelection = copyOption.AddChild<Sandbox.UI.Label>( "genturychat-action-text" );
		copyOption.Bind( () => CopySelection() );
		GenturyChatButton cancel = selection.AddChild<GenturyChatButton>( "genturychat-action" );
		Sandbox.UI.Label cancelLabel = cancel.AddChild<Sandbox.UI.Label>( "genturychat-action-text" );
		cancelLabel.Text = GenturyChatStrings.Translate( language, "selection_cancel" );
		cancel.Bind( () => CancelSelection() );
	}

	private void DeleteSelectionBar()
	{
		if ( selection == null ) return;
		DeletePanel( selection );
		selection = null;
		copySelection = null;
	}

	private void ScrollToLatest()
	{
		unreadCount = 0;
		list.TryScrollToBottom();
	}

	// The engine applies the focus pseudo-class to the focused panel and its ancestors. Scripts cannot read
	// InputFocus directly.
	public static bool ContainsFocus( Sandbox.UI.Panel p )
	{
		return p != null && p.IsValid() && p.HasFocus;
	}

	// Check direct children for current focus or stale focus after a deletion.
	public static bool FocusedChild( Sandbox.UI.Panel p )
	{
		if ( p == null || !p.IsValid() ) return false;
		foreach ( Sandbox.UI.Panel child in p.Children )
		{
			if ( child != null && child.HasFocus ) return true;
		}
		return false;
	}

	// The picker and settings are children of this window. The context menu has its own parent.
	private bool HasChatFocus()
	{
		return ContainsFocus( this ) || ContainsFocus( Menu );
	}

	// Focus rests on the window itself with no pending clipboard shortcut.
	private bool IsFocusFree()
	{
		return pendingCopy.Length == 0 && HasFocus && !FocusedChild( this );
	}

	public void FocusInput()
	{
		inputRequestedAt = RealTime.Now;
		if ( IsReady && IsOpen ) InputBox.Focus();
	}

	// The engine clears focus along the old parent's chain. Deleting a focused panel breaks that chain, leaving
	// stale focus on its ancestors. Hide it, request focus elsewhere and delete it on the first frame after focus
	// moves. Return true if deletion is pending.
	public bool Retire( Sandbox.UI.Panel p )
	{
		if ( p == null || !p.IsValid() ) return false;
		if ( !ContainsFocus( p ) )
		{
			p.Delete( true );
			return false;
		}
		if ( p.HasClass( "genturychat-retired" ) ) return true;
		p.AddClass( "genturychat-retired" );
		p.TabIndex = -1;
		retired.Add( p );
		return true;
	}

	// Retire all children and report whether any held focus.
	public bool RetireChildren( Sandbox.UI.Panel p )
	{
		if ( p == null || !p.IsValid() ) return false;
		if ( !FocusedChild( p ) )
		{
			p.DeleteChildren( true );
			return false;
		}
		bool hadItems = false;
		foreach ( Sandbox.UI.Panel child in new List<Sandbox.UI.Panel>( p.Children ) )
		{
			if ( child != null && Retire( child ) ) hadItems = true;
		}
		return hadItems;
	}

	// Ignore a retired control and all its descendants.
	public static bool IsRetired( Sandbox.UI.Panel p )
	{
		for ( Sandbox.UI.Panel q = p; q != null && q.IsValid(); q = q.Parent )
		{
			if ( q.HasClass( "genturychat-retired" ) ) return true;
		}
		return false;
	}

	private void DeleteRetired()
	{
		for ( int i = retired.Count - 1; i >= 0; i-- )
		{
			Sandbox.UI.Panel p = retired[i];
			if ( p != null && p.IsValid() && p.HasFocus ) continue;
			retired.RemoveAt( i );
			if ( p != null && p.IsValid() ) p.Delete( true );
		}
	}

	// Move focus to the input when removing controls so chat stays open.
	public void DeletePanel( Sandbox.UI.Panel p )
	{
		if ( Retire( p ) ) FocusInput();
	}

	public void ClearContent( Sandbox.UI.Panel p )
	{
		if ( RetireChildren( p ) ) FocusInput();
	}

	protected override void OnEscape( Sandbox.UI.PanelEvent e )
	{
		try
		{
			e.StopPropagation();
			HandleEscape();
		}
		catch ( Exception error )
		{
			if ( ChatSystem != null ) ChatSystem.Fail( "Escape in the chat window", error.Message );
		}
	}

	public override void Tick()
	{
		if ( !IsReady ) return;
		try
		{
			float now = RealTime.Now;
			PositionPanel( false );
			int seconds = ChatSystem != null ? ChatSystem.Preferences.FadeSeconds : 8;
			for ( int i = rows.Count - 1; i >= 0; i-- )
			{
				GenturyChatRow row = rows[i];
				if ( row.IsFaded ) break;
				if ( seconds > 0 && now - row.ReceivedAt > seconds ) row.FadeOut();
			}
			if ( toastUntil > 0f && now > toastUntil )
			{
				toastUntil = 0f;
				toast.SetClass( "genturychat-visible", false );
			}
			if ( pendingCopyUntil > 0f && now > pendingCopyUntil )
			{
				ClearPendingCopy();
			}
			DeleteRetired();
			if ( !IsOpen ) return;
			if ( list.IsScrollAtBottom ) unreadCount = 0;
			if ( unreadCount == 0 && newMessages.HasClass( "genturychat-visible" ) && ContainsFocus( newMessages ) ) FocusInput();
			newMessages.SetClass( "genturychat-visible", unreadCount > 0 );
			newMessages.TabIndex = unreadCount > 0 ? 0 : -1;
			TrackFocus( now );
		}
		catch ( Exception e )
		{
			if ( ChatSystem != null ) ChatSystem.Fail( "window update", e.Message );
		}
	}

	// Close on focus loss. If the input never received focus, restore the default chat so the player can still
	// type.
	private void TrackFocus( float now )
	{
		// Removing a focused panel can cancel a same-frame input request. Retry recent requests before closing.
		if ( !HasChatFocus() && now - inputRequestedAt < FocusRequestTimeout )
		{
			InputBox.Focus();
			return;
		}
		if ( HasChatFocus() )
		{
			hadFocus = true;
			if ( IsFocusFree() ) InputBox.Focus();
			if ( Emojis != null && emojiButton.HasClass( "genturychat-active" ) != Emojis.IsOpen ) emojiButton.SetClass( "genturychat-active", Emojis.IsOpen );
			return;
		}
		if ( hadFocus )
		{
			Close();
			return;
		}
		// Allow at least half a second and several frames for focus. First-use compilation can stall the opening
		// frame while real time advances.
		int frames = ChatSystem != null ? ChatSystem.FrameNumber - openFrame : FocusGraceFrames;
		if ( now - openedAt > 0.5f && frames >= FocusGraceFrames )
		{
			Close();
			if ( ChatSystem != null ) ChatSystem.Fail( "keyboard focus", "the window did not receive focus after " + (int)( ( now - openedAt ) * 1000f ) + " ms and " + frames + " frames" );
		}
	}
}
