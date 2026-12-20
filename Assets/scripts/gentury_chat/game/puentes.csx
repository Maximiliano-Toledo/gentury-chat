// gentury-chat: puentes con el juego base y addons opcionales.
// Es el único archivo que nombra tipos de afuera del motor, y solo dentro de cuerpos de métodos: si una
// actualización los cambia, el addon carga igual y cada puente contesta algo sensato.
// Cada puente son dos métodos: el privado nombra esos tipos y el público lo llama dentro de try/catch
// (un tipo que falta hace fallar la llamada entera, antes del try del propio método).
public static class GenturyChatPuentes
{
	// SUPERUSER resuelve el prefijo personal o del rango en el servidor. Solo usamos su etiqueta pública.
	public static void ConsultarPrefijo( Scene escena, GenturyChatMensaje m )
	{
		if ( m.Tipo != 0 || string.IsNullOrEmpty( m.SteamId ) || m.SteamId == "0" ) return;
		try
		{
			if ( Game.TypeLibrary.GetType( "SuperuserHost" ) != null ) LeerPrefijoSuperuser( escena, m );
		}
		catch ( Exception )
		{
			// Si el addon cambia o todavía no hay datos, igual se muestra el mensaje.
		}
	}

	private static void LeerPrefijoSuperuser( Scene escena, GenturyChatMensaje m )
	{
		var host = SuperuserHost.Find( escena );
		if ( host == null ) return;
		var tags = host.PlayerTags;
		tags.Read( host.Ranks );
		// false elige la etiqueta del jugador, sin la variante exclusiva del marcador.
		m.PonerPrefijo( tags.Source( m.SteamId, false ), tags.Ink( m.SteamId ) );
	}

	public static bool DibujarPrefijo( Sandbox.UI.Panel autor, GenturyChatMensaje m )
	{
		if ( string.IsNullOrEmpty( m.Prefijo ) ) return false;
		try
		{
			return Game.TypeLibrary.GetType( "SBStyledText" ) != null && DibujarPrefijoSuperuser( autor, m );
		}
		catch ( Exception )
		{
			return false;
		}
	}

	private static bool DibujarPrefijoSuperuser( Sandbox.UI.Panel autor, GenturyChatMensaje m )
	{
		var etiqueta = autor.AddChild( new SBStyledText() );
		etiqueta.AddClass( "genturychat-prefijo" );
		etiqueta.Show( m.Prefijo, m.ColorPrefijo );
		return !etiqueta.HasClass( "sb-style-empty" );
	}

	public static bool EsAdmin( Connection c )
	{
		if ( c == null ) return false;
		try
		{
			return EsAdminDelJuego( c );
		}
		catch ( Exception )
		{
			return c.IsHost;
		}
	}

	private static bool EsAdminDelJuego( Connection c )
	{
		return Permissions.Has( c, Permissions.Admin );
	}

	// Copia al portapapeles con una función pública del juego base: su menú de «Copiar» de las listas.
	// Falso ante cualquier falla: quien llama cae a «Apretá Ctrl+C».
	public static bool Copiar( string texto )
	{
		if ( string.IsNullOrEmpty( texto ) ) return false;
		try
		{
			return CopiarPorElJuego( texto );
		}
		catch ( Exception )
		{
			return false;
		}
	}

	private static bool CopiarPorElJuego( string texto )
	{
		Sandbox.UI.Menu menu = new Sandbox.UI.Menu();
		bool copiado = false;
		try
		{
			SpawnlistItem item = new SpawnlistItem();
			item.Ident = texto;
			SpawnlistData.PopulateContextMenu( menu, null, item, null, false );
			Sandbox.UI.Menu copiar = menu.FindOption( "#spawnmenu.copy" );
			if ( copiar != null && copiar.Clicked != null )
			{
				copiar.Clicked.Invoke();
				copiado = true;
			}
		}
		finally
		{
			menu.Delete( true );
		}
		return copiado;
	}

	// El código de idioma admite variantes regionales como es-AR.
	public static string IdiomaDetectado()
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
