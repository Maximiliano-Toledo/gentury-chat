// Run alongside the addon scripts in s&box. No downloads or messages are sent.
// The .NET checks alone cannot detect members missing from Game.Scripting.
GenturyChatEngineChecks.Probar();

public static class GenturyChatEngineChecks
{
	public static void Probar()
	{
		string pagina = "https://tenor.com/view/cat-looking-eyes-emoji-let%27s-take-a-look-gif-16800462008013598153";
		string gif = "https://media1.tenor.com/m/6Sc7LwIYrckAAAAC/cat-looking.gif";
		string texto = "mirá " + pagina;
		GenturyChatHistorial historial = new GenturyChatHistorial( 50 );
		GenturyChatMensaje m = historial.Agregar( 0, "Test", "1", texto, "18:35" );
		if ( m.Texto != texto || m.Imagen != pagina || !m.Automatica( new GenturyChatPreferencias() ) )
			throw new Exception( "Tenor history entry" );
		if ( GenturyChatImagenes.MedioDePaginaTenor( pagina ) != "https://media.tenor.com/6Sc7LwIYrckAAAAC/tenor.gif" )
			throw new Exception( "Tenor media ID" );
		if ( GenturyChatImagenes.GifTenor( "<meta property='og:image' content='" + gif + "'>" ) != gif )
			throw new Exception( "Tenor metadata" );
		if ( GenturyChatEnlaces.Abrible( "https://user@example.org" ) || GenturyChatEnlaces.Abrible( "https://example.org/%xx" ) )
			throw new Exception( "Invalid link accepted" );
		if ( GenturyChatImagenes.Primera( "https://example.org " + gif ) != gif )
			throw new Exception( "Direct GIF" );
		string klipy = "https://klipy.com/gifs/hishi-akebono-beko-pegasus";
		string catalogo = FileSystem.Mounted.ReadAllText( "gentury_chat/klipy.txt" );
		if ( GenturyChatImagenes.Primera( klipy ) != klipy ||
			GenturyChatImagenes.BuscarKlipy( klipy, catalogo ) != "https://static.klipy.com/ii/4493325008d34b7bf8cd6813cd5c1619/20/1a/nGoVX9UiiID3GQo8.gif" )
			throw new Exception( "Klipy page or missing catalog" );
		GenturyChatPuentes.ConsultarPrefijo( null, m );
		if ( m.Prefijo != "" ) throw new Exception( "No SUPERUSER host" );
		m.PonerPrefijo( "[wave]VIP[/]", "#bc891a" );
		var autor = new Sandbox.UI.Panel();
		try
		{
			bool disponible = Game.TypeLibrary.GetType( "SBStyledText" ) != null;
			if ( GenturyChatPuentes.DibujarPrefijo( autor, m ) != disponible ||
				autor.ChildrenCount != ( disponible ? 1 : 0 ) )
				throw new Exception( "Optional SUPERUSER prefix renderer" );
			if ( disponible && autor.GetChild( 0 ).ChildrenCount == 0 )
				throw new Exception( "Missing SUPERUSER glyphs" );
		}
		finally
		{
			autor.Delete( true );
		}
		Log.Info( "gentury-chat engine checks passed" );
	}
}
