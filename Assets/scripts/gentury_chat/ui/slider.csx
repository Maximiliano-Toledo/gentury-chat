// Click or drag the track, or use the arrow, Home and End keys. onChange previews each update. onRelease
// commits the value on mouse release or each key press.
public sealed class GenturyChatSlider : Sandbox.UI.Panel
{
	public int Value { get; private set; }
	public int Minimum { get; private set; }
	public int Maximum { get; private set; }
	public int Step { get; private set; }
	public bool IsDragging { get; private set; }

	private Sandbox.UI.Panel fill;
	private Sandbox.UI.Panel thumb;
	private Action<int> onChange;
	private Action<int> onRelease;

	public GenturyChatSlider()
	{
		AcceptsFocus = true;
		FocusOnClick = false;
		AddChild<Sandbox.UI.Panel>( "genturychat-slider-rail" );
		fill = AddChild<Sandbox.UI.Panel>( "genturychat-slider-fill" );
		thumb = AddChild<Sandbox.UI.Panel>( "genturychat-slider-thumb" );
	}

	public void Bind( int minimum, int maximum, int step, int value, Action<int> onChange, Action<int> onRelease )
	{
		Minimum = minimum;
		Maximum = maximum > minimum ? maximum : minimum + 1;
		Step = step > 0 ? step : 1;
		this.onChange = onChange;
		this.onRelease = onRelease;
		Value = Clamp( value );
		RenderState();
	}

	// Clamp to a valid step inside the range.
	public int Clamp( int value )
	{
		int v = value < Minimum ? Minimum : ( value > Maximum ? Maximum : value );
		return Minimum + ( v - Minimum + Step / 2 ) / Step * Step;
	}

	// Convert a position on the track from 0 at the left to 1 at the right.
	public int ValueAt( float fraction )
	{
		float f = fraction < 0f ? 0f : ( fraction > 1f ? 1f : fraction );
		return Clamp( Minimum + (int)MathF.Round( f * ( Maximum - Minimum ) ) );
	}

	// Notify listeners when the value changes and commit it on release.
	public void SetValue( int value, bool release )
	{
		int updated = Clamp( value );
		bool change = updated != Value;
		Value = updated;
		RenderState();
		if ( change ) Notify( onChange );
		if ( release ) Notify( onRelease );
	}

	private void Notify( Action<int> callback )
	{
		try
		{
			Action<int> invoke = callback;
			if ( invoke != null ) invoke( Value );
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Slider update failed. " + e.Message );
		}
	}

	private void RenderState()
	{
		float percent = ( Value - Minimum ) * 100f / ( Maximum - Minimum );
		fill.Style.Width = Sandbox.UI.Length.Percent( percent );
		thumb.Style.Left = Sandbox.UI.Length.Percent( percent );
	}

	private float Fraction( float screenX )
	{
		float width = Box.Rect.Width;
		if ( width <= 0f ) return 0f;
		return ( screenX - Box.Rect.Left ) / width;
	}

	public override bool WantsDrag
	{
		get { return true; }
	}

	protected override void OnDragStart( Sandbox.UI.DragEvent e )
	{
		try
		{
			e.StopPropagation();
			IsDragging = true;
			SetValue( ValueAt( Fraction( e.ScreenPosition.x ) ), false );
		}
		catch ( Exception error )
		{
			Log.Warning( "[gentury-chat] Could not start dragging the slider. " + error.Message );
		}
	}

	protected override void OnDrag( Sandbox.UI.DragEvent e )
	{
		try
		{
			e.StopPropagation();
			SetValue( ValueAt( Fraction( e.ScreenPosition.x ) ), false );
		}
		catch ( Exception error )
		{
			Log.Warning( "[gentury-chat] Slider drag failed. " + error.Message );
		}
	}

	protected override void OnDragEnd( Sandbox.UI.DragEvent e )
	{
		Finish( e );
	}

	protected override void OnDragCancel( Sandbox.UI.DragEvent e )
	{
		Finish( e );
	}

	private void Finish( Sandbox.UI.DragEvent e )
	{
		try
		{
			e.StopPropagation();
			IsDragging = false;
			SetValue( Value, true );
		}
		catch ( Exception error )
		{
			Log.Warning( "[gentury-chat] Slider release failed. " + error.Message );
		}
	}

	// Move the thumb to the clicked position even without a drag.
	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		try
		{
			e.StopPropagation();
			if ( IsDragging ) return;
			float width = Box.Rect.Width;
			SetValue( ValueAt( width > 0f ? e.LocalPosition.x / width : 0f ), true );
		}
		catch ( Exception error )
		{
			Log.Warning( "[gentury-chat] Slider click failed. " + error.Message );
		}
	}

	// Arrow keys repeat one step at a time. Home and End jump to the limits.
	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		string button = e.Button;
		if ( button == "escape" && GenturyChatWindow.HandleEscapeFrom( this ) )
		{
			e.StopPropagation = true;
			return;
		}
		int destination = Value;
		if ( button == "left" || button == "down" ) destination = Value - Step;
		else if ( button == "right" || button == "up" ) destination = Value + Step;
		else if ( button == "home" ) destination = Minimum;
		else if ( button == "end" ) destination = Maximum;
		else
		{
			base.OnButtonTyped( e );
			return;
		}
		e.StopPropagation = true;
		SetValue( destination, true );
	}
}
