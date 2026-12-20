// Look up English and Rioplatense Spanish interface text.
public static class GenturyChatStrings
{
	public static string Translate( string language, string key )
	{
		Dictionary<string, string> entries = language == "es" ? GenturyChatSpanish.Entries : GenturyChatEnglish.Entries;
		string value;
		if ( key != null && entries.TryGetValue( key, out value ) ) return value;
		return key ?? "";
	}

	// Replace the single {0} placeholder.
	public static string Format( string language, string key, string replacement )
	{
		return Translate( language, key ).Replace( "{0}", replacement ?? "" );
	}

	// Use the selected language or the detected game language in automatic mode.
	public static string Language( string preference, string detected )
	{
		if ( preference == "es" || preference == "en" ) return preference;
		if ( string.IsNullOrEmpty( detected ) ) return "es";
		return detected.ToLowerInvariant().StartsWith( "es", StringComparison.Ordinal ) ? "es" : "en";
	}
}
