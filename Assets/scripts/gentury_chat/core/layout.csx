// Compute window bounds in stylesheet pixels. Store the nearest corner and relative offsets so the message list
// grows away from the anchor. The resize handle sits at the opposite corner.
public sealed class GenturyChatBounds
{
	public float X;
	public float Y;
	public float Width;
	public float Height;

	public GenturyChatBounds( float x, float y, float width, float height )
	{
		X = x;
		Y = y;
		Width = width;
		Height = height;
	}

	public string Describe()
	{
		return (int)MathF.Round( X ) + " " + (int)MathF.Round( Y ) + " " + (int)MathF.Round( Width ) + " " + (int)MathF.Round( Height );
	}
}

public static class GenturyChatLayout
{
	// Store positions and dimensions in hundred-thousandths of the screen.
	public const int ScreenUnits = 100000;
	public const float Margin = 8f;
	public const float DefaultWidth = 600f;
	public const float DefaultHeight = 446f;
	// Leave room for the input, its buttons and about four rows even at the largest text size.
	public const float MinWidth = 340f;
	public const float MinHeight = 256f;
	// Reserve some screen space outside the window.
	public const float MaxFraction = 0.9f;
	// Height used by the borders, padding, header, footer and gaps outside the list.
	public const float ListChromeHeight = 106f;
	// Maximum image height at the default window size.
	public const float MaxImageHeight = 240f;
	private const float DefaultSideOffset = 64f;
	private const float DefaultEdgeOffset = 0.2f;
	// Distance from the bottom edge to the top of the input, including the footer gap.
	private const float InputOffset = 57f;

	public static bool IsTop( int corner )
	{
		return corner == 1 || corner == 3;
	}

	public static bool IsRight( int corner )
	{
		return corner >= 2;
	}

	private static float Clamp( float value, float minimum, float maximum )
	{
		if ( value > maximum ) value = maximum;
		if ( value < minimum ) value = minimum;
		return value;
	}

	// Clamp to the available screen size, even on screens smaller than the minimum.
	private static float ClampSize( float value, float minimum, float screenSize )
	{
		float maximum = screenSize * MaxFraction;
		if ( minimum > maximum ) minimum = maximum;
		return Clamp( value, minimum, maximum );
	}

	private static GenturyChatBounds KeepOnScreen( float x, float y, float width, float height, float screenWidth, float screenHeight )
	{
		return new GenturyChatBounds( Clamp( x, Margin, MathF.Max( Margin, screenWidth - Margin - width ) ),
			Clamp( y, Margin, MathF.Max( Margin, screenHeight - Margin - height ) ), width, height );
	}

	// Resolve the saved layout for this screen.
	public static GenturyChatBounds GetWindowBounds( GenturyChatPreferences p, float screenWidth, float screenHeight )
	{
		float width = ClampSize( p.Width < 0 ? DefaultWidth : screenWidth * p.Width / ScreenUnits, MinWidth, screenWidth );
		float height = ClampSize( p.Height < 0 ? DefaultHeight : screenHeight * p.Height / ScreenUnits, MinHeight, screenHeight );
		float side = p.OffsetX < 0 ? DefaultSideOffset : screenWidth * p.OffsetX / ScreenUnits;
		float border = p.OffsetY < 0 ? screenHeight * DefaultEdgeOffset : screenHeight * p.OffsetY / ScreenUnits;
		float x = IsRight( p.Position ) ? screenWidth - side - width : side;
		float y = IsTop( p.Position ) ? border : screenHeight - border - height;
		return KeepOnScreen( x, y, width, height, screenWidth, screenHeight );
	}

	public static GenturyChatBounds Move( GenturyChatBounds start, float dx, float dy, float screenWidth, float screenHeight )
	{
		return KeepOnScreen( start.X + dx, start.Y + dy, start.Width, start.Height, screenWidth, screenHeight );
	}

	// Drag the corner opposite the fixed anchor.
	public static GenturyChatBounds Resize( GenturyChatBounds start, int corner, float dx, float dy, float screenWidth, float screenHeight )
	{
		bool right = IsRight( corner );
		bool top = IsTop( corner );
		float fixedRight = start.X + start.Width;
		float fixedBottom = start.Y + start.Height;
		float availableWidth = right ? fixedRight - Margin : screenWidth - Margin - start.X;
		float availableHeight = top ? screenHeight - Margin - start.Y : fixedBottom - Margin;
		float width = MathF.Min( ClampSize( start.Width + ( right ? -dx : dx ), MinWidth, screenWidth ), availableWidth );
		float height = MathF.Min( ClampSize( start.Height + ( top ? dy : -dy ), MinHeight, screenHeight ), availableHeight );
		return new GenturyChatBounds( right ? fixedRight - width : start.X, top ? start.Y : fixedBottom - height, width, height );
	}

	// Choose the screen corner nearest the center of the window.
	public static int Corner( GenturyChatBounds m, float screenWidth, float screenHeight )
	{
		int corner = m.X + m.Width / 2f > screenWidth / 2f ? 2 : 0;
		if ( m.Y + m.Height / 2f < screenHeight / 2f ) corner++;
		return corner;
	}

	private static int ToScreenUnits( float value, float screenSize )
	{
		return (int)MathF.Round( Clamp( value / screenSize, 0f, 1f ) * ScreenUnits );
	}

	// Save the position on every drag and the size only after resizing.
	public static void Save( GenturyChatPreferences p, GenturyChatBounds m, bool includeSize, float screenWidth, float screenHeight )
	{
		if ( screenWidth < 1f || screenHeight < 1f ) return;
		p.Position = Corner( m, screenWidth, screenHeight );
		p.OffsetX = ToScreenUnits( IsRight( p.Position ) ? screenWidth - m.X - m.Width : m.X, screenWidth );
		p.OffsetY = ToScreenUnits( IsTop( p.Position ) ? m.Y : screenHeight - m.Y - m.Height, screenHeight );
		if ( !includeSize ) return;
		p.Width = ToScreenUnits( m.Width, screenWidth );
		p.Height = ToScreenUnits( m.Height, screenHeight );
	}

	public static void Reset( GenturyChatPreferences p )
	{
		p.Position = 0;
		p.OffsetX = -1;
		p.OffsetY = -1;
		p.Width = -1;
		p.Height = -1;
	}

	// Place the emoji or settings panel toward the screen center. If space runs out, overlap the window while
	// keeping the input accessible and the panel on screen.
	public static GenturyChatBounds SidePanel( GenturyChatBounds v, int corner, float width, float height, float screenWidth, float screenHeight )
	{
		height = MathF.Min( height, screenHeight - 2f * Margin );
		width = MathF.Min( width, screenWidth - 2f * Margin );
		bool right = IsRight( corner );
		float x = right ? v.X - Margin - width : v.X + v.Width + Margin;
		float y = IsTop( corner ) ? v.Y : v.Y + v.Height - height;
		if ( x < Margin || x + width > screenWidth - Margin )
		{
			x = right ? v.X : v.X + v.Width - width;
			y = v.Y + v.Height - InputOffset - height;
		}
		return KeepOnScreen( x, y, width, height, screenWidth, screenHeight );
	}

	// Allow up to 240 pixels for previews at the default size. Shorter lists still need room for text.
	public static float ImageHeightLimit( float windowHeight )
	{
		return Clamp( windowHeight - ListChromeHeight - 100f, 48f, MaxImageHeight );
	}
}
