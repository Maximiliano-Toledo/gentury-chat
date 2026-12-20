// Generate a shared stylesheet for the chat window and menu from local theme settings.
public sealed class GenturyChatTheme
{
	// The default open window has 95% opacity. Legacy preferences derive row opacity from the window opacity and
	// RowOpacityFactor.
	public const int MinOpacity = 10;
	public const int MaxOpacity = 100;
	public const int OpacityStep = 5;
	public const int RowOpacityFactor = 80;
	// Add a shadow when the text or player names fall below the minimum contrast on the worst-case background.
	public const float TextContrast = 4.5f;
	public const float NameContrast = 3f;

	// 0 dark, 1 light.
	public int Base;
	public int BackgroundOpacity = 95;
	// Row opacity can be set independently of the open window.
	public int RowOpacity = 76;
	public int Radius = 10;
	public int Accent;
	// 0 comfortable, 1 compact.
	public int Density;
	public int Font;

	// Display presets in this order, starting with the default.
	public static readonly string[] Ids = { "dark", "light", "glass", "compact" };
	// Use fonts the engine resolves by name. Roboto Condensed ships with the engine but cannot be selected by
	// name.
	public static readonly string[] Fonts = { "Poppins", "Inter", "Roboto", "Roboto Mono" };
	// Accent IDs map to localized labels. The dark palette uses bright and soft shades. The light palette uses
	// deeper shades. Each targets a contrast ratio of at least 4.5 to 1.
	public static readonly string[] Accents = { "blue", "teal", "green", "yellow", "orange", "pink", "purple", "gray" };
	private static readonly string[] Bright = { "#3fa9f5", "#2ec4b6", "#5cc96b", "#f2c230", "#f5894b", "#f0679e", "#a98bf5", "#b8c4cf" };
	private static readonly string[] Soft = { "#8fd0ff", "#8eeadf", "#a6e8ae", "#f8dc85", "#fbbf99", "#f7a8c8", "#d2c3fb", "#e2e8ee" };
	private static readonly string[] Deep = { "#1563a8", "#0a7268", "#25742f", "#7d5c00", "#a8441a", "#b0275f", "#6a42c4", "#4d5b69" };
	private static readonly string[] SoftDarkAccents = { "#0d4a80", "#06564e", "#1a5a23", "#5f4600", "#853412", "#8a1c49", "#52309e", "#3a4652" };

	// Each palette supplies values in the same order as these base tokens.
	private static readonly string[] BaseTokens = { "background_rgb", "surface", "surface_rgb", "input_background", "border", "strong_border",
		"text", "text2", "text3", "text4", "muted", "danger", "shadow" };
	private static readonly string[] Dark = { "20, 26, 33", "#1b2733", "27, 39, 51", "#0e1318", "#2c3743", "#3d4c5c",
		"#e8eef4", "#c3d0dc", "#9fb0c0", "#8a9bad", "#6b7d8f", "#ff9a8f", "0px 1px 3px rgba( 0, 0, 0, 0.95 )" };
	private static readonly string[] Light = { "244, 246, 248", "#ffffff", "255, 255, 255", "#ffffff", "#c9d3dc", "#9aa9b7",
		"#121a22", "#2b3947", "#45556a", "#56677a", "#7d8c9b", "#b3261e", "0px 0px 3px rgba( 255, 255, 255, 1 )" };
	// The full set of tokens available to the stylesheet template.
	public static readonly string[] Tokens = { "background_rgb", "surface", "surface_rgb", "input_background", "border", "strong_border",
		"text", "text2", "text3", "text4", "muted", "danger", "shadow", "window_background", "row_background",
		"accent", "soft_accent", "accent_rgb", "on_accent", "font", "radius", "inner_radius" };

	public static string ValidId( string id )
	{
		string queryText = ( id ?? "" ).Trim().ToLowerInvariant();
		for ( int i = 0; i < Ids.Length; i++ )
		{
			if ( Ids[i] == queryText ) return queryText;
		}
		return Ids[0];
	}

	public static int IndexOf( string id )
	{
		string valid = ValidId( id );
		for ( int i = 0; i < Ids.Length; i++ )
		{
			if ( Ids[i] == valid ) return i;
		}
		return 0;
	}

	// Unknown IDs select the default preset.
	public static GenturyChatTheme Preset( string id )
	{
		GenturyChatTheme t = new GenturyChatTheme();
		string valid = ValidId( id );
		if ( valid == "light" )
		{
			t.Base = 1;
			t.Font = 1;
		}
		else if ( valid == "glass" ) t.BackgroundOpacity = 40;
		else if ( valid == "compact" )
		{
			t.BackgroundOpacity = 85;
			t.Density = 1;
			t.Font = 2;
		}
		t.RowOpacity = ( t.BackgroundOpacity * RowOpacityFactor + 50 ) / 100;
		return t;
	}

	// Clamp background opacity to a valid slider step.
	public static int ClampOpacity( int background )
	{
		int f = background < MinOpacity ? MinOpacity : ( background > MaxOpacity ? MaxOpacity : background );
		return ( f + OpacityStep / 2 ) / OpacityStep * OpacityStep;
	}

	public GenturyChatTheme Copy()
	{
		GenturyChatTheme t = new GenturyChatTheme();
		t.Base = Base;
		t.BackgroundOpacity = BackgroundOpacity;
		t.Radius = Radius;
		t.RowOpacity = RowOpacity;
		t.Accent = Accent;
		t.Density = Density;
		t.Font = Font;
		return t;
	}

	public bool Matches( GenturyChatTheme other )
	{
		return other != null && other.Radius == Radius && other.RowOpacity == RowOpacity && other.Base == Base && other.BackgroundOpacity == BackgroundOpacity && other.Accent == Accent && other.Density == Density && other.Font == Font;
	}

	// Return the matching preset index or -1 for a custom theme.
	public int PresetIndex()
	{
		for ( int i = 0; i < Ids.Length; i++ )
		{
			if ( Preset( Ids[i] ).Matches( this ) ) return i;
		}
		return -1;
	}

	// Clamp each value to its supported range.
	public void Clamp()
	{
		Base = Base == 1 ? 1 : 0;
		BackgroundOpacity = ClampOpacity( BackgroundOpacity );
		Radius = Radius < 0 ? 0 : ( Radius > 20 ? 20 : Radius );
		RowOpacity = RowOpacity < 0 ? 0 : ( RowOpacity > 100 ? 100 : RowOpacity );
		Accent = Accent < 0 || Accent >= Accents.Length ? 0 : Accent;
		Density = Density == 1 ? 1 : 0;
		Font = Font < 0 || Font >= Fonts.Length ? 0 : Font;
	}

	// Share stylesheets between themes with the same signature. A separate CSS class controls density.
	public string Signature()
	{
		return "genturychat-theme-" + Base + "-" + BackgroundOpacity + "-" + Accent + "-" + Font + "-" + Radius + "-" + EffectiveRowOpacity();
	}

	public string AccentColor()
	{
		return Base == 1 ? Deep[Accent] : Bright[Accent];
	}

	public string SoftAccentColor()
	{
		return Base == 1 ? SoftDarkAccents[Accent] : Soft[Accent];
	}

	public string TextColor()
	{
		return Base == 1 ? Light[6] : Dark[6];
	}

	public string BackgroundColor()
	{
		return Base == 1 ? "#f4f6f8" : "#141a21";
	}

	// Show the accent swatch for the selected base palette.
	public string Swatch( int accent )
	{
		if ( accent < 0 || accent >= Accents.Length ) return Bright[0];
		return Base == 1 ? Deep[accent] : Bright[accent];
	}

	// Closed-chat row opacity as a percentage.
	public int EffectiveRowOpacity()
	{
		return RowOpacity;
	}

	// Test the lower of the two opacities against the least favorable map color. Use a shadow when either player
	// names or body text would lose contrast.
	public bool NeedsShadow()
	{
		string background = BackgroundColor();
		string map = Base == 1 ? "#000000" : "#ffffff";
		int alpha = Math.Min( BackgroundOpacity, EffectiveRowOpacity() );
		int r = Blend( Channel( background, 0 ), Channel( map, 0 ), alpha );
		int g = Blend( Channel( background, 1 ), Channel( map, 1 ), alpha );
		int b = Blend( Channel( background, 2 ), Channel( map, 2 ), alpha );
		float backgroundLuminance = Luminance( r, g, b );
		float textLuminance = HexLuminance( TextColor() );
		float nameLuminance = HexLuminance( AccentColor() );
		return Contrast( textLuminance, backgroundLuminance ) < TextContrast || Contrast( nameLuminance, backgroundLuminance ) < NameContrast;
	}

	private static int Blend( int foreground, int backdrop, int alpha )
	{
		return ( foreground * alpha + backdrop * ( 100 - alpha ) + 50 ) / 100;
	}

	// Read a channel from a hex color using 0 for red, 1 for green and 2 for blue.
	public static int Channel( string hex, int channel )
	{
		string h = ( hex ?? "" ).TrimStart( '#' );
		if ( h.Length != 6 || channel < 0 || channel > 2 ) return 0;
		return HexDigit( h[channel * 2] ) * 16 + HexDigit( h[channel * 2 + 1] );
	}

	private static int HexDigit( char c )
	{
		if ( c >= '0' && c <= '9' ) return c - '0';
		if ( c >= 'a' && c <= 'f' ) return c - 'a' + 10;
		if ( c >= 'A' && c <= 'F' ) return c - 'A' + 10;
		return 0;
	}

	// Compute WCAG 2 relative luminance from 8-bit RGB channels.
	public static float Luminance( int r, int g, int b )
	{
		return 0.2126f * Linear( r ) + 0.7152f * Linear( g ) + 0.0722f * Linear( b );
	}

	public static float HexLuminance( string hex )
	{
		return Luminance( Channel( hex, 0 ), Channel( hex, 1 ), Channel( hex, 2 ) );
	}

	private static float Linear( int channel )
	{
		float c = channel / 255f;
		if ( c <= 0.03928f ) return c / 12.92f;
		return MathF.Pow( ( c + 0.055f ) / 1.055f, 2.4f );
	}

	public static float Contrast( float first, float second )
	{
		float light = MathF.Max( first, second );
		float dark = MathF.Min( first, second );
		return ( light + 0.05f ) / ( dark + 0.05f );
	}

	// Format a percentage as a CSS number independent of locale.
	public static string Alpha( int percent )
	{
		int c = percent < 0 ? 0 : ( percent > 100 ? 100 : percent );
		if ( c == 100 ) return "1";
		return "0." + ( c < 10 ? "0" : "" ) + c;
	}

	// Resolve every stylesheet token for this theme.
	public Dictionary<string, string> Values()
	{
		Dictionary<string, string> v = new Dictionary<string, string>();
		string[] selectedBase = Base == 1 ? Light : Dark;
		for ( int i = 0; i < BaseTokens.Length; i++ ) v[BaseTokens[i]] = selectedBase[i];
		v["window_background"] = "rgba( " + selectedBase[0] + ", " + Alpha( BackgroundOpacity ) + " )";
		v["row_background"] = "rgba( " + selectedBase[0] + ", " + Alpha( EffectiveRowOpacity() ) + " )";
		string accent = AccentColor();
		v["accent"] = accent;
		v["soft_accent"] = SoftAccentColor();
		v["accent_rgb"] = Channel( accent, 0 ) + ", " + Channel( accent, 1 ) + ", " + Channel( accent, 2 );
		v["on_accent"] = Base == 1 ? "#ffffff" : "#0d1319";
		v["font"] = Fonts[Font];
		v["radius"] = Radius + "px";
		v["inner_radius"] = ( Radius * 3 / 5 ) + "px";
		return v;
	}
}
