// Parse local preferences, tolerating missing and malformed entries.
public static class GenturyChatSettings
{
	// Split each key=value line at its first equals sign. Skip lines with no key.
	public static Dictionary<string, string> ParsePairs( string text )
	{
		Dictionary<string, string> result = new Dictionary<string, string>();
		if ( string.IsNullOrEmpty( text ) ) return result;
		string[] lines = text.Split( '\n' );
		for ( int i = 0; i < lines.Length; i++ )
		{
			string line = lines[i].Trim();
			int separator = line.IndexOf( '=' );
			if ( separator <= 0 ) continue;
			string key = line.Substring( 0, separator ).Trim().ToLowerInvariant();
			if ( key.Length == 0 ) continue;
			result[key] = line.Substring( separator + 1 ).Trim();
		}
		return result;
	}

	public static bool ReadBool( Dictionary<string, string> pairs, string key, bool fallback )
	{
		string value;
		if ( !pairs.TryGetValue( key, out value ) ) return fallback;
		if ( value == "1" ) return true;
		if ( value == "0" ) return false;
		return fallback;
	}

	public static int ReadInt( Dictionary<string, string> pairs, string key, int fallback, int minimum, int maximum )
	{
		string value;
		if ( !pairs.TryGetValue( key, out value ) ) return fallback;
		int number;
		if ( !int.TryParse( value, out number ) ) return fallback;
		if ( number < minimum ) return minimum;
		if ( number > maximum ) return maximum;
		return number;
	}
}
