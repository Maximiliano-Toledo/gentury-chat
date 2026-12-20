// Pure rules for multiplayer behavior and chat visibility.
public static class GenturyChatRules
{
	private const string Wave = "👋 ";
	private const string Joined = " has joined the game";
	private const string Left = " left the game";

	// Suppressing a player message on the host prevents delivery to everyone. Only a solo host can do so.
	// Dedicated servers always pass messages through.
	public static bool ShouldSuppress( bool isHost, bool isDedicated, bool noSender, bool hasOtherPlayers, bool windowReady, bool replaceDefaultChat )
	{
		return windowReady && replaceDefaultChat && !isDedicated && ( !isHost || noSender || !hasOtherPlayers );
	}

	// Keep the original link visible while idle or after a download failure.
	public static string HiddenLink( GenturyChatMessage m, bool showImages, bool autoLoad )
	{
		if ( m == null ) return "";
		if ( string.IsNullOrEmpty( m.ImageUrl ) ) return "";
		if ( m.ImageState == 4 ) return m.ImageUrl;
		if ( !showImages || m.ImageHidden || m.ImageState == 3 ) return "";
		if ( m.ImageState == 0 && !autoLoad && !m.ImageRequested ) return "";
		return m.ImageUrl;
	}

	// Translate built-in English join and leave notices for Spanish-speaking players.
	public static string TranslateNotice( string text, string language )
	{
		if ( text == null ) return "";
		if ( language != "es" || !text.StartsWith( Wave, StringComparison.Ordinal ) ) return text;
		if ( text.EndsWith( Joined, StringComparison.Ordinal ) && text.Length > Wave.Length + Joined.Length )
			return Wave + text.Substring( Wave.Length, text.Length - Wave.Length - Joined.Length ) + GenturyChatSpanish.JoinedSuffix;
		if ( text.EndsWith( Left, StringComparison.Ordinal ) && text.Length > Wave.Length + Left.Length )
			return Wave + text.Substring( Wave.Length, text.Length - Wave.Length - Left.Length ) + GenturyChatSpanish.LeftSuffix;
		return text;
	}

	// Decide whether to consume the normal chat key and open this window.
	public static bool ShouldHandleChatKey( bool pressed, bool windowReady, bool isOpen, bool replaceDefaultChat, bool failed, bool pauseMenuOpen )
	{
		return pressed && windowReady && !isOpen && replaceDefaultChat && !failed && !pauseMenuOpen;
	}

	// Use the alternate key only when both chats are enabled.
	public static bool ShouldOpenWithAlternateKey( bool released, bool windowReady, bool isOpen, bool replaceDefaultChat, bool failed, bool pauseMenuOpen )
	{
		return released && windowReady && !isOpen && !replaceDefaultChat && !failed && !pauseMenuOpen;
	}

	// A dedicated session also reports true on connected clients. Only the host process runs without a local
	// player or display.
	public static bool IsDedicatedServer( bool dedicatedSession, bool isHost )
	{
		return dedicatedSession && isHost;
	}
}
