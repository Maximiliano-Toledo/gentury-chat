// Split links into their own segments while keeping the original message for copying.
public sealed class GenturyChatSegment
{
	public bool IsLink;
	public string Text;

	public GenturyChatSegment( bool isLink, string text )
	{
		IsLink = isLink;
		Text = text;
	}
}

public static class GenturyChatLinks
{
	// Punctuation that often follows a link in prose.
	private const string TrailingPunctuation = ".,;:!?]}\"'";

	public static bool CanOpen( string url )
	{
		if ( string.IsNullOrEmpty( url ) || SchemeLength( url, 0 ) == 0 ) return false;
		// The script runtime exposes Uri.TryCreate and Host but omits UserInfo, HostNameType and
		// IsWellFormedOriginalString. Validate the original authority before parsing.
		System.Text.RegularExpressions.Match start = System.Text.RegularExpressions.Regex.Match(
			url, "(?i)^https?://([a-z0-9.-]+)(:[0-9]{1,5})?([/?#]|$)" );
		if ( !start.Success ) return false;
		string hostName = start.Groups[1].Value.ToLowerInvariant();
		if ( !GenturyChatImages.IsHostName( hostName ) ) return false;
		if ( System.Text.RegularExpressions.Regex.IsMatch( url, "[\\s\\p{Cc}\\p{Cf}\\\\<>\"{}|^\\x60]|%(?![a-fA-F0-9]{2})" ) ) return false;
		Uri destination;
		return Uri.TryCreate( url, UriKind.Absolute, out destination ) && destination.Host == hostName;
	}

	// Return the length of the HTTP or HTTPS scheme at this offset, or zero.
	private static int SchemeLength( string message, int i )
	{
		char c = message[i];
		if ( c != 'h' && c != 'H' ) return 0;
		if ( i + 8 <= message.Length && message.Substring( i, 8 ).ToLowerInvariant() == "https://" ) return 8;
		if ( i + 7 <= message.Length && message.Substring( i, 7 ).ToLowerInvariant() == "http://" ) return 7;
		return 0;
	}

	public static List<GenturyChatSegment> Split( string message )
	{
		List<GenturyChatSegment> result = new List<GenturyChatSegment>();
		if ( string.IsNullOrEmpty( message ) ) return result;
		int fromIndex = 0;
		int i = 0;
		while ( i < message.Length )
		{
			int length = SchemeLength( message, i );
			if ( length == 0 )
			{
				i++;
				continue;
			}
			int end = i + length;
			int parentheses = 0;
			while ( end < message.Length && !char.IsWhiteSpace( message[end] ) )
			{
				char c = message[end];
				if ( c == '<' || c == '>' || c == '"' || ( c == ')' && parentheses == 0 ) ) break;
				if ( c == '(' ) parentheses++;
				if ( c == ')' ) parentheses--;
				end++;
			}
			while ( end > i + length && TrailingPunctuation.IndexOf( message[end - 1] ) >= 0 ) end--;
			string url = message.Substring( i, end - i );
			if ( !CanOpen( url ) )
			{
				i = end;
				continue;
			}
			if ( i > fromIndex ) result.Add( new GenturyChatSegment( false, message.Substring( fromIndex, i - fromIndex ) ) );
			result.Add( new GenturyChatSegment( true, url ) );
			fromIndex = end;
			i = end;
		}
		if ( fromIndex < message.Length ) result.Add( new GenturyChatSegment( false, message.Substring( fromIndex ) ) );
		return result;
	}

	// Remove only the first matching link and collapse the gap it leaves. An image-only message has no remaining
	// segments.
	public static List<GenturyChatSegment> WithoutLink( string message, string url )
	{
		List<GenturyChatSegment> segments = Split( message );
		int spaceLeft = -1;
		for ( int i = 0; i < segments.Count && spaceLeft < 0; i++ )
		{
			if ( segments[i].IsLink && segments[i].Text == url ) spaceLeft = i;
		}
		if ( spaceLeft < 0 ) return segments;
		segments.RemoveAt( spaceLeft );
		if ( spaceLeft < segments.Count && !segments[spaceLeft].IsLink )
		{
			bool hasPrevious = spaceLeft > 0 && segments[spaceLeft - 1].Text.Trim().Length > 0;
			if ( !hasPrevious ) segments[spaceLeft].Text = segments[spaceLeft].Text.TrimStart();
		}
		if ( spaceLeft > 0 && !segments[spaceLeft - 1].IsLink ) segments[spaceLeft - 1].Text = segments[spaceLeft - 1].Text.TrimEnd();
		for ( int i = segments.Count - 1; i >= 0; i-- )
		{
			if ( segments[i].Text.Length == 0 ) segments.RemoveAt( i );
		}
		return segments;
	}

	public static string First( string message )
	{
		List<GenturyChatSegment> segments = Split( message );
		for ( int i = 0; i < segments.Count; i++ )
		{
			if ( segments[i].IsLink ) return segments[i].Text;
		}
		return "";
	}
}
