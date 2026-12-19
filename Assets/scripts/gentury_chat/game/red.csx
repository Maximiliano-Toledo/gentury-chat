// gentury-chat: lo que viaja por la red. Vive en un objeto de red que crea el anfitrión.
// Los ajustes llegan a quien entra tarde por la cadena sincronizada; lo demás son pedidos al anfitrión
// (que valida todo) y avisos del anfitrión a los jugadores.
public sealed class GenturyChatRed : Component
{
	[Sync( SyncFlags.FromHost )] public string Ajustes { get; set; }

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
	public void PedirAjustes( string valores )
	{
		try
		{
			GenturyChatSistema sistema = Sistema();
			if ( sistema != null ) sistema.AplicarAjustes( Rpc.Caller ?? Connection.Local, valores );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: pedido de ajustes: " + e.Message );
		}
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
	public void Concesion( string steamId, string url, int imagenNumero )
	{
		try
		{
			if ( !DelAnfitrion() ) return;
			GenturyChatSistema sistema = Sistema();
			if ( sistema != null ) sistema.AlConceder( steamId, url, imagenNumero );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: concesión de imagen: " + e.Message );
		}
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Rechazo( string motivo, string url )
	{
		try
		{
			if ( !DelAnfitrion() ) return;
			GenturyChatSistema sistema = Sistema();
			if ( sistema != null ) sistema.AlRechazar( motivo, url );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: rechazo de imagen: " + e.Message );
		}
	}

	// El mensaje de ese jugador se queda sin imagen: quien la esperaba vuelve a mostrar el enlace.
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void SinImagen( string steamId, string url )
	{
		try
		{
			if ( !DelAnfitrion() ) return;
			GenturyChatSistema sistema = Sistema();
			if ( sistema != null ) sistema.AlNegar( steamId, url );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: imagen no concedida: " + e.Message );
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
