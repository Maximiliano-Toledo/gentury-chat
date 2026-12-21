// Validate the URL before downloading and check the pixel dimensions after decoding.
public static class GenturyChatImages
{
	// Only these sources qualify for automatic loading. Other supported hosts require View.
	private static readonly string[] AutoLoadHosts = { "i.imgur.com", "cdn.discordapp.com", "media.discordapp.net",
		"media.tenor.com", "i.giphy.com", "media.giphy.com", "upload.wikimedia.org" };
	public const int MaxDimension = 4096;
	// Queue any requests beyond the concurrent download limit.
	public const int MaxConcurrentLoads = 3;

	// The engine advances animated GIF and WebP frames as the UI repaints.
	private static readonly string[] AllowedExtensions = { ".png", ".jpg", ".jpeg", ".webp", ".gif" };

	private static bool IsAsciiLetter( char c )
	{
		return c >= 'a' && c <= 'z';
	}

	// Require lowercase ASCII labels with no empty parts or leading or trailing hyphens. The final label must
	// contain only letters, excluding IP literals.
	public static bool IsHostName( string name )
	{
		if ( name.Length < 3 || name.Length > 100 ) return false;
		string[] parts = name.Split( '.' );
		if ( parts.Length < 2 ) return false;
		for ( int i = 0; i < parts.Length; i++ )
		{
			string part = parts[i];
			if ( part.Length == 0 || part.Length > 63 || part[0] == '-' || part[part.Length - 1] == '-' ) return false;
			for ( int j = 0; j < part.Length; j++ )
			{
				char c = part[j];
				if ( !IsAsciiLetter( c ) && !( c >= '0' && c <= '9' ) && c != '-' ) return false;
			}
		}
		string last = parts[parts.Length - 1];
		if ( last.Length < 2 || last == "localhost" || last == "local" || last == "internal" || last == "lan" || last == "home" || last == "arpa" ) return false;
		for ( int i = 0; i < last.Length; i++ )
		{
			if ( !IsAsciiLetter( last[i] ) ) return false;
		}
		return true;
	}

	public static bool ShouldAutoLoad( string url )
	{
		if ( IsTenorPage( url ) || IsKlipyPage( url ) || IsKlipyMedia( url ) ) return true;
		string hostName = GetHost( url );
		for ( int i = 0; i < AutoLoadHosts.Length; i++ )
		{
			if ( hostName == AutoLoadHosts[i] ) return true;
		}
		return false;
	}

	private static bool StartsWithHttps( string url )
	{
		return url != null && url.Length >= 8 && url.Substring( 0, 8 ).ToLowerInvariant() == "https://";
	}

	// Return the original authority between the scheme and first slash, or null without a slash.
	private static string RawHost( string url )
	{
		int slash = url.IndexOf( '/', 8 );
		if ( slash < 0 ) return null;
		return url.Substring( 8, slash - 8 );
	}

	// Return the lowercase host for an HTTPS URL with a path, or an empty string.
	public static string GetHost( string url )
	{
		if ( !StartsWithHttps( url ) ) return "";
		string raw = RawHost( url );
		if ( raw == null ) return "";
		string name = raw.ToLowerInvariant();
		for ( int i = 0; i < name.Length; i++ )
		{
			char c = name[i];
			if ( !IsAsciiLetter( c ) && !( c >= '0' && c <= '9' ) && c != '-' && c != '.' ) return "";
		}
		return name;
	}

	// Lowercase path without the query or fragment.
	private static string UrlPath( string url )
	{
		if ( string.IsNullOrEmpty( url ) ) return "";
		int scheme = url.IndexOf( "://" );
		if ( scheme < 0 ) return "";
		int slash = url.IndexOf( '/', scheme + 3 );
		if ( slash < 0 ) return "";
		int end = url.Length;
		int query = url.IndexOf( '?', slash );
		if ( query >= 0 && query < end ) end = query;
		int anchor = url.IndexOf( '#', slash );
		if ( anchor >= 0 && anchor < end ) end = anchor;
		return url.Substring( slash, end - slash ).ToLowerInvariant();
	}

	private static bool HasExtension( string path, string[] extensions )
	{
		for ( int i = 0; i < extensions.Length; i++ )
		{
			if ( path.Length > extensions[i].Length + 1 && path.EndsWith( extensions[i], StringComparison.Ordinal ) ) return true;
		}
		return false;
	}

	public static bool IsDirectImage( string url )
	{
		if ( !StartsWithHttps( url ) ) return false;
		for ( int i = 0; i < url.Length; i++ )
		{
			int n = (int)url[i];
			if ( n <= 0x20 || n >= 0x7F || n == 0x5C ) return false;
		}
		return IsHostName( GetHost( url ) ) && HasExtension( UrlPath( url ), AllowedExtensions );
	}

	// Accept individual GIF pages only. Keep the original URL for copying, opening and moderation, and keep page
	// HTML out of the image decoder.
	public static bool IsTenorPage( string url )
	{
		if ( GetHost( url ) != "tenor.com" || !GenturyChatLinks.CanOpen( url ) ) return false;
		return System.Text.RegularExpressions.Regex.IsMatch( UrlPath( url ), "^/view/([a-z0-9_'-]|%27|%[89a-f][a-f0-9])+-[0-9]+/?$" );
	}

	public static bool Supports( string url )
	{
		return IsDirectImage( url ) || IsTenorPage( url ) || IsKlipyPage( url );
	}

	public static bool IsKlipyPage( string url )
	{
		return GetHost( url ) == "klipy.com" && GenturyChatLinks.CanOpen( url )
			&& System.Text.RegularExpressions.Regex.IsMatch( UrlPath( url ), "^/gifs/[a-z0-9][a-z0-9_-]*/?$" );
	}

	private static bool IsKlipyMedia( string url )
	{
		string hostName = GetHost( url );
		return ( hostName == "static.klipy.com" || hostName == "static1.klipy.com" )
			&& IsDirectImage( url ) && GenturyChatLinks.CanOpen( url )
			&& System.Text.RegularExpressions.Regex.IsMatch( UrlPath( url ), "^/ii/[a-z0-9_-]+(/[a-z0-9_-]+)*\\.gif$" );
	}

	// Klipy page slugs omit the file ID. Guessing a path can return an error GIF with HTTP status 200.
	public static string FindKlipyGif( string page, string catalog )
	{
		if ( !IsKlipyPage( page ) || string.IsNullOrEmpty( catalog ) ) return "";
		string path = UrlPath( page ).TrimEnd( '/' );
		foreach ( string line in catalog.Split( '\n' ) )
		{
			int cutoff = line.IndexOf( ' ' );
			if ( cutoff <= 0 ) continue;
			string key = line.Substring( 0, cutoff );
			if ( !IsKlipyPage( key ) || UrlPath( key ).TrimEnd( '/' ) != path ) continue;
			string gif = line.Substring( cutoff + 1 ).Trim();
			if ( IsKlipyMedia( gif ) ) return gif;
		}
		return "";
	}

	// Modern Tenor links encode an eight-byte big-endian ID followed by the four-byte format code 2. Short legacy
	// IDs map to an unrelated media key, so TenorMedia falls back to the page's .gif redirect.
	public static string MediaFromTenorPage( string url )
	{
		if ( !IsTenorPage( url ) ) return "";
		string path = UrlPath( url ).TrimEnd( '/' );
		string number = path.Substring( path.LastIndexOf( '-' ) + 1 );
		ulong id;
		if ( !ulong.TryParse( number, out id ) || id <= 4294967295UL ) return "";
		byte[] data = new byte[12];
		for ( int i = 7; i >= 0; i-- )
		{
			data[i] = (byte)( id % 256UL );
			id = id / 256UL;
		}
		data[11] = 2;
		string key = Convert.ToBase64String( data ).Replace( '+', '-' ).Replace( '/', '_' );
		return "https://media.tenor.com/" + key + "/tenor.gif";
	}

	// Scripts cannot read the page, so resolve legacy IDs through Tenor's own redirect: appending .gif to a GIF page
	// answers with a 302 to the media file, which Texture.Load follows. Modern IDs skip the page request.
	public static string TenorMedia( string url )
	{
		string media = MediaFromTenorPage( url );
		if ( media.Length > 0 || !IsTenorPage( url ) ) return media;
		return "https://tenor.com" + UrlPath( url ).TrimEnd( '/' ) + ".gif";
	}

	private static bool IsTenorHost( string hostName )
	{
		return hostName == "media.tenor.com" || hostName == "media1.tenor.com" || hostName == "c.tenor.com";
	}

	public const int MaxPageBytes = 512 * 1024;

	public static string TenorGif( string html )
	{
		return GifFromMetadata( html, false );
	}

	public static string KlipyGif( string html )
	{
		return GifFromMetadata( html, true );
	}

	private static string GifFromMetadata( string html, bool klipy )
	{
		if ( string.IsNullOrEmpty( html ) || html.Length > MaxPageBytes ) return "";
		foreach ( System.Text.RegularExpressions.Match meta in System.Text.RegularExpressions.Regex.Matches( html, "(?i)<meta\\s[^<>]{1,2048}>" ) )
		{
			if ( !System.Text.RegularExpressions.Regex.IsMatch( meta.Value, "(?i)\\sproperty\\s*=\\s*['\"]og:image['\"]" ) ) continue;
			System.Text.RegularExpressions.Match content = System.Text.RegularExpressions.Regex.Match( meta.Value, "(?i)\\scontent\\s*=\\s*['\"]([^'\"<>]+)['\"]" );
			if ( !content.Success ) continue;
			string url = System.Net.WebUtility.HtmlDecode( content.Groups[1].Value );
			if ( klipy )
			{
				if ( IsKlipyMedia( url ) ) return url;
				continue;
			}
			if ( IsTenorHost( GetHost( url ) ) && IsDirectImage( url ) && GenturyChatLinks.CanOpen( url )
				&& UrlPath( url ).EndsWith( ".gif", StringComparison.Ordinal ) ) return url;
		}
		return "";
	}

	// Use the first valid image even if other links appear earlier.
	public static string First( string text )
	{
		foreach ( GenturyChatSegment segment in GenturyChatLinks.Split( text ) )
		{
			if ( segment.IsLink && Supports( segment.Text ) ) return segment.Text;
		}
		return "";
	}

	// IsLoaded can be true for a 1 × 1 placeholder. The dimensions alone cannot distinguish an empty response from
	// a connection or decoding failure.
	public static string LoadError( bool error, int width, int height, int maxDimension )
	{
		if ( width > maxDimension || height > maxDimension ) return "too_large";
		if ( error || width <= 1 || height <= 1 ) return "error";
		return "";
	}

	// Retry the same URL at most once. Keep automatic loading restricted to its original hosts.
	public static bool CanRetry( string url )
	{
		if ( !IsDirectImage( url ) ) return false;
		string hostName = GetHost( url );
		return hostName == "i.imgur.com" || IsTenorHost( hostName )
			|| hostName == "i.giphy.com" || hostName == "media.giphy.com" || hostName == "media0.giphy.com"
			|| hostName == "media1.giphy.com" || hostName == "media2.giphy.com" || hostName == "media3.giphy.com" || hostName == "media4.giphy.com";
	}

	// Derive the in-memory extension from the file signature. A CDN may negotiate a different format or return
	// HTML with a successful status.
	public static string DetectFormat( byte[] data )
	{
		if ( data == null || data.Length < 12 ) return "";
		if ( data[0] == 255 && data[1] == 216 && data[2] == 255 ) return ".jpg";
		if ( data[0] == 137 && data[1] == 'P' && data[2] == 'N' && data[3] == 'G'
			&& data[4] == 13 && data[5] == 10 && data[6] == 26 && data[7] == 10 ) return ".png";
		if ( data[0] == 'G' && data[1] == 'I' && data[2] == 'F' && data[3] == '8'
			&& ( data[4] == '7' || data[4] == '9' ) && data[5] == 'a' ) return ".gif";
		if ( data[0] == 'R' && data[1] == 'I' && data[2] == 'F' && data[3] == 'F'
			&& data[8] == 'W' && data[9] == 'E' && data[10] == 'B' && data[11] == 'P' ) return ".webp";
		return "";
	}

	public const int MaxRetryBytes = 16 * 1024 * 1024;

	public static async System.Threading.Tasks.Task<byte[]> Read( System.IO.Stream source, int limit, System.Threading.CancellationToken token )
	{
		System.IO.MemoryStream data = new System.IO.MemoryStream();
		byte[] buffer = new byte[65536];
		while ( true )
		{
			int count = await source.ReadAsync( buffer, 0, buffer.Length, token );
			if ( count == 0 ) return data.ToArray();
			if ( data.Length + count > limit ) return null;
			data.Write( buffer, 0, count );
		}
	}
}
