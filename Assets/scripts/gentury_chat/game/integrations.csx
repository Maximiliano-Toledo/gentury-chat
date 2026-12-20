// Keep references to optional game and addon types inside private method bodies. The script runtime can fail
// before a method starts if a type is missing, so each public caller catches errors around the entire call.
public static class GenturyChatIntegrations
{
	// SUPERUSER resolves personal and rank prefixes on the host. Read only the public player tag.
	public static void ResolvePrefix( Scene scene, GenturyChatMessage m )
	{
		if ( m.Type != 0 || string.IsNullOrEmpty( m.SteamId ) || m.SteamId == "0" ) return;
		try
		{
			if ( Game.TypeLibrary.GetType( "SuperuserHost" ) != null ) ReadSuperuserPrefix( scene, m );
		}
		catch ( Exception )
		{
			// Keep showing messages while the addon is unavailable or its data is incomplete.
		}
	}

	private static void ReadSuperuserPrefix( Scene scene, GenturyChatMessage m )
	{
		var host = SuperuserHost.Find( scene );
		if ( host == null ) return;
		var tags = host.PlayerTags;
		tags.Read( host.Ranks );
		// Pass false to select the public tag instead of the scoreboard override.
		m.SetPrefix( tags.Source( m.SteamId, false ), tags.Ink( m.SteamId ) );
	}

	public static bool RenderPrefix( Sandbox.UI.Panel author, GenturyChatMessage m )
	{
		if ( string.IsNullOrEmpty( m.Prefix ) ) return false;
		try
		{
			return Game.TypeLibrary.GetType( "SBStyledText" ) != null && RenderSuperuserPrefix( author, m );
		}
		catch ( Exception )
		{
			return false;
		}
	}

	private static bool RenderSuperuserPrefix( Sandbox.UI.Panel author, GenturyChatMessage m )
	{
		var label = author.AddChild( new SBStyledText() );
		label.AddClass( "genturychat-prefix" );
		label.Show( m.Prefix, m.PrefixColor );
		return !label.HasClass( "sb-style-empty" );
	}

	public static bool IsAdmin( Connection c )
	{
		if ( c == null ) return false;
		try
		{
			return IsGameAdmin( c );
		}
		catch ( Exception )
		{
			return c.IsHost;
		}
	}

	private static bool IsGameAdmin( Connection c )
	{
		return Permissions.Has( c, Permissions.Admin );
	}

	// Use the base game's Copy action. Return false to prompt for Ctrl+C when that action is unavailable.
	public static bool CopyToClipboard( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return false;
		try
		{
			return CopyViaGame( text );
		}
		catch ( Exception )
		{
			return false;
		}
	}

	private static bool CopyViaGame( string text )
	{
		Sandbox.UI.Menu menu = new Sandbox.UI.Menu();
		bool copied = false;
		try
		{
			SpawnlistItem item = new SpawnlistItem();
			item.Ident = text;
			SpawnlistData.PopulateContextMenu( menu, null, item, null, false );
			Sandbox.UI.Menu copyOption = menu.FindOption( "#spawnmenu.copy" );
			if ( copyOption != null && copyOption.Clicked != null )
			{
				copyOption.Clicked.Invoke();
				copied = true;
			}
		}
		finally
		{
			menu.Delete( true );
		}
		return copied;
	}

	// Language codes can include region suffixes such as es-AR.
	public static string DetectedLanguage()
	{
		try
		{
			return Game.Language.SelectedCode;
		}
		catch ( Exception )
		{
			return "en";
		}
	}
}
