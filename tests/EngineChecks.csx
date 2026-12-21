// Run alongside the addon scripts in s&box. No downloads or messages are sent.
// The .NET checks alone cannot detect members missing from Game.Scripting.
GenturyChatEngineChecks.Run();

public static class GenturyChatEngineChecks
{
	public static void Run()
	{
		foreach ( string id in GenturyChatTheme.Ids )
		{
			string sheet = GenturyChatStyles.ForTheme( GenturyChatTheme.Preset( id ) );
			if ( System.Text.RegularExpressions.Regex.IsMatch( sheet, @"\{[a-z0-9_]+\}" ) )
				throw new Exception( "Unresolved style token in theme " + id );
		}
		string page = "https://tenor.com/view/cat-looking-eyes-emoji-let%27s-take-a-look-gif-16800462008013598153";
		string gif = "https://media1.tenor.com/m/6Sc7LwIYrckAAAAC/cat-looking.gif";
		string text = "look " + page;
		GenturyChatHistory history = new GenturyChatHistory( 50 );
		GenturyChatMessage m = history.AddMessage( 0, "Test", "1", text, "18:35" );
		if ( m.Text != text || m.ImageUrl != page || !m.ShouldAutoLoad( new GenturyChatPreferences() ) )
			throw new Exception( "Tenor history entry" );
		if ( GenturyChatImages.MediaFromTenorPage( page ) != "https://media.tenor.com/6Sc7LwIYrckAAAAC/tenor.gif" )
			throw new Exception( "Tenor media ID" );
		string legacy = "https://tenor.com/view/stickman-hat-dance-cool-gif-14264981";
		if ( GenturyChatImages.TenorMedia( legacy + "/?ref=share" ) != legacy + ".gif" )
			throw new Exception( "Tenor legacy redirect" );
		if ( GenturyChatImages.TenorGif( "<meta property='og:image' content='" + gif + "'>" ) != gif )
			throw new Exception( "Tenor metadata" );
		if ( GenturyChatLinks.CanOpen( "https://user@example.org" ) || GenturyChatLinks.CanOpen( "https://example.org/%xx" ) )
			throw new Exception( "Invalid link accepted" );
		if ( GenturyChatImages.First( "https://example.org " + gif ) != gif )
			throw new Exception( "Direct GIF" );
		string klipy = "https://klipy.com/gifs/hishi-akebono-beko-pegasus";
		string catalog = FileSystem.Mounted.ReadAllText( "gentury_chat/klipy.txt" );
		if ( GenturyChatImages.First( klipy ) != klipy ||
			GenturyChatImages.FindKlipyGif( klipy, catalog ) != "https://static.klipy.com/ii/4493325008d34b7bf8cd6813cd5c1619/20/1a/nGoVX9UiiID3GQo8.gif" )
			throw new Exception( "Klipy page or missing catalog" );
		GenturyChatIntegrations.ResolvePrefix( null, m );
		if ( m.Prefix != "" ) throw new Exception( "No SUPERUSER host" );
		m.SetPrefix( "[wave]VIP[/]", "#bc891a" );
		var author = new Sandbox.UI.Panel();
		try
		{
			bool available = Game.TypeLibrary.GetType( "SBStyledText" ) != null;
			if ( GenturyChatIntegrations.RenderPrefix( author, m ) != available ||
				author.ChildrenCount != ( available ? 1 : 0 ) )
				throw new Exception( "Optional SUPERUSER prefix renderer" );
			if ( available && author.GetChild( 0 ).ChildrenCount == 0 )
				throw new Exception( "Missing SUPERUSER glyphs" );
		}
		finally
		{
			author.Delete( true );
		}
		Log.Info( "gentury-chat engine checks passed" );
	}
}
