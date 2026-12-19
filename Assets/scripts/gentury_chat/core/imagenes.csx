// gentury-chat: qué dirección de imagen se puede pedir y qué imagen cargada se puede mostrar.
// El motor no deja ver el peso ni el tipo antes de bajar: se valida la dirección antes y los píxeles después.
public static class GenturyChatImagenes
{
	public const string SitiosDeFabrica = "i.imgur.com,cdn.discordapp.com,media.discordapp.net,media.tenor.com,i.giphy.com";
	public const int MaxSitios = 12;
	// Cuántas imágenes se cargan a la vez; las demás esperan su turno.
	public const int MaxCargas = 3;

	// El .gif (y un .webp animado) se anima solo: el motor avanza sus cuadros en cada vuelta y la interfaz lo repinta.
	private static readonly string[] Permitidas = { ".png", ".jpg", ".jpeg", ".webp", ".gif" };
	private static readonly string[] DeImagen = { ".png", ".jpg", ".jpeg", ".webp", ".gif", ".svg", ".bmp", ".avif" };

	private static bool LetraAscii( char c )
	{
		return c >= 'a' && c <= 'z';
	}

	// Un nombre de sitio en minúsculas: letras ASCII, dígitos, guion y punto; al menos un punto;
	// ninguna parte vacía ni con guion en el borde; una letra en la última parte (deja afuera las IP).
	private static bool NombreDeSitio( string nombre )
	{
		if ( nombre.Length < 3 || nombre.Length > 100 ) return false;
		string[] partes = nombre.Split( '.' );
		if ( partes.Length < 2 ) return false;
		for ( int i = 0; i < partes.Length; i++ )
		{
			string parte = partes[i];
			if ( parte.Length == 0 || parte[0] == '-' || parte[parte.Length - 1] == '-' ) return false;
			for ( int j = 0; j < parte.Length; j++ )
			{
				char c = parte[j];
				if ( !LetraAscii( c ) && !( c >= '0' && c <= '9' ) && c != '-' ) return false;
			}
		}
		string ultima = partes[partes.Length - 1];
		for ( int i = 0; i < ultima.Length; i++ )
		{
			if ( LetraAscii( ultima[i] ) ) return true;
		}
		return false;
	}

	// La lista de sitios que escribió el admin, limpia: separada por coma, espacio o salto.
	public static List<string> Sitios( string lista )
	{
		List<string> salida = new List<string>();
		if ( string.IsNullOrEmpty( lista ) ) return salida;
		string[] partes = lista.Split( new char[] { ',', ' ', '\n', '\r', '\t', ';' } );
		for ( int i = 0; i < partes.Length && salida.Count < MaxSitios; i++ )
		{
			string nombre = partes[i].Trim().ToLowerInvariant();
			if ( nombre.Length == 0 || !NombreDeSitio( nombre ) || salida.Contains( nombre ) ) continue;
			salida.Add( nombre );
		}
		return salida;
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

	// "" si la dirección se puede pedir. Si no, el motivo: esquema, forma, sitio o extension (en ese orden).
	public static string Motivo( string url, string sitios )
	{
		if ( !EmpiezaConHttps( url ) ) return "esquema";
		for ( int i = 0; i < url.Length; i++ )
		{
			int n = (int)url[i];
			if ( n <= 0x20 || n >= 0x7F || n == 0x5C ) return "forma";
		}
		string sitio = Sitio( url );
		if ( sitio.Length == 0 ) return "forma";
		if ( !Sitios( sitios ).Contains( sitio ) ) return "sitio";
		if ( !TerminaEn( Ruta( url ), Permitidas ) ) return "extension";
		return "";
	}

	// Para avisarle a quien pegó una imagen que no se va a mostrar.
	public static bool PareceImagen( string url )
	{
		return TerminaEn( Ruta( url ), DeImagen );
	}

	// "" si la imagen cargada se muestra. Si no: error, vacia o grande (en ese orden).
	public static string MotivoCarga( bool error, int ancho, int alto, int maxLado )
	{
		if ( error ) return "error";
		if ( ancho <= 1 || alto <= 1 ) return "vacia";
		if ( ancho > maxLado || alto > maxLado ) return "grande";
		return "";
	}
}
