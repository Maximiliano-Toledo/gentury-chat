// gentury-chat: guardado. En el servidor van los ajustes; en la máquina de cada jugador, sus preferencias.
public static class GenturyChatArchivos
{
	public const string Carpeta = "gentury_chat";

	// El texto de un archivo del addon, o null si no está o no se pudo leer.
	public static string Leer( string nombre )
	{
		try
		{
			string ruta = Carpeta + "/" + nombre;
			if ( !FileSystem.Data.FileExists( ruta ) ) return null;
			return FileSystem.Data.ReadAllText( ruta );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: no se pudo leer " + nombre + ": " + e.Message );
			return null;
		}
	}

	public static bool Guardar( string nombre, string texto )
	{
		try
		{
			FileSystem.Data.CreateDirectory( Carpeta );
			FileSystem.Data.WriteAllText( Carpeta + "/" + nombre, texto ?? "" );
			return true;
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: no se pudo guardar " + nombre + ": " + e.Message );
			return false;
		}
	}
}
