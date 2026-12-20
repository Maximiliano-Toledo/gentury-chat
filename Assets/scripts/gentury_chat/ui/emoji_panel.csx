// Build the picker on first use. Tab moves between bilingual search, recent emoji and the scrollable grid.
// Arrows move the selection and Enter or Space inserts the emoji.
public sealed class GenturyChatEmojiPanel : Sandbox.UI.Panel
{
	public const float Width = 336f;
	public const float Height = 388f;

	public bool IsOpen { get; private set; }

	private GenturyChatInput inputBox;
	private GenturyChatSystem chatSystem;
	private GenturyChatEmojiSearch searchBox;
	private Sandbox.UI.Label recentLabel;
	private GenturyChatEmojiGrid recent;
	private Sandbox.UI.Label allLabel;
	private GenturyChatEmojiGrid grid;
	private Sandbox.UI.Label empty;
	private string query = "";
	private bool showNames = true;

	public GenturyChatEmojiPanel()
	{
		searchBox = AddChild<GenturyChatEmojiSearch>( "genturychat-field genturychat-emojis-search" );
		searchBox.MaxLength = 32;
		Action<string> onSearch = Search;
		searchBox.OnTextEdited = onSearch;
		Action onCancel = OnCancel;
		searchBox.AddEventListener( "oncancel", onCancel );
		Action onEnter = ChooseFirst;
		searchBox.AddEventListener( "onsubmit", onEnter );
		recentLabel = AddChild<Sandbox.UI.Label>( "genturychat-emojis-label" );
		recent = AddChild<GenturyChatEmojiGrid>( "genturychat-emojis-recent" );
		recent.Bind( glyph => Choose( glyph ) );
		allLabel = AddChild<Sandbox.UI.Label>( "genturychat-emojis-label" );
		grid = AddChild<GenturyChatEmojiGrid>( "genturychat-emojis-grid" );
		grid.Bind( glyph => Choose( glyph ) );
		empty = AddChild<Sandbox.UI.Label>( "genturychat-emojis-empty" );
	}

	public void Bind( GenturyChatInput inputBox, GenturyChatSystem chatSystem )
	{
		this.inputBox = inputBox;
		this.chatSystem = chatSystem;
		Rebuild();
	}

	private string Language()
	{
		return chatSystem != null ? chatSystem.Language() : "en";
	}

	// Refresh labels, recent emoji and grid contents at startup and on language changes.
	public void Rebuild()
	{
		string language = Language();
		searchBox.Placeholder = GenturyChatStrings.Translate( language, "emoji_search" );
		recentLabel.Text = GenturyChatStrings.Translate( language, "emoji_recent" );
		allLabel.Text = GenturyChatStrings.Translate( language, "emoji_all" );
		empty.Text = GenturyChatStrings.Translate( language, "emoji_empty" );
		RenderRecent();
		RenderGrid();
	}

	public void Toggle()
	{
		if ( IsOpen ) Close();
		else Open();
	}

	public void Open()
	{
		IsOpen = true;
		SetClass( "genturychat-visible", true );
		RenderRecent();
		searchBox.Focus();
	}

	public void Close()
	{
		if ( !IsOpen ) return;
		IsOpen = false;
		SetClass( "genturychat-visible", false );
		// Return focus to the message field when hiding the picker.
		if ( GenturyChatWindow.ContainsFocus( this ) && inputBox != null ) inputBox.Focus();
	}

	// Route Escape through the window so the same key press cannot close both the picker and the chat.
	private void OnCancel()
	{
		try
		{
			if ( inputBox != null && inputBox.HasWindow() )
			{
				inputBox.Escape();
				return;
			}
			Close();
			if ( inputBox != null ) inputBox.Focus();
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Escape failed in the emoji picker. " + e.Message );
		}
	}

	public void Search( string text )
	{
		try
		{
			query = ( text ?? "" ).Trim();
			RenderGrid();
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Emoji search failed. " + e.Message );
		}
	}

	// Enter in the search field selects the first result and returns focus to the input.
	private void ChooseFirst()
	{
		List<GenturyChatEmoji> list = GetEmojis();
		if ( list.Count > 0 ) Choose( list[0].Glyph );
		Close();
		if ( inputBox != null ) inputBox.Focus();
	}

	public void Choose( string glyph )
	{
		try
		{
			if ( inputBox != null ) inputBox.InsertAtCaret( glyph );
			if ( chatSystem != null )
			{
				chatSystem.Preferences.RecentEmojis = GenturyChatEmojis.AddRecent( chatSystem.Preferences.RecentEmojis, glyph, GenturyChatPreferences.MaxRecentEmojis );
				chatSystem.SavePreferences();
			}
			RenderRecent();
			if ( inputBox != null ) inputBox.Focus();
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Emoji selection failed. " + e.Message );
		}
	}

	private List<GenturyChatEmoji> GetEmojis()
	{
		return query.Length == 0 ? GenturyChatEmojis.All() : GenturyChatEmojis.Search( query, 400 );
	}

	private void RenderGrid()
	{
		grid.ClearContent();
		List<GenturyChatEmoji> list = GetEmojis();
		string language = Language();
		for ( int i = 0; i < list.Count; i++ )
		{
			SetTooltip( grid.AddItem( list[i].Glyph ), ":" + GenturyChatEmojis.Name( list[i], language ) + ":" );
		}
		empty.SetClass( "genturychat-visible", list.Count == 0 );
		// An empty grid takes no space, keeping the status message immediately below search.
		grid.SetClass( "genturychat-hidden", list.Count == 0 );
		allLabel.SetClass( "genturychat-hidden", query.Length > 0 );
	}

	private void RenderRecent()
	{
		recent.ClearContent();
		string saved = chatSystem != null ? chatSystem.Preferences.RecentEmojis : "";
		string[] parts = ( saved ?? "" ).Split( ' ' );
		int added = 0;
		for ( int i = 0; i < parts.Length && added < 16; i++ )
		{
			if ( parts[i].Length == 0 ) continue;
			recent.AddItem( parts[i] );
			added++;
		}
		recentLabel.SetClass( "genturychat-hidden", added == 0 );
		recent.SetClass( "genturychat-hidden", added == 0 );
	}

	// Show the shortcode on hover. Stop attempting tooltips if the engine rejects them.
	private void SetTooltip( Sandbox.UI.Label cell, string name )
	{
		if ( !showNames ) return;
		try
		{
			cell.Tooltip = name;
		}
		catch ( Exception )
		{
			showNames = false;
		}
	}
}

// Select the first result unless Enter was already down when search gained focus.
public sealed class GenturyChatEmojiSearch : Sandbox.UI.TextEntry
{
	private readonly GenturyChatEnterKey enter = new GenturyChatEnterKey();

	protected override void OnFocus( Sandbox.UI.PanelEvent e )
	{
		enter.OnFocusGained();
		base.OnFocus( e );
	}

	public override void OnButtonEvent( Sandbox.UI.ButtonEvent e )
	{
		enter.OnKeyEvent( e );
		base.OnButtonEvent( e );
	}

	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		if ( GenturyChatEnterKey.IsEnter( e.Button ) && !enter.IsFresh() )
		{
			e.StopPropagation = true;
			return;
		}
		base.OnButtonTyped( e );
	}
}

// Each grid takes a single Tab stop. Show the arrow-key selection only while focused. Enter and Space choose
// the highlighted cell.
public sealed class GenturyChatEmojiGrid : Sandbox.UI.Panel
{
	private readonly List<Sandbox.UI.Label> cells = new List<Sandbox.UI.Label>();
	private Action<string> onSelect;
	private int selectedCell;

	public GenturyChatEmojiGrid()
	{
		AcceptsFocus = true;
		FocusOnClick = false;
	}

	public void Bind( Action<string> onSelect )
	{
		this.onSelect = onSelect;
	}

	public void ClearContent()
	{
		bool hadItems = GenturyChatWindow.FocusedChild( this );
		DeleteChildren( true );
		cells.Clear();
		selectedCell = 0;
		if ( hadItems ) Focus();
	}

	public Sandbox.UI.Label AddItem( string glyph )
	{
		Sandbox.UI.Label cell = AddChild<Sandbox.UI.Label>( cells.Count == 0 ? "genturychat-emoji genturychat-marked" : "genturychat-emoji" );
		cell.Text = glyph;
		cell.AddEventListener( "onclick", () => Choose( glyph ) );
		cells.Add( cell );
		return cell;
	}

	private void Choose( string glyph )
	{
		Action<string> invoke = onSelect;
		if ( invoke != null ) invoke( glyph );
	}

	// Count cells in the first row after layout.
	private int Columns()
	{
		int columns = 1;
		float top = cells[0].Box.Rect.Top;
		while ( columns < cells.Count && MathF.Abs( cells[columns].Box.Rect.Top - top ) < 2f ) columns++;
		return columns;
	}

	private void SetSelected( int index )
	{
		if ( index < 0 ) index = 0;
		if ( index >= cells.Count ) index = cells.Count - 1;
		cells[selectedCell].SetClass( "genturychat-marked", false );
		selectedCell = index;
		cells[selectedCell].SetClass( "genturychat-marked", true );
		ScrollIntoView( cells[selectedCell].Box.Rect );
	}

	// Ignore repeats so holding Enter cannot select multiple emoji.
	public override void OnButtonEvent( Sandbox.UI.ButtonEvent e )
	{
		if ( e.Pressed && GenturyChatButton.IsActivationKey( e.Button ) && cells.Count > 0 )
		{
			e.StopPropagation = true;
			Choose( cells[selectedCell].Text );
			return;
		}
		base.OnButtonEvent( e );
	}

	// Allow arrow keys to repeat.
	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		string button = e.Button;
		if ( GenturyChatButton.IsActivationKey( button ) || ( button == "escape" && GenturyChatWindow.HandleEscapeFrom( this ) ) )
		{
			e.StopPropagation = true;
			return;
		}
		int step = 0;
		if ( button == "left" ) step = -1;
		else if ( button == "right" ) step = 1;
		else if ( button == "up" || button == "down" ) step = cells.Count == 0 ? 0 : ( button == "up" ? -Columns() : Columns() );
		if ( step == 0 || cells.Count == 0 )
		{
			base.OnButtonTyped( e );
			return;
		}
		e.StopPropagation = true;
		SetSelected( selectedCell + step );
	}
}
