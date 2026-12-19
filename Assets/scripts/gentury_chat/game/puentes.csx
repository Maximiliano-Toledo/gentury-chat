// gentury-chat: puentes con el juego base y con SUPERUSER.
// Es el único archivo que nombra tipos de afuera del motor, y solo dentro de cuerpos de métodos: si una
// actualización los cambia, el addon carga igual y cada puente contesta algo sensato.
// Cada puente son dos métodos: el privado nombra esos tipos y el público lo llama dentro de try/catch
// (un tipo que falta hace fallar la llamada entera, antes del try del propio método).
public static class GenturyChatPuentes
{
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

	// Los rangos de SUPERUSER de un jugador, en minúsculas y separados por coma. Sin SUPERUSER, "".
	public static string Rangos( Connection c )
	{
		if ( c == null ) return "";
		try
		{
			if ( TypeLibrary.GetType( "Superuser" ) == null ) return "";
			return RangosDeSuperuser( c ) ?? "";
		}
		catch ( Exception )
		{
			return "";
		}
	}

	private static string RangosDeSuperuser( Connection c )
	{
		List<string> rangos = Superuser.RanksOf( c );
		if ( rangos == null ) return "";
		return string.Join( ",", rangos ).ToLowerInvariant();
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

	// «es» o «en»: el idioma del juego no está al alcance de un script, así que se resuelven frases
	// del juego base y se comparan con su traducción al castellano.
	public static string IdiomaDetectado()
	{
		try
		{
			return IdiomaDelJuego();
		}
		catch ( Exception )
		{
			return "en";
		}
	}

	private static string IdiomaDelJuego()
	{
		if ( LocalizedText.Resolve( "#spawnmenu.tab.spawnlists" ) == "Listas de creación" ) return "es";
		if ( LocalizedText.Resolve( "#spawnmenu.spawnlist.new_button" ) == "Nueva lista de creación" ) return "es";
		string herramienta = LocalizedText.Resolve( "#asset.toolgun.description" );
		if ( herramienta == "Vaya herramienta estás hecho." || herramienta == "Eres toda una herramienta." ) return "es";
		return "en";
	}
}
