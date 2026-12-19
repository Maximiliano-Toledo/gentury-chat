// gentury-chat: emojis con nombre en castellano y en inglés, buscador, atajos :nombre: y recientes.
// La tabla es propia (la del motor no está al alcance de un script) y tiene solo emojis de un carácter.
public sealed class GenturyChatEmoji
{
	public string Signo;
	public string Grupo;
	public string Es;
	public string En;
	// Todos los nombres entre espacios, para buscar rápido.
	public string Clave;
}

public static class GenturyChatEmojis
{
	// Se llenan juntas la primera vez que se piden. Una recarga de scripts con cambios de estructura puede
	// traer la lista llena y el diccionario vacío (medido): si falta alguna, se rehacen las dos.
	private static readonly List<GenturyChatEmoji> Lista = new List<GenturyChatEmoji>();
	private static readonly Dictionary<string, string> PorNombre = new Dictionary<string, string>();

	public static List<GenturyChatEmoji> Todos()
	{
		if ( Lista.Count > 0 && PorNombre.Count > 0 ) return Lista;
		Lista.Clear();
		PorNombre.Clear();
		string[] filas = GenturyChatEmojisTabla.Filas;
		for ( int i = 0; i < filas.Length; i++ )
		{
			string[] partes = filas[i].Split( '|' );
			if ( partes.Length != 4 ) continue;
			GenturyChatEmoji e = new GenturyChatEmoji();
			e.Signo = partes[0];
			e.Grupo = partes[1];
			e.Es = partes[2];
			e.En = partes[3];
			e.Clave = " " + e.Es + " " + e.En + " ";
			Lista.Add( e );
			string[] nombres = ( e.Es + " " + e.En ).Split( ' ' );
			for ( int j = 0; j < nombres.Length; j++ )
			{
				if ( nombres[j].Length > 0 ) PorNombre[nombres[j]] = e.Signo;
			}
		}
		return Lista;
	}

	// El nombre principal de un emoji en un idioma: el que se muestra como :nombre:.
	public static string Nombre( GenturyChatEmoji e, string idioma )
	{
		string lista = idioma == "es" ? e.Es : e.En;
		int espacio = lista.IndexOf( ' ' );
		return espacio < 0 ? lista : lista.Substring( 0, espacio );
	}

	// Minúsculas y sin tildes ni diéresis; la ñ queda n.
	public static string SinAcentos( string texto )
	{
		if ( string.IsNullOrEmpty( texto ) ) return "";
		string minusculas = texto.ToLowerInvariant();
		StringBuilder sb = new StringBuilder();
		for ( int i = 0; i < minusculas.Length; i++ )
		{
			char c = minusculas[i];
			switch ( c )
			{
				case 'á': sb.Append( 'a' ); break;
				case 'é': sb.Append( 'e' ); break;
				case 'í': sb.Append( 'i' ); break;
				case 'ó': sb.Append( 'o' ); break;
				case 'ú': sb.Append( 'u' ); break;
				case 'ü': sb.Append( 'u' ); break;
				case 'ñ': sb.Append( 'n' ); break;
				default: sb.Append( c ); break;
			}
		}
		return sb.ToString();
	}

	// Primero los que tienen un nombre que empieza con la consulta, después los que la contienen.
	public static List<GenturyChatEmoji> Buscar( string consulta, int tope )
	{
		List<GenturyChatEmoji> todos = Todos();
		List<GenturyChatEmoji> salida = new List<GenturyChatEmoji>();
		string buscado = SinAcentos( consulta ).Trim().Replace( ' ', '_' ).Replace( ":", "" );
		if ( buscado.Length == 0 )
		{
			for ( int i = 0; i < todos.Count && salida.Count < tope; i++ ) salida.Add( todos[i] );
			return salida;
		}
		string alPrincipio = " " + buscado;
		for ( int i = 0; i < todos.Count && salida.Count < tope; i++ )
		{
			if ( todos[i].Clave.Contains( alPrincipio ) ) salida.Add( todos[i] );
		}
		for ( int i = 0; i < todos.Count && salida.Count < tope; i++ )
		{
			if ( todos[i].Clave.Contains( buscado ) && !todos[i].Clave.Contains( alPrincipio ) ) salida.Add( todos[i] );
		}
		return salida;
	}

	public static string Signo( string nombre )
	{
		if ( string.IsNullOrEmpty( nombre ) ) return "";
		Todos();
		string signo;
		if ( PorNombre.TryGetValue( nombre.ToLowerInvariant(), out signo ) ) return signo;
		return "";
	}

	private static bool DeNombre( char c )
	{
		return ( c >= 'a' && c <= 'z' ) || ( c >= 'A' && c <= 'Z' ) || ( c >= '0' && c <= '9' ) || c == '_';
	}

	// Cada :nombre: conocido pasa a su signo; lo demás queda igual.
	public static string Reemplazar( string texto )
	{
		if ( string.IsNullOrEmpty( texto ) ) return "";
		if ( texto.IndexOf( ':' ) < 0 ) return texto;
		StringBuilder sb = new StringBuilder();
		int i = 0;
		while ( i < texto.Length )
		{
			if ( texto[i] != ':' )
			{
				sb.Append( texto[i] );
				i++;
				continue;
			}
			int j = i + 1;
			while ( j < texto.Length && DeNombre( texto[j] ) ) j++;
			string signo = "";
			if ( j < texto.Length && texto[j] == ':' && j > i + 1 ) signo = Signo( texto.Substring( i + 1, j - i - 1 ) );
			if ( signo.Length > 0 )
			{
				sb.Append( signo );
				i = j + 1;
				continue;
			}
			// No era un atajo: se copia hasta el próximo «:», que puede abrir otro.
			sb.Append( texto.Substring( i, j - i ) );
			i = j;
		}
		return sb.ToString();
	}

	// Si justo antes del cursor hay «:» y dos o más letras, y ese «:» abre palabra, devuelve esas letras.
	public static string AtajoAbierto( string texto, int cursor )
	{
		if ( string.IsNullOrEmpty( texto ) || cursor < 3 || cursor > texto.Length ) return "";
		int i = cursor;
		while ( i > 0 && DeNombre( texto[i - 1] ) ) i--;
		if ( cursor - i < 2 || i == 0 || texto[i - 1] != ':' ) return "";
		if ( i >= 2 && !char.IsWhiteSpace( texto[i - 2] ) ) return "";
		return texto.Substring( i, cursor - i );
	}

	// Cambia el atajo abierto (con su «:») por el signo. El cursor nuevo es resultado.Length - ( texto.Length - cursor ).
	public static string Completar( string texto, int cursor, string signo )
	{
		string atajo = AtajoAbierto( texto, cursor );
		if ( atajo.Length == 0 ) return texto ?? "";
		int inicio = cursor - atajo.Length - 1;
		return texto.Substring( 0, inicio ) + signo + texto.Substring( cursor );
	}

	// La lista de recientes con el signo adelante, sin repetir y con tope.
	public static string Reciente( string recientes, string signo, int tope )
	{
		List<string> salida = new List<string>();
		if ( !string.IsNullOrEmpty( signo ) ) salida.Add( signo );
		if ( !string.IsNullOrEmpty( recientes ) )
		{
			string[] partes = recientes.Split( ' ' );
			for ( int i = 0; i < partes.Length && salida.Count < tope; i++ )
			{
				if ( partes[i].Length > 0 && !salida.Contains( partes[i] ) ) salida.Add( partes[i] );
			}
		}
		return string.Join( " ", salida );
	}
}
