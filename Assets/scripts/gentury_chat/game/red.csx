// Identificadores de imágenes y moderación puntual. El chat y las preferencias no dependen de este objeto.
public sealed class GenturyChatRed : Component
{
	public static GenturyChatRed Buscar( Scene scene )
	{
		if ( scene == null ) return null;
		foreach ( GenturyChatRed red in scene.GetAllComponents<GenturyChatRed>() )
		{
			if ( red.IsValid() ) return red;
		}
		return null;
	}

	private GenturyChatSistema Sistema()
	{
		return Scene.GetSystem<GenturyChatSistema>();
	}

	// Un aviso solo vale si lo mandó el anfitrión.
	private static bool DelAnfitrion()
	{
		return Rpc.Caller == null || Rpc.Caller.IsHost;
	}

	[Rpc.Host]
	public void PedirQuitar( int imagenNumero )
	{
		try
		{
			GenturyChatSistema sistema = Sistema();
			if ( sistema != null ) sistema.AplicarQuitar( Rpc.Caller ?? Connection.Local, imagenNumero );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: pedido de quitar una imagen: " + e.Message );
		}
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Identificar( string steamId, string url, int imagenNumero )
	{
		try
		{
			if ( !DelAnfitrion() ) return;
			GenturyChatSistema sistema = Sistema();
			if ( sistema != null ) sistema.AlIdentificar( steamId, url, imagenNumero );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: identificación de imagen: " + e.Message );
		}
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Quitar( int imagenNumero )
	{
		try
		{
			if ( !DelAnfitrion() ) return;
			GenturyChatSistema sistema = Sistema();
			if ( sistema != null ) sistema.AlQuitar( imagenNumero );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: quitar una imagen: " + e.Message );
		}
	}
}
