// Per-player preferences. Preserve the existing filename and serialized keys so updates can read settings from
// earlier releases.
public sealed class GenturyChatPreferences
{
	public const int MaxRecentEmojis = 24;

	// 0 small, 1 normal, 2 large.
	public int TextSize = 1;
	public bool ShowTimestamps;
	// Measure offsets from the chosen corner. Values 0 through 3 mean bottom left, top left, bottom right and top
	// right.
	public int Position;
	// Store offsets and dimensions as integer screen fractions to avoid locale-dependent decimals. A value of -1
	// selects the default.
	public int OffsetX = -1;
	public int OffsetY = -1;
	public int Width = -1;
	public int Height = -1;
	public bool ShowImages = true;
	public bool AutoLoadImages = true;
	public int ImageHeight = 220;
	public int FadeSeconds = 8;
	public int HistoryLimit = 200;
	public bool ReplaceDefaultChat = true;
	// Supported language codes are auto, es and en.
	public string Language = "auto";
	// Space-separated recently used emoji.
	public string RecentEmojis = "";
	// One of ChatKeys opens the addon when the default chat remains active.
	public string ChatKey = "j";
	// Show player avatars next to names.
	public bool ShowAvatars = true;
	public GenturyChatTheme Theme = new GenturyChatTheme();

	// Use engine key names that avoid common bindings. The engine reserves F1 through F12 and PICASSO uses Home
	// for photo mode.
	public static readonly string[] ChatKeys = { "j", "o", "i" };

	// Return the canonical key name or the default.
	public static string ValidKey( string text )
	{
		string requested = ( text ?? "" ).Trim().ToLowerInvariant();
		for ( int i = 0; i < ChatKeys.Length; i++ )
		{
			if ( ChatKeys[i] == requested ) return requested;
		}
		return ChatKeys[0];
	}

	public void ResetAppearance()
	{
		Theme = new GenturyChatTheme();
		ShowAvatars = true;
		TextSize = 1;
	}

	public static int TextSizePixels( int textSize )
	{
		if ( textSize == 0 ) return 13;
		if ( textSize == 2 ) return 18;
		return 15;
	}

	private static string CleanRecentEmojis( string text )
	{
		string[] parts = GenturyChatText.SingleLine( text ).Split( ' ' );
		List<string> result = new List<string>();
		for ( int i = 0; i < parts.Length && result.Count < MaxRecentEmojis; i++ )
		{
			if ( parts[i].Length == 0 || parts[i].Length > 8 || result.Contains( parts[i] ) ) continue;
			result.Add( parts[i] );
		}
		return string.Join( " ", result );
	}

	public static GenturyChatPreferences Read( string text )
	{
		GenturyChatPreferences p = new GenturyChatPreferences();
		Dictionary<string, string> pairs = GenturyChatSettings.ParsePairs( text );
		p.TextSize = GenturyChatSettings.ReadInt( pairs, "letra", 1, 0, 2 );
		p.ShowTimestamps = GenturyChatSettings.ReadBool( pairs, "horas", false );
		p.Position = GenturyChatSettings.ReadInt( pairs, "posicion", 0, 0, 3 );
		p.OffsetX = GenturyChatSettings.ReadInt( pairs, "lugar_x", -1, -1, GenturyChatLayout.ScreenUnits );
		p.OffsetY = GenturyChatSettings.ReadInt( pairs, "lugar_y", -1, -1, GenturyChatLayout.ScreenUnits );
		p.Width = GenturyChatSettings.ReadInt( pairs, "ancho", -1, -1, GenturyChatLayout.ScreenUnits );
		p.Height = GenturyChatSettings.ReadInt( pairs, "alto", -1, -1, GenturyChatLayout.ScreenUnits );
		p.ShowImages = GenturyChatSettings.ReadBool( pairs, "imagenes", true );
		string value;
		if ( pairs.TryGetValue( "idioma", out value ) )
		{
			value = value.ToLowerInvariant();
			if ( value == "es" || value == "en" ) p.Language = value;
		}
		if ( pairs.TryGetValue( "recientes", out value ) ) p.RecentEmojis = CleanRecentEmojis( value );
		if ( pairs.TryGetValue( "tecla", out value ) ) p.ChatKey = ValidKey( value );
		p.ShowAvatars = GenturyChatSettings.ReadBool( pairs, "avatares", true );
		p.AutoLoadImages = GenturyChatSettings.ReadBool( pairs, "imagenes_solas", true );
		p.ReplaceDefaultChat = GenturyChatSettings.ReadBool( pairs, "reemplazar", true );
		p.ImageHeight = GenturyChatSettings.ReadInt( pairs, "imagen_alto", 220, 80, 240 );
		p.FadeSeconds = GenturyChatSettings.ReadInt( pairs, "segundos", 8, 0, 60 );
		p.HistoryLimit = GenturyChatSettings.ReadInt( pairs, "historial", 200, 50, 500 );
		p.Theme.Radius = GenturyChatSettings.ReadInt( pairs, "tema_radio", 10, 0, 20 );
		p.Theme.Base = GenturyChatSettings.ReadInt( pairs, "tema_base", 0, 0, 1 );
		p.Theme.BackgroundOpacity = GenturyChatSettings.ReadInt( pairs, "tema_fondo", 95, GenturyChatTheme.MinOpacity, GenturyChatTheme.MaxOpacity );
		p.Theme.Accent = GenturyChatSettings.ReadInt( pairs, "tema_acento", 0, 0, GenturyChatTheme.Accents.Length - 1 );
		p.Theme.Density = GenturyChatSettings.ReadInt( pairs, "tema_densidad", 0, 0, 1 );
		p.Theme.Font = GenturyChatSettings.ReadInt( pairs, "tema_fuente", 0, 0, GenturyChatTheme.Fonts.Length - 1 );
		int rows = ( GenturyChatTheme.ClampOpacity( p.Theme.BackgroundOpacity ) * GenturyChatTheme.RowOpacityFactor + 50 ) / 100;
		p.Theme.RowOpacity = GenturyChatSettings.ReadInt( pairs, "tema_filas", rows, 0, 100 );
		p.Theme.Clamp();
		return p;
	}

	public string Write()
	{
		StringBuilder sb = new StringBuilder();
		sb.Append( "letra=" ).Append( TextSize ).Append( '\n' );
		sb.Append( "horas=" ).Append( ShowTimestamps ? "1" : "0" ).Append( '\n' );
		sb.Append( "posicion=" ).Append( Position ).Append( '\n' );
		sb.Append( "lugar_x=" ).Append( OffsetX ).Append( '\n' );
		sb.Append( "lugar_y=" ).Append( OffsetY ).Append( '\n' );
		sb.Append( "ancho=" ).Append( Width ).Append( '\n' );
		sb.Append( "alto=" ).Append( Height ).Append( '\n' );
		sb.Append( "imagenes=" ).Append( ShowImages ? "1" : "0" ).Append( '\n' );
		sb.Append( "idioma=" ).Append( Language ).Append( '\n' );
		sb.Append( "recientes=" ).Append( RecentEmojis ).Append( '\n' );
		sb.Append( "tecla=" ).Append( ChatKey ).Append( '\n' );
		sb.Append( "avatares=" ).Append( ShowAvatars ? "1" : "0" ).Append( '\n' );
		sb.Append( "imagenes_solas=" ).Append( AutoLoadImages ? "1" : "0" ).Append( '\n' );
		sb.Append( "reemplazar=" ).Append( ReplaceDefaultChat ? "1" : "0" ).Append( '\n' );
		sb.Append( "imagen_alto=" ).Append( ImageHeight ).Append( '\n' );
		sb.Append( "segundos=" ).Append( FadeSeconds ).Append( '\n' );
		sb.Append( "historial=" ).Append( HistoryLimit ).Append( '\n' );
		sb.Append( "tema_radio=" ).Append( Theme.Radius ).Append( '\n' );
		sb.Append( "tema_filas=" ).Append( Theme.RowOpacity ).Append( '\n' );
		sb.Append( "tema_base=" ).Append( Theme.Base ).Append( '\n' );
		sb.Append( "tema_fondo=" ).Append( Theme.BackgroundOpacity ).Append( '\n' );
		sb.Append( "tema_acento=" ).Append( Theme.Accent ).Append( '\n' );
		sb.Append( "tema_densidad=" ).Append( Theme.Density ).Append( '\n' );
		sb.Append( "tema_fuente=" ).Append( Theme.Font ).Append( '\n' );
		return sb.ToString();
	}
}
