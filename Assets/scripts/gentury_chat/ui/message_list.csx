// Keep the first visible row steady when content above it changes height or leaves the history. The engine
// handles pinning to the bottom. The list takes one Tab stop. Use arrows, Home and End to navigate, Enter to
// open a menu or toggle a selection, and Shift to extend it.
public sealed class GenturyChatMessageList : Sandbox.UI.Panel
{
	// Remember the first visible row and its previous content position.
	private Sandbox.UI.Panel anchor;
	private float anchorY;
	private bool warned;
	private GenturyChatWindow window;
	// Zero means no keyboard selection. Tab selects the last message initially.
	private int selectedRow;

	public GenturyChatMessageList()
	{
		AcceptsFocus = true;
		FocusOnClick = false;
	}

	public void Bind( GenturyChatWindow window )
	{
		this.window = window;
	}

	private int SelectedIndex()
	{
		int last = -1;
		for ( int i = 0; i < ChildrenCount; i++ )
		{
			GenturyChatRow row = GetChild( i ) as GenturyChatRow;
			if ( row == null || row.Message == null || row.HasClass( "genturychat-retired" ) ) continue;
			if ( row.Message.Number == selectedRow ) return i;
			last = i;
		}
		return last;
	}

	// Move by one row or jump to a boundary without going beyond the list.
	private void SetSelected( int index, int step )
	{
		GenturyChatRow selectedIndex = null;
		for ( int i = index; i >= 0 && i < ChildrenCount; i += step )
		{
			GenturyChatRow row = GetChild( i ) as GenturyChatRow;
			if ( row == null || row.Message == null || row.HasClass( "genturychat-retired" ) ) continue;
			selectedIndex = row;
			break;
		}
		if ( selectedIndex == null ) return;
		for ( int i = 0; i < ChildrenCount; i++ )
		{
			Sandbox.UI.Panel row = GetChild( i );
			if ( row != selectedIndex && row.HasClass( "genturychat-focused" ) ) row.SetClass( "genturychat-focused", false );
		}
		selectedIndex.SetClass( "genturychat-focused", true );
		selectedRow = selectedIndex.Message.Number;
		ScrollIntoView( selectedIndex.Box.Rect );
	}

	protected override void OnFocus( Sandbox.UI.PanelEvent e )
	{
		try
		{
			int index = SelectedIndex();
			if ( index >= 0 ) SetSelected( index, 1 );
		}
		catch ( Exception error )
		{
			Log.Warning( "[gentury-chat] Could not select a row. " + error.Message );
		}
		base.OnFocus( e );
	}

	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		string button = e.Button;
		bool moves = button == "up" || button == "down" || button == "home" || button == "end";
		if ( button == "escape" && GenturyChatWindow.HandleEscapeFrom( this ) )
		{
			e.StopPropagation = true;
			return;
		}
		if ( !moves && !GenturyChatButton.IsActivationKey( button ) )
		{
			base.OnButtonTyped( e );
			return;
		}
		e.StopPropagation = true;
		if ( !moves ) return;
		try
		{
			int index = SelectedIndex();
			if ( button == "home" ) SetSelected( 0, 1 );
			else if ( button == "end" ) SetSelected( ChildrenCount - 1, -1 );
			else if ( index >= 0 ) SetSelected( index + ( button == "up" ? -1 : 1 ), button == "up" ? -1 : 1 );
		}
		catch ( Exception error )
		{
			Log.Warning( "[gentury-chat] Could not move the row selection. " + error.Message );
		}
	}

	// React only to the initial Enter or Space press to avoid repeatedly opening menus.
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
			int index = SelectedIndex();
			GenturyChatRow row = index >= 0 ? GetChild( index ) as GenturyChatRow : null;
			if ( row != null && window != null ) window.OnRowKey( row.Message, e.HasShift );
		}
		catch ( Exception error )
		{
			Log.Warning( "[gentury-chat] Enter failed on a message row. " + error.Message );
		}
	}

	protected override void FinalLayoutChildren( Vector2 offset )
	{
		bool bottom = IsScrollAtBottom;
		base.FinalLayoutChildren( offset );
		try
		{
			if ( !bottom && anchor != null && anchor.IsValid() && anchor.Parent == this )
			{
				float shift = anchor.Box.Rect.Top - offset.y - anchorY;
				if ( shift > 0.5f || shift < -0.5f )
				{
					ScrollOffset = new Vector2( ScrollOffset.x, ScrollOffset.y + shift );
					offset = new Vector2( offset.x, offset.y - shift );
					base.FinalLayoutChildren( offset );
				}
			}
			AnchorScroll( offset );
		}
		catch ( Exception e )
		{
			anchor = null;
			if ( !warned ) Log.Warning( "[gentury-chat] Could not restore the reading position. " + e.Message );
			warned = true;
		}
	}

	// Rows are sorted vertically, so binary search finds the first visible one.
	private void AnchorScroll( Vector2 offset )
	{
		float top = Box.Rect.Top;
		int fromIndex = 0;
		int until = ChildrenCount - 1;
		anchor = null;
		while ( fromIndex <= until )
		{
			int middle = ( fromIndex + until ) / 2;
			Sandbox.UI.Panel row = GetChild( middle );
			// Skip any hidden row retired ahead of its replacement. See GenturyChatWindow.Retire.
			if ( row.HasClass( "genturychat-retired" ) ) fromIndex = middle + 1;
			else if ( !( row is GenturyChatRow ) ) until = middle - 1;
			else if ( row.Box.Rect.Bottom > top )
			{
				anchor = row;
				until = middle - 1;
			}
			else fromIndex = middle + 1;
		}
		if ( anchor != null ) anchorY = anchor.Box.Rect.Top - offset.y;
	}
}
