// Emoji search, shortcodes and recently used emoji in English and Spanish. Scripts cannot access the engine's
// catalog, so this addon supplies its own.
public sealed class GenturyChatEmoji
{
	public string Glyph;
	public string Group;
	public string SpanishNames;
	public string EnglishNames;
	// Surround the aliases with spaces to make prefix matching cheap.
	public string SearchKey;
}

public static class GenturyChatEmojis
{
	// Hot reload can preserve the list while clearing the lookup table. Rebuild both if either is empty.
	private static readonly List<GenturyChatEmoji> Entries = new List<GenturyChatEmoji>();
	private static readonly Dictionary<string, string> ByName = new Dictionary<string, string>();

	public static List<GenturyChatEmoji> All()
	{
		if ( Entries.Count > 0 && ByName.Count > 0 ) return Entries;
		Entries.Clear();
		ByName.Clear();
		string[] rows = GenturyChatEmojiCatalog.Rows;
		for ( int i = 0; i < rows.Length; i++ )
		{
			string[] parts = rows[i].Split( '|' );
			if ( parts.Length != 4 ) continue;
			GenturyChatEmoji e = new GenturyChatEmoji();
			e.Glyph = parts[0];
			e.Group = parts[1];
			e.SpanishNames = parts[2];
			e.EnglishNames = parts[3];
			e.SearchKey = " " + e.SpanishNames + " " + e.EnglishNames + " ";
			Entries.Add( e );
			string[] names = ( e.SpanishNames + " " + e.EnglishNames ).Split( ' ' );
			for ( int j = 0; j < names.Length; j++ )
			{
				if ( names[j].Length > 0 ) ByName[names[j]] = e.Glyph;
			}
		}
		return Entries;
	}

	// The first alias in the selected language is the one displayed as a shortcode.
	public static string Name( GenturyChatEmoji e, string language )
	{
		string aliases = language == "es" ? e.SpanishNames : e.EnglishNames;
		int space = aliases.IndexOf( ' ' );
		return space < 0 ? aliases : aliases.Substring( 0, space );
	}

	// Normalize Spanish search terms to lowercase ASCII equivalents.
	public static string NormalizeSearch( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return "";
		string lowercase = text.ToLowerInvariant();
		StringBuilder sb = new StringBuilder();
		for ( int i = 0; i < lowercase.Length; i++ )
		{
			char c = lowercase[i];
			switch ( c )
			{
				case 'á': sb.Append( 'a' ); break;
				case 'é': sb.Append( 'e' ); break;
				case 'í': sb.Append( 'i' ); break;
				case 'ó': sb.Append( 'o' ); break;
				case 'ú': sb.Append( 'u' ); break;
				case 'ü': sb.Append( 'u' ); break;
				case 'ñ': sb.Append( 'n' ); break;
				default: sb.Append( c ); break;
			}
		}
		return sb.ToString();
	}

	// Show prefix matches first, followed by other matches.
	public static List<GenturyChatEmoji> Search( string query, int limit )
	{
		List<GenturyChatEmoji> all = All();
		List<GenturyChatEmoji> result = new List<GenturyChatEmoji>();
		string queryText = NormalizeSearch( query ).Trim().Replace( ' ', '_' ).Replace( ":", "" );
		if ( queryText.Length == 0 )
		{
			for ( int i = 0; i < all.Count && result.Count < limit; i++ ) result.Add( all[i] );
			return result;
		}
		string prefix = " " + queryText;
		for ( int i = 0; i < all.Count && result.Count < limit; i++ )
		{
			if ( all[i].SearchKey.Contains( prefix ) ) result.Add( all[i] );
		}
		for ( int i = 0; i < all.Count && result.Count < limit; i++ )
		{
			if ( all[i].SearchKey.Contains( queryText ) && !all[i].SearchKey.Contains( prefix ) ) result.Add( all[i] );
		}
		return result;
	}

	public static string Glyph( string name )
	{
		if ( string.IsNullOrEmpty( name ) ) return "";
		All();
		string glyph;
		if ( ByName.TryGetValue( name.ToLowerInvariant(), out glyph ) ) return glyph;
		return "";
	}

	private static bool IsNameCharacter( char c )
	{
		return ( c >= 'a' && c <= 'z' ) || ( c >= 'A' && c <= 'Z' ) || ( c >= '0' && c <= '9' ) || c == '_';
	}

	// Replace recognized shortcodes with their glyphs and preserve the remaining text.
	public static string ExpandShortcodes( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return "";
		if ( text.IndexOf( ':' ) < 0 ) return text;
		StringBuilder sb = new StringBuilder();
		int i = 0;
		while ( i < text.Length )
		{
			if ( text[i] != ':' )
			{
				sb.Append( text[i] );
				i++;
				continue;
			}
			int j = i + 1;
			while ( j < text.Length && IsNameCharacter( text[j] ) ) j++;
			string glyph = "";
			if ( j < text.Length && text[j] == ':' && j > i + 1 ) glyph = Glyph( text.Substring( i + 1, j - i - 1 ) );
			if ( glyph.Length > 0 )
			{
				sb.Append( glyph );
				i = j + 1;
				continue;
			}
			// Keep the next colon available to start another shortcode.
			sb.Append( text.Substring( i, j - i ) );
			i = j;
		}
		return sb.ToString();
	}

	// Return at least two name characters immediately before the caret when a colon starts the word.
	public static string ActiveShortcode( string text, int cursor )
	{
		if ( string.IsNullOrEmpty( text ) || cursor < 3 || cursor > text.Length ) return "";
		int i = cursor;
		while ( i > 0 && IsNameCharacter( text[i - 1] ) ) i--;
		if ( cursor - i < 2 || i == 0 || text[i - 1] != ':' ) return "";
		if ( i >= 2 && !char.IsWhiteSpace( text[i - 2] ) ) return "";
		return text.Substring( i, cursor - i );
	}

	// Replace the open shortcode including its colon. Keep the caret the same distance from the end.
	public static string Complete( string text, int cursor, string glyph )
	{
		string shortcode = ActiveShortcode( text, cursor );
		if ( shortcode.Length == 0 ) return text ?? "";
		int start = cursor - shortcode.Length - 1;
		return text.Substring( 0, start ) + glyph + text.Substring( cursor );
	}

	// Move the chosen glyph to the front, remove duplicates and keep the list within its limit.
	public static string AddRecent( string recent, string glyph, int limit )
	{
		List<string> result = new List<string>();
		if ( !string.IsNullOrEmpty( glyph ) ) result.Add( glyph );
		if ( !string.IsNullOrEmpty( recent ) )
		{
			string[] parts = recent.Split( ' ' );
			for ( int i = 0; i < parts.Length && result.Count < limit; i++ )
			{
				if ( parts[i].Length > 0 && !result.Contains( parts[i] ) ) result.Add( parts[i] );
			}
		}
		return string.Join( " ", result );
	}
}
