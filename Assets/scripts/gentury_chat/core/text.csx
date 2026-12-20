// Single-line text cleanup, truncation and paste handling independent of the engine.
public static class GenturyChatText
{
	// Filter the invisible characters stripped by the engine along with control characters.
	private static bool IsInvisible( char c )
	{
		int n = (int)c;
		if ( n <= 0x1F || n == 0x7F ) return true;
		if ( n >= 0x200B && n <= 0x200F ) return true;
		if ( n >= 0x202A && n <= 0x202E ) return true;
		return n == 0x2028 || n == 0x2029 || n == 0xFEFF;
	}

	// Replace line breaks and tabs with spaces, drop invisible characters and collapse repeated spaces. Keep outer
	// spaces when pasting into a sentence.
	public static string Flatten( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return "";
		StringBuilder sb = new StringBuilder();
		bool space = false;
		for ( int i = 0; i < text.Length; i++ )
		{
			char c = text[i];
			if ( c == ' ' || c == '\n' || c == '\r' || c == '\t' )
			{
				if ( !space ) sb.Append( ' ' );
				space = true;
				continue;
			}
			if ( IsInvisible( c ) ) continue;
			sb.Append( c );
			space = false;
		}
		return sb.ToString();
	}

	public static string SingleLine( string text )
	{
		return Flatten( text ).Trim();
	}

	// Fit within the UTF-16 limit without splitting a trailing emoji.
	public static string Truncate( string text, int maximum )
	{
		if ( string.IsNullOrEmpty( text ) || maximum <= 0 ) return "";
		if ( text.Length <= maximum ) return text;
		int end = maximum;
		if ( char.IsHighSurrogate( text[end - 1] ) ) end--;
		return text.Substring( 0, end );
	}

	// Trim the final single-line message to the engine's length limit.
	public static string ForSending( string text, int maximum )
	{
		return Truncate( SingleLine( text ), maximum ).TrimEnd();
	}

	// Fit pasted text into the remaining space in the input.
	public static string ForPaste( string pasted, int spaceLeft )
	{
		if ( spaceLeft <= 0 ) return "";
		return Truncate( Flatten( pasted ), spaceLeft );
	}

	// The caret counts visible graphemes while strings use UTF-16 offsets. Account for surrogate pairs, variation
	// selectors, skin tones, zero-width joiners and flags.

	private static int CodePointLength( string text, int i )
	{
		return char.IsHighSurrogate( text[i] ) && i + 1 < text.Length ? 2 : 1;
	}

	private static bool IsRegionalIndicator( string text, int i )
	{
		return i + 1 < text.Length && text[i] == '\uD83C' && text[i + 1] >= '\uDDE6' && text[i + 1] <= '\uDDFF';
	}

	private static int GraphemeEnd( string text, int i )
	{
		int n = text.Length;
		bool flag = IsRegionalIndicator( text, i );
		i += CodePointLength( text, i );
		if ( flag && IsRegionalIndicator( text, i ) ) i += 2;
		while ( i < n )
		{
			char c = text[i];
			if ( c == '\u200D' )
			{
				i++;
				if ( i < n ) i += CodePointLength( text, i );
				continue;
			}
			if ( c == '\uFE0F' || c == '\uFE0E' || c == '\u20E3' || ( c >= '\u0300' && c <= '\u036F' ) )
			{
				i++;
				continue;
			}
			if ( c == '\uD83C' && i + 1 < n && text[i + 1] >= '\uDFFB' && text[i + 1] <= '\uDFFF' )
			{
				i += 2;
				continue;
			}
			break;
		}
		return i;
	}

	// Find the UTF-16 offset of the grapheme at a zero-based index.
	public static int GraphemeIndex( string text, int graphemeIndex )
	{
		if ( string.IsNullOrEmpty( text ) || graphemeIndex <= 0 ) return 0;
		int i = 0;
		for ( int k = 0; k < graphemeIndex && i < text.Length; k++ ) i = GraphemeEnd( text, i );
		return i;
	}

	// Count the graphemes before a UTF-16 offset.
	public static int CountGraphemes( string text, int index )
	{
		if ( string.IsNullOrEmpty( text ) || index <= 0 ) return 0;
		int i = 0;
		int graphemes = 0;
		while ( i < text.Length && i < index )
		{
			i = GraphemeEnd( text, i );
			graphemes++;
		}
		return graphemes;
	}
}
