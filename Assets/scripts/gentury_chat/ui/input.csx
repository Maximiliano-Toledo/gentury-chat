// Keep pasted text on one line within the engine's length limit and expand emoji shortcodes. Enter sends the
// message. With suggestions visible, arrows navigate and Tab completes. Otherwise Tab moves focus.
public sealed class GenturyChatInput : Sandbox.UI.TextEntry
{
	public int MaxMessageLength { get; private set; }

	private GenturyChatWindow window;
	private GenturyChatSystem chatSystem;
	// Prevent recursive updates while the input changes its own text.
	private bool changing;
	private readonly GenturyChatEnterKey enter = new GenturyChatEnterKey();

	public void Bind( GenturyChatWindow window, GenturyChatSystem chatSystem )
	{
		this.window = window;
		this.chatSystem = chatSystem;
		MaxMessageLength = Sandbox.Platform.Chat.MaxMessageLength;
		MaxLength = MaxMessageLength;
	}

	private string Language()
	{
		return chatSystem != null ? chatSystem.Language() : "en";
	}

	private void Notify( string key )
	{
		if ( window != null ) window.Notify( GenturyChatStrings.Translate( Language(), key ) );
	}

	protected override void OnPaste( Sandbox.UI.PasteEvent e )
	{
		try
		{
			string value = e.ClipboardValue ?? "";
			string chosen = GetClipboardValue( false ) ?? "";
			int spaceLeft = MaxMessageLength - ( Text ?? "" ).Length + chosen.Length;
			string cleaned = GenturyChatText.ForPaste( value, spaceLeft );
			bool truncated = cleaned.Length < GenturyChatText.Flatten( value ).Length;
			e.ClipboardValue = cleaned;
			if ( truncated ) Notify( "paste_truncated" );
		}
		catch ( Exception )
		{
			e.ClipboardValue = "";
		}
		base.OnPaste( e );
	}

	public override void OnValueChanged()
	{
		base.OnValueChanged();
		if ( changing ) return;
		changing = true;
		try
		{
			string current = Text ?? "";
			string updated = GenturyChatText.Truncate( GenturyChatEmojis.ExpandShortcodes( current ), MaxMessageLength );
			if ( updated != current ) SetInput( updated, CaretPosition - ( TextLength - GenturyChatText.CountGraphemes( updated, updated.Length ) ) );
			if ( window != null ) window.OnInputChanged();
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Input update failed. " + e.Message );
		}
		changing = false;
	}

	// Position the caret by visible graphemes after replacing the text.
	private void SetInput( string updated, int cursor )
	{
		bool before = changing;
		changing = true;
		Text = updated;
		int limit = GenturyChatText.CountGraphemes( updated, updated.Length );
		CaretPosition = cursor < 0 ? 0 : ( cursor > limit ? limit : cursor );
		changing = before;
	}

	// Insert at the caret. Warn and leave the text unchanged if the insertion would exceed the limit.
	public void InsertAtCaret( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return;
		string current = Text ?? "";
		if ( current.Length + text.Length > MaxMessageLength )
		{
			Notify( "no_room" );
			return;
		}
		int cursor = CaretPosition;
		int index = GenturyChatText.GraphemeIndex( current, cursor );
		SetInput( current.Substring( 0, index ) + text + current.Substring( index ), cursor + GenturyChatText.CountGraphemes( text, text.Length ) );
		if ( window != null ) window.OnInputChanged();
	}

	// Offer up to six matches for a shortcode immediately before the caret.
	public List<GenturyChatEmoji> Suggestions()
	{
		string current = Text ?? "";
		string shortcode = GenturyChatEmojis.ActiveShortcode( current, GenturyChatText.GraphemeIndex( current, CaretPosition ) );
		if ( shortcode.Length == 0 ) return new List<GenturyChatEmoji>();
		return GenturyChatEmojis.Search( shortcode, 6 );
	}

	public void Complete( string glyph )
	{
		string current = Text ?? "";
		int index = GenturyChatText.GraphemeIndex( current, CaretPosition );
		string updated = GenturyChatEmojis.Complete( current, index, glyph );
		if ( updated == current || updated.Length > MaxMessageLength ) return;
		SetInput( updated, GenturyChatText.CountGraphemes( updated, updated.Length - ( current.Length - index ) ) );
		if ( window != null ) window.OnInputChanged();
	}

	// Send any nonempty input, then clear the field and close the window.
	public void Submit()
	{
		string text = Text ?? "";
		SetInput( "", 0 );
		if ( window != null ) window.OnInputChanged();
		try
		{
			if ( chatSystem != null && GenturyChatText.SingleLine( text ).Length > 0 ) chatSystem.Send( text );
		}
		catch ( Exception e )
		{
			if ( chatSystem != null ) chatSystem.Fail( "message submission", e.Message );
		}
		if ( window != null ) window.Close();
	}

	// The engine can deliver Escape twice through different paths, even across a focus change. Share the window's
	// timing guard with the emoji search field.
	public void Escape()
	{
		if ( window != null ) window.HandleEscape();
	}

	public bool HasWindow()
	{
		return window != null;
	}

	protected override void OnEscape( Sandbox.UI.PanelEvent e )
	{
		try
		{
			e.StopPropagation();
			Escape();
		}
		catch ( Exception error )
		{
			if ( chatSystem != null ) chatSystem.Fail( "Escape in the message field", error.Message );
		}
	}

	public void IsStaleEnter()
	{
		enter.OnFocusGained();
	}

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
		string button = e.Button;
		bool suggest = window != null && window.HasSuggestions();
		bool shortcode = suggest && ( ( button == "tab" && !e.HasShift ) || button == "up" || button == "down" );
		if ( !shortcode && !GenturyChatEnterKey.IsEnter( button ) && button != "escape" )
		{
			base.OnButtonTyped( e );
			return;
		}
		e.StopPropagation = true;
		try
		{
			if ( button == "tab" ) window.CompleteSuggestion();
			else if ( button == "up" ) window.MoveSuggestion( -1 );
			else if ( button == "down" ) window.MoveSuggestion( 1 );
			else if ( button == "escape" ) Escape();
			else if ( enter.IsFresh() ) Submit();
		}
		catch ( Exception error )
		{
			if ( chatSystem != null ) chatSystem.Fail( "message field key handling", error.Message );
		}
	}
}
