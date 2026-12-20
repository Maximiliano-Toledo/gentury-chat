// The header moves the window and the corner resizes it. The engine starts dragging after five pixels and
// captures the mouse outside the panel. Forward all changes to the window.
public sealed class GenturyChatDragHandle : Sandbox.UI.Panel
{
	private GenturyChatWindow window;
	private bool resizes;
	// Allow the settings button inside the header to receive clicks without starting a drag.
	private Sandbox.UI.Panel button;

	public void Bind( GenturyChatWindow window, bool resizes, Sandbox.UI.Panel button )
	{
		this.window = window;
		this.resizes = resizes;
		this.button = button;
	}

	private bool IsOverButton()
	{
		return button != null && button.HasHovered;
	}

	public override bool WantsDrag
	{
		get { return window != null && window.IsOpen && !IsOverButton(); }
	}

	protected override void OnDragStart( Sandbox.UI.DragEvent e )
	{
		try
		{
			e.StopPropagation();
			if ( window != null ) window.StartDrag( resizes, e.ScreenPosition );
		}
		catch ( Exception error )
		{
			Log.Warning( "[gentury-chat] Could not start dragging the window. " + error.Message );
		}
	}

	protected override void OnDrag( Sandbox.UI.DragEvent e )
	{
		try
		{
			e.StopPropagation();
			if ( window != null ) window.ContinueDrag( e.ScreenPosition );
		}
		catch ( Exception error )
		{
			Log.Warning( "[gentury-chat] Could not drag the window. " + error.Message );
		}
	}

	protected override void OnDragEnd( Sandbox.UI.DragEvent e )
	{
		Finish( e );
	}

	// Keep the current position if Escape or lost mouse capture cancels a drag.
	protected override void OnDragCancel( Sandbox.UI.DragEvent e )
	{
		Finish( e );
	}

	private void Finish( Sandbox.UI.DragEvent e )
	{
		try
		{
			e.StopPropagation();
			if ( window != null ) window.EndDrag();
		}
		catch ( Exception error )
		{
			Log.Warning( "[gentury-chat] Could not finish dragging the window. " + error.Message );
		}
	}

	protected override void OnDoubleClick( Sandbox.UI.MousePanelEvent e )
	{
		try
		{
			e.StopPropagation();
			if ( window != null && !resizes && !IsOverButton() ) window.ResetLayout();
		}
		catch ( Exception error )
		{
			Log.Warning( "[gentury-chat] Header double-click failed. " + error.Message );
		}
	}
}
