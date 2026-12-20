// Position a context menu inside a full-screen click target. Keep the options inside the screen. Close on
// selection, Escape or an outside click. Arrows and Tab navigate. Enter and Space activate an option.
public sealed class GenturyChatMenu : Sandbox.UI.Panel
{
	// Match stylesheet dimensions to position the menu before layout.
	private const float Width = 280f;
	private const float OptionHeight = 32f;
	private const float PanelPadding = 5f;
	private const float SeparatorHeight = 9f;
	private const float Margin = 8f;

	public bool IsOpen { get; private set; }
	public int OptionCount { get; private set; }

	private GenturyChatWindow window;
	private GenturyChatMessage message;
	private Sandbox.UI.Panel list;
	private readonly List<Sandbox.UI.Panel> panels = new List<Sandbox.UI.Panel>();
	private readonly List<string> actions = new List<string>();
	private int focused = -1;
	private int separators;
	// Restore focus to the list for keyboard navigation or the input for mouse interaction.
	private Sandbox.UI.Panel returnFocus;
	private readonly GenturyChatThemeSheet themeSheet = new GenturyChatThemeSheet();

	public GenturyChatMenu()
	{
		themeSheet.ApplyTo( this, new GenturyChatTheme() );
		AddClass( "genturychat-menu" );
		AcceptsFocus = true;
		TabIndex = -1;
		list = AddChild<Sandbox.UI.Panel>( "genturychat-menu-list" );
	}

	// Share the current theme with the chat window.
	public void UpdateTheme( GenturyChatTheme theme )
	{
		themeSheet.ApplyTo( this, theme );
	}

	// Open at the pointer.
	public void Open( GenturyChatWindow window, GenturyChatMessage m, bool isAdmin )
	{
		OpenAt( window, m, isAdmin, null, Vector2.Zero, false );
	}

	// For keyboard access, use the supplied screen position, highlight the first option and restore focus to
	// returnFocus when closed.
	public void OpenAt( GenturyChatWindow window, GenturyChatMessage m, bool isAdmin, Sandbox.UI.Panel returnFocus, Vector2 point, bool keyboard )
	{
		if ( window == null || m == null ) return;
		this.window = window;
		this.returnFocus = returnFocus;
		message = m;
		Build( window.Language(), m, isAdmin );
		PositionPanel( keyboard ? point : ( Parent != null ? Parent.MousePosition : point ) );
		IsOpen = true;
		SetClass( "genturychat-visible", true );
		if ( keyboard ) MoveSelection( 1 );
		Focus();
	}

	public void Close()
	{
		if ( !IsOpen ) return;
		IsOpen = false;
		SetClass( "genturychat-visible", false );
		Blur();
		if ( window == null || !window.IsOpen ) return;
		if ( returnFocus != null && returnFocus.IsValid() && returnFocus.IsVisible ) returnFocus.Focus();
		else window.InputBox.Focus();
	}

	// Admins can remove a public image without opening it. Omit that action for images already removed.
	private void Build( string language, GenturyChatMessage m, bool isAdmin )
	{
		list.DeleteChildren( true );
		panels.Clear();
		actions.Clear();
		focused = -1;
		separators = 0;
		bool player = m.Type == 0;
		AddOption( "copy", "content_copy", GenturyChatStrings.Translate( language, "menu_copy" ), false, false );
		AddOption( "time", "schedule", GenturyChatStrings.Translate( language, "menu_copy_with_time" ), false, false );
		if ( player && m.Name.Length > 0 ) AddOption( "name", "person", GenturyChatStrings.Translate( language, "menu_copy_name" ), false, false );
		if ( player && m.SteamId.Length > 0 ) AddOption( "steamid", "badge", GenturyChatStrings.Translate( language, "menu_copy_steamid" ), false, false );
		if ( GenturyChatLinks.First( m.Text ).Length > 0 ) AddOption( "link", "link", GenturyChatStrings.Translate( language, "menu_copy_link" ), false, false );
		if ( CanHideImage( m ) ) AddOption( m.ImageHidden ? "show" : "hide", m.ImageHidden ? "image" : "visibility_off", GenturyChatStrings.Translate( language, m.ImageHidden ? "menu_show_image" : "menu_hide_image" ), false, false );
		AddOption( "select", "checklist", GenturyChatStrings.Translate( language, "menu_select_multiple" ), true, false );
		if ( isAdmin && m.ImageId > 0 && m.ImageState != 4 ) AddOption( "remove", "hide_image", GenturyChatStrings.Translate( language, "menu_remove_image" ), true, true );
		OptionCount = panels.Count;
	}

	// Offer visibility controls for loading, visible or hidden images. Skip disabled, failed and unopened manual
	// previews.
	private bool CanHideImage( GenturyChatMessage m )
	{
		GenturyChatSystem chatSystem = window.ChatSystem;
		if ( chatSystem == null || !chatSystem.Preferences.ShowImages || string.IsNullOrEmpty( m.ImageUrl ) || m.ImageState > 2 ) return false;
		return m.ImageHidden || m.ImageState > 0 || m.ImageRequested || m.ShouldAutoLoad( chatSystem.Preferences );
	}

	private void AddOption( string action, string icon, string text, bool separator, bool danger )
	{
		if ( separator )
		{
			list.AddChild<Sandbox.UI.Panel>( "genturychat-menu-separator" );
			separators++;
		}
		Sandbox.UI.Panel option = list.AddChild<Sandbox.UI.Panel>( danger ? "genturychat-menu-option genturychat-danger" : "genturychat-menu-option" );
		Sandbox.UI.IconPanel drawing = option.AddChild<Sandbox.UI.IconPanel>( "genturychat-menu-icon" );
		drawing.Text = icon;
		Sandbox.UI.Label label = option.AddChild<Sandbox.UI.Label>( "genturychat-menu-text" );
		label.Text = text;
		int index = panels.Count;
		option.AddEventListener( "onclick", () => Choose( index ) );
		panels.Add( option );
		actions.Add( action );
	}

	// Flip the menu when there is insufficient space below or to the right. Anchor it to the chosen edge so font
	// changes preserve its position.
	private void PositionPanel( Vector2 point )
	{
		Sandbox.UI.Panel screenSize = Parent;
		if ( screenSize == null ) return;
		// Use the window scale until the new menu has been laid out.
		float scale = window.ScaleFromScreen;
		float screenWidth = screenSize.Box.Rect.Width * scale;
		float screenHeight = screenSize.Box.Rect.Height * scale;
		Vector2 p = point * scale;
		float height = 2f * PanelPadding + OptionHeight * OptionCount + SeparatorHeight * separators;
		// Wait for a nonzero screen size before positioning.
		bool left = screenWidth > 0f && p.x + Width > screenWidth - Margin && p.x - Width >= Margin;
		bool top = screenHeight > 0f && p.y + height > screenHeight - Margin && p.y - height >= Margin;
		float x = p.x;
		float y = p.y;
		// Keep the menu on screen even if it cannot fit on either side of the pointer.
		if ( screenWidth > 0f ) x = MathF.Min( x, screenWidth - Margin - Width );
		if ( screenHeight > 0f ) y = MathF.Min( y, screenHeight - Margin - height );
		if ( x < Margin ) x = Margin;
		if ( y < Margin ) y = Margin;
		list.Style.Left = left ? null : Sandbox.UI.Length.Pixels( x );
		list.Style.Right = left ? Sandbox.UI.Length.Pixels( screenWidth - p.x ) : null;
		list.Style.Top = top ? null : Sandbox.UI.Length.Pixels( y );
		list.Style.Bottom = top ? Sandbox.UI.Length.Pixels( screenHeight - p.y ) : null;
	}

	public void MoveSelection( int step )
	{
		if ( OptionCount == 0 ) return;
		if ( focused < 0 ) HighlightOption( step > 0 ? 0 : OptionCount - 1 );
		else HighlightOption( ( focused + step + OptionCount ) % OptionCount );
	}

	private void HighlightOption( int index )
	{
		if ( index < 0 || index >= OptionCount ) return;
		focused = index;
		for ( int i = 0; i < panels.Count; i++ ) panels[i].SetClass( "genturychat-focused", i == focused );
	}

	// Close first so the keyboard copy fallback can take focus.
	public void Choose( int index )
	{
		try
		{
			if ( !IsOpen || index < 0 || index >= actions.Count ) return;
			string action = actions[index];
			GenturyChatMessage m = message;
			Close();
			RunAction( action, m );
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Menu action failed. " + e.Message );
		}
	}

	private void RunAction( string action, GenturyChatMessage m )
	{
		if ( window == null || m == null ) return;
		switch ( action )
		{
			case "copy": window.CopyToClipboard( m.Text ); break;
			case "time": window.CopyToClipboard( GenturyChatHistory.Line( m, true ) ); break;
			case "name": window.CopyToClipboard( m.Name ); break;
			case "steamid": window.CopyToClipboard( m.SteamId ); break;
			case "link": window.CopyToClipboard( m.ImageUrl.Length > 0 ? m.ImageUrl : GenturyChatLinks.First( m.Text ) ); break;
			case "hide": window.HideImage( m ); break;
			case "show": window.ShowImage( m ); break;
			case "select": window.StartSelection( m.Number ); break;
			case "remove": window.RemoveImage( m ); break;
		}
	}

	// Dismiss the menu on an outside click without choosing an option.
	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		try
		{
			if ( e.Target == this ) Close();
		}
		catch ( Exception error )
		{
			Log.Warning( "[gentury-chat] Click outside the menu failed. " + error.Message );
		}
	}

	protected override void OnRightClick( Sandbox.UI.MousePanelEvent e )
	{
		try
		{
			if ( e.Target == this ) Close();
		}
		catch ( Exception error )
		{
			Log.Warning( "[gentury-chat] Right-click outside the menu failed. " + error.Message );
		}
	}

	// Let the window handle each Escape press once so closing the menu cannot also close chat.
	private void Escape()
	{
		if ( window != null ) window.HandleEscape();
		else Close();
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
			Log.Warning( "[gentury-chat] Escape failed in the menu. " + error.Message );
		}
	}

	// Ignore repeats of the Enter press that opened the menu.
	public override void OnButtonEvent( Sandbox.UI.ButtonEvent e )
	{
		if ( !e.Pressed || !GenturyChatButton.IsActivationKey( e.Button ) )
		{
			base.OnButtonEvent( e );
			return;
		}
		e.StopPropagation = true;
		try
		{
			Choose( focused );
		}
		catch ( Exception error )
		{
			Log.Warning( "[gentury-chat] Menu key handling failed. " + error.Message );
		}
	}

	// Allow repeated navigation. Tab cycles through menu options like the arrows.
	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		string button = e.Button;
		bool moves = button == "down" || button == "up" || button == "tab" || button == "home" || button == "end";
		if ( !moves && !GenturyChatButton.IsActivationKey( button ) && button != "escape" )
		{
			base.OnButtonTyped( e );
			return;
		}
		e.StopPropagation = true;
		try
		{
			if ( button == "down" || ( button == "tab" && !e.HasShift ) ) MoveSelection( 1 );
			else if ( button == "up" || button == "tab" ) MoveSelection( -1 );
			else if ( button == "home" ) HighlightOption( 0 );
			else if ( button == "end" ) HighlightOption( OptionCount - 1 );
			else if ( button == "escape" ) Escape();
		}
		catch ( Exception error )
		{
			Log.Warning( "[gentury-chat] Menu key handling failed. " + error.Message );
		}
	}
}
