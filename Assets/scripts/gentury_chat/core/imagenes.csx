// gentury-chat: qué dirección de imagen se puede pedir y qué imagen cargada se puede mostrar.
// Se valida la dirección antes de cargar y los píxeles después de decodificar.
public static class GenturyChatImagenes
{
	// Solo estas fuentes se descargan sin intervención. Las demás ofrecen «Ver».
	private static readonly string[] Automaticos = { "i.imgur.com", "cdn.discordapp.com", "media.discordapp.net",
		"media.tenor.com", "i.giphy.com", "media.giphy.com", "upload.wikimedia.org" };
	public const int MaxLado = 4096;
	// Cuántas imágenes se cargan a la vez; las demás esperan su turno.
	public const int MaxCargas = 3;

	// El .gif (y un .webp animado) se anima solo: el motor avanza sus cuadros en cada vuelta y la interfaz lo repinta.
	private static readonly string[] Permitidas = { ".png", ".jpg", ".jpeg", ".webp", ".gif" };

	private static bool LetraAscii( char c )
	{
		return c >= 'a' && c <= 'z';
	}

	// Un nombre de sitio en minúsculas: letras ASCII, dígitos, guion y punto; al menos un punto;
	// ninguna parte vacía ni con guion en el borde; solo letras en la última parte (deja afuera las IP).
	public static bool NombreDeSitio( string nombre )
	{
		if ( nombre.Length < 3 || nombre.Length > 100 ) return false;
		string[] partes = nombre.Split( '.' );
		if ( partes.Length < 2 ) return false;
		for ( int i = 0; i < partes.Length; i++ )
		{
			string parte = partes[i];
			if ( parte.Length == 0 || parte.Length > 63 || parte[0] == '-' || parte[parte.Length - 1] == '-' ) return false;
			for ( int j = 0; j < parte.Length; j++ )
			{
				char c = parte[j];
				if ( !LetraAscii( c ) && !( c >= '0' && c <= '9' ) && c != '-' ) return false;
			}
		}
		string ultima = partes[partes.Length - 1];
		if ( ultima.Length < 2 || ultima == "localhost" || ultima == "local" || ultima == "internal" || ultima == "lan" || ultima == "home" || ultima == "arpa" ) return false;
		for ( int i = 0; i < ultima.Length; i++ )
		{
			if ( !LetraAscii( ultima[i] ) ) return false;
		}
		return true;
	}

	public static bool Automatica( string url )
	{
		if ( EsPaginaTenor( url ) || EsPaginaKlipy( url ) || MedioKlipy( url ) ) return true;
		string sitio = Sitio( url );
		for ( int i = 0; i < Automaticos.Length; i++ )
		{
			if ( sitio == Automaticos[i] ) return true;
		}
		return false;
	}

	private static bool EmpiezaConHttps( string url )
	{
		return url != null && url.Length >= 8 && url.Substring( 0, 8 ).ToLowerInvariant() == "https://";
	}

	// Lo que hay entre «https://» y la primera barra, tal cual vino; null si no hay barra.
	private static string SitioCrudo( string url )
	{
		int barra = url.IndexOf( '/', 8 );
		if ( barra < 0 ) return null;
		return url.Substring( 8, barra - 8 );
	}

	// El nombre del sitio en minúsculas, o "" si la forma no es «https», dos puntos, dos barras, sitio, barra y algo más.
	public static string Sitio( string url )
	{
		if ( !EmpiezaConHttps( url ) ) return "";
		string crudo = SitioCrudo( url );
		if ( crudo == null ) return "";
		string nombre = crudo.ToLowerInvariant();
		for ( int i = 0; i < nombre.Length; i++ )
		{
			char c = nombre[i];
			if ( !LetraAscii( c ) && !( c >= '0' && c <= '9' ) && c != '-' && c != '.' ) return "";
		}
		return nombre;
	}

	// La ruta en minúsculas, sin consulta ni ancla; "" si no hay.
	private static string Ruta( string url )
	{
		if ( string.IsNullOrEmpty( url ) ) return "";
		int esquema = url.IndexOf( "://" );
		if ( esquema < 0 ) return "";
		int barra = url.IndexOf( '/', esquema + 3 );
		if ( barra < 0 ) return "";
		int fin = url.Length;
		int consulta = url.IndexOf( '?', barra );
		if ( consulta >= 0 && consulta < fin ) fin = consulta;
		int ancla = url.IndexOf( '#', barra );
		if ( ancla >= 0 && ancla < fin ) fin = ancla;
		return url.Substring( barra, fin - barra ).ToLowerInvariant();
	}

	private static bool TerminaEn( string ruta, string[] extensiones )
	{
		for ( int i = 0; i < extensiones.Length; i++ )
		{
			if ( ruta.Length > extensiones[i].Length + 1 && ruta.EndsWith( extensiones[i], StringComparison.Ordinal ) ) return true;
		}
		return false;
	}

	public static bool Valida( string url )
	{
		if ( !EmpiezaConHttps( url ) ) return false;
		for ( int i = 0; i < url.Length; i++ )
		{
			int n = (int)url[i];
			if ( n <= 0x20 || n >= 0x7F || n == 0x5C ) return false;
		}
		return NombreDeSitio( Sitio( url ) ) && TerminaEn( Ruta( url ), Permitidas );
	}

	// Solo páginas de un GIF individual. Nunca se usa el HTML como textura ni se reemplaza
	// la URL del mensaje (es la que se copia, se abre y se usa para moderar).
	public static bool EsPaginaTenor( string url )
	{
		if ( Sitio( url ) != "tenor.com" || !GenturyChatEnlaces.Abrible( url ) ) return false;
		return System.Text.RegularExpressions.Regex.IsMatch( Ruta( url ), "^/view/([a-z0-9_'-]|%27|%[89a-f][a-f0-9])+-[0-9]+/?$" );
	}

	public static bool Admite( string url )
	{
		return Valida( url ) || EsPaginaTenor( url ) || EsPaginaKlipy( url );
	}

	public static bool EsPaginaKlipy( string url )
	{
		return Sitio( url ) == "klipy.com" && GenturyChatEnlaces.Abrible( url )
			&& System.Text.RegularExpressions.Regex.IsMatch( Ruta( url ), "^/gifs/[a-z0-9][a-z0-9_-]*/?$" );
	}

	private static bool MedioKlipy( string url )
	{
		string sitio = Sitio( url );
		return ( sitio == "static.klipy.com" || sitio == "static1.klipy.com" )
			&& Valida( url ) && GenturyChatEnlaces.Abrible( url )
			&& System.Text.RegularExpressions.Regex.IsMatch( Ruta( url ), "^/ii/[a-z0-9_-]+(/[a-z0-9_-]+)*\\.gif$" );
	}

	// Klipy no codifica el identificador del archivo en el título de la página.
	// Las rutas inventadas devuelven un GIF de error con HTTP 200.
	public static string BuscarKlipy( string pagina, string catalogo )
	{
		if ( !EsPaginaKlipy( pagina ) || string.IsNullOrEmpty( catalogo ) ) return "";
		string ruta = Ruta( pagina ).TrimEnd( '/' );
		foreach ( string linea in catalogo.Split( '\n' ) )
		{
			int corte = linea.IndexOf( ' ' );
			if ( corte <= 0 ) continue;
			string clave = linea.Substring( 0, corte );
			if ( !EsPaginaKlipy( clave ) || Ruta( clave ).TrimEnd( '/' ) != ruta ) continue;
			string gif = linea.Substring( corte + 1 ).Trim();
			if ( MedioKlipy( gif ) ) return gif;
		}
		return "";
	}

	// En los enlaces modernos de Tenor, la clave del GIF es el ID en 8 bytes
	// (primero el más significativo) seguido del código de formato 2 en 4 bytes.
	// Los ID cortos antiguos necesitan los metadatos de la página.
	public static string MedioDePaginaTenor( string url )
	{
		if ( !EsPaginaTenor( url ) ) return "";
		string ruta = Ruta( url ).TrimEnd( '/' );
		string numero = ruta.Substring( ruta.LastIndexOf( '-' ) + 1 );
		ulong id;
		if ( !ulong.TryParse( numero, out id ) || id <= 4294967295UL ) return "";
		byte[] datos = new byte[12];
		for ( int i = 7; i >= 0; i-- )
		{
			datos[i] = (byte)( id % 256UL );
			id = id / 256UL;
		}
		datos[11] = 2;
		string clave = Convert.ToBase64String( datos ).Replace( '+', '-' ).Replace( '/', '_' );
		return "https://media.tenor.com/" + clave + "/tenor.gif";
	}

	private static bool MedioTenor( string sitio )
	{
		return sitio == "media.tenor.com" || sitio == "media1.tenor.com" || sitio == "c.tenor.com";
	}

	public const int MaxBytesPagina = 512 * 1024;

	public static string GifTenor( string html )
	{
		return GifDePagina( html, false );
	}

	public static string GifKlipy( string html )
	{
		return GifDePagina( html, true );
	}

	private static string GifDePagina( string html, bool klipy )
	{
		if ( string.IsNullOrEmpty( html ) || html.Length > MaxBytesPagina ) return "";
		foreach ( System.Text.RegularExpressions.Match meta in System.Text.RegularExpressions.Regex.Matches( html, "(?i)<meta\\s[^<>]{1,2048}>" ) )
		{
			if ( !System.Text.RegularExpressions.Regex.IsMatch( meta.Value, "(?i)\\sproperty\\s*=\\s*['\"]og:image['\"]" ) ) continue;
			System.Text.RegularExpressions.Match contenido = System.Text.RegularExpressions.Regex.Match( meta.Value, "(?i)\\scontent\\s*=\\s*['\"]([^'\"<>]+)['\"]" );
			if ( !contenido.Success ) continue;
			string url = System.Net.WebUtility.HtmlDecode( contenido.Groups[1].Value );
			if ( klipy )
			{
				if ( MedioKlipy( url ) ) return url;
				continue;
			}
			if ( MedioTenor( Sitio( url ) ) && Valida( url ) && GenturyChatEnlaces.Abrible( url )
				&& Ruta( url ).EndsWith( ".gif", StringComparison.Ordinal ) ) return url;
		}
		return "";
	}

	// El primer enlace de imagen válido, aunque antes haya otros enlaces.
	public static string Primera( string texto )
	{
		foreach ( GenturyChatTramo tramo in GenturyChatEnlaces.Partir( texto ) )
		{
			if ( tramo.EsEnlace && Admite( tramo.Texto ) ) return tramo.Texto;
		}
		return "";
	}

	// La textura web puede quedar en 1 × 1 aunque IsLoaded sea verdadero.
	// No dice si faltaron bytes, falló la conexión o no se pudo decodificar.
	public static string MotivoCarga( bool error, int ancho, int alto, int maxLado )
	{
		if ( ancho > maxLado || alto > maxLado ) return "grande";
		if ( error || ancho <= 1 || alto <= 1 ) return "error";
		return "";
	}

	// Un único segundo intento sobre la misma URL. No amplía la lista de carga automática.
	public static bool AdmiteReintento( string url )
	{
		if ( !Valida( url ) ) return false;
		string sitio = Sitio( url );
		return sitio == "i.imgur.com" || MedioTenor( sitio )
			|| sitio == "i.giphy.com" || sitio == "media.giphy.com" || sitio == "media0.giphy.com"
			|| sitio == "media1.giphy.com" || sitio == "media2.giphy.com" || sitio == "media3.giphy.com" || sitio == "media4.giphy.com";
	}

	// La extensión del archivo en memoria viene de los bytes. Un CDN puede negociar otro formato
	// o devolver una página HTML con estado 200.
	public static string Formato( byte[] datos )
	{
		if ( datos == null || datos.Length < 12 ) return "";
		if ( datos[0] == 255 && datos[1] == 216 && datos[2] == 255 ) return ".jpg";
		if ( datos[0] == 137 && datos[1] == 'P' && datos[2] == 'N' && datos[3] == 'G'
			&& datos[4] == 13 && datos[5] == 10 && datos[6] == 26 && datos[7] == 10 ) return ".png";
		if ( datos[0] == 'G' && datos[1] == 'I' && datos[2] == 'F' && datos[3] == '8'
			&& ( datos[4] == '7' || datos[4] == '9' ) && datos[5] == 'a' ) return ".gif";
		if ( datos[0] == 'R' && datos[1] == 'I' && datos[2] == 'F' && datos[3] == 'F'
			&& datos[8] == 'W' && datos[9] == 'E' && datos[10] == 'B' && datos[11] == 'P' ) return ".webp";
		return "";
	}

	public const int MaxBytesReintento = 16 * 1024 * 1024;

	public static async System.Threading.Tasks.Task<byte[]> Leer( System.IO.Stream origen, int limite, System.Threading.CancellationToken token )
	{
		System.IO.MemoryStream datos = new System.IO.MemoryStream();
		byte[] bloque = new byte[65536];
		while ( true )
		{
			int cantidad = await origen.ReadAsync( bloque, 0, bloque.Length, token );
			if ( cantidad == 0 ) return datos.ToArray();
			if ( datos.Length + cantidad > limite ) return null;
			datos.Write( bloque, 0, cantidad );
		}
	}
}
