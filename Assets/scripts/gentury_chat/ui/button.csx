// Tab focuses the button. Enter, Space and clicks activate it. Mouse clicks leave focus unchanged so only
// keyboard navigation shows the focus ring.
public sealed class GenturyChatButton : Sandbox.UI.Panel
{
	private Action onPress;

	public GenturyChatButton()
	{
		AcceptsFocus = true;
		FocusOnClick = false;
	}

	public void Bind( Action onPress )
	{
		this.onPress = onPress;
	}

	public void Press()
	{
		Action invoke = onPress;
		if ( invoke != null ) invoke();
	}

	public static bool IsActivationKey( string button )
	{
		return button == "enter" || button == "pad_enter" || button == "space";
	}

	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		e.StopPropagation();
		Press();
	}

	// Act on the press event only. Holding Enter also sends repeated typing events.
	public override void OnButtonEvent( Sandbox.UI.ButtonEvent e )
	{
		if ( e.Pressed && IsActivationKey( e.Button ) )
		{
			e.StopPropagation = true;
			Press();
			return;
		}
		base.OnButtonEvent( e );
	}

	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		if ( IsActivationKey( e.Button ) )
		{
			e.StopPropagation = true;
			return;
		}
		if ( e.Button == "escape" && GenturyChatWindow.HandleEscapeFrom( this ) )
		{
			e.StopPropagation = true;
			return;
		}
		base.OnButtonTyped( e );
	}
}

// Ignore Enter if it was already down when the field gained focus. If the engine misses the release event,
// accept Enter again after 1.1 seconds without repeats.
public sealed class GenturyChatEnterKey
{
	private const float FallbackDelay = 1.1f;
	private bool stale;
	private float lastPress;

	public static bool IsEnter( string button )
	{
		return button == "enter" || button == "pad_enter";
	}

	public void OnFocusGained()
	{
		stale = true;
		lastPress = RealTime.Now;
	}

	public void OnKeyEvent( Sandbox.UI.ButtonEvent e )
	{
		if ( IsEnter( e.Button ) ) stale = false;
	}

	// Check whether the latest Enter event is a fresh press.
	public bool IsFresh()
	{
		if ( !stale ) return true;
		float now = RealTime.Now;
		bool consecutive = now - lastPress < FallbackDelay;
		lastPress = now;
		if ( consecutive ) return false;
		stale = false;
		return true;
	}
}
