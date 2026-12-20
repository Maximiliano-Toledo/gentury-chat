// Store each player's settings in the addon's local data directory.
public static class GenturyChatFiles
{
	public const string Folder = "gentury_chat";

	// Return null when the file is missing or unreadable.
	public static string Read( string name )
	{
		try
		{
			string path = Folder + "/" + name;
			if ( !FileSystem.Data.FileExists( path ) ) return null;
			return FileSystem.Data.ReadAllText( path );
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Failed to read " + name + ": " + e.Message );
			return null;
		}
	}

	public static bool Save( string name, string text )
	{
		try
		{
			FileSystem.Data.CreateDirectory( Folder );
			FileSystem.Data.WriteAllText( Folder + "/" + name, text ?? "" );
			return true;
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Failed to save " + name + ": " + e.Message );
			return false;
		}
	}
}
