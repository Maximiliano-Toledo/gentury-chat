// gentury-chat: ajustes del servidor. Se guardan en gentury_chat/ajustes.txt como líneas clave=valor,
// tolerantes a la edición a mano: lo que no se entiende queda de fábrica y lo que se pasa, en el límite.
public sealed class GenturyChatAjustes
{
	// Los rangos de los números: lo que se pasa queda en el límite. También los muestra el panel de ajustes.
	public const int LadoMinimo = 256;
	public const int LadoMaximo = 4096;
	public const int AltoMinimo = 80;
	public const int AltoMaximo = 240;
	public const int HistorialMinimo = 50;
	public const int HistorialMaximo = 500;

	// Reemplazar el chat original. Apagado, el addon convive: no suprime, no toma la tecla de chat y se abre
	// con la tecla que cada jugador tiene en sus preferencias (J de fábrica).
	public bool Reemplazar = true;
	// Apagadas, nadie manda imágenes, tampoco los admins.
	public bool Imagenes = true;
	// Las imágenes concedidas se muestran sin tocar nada. Apagado, cada jugador las pide con «Ver».
	public bool ImagenesSolas = true;
	// Quién puede además de los admins: «admin» (nadie más), «todos» o rangos de SUPERUSER separados por coma.
	public string ImagenesRangos = "admin";
	public string Sitios = GenturyChatImagenes.SitiosDeFabrica;
	public int ImagenMaxLado = 2048;
	public int ImagenAlto = 220;
	public int Historial = 200;
	// El tema armado que ve quien no eligió uno en «Para vos» (ver GenturyChatTema.Ids).
	public string Tema = GenturyChatTema.Ids[0];

	// Las líneas clave=valor de un texto. Ignora lo que no tiene «=» y corta en el primero.
	public static Dictionary<string, string> Pares( string texto )
	{
		Dictionary<string, string> salida = new Dictionary<string, string>();
		if ( string.IsNullOrEmpty( texto ) ) return salida;
		string[] lineas = texto.Split( '\n' );
		for ( int i = 0; i < lineas.Length; i++ )
		{
			string linea = lineas[i].Trim();
			int igual = linea.IndexOf( '=' );
			if ( igual <= 0 ) continue;
			string clave = linea.Substring( 0, igual ).Trim().ToLowerInvariant();
			if ( clave.Length == 0 ) continue;
			salida[clave] = linea.Substring( igual + 1 ).Trim();
		}
		return salida;
	}

	public static bool Si( Dictionary<string, string> pares, string clave, bool deFabrica )
	{
		string valor;
		if ( !pares.TryGetValue( clave, out valor ) ) return deFabrica;
		if ( valor == "1" ) return true;
		if ( valor == "0" ) return false;
		return deFabrica;
	}

	public static int Entero( Dictionary<string, string> pares, string clave, int deFabrica, int minimo, int maximo )
	{
		string valor;
		if ( !pares.TryGetValue( clave, out valor ) ) return deFabrica;
		int numero;
		if ( !int.TryParse( valor, out numero ) ) return deFabrica;
		if ( numero < minimo ) return minimo;
		if ( numero > maximo ) return maximo;
		return numero;
	}

	// Rangos en minúsculas, separados por coma, sin repetir y hasta 120 caracteres. Vacío: «admin».
	public static string Rangos( string texto )
	{
		if ( string.IsNullOrEmpty( texto ) ) return "admin";
		string[] partes = texto.Split( ',' );
		List<string> salida = new List<string>();
		int largo = 0;
		for ( int i = 0; i < partes.Length; i++ )
		{
			string rango = partes[i].Trim().ToLowerInvariant();
			if ( rango.Length == 0 || rango.Length > 32 || salida.Contains( rango ) ) continue;
			bool vale = true;
			for ( int j = 0; j < rango.Length; j++ )
			{
				char c = rango[j];
				if ( !( c >= 'a' && c <= 'z' ) && !( c >= '0' && c <= '9' ) && c != '_' && c != '-' && c != '.' ) vale = false;
			}
			if ( !vale ) continue;
			int suma = largo + rango.Length + ( salida.Count > 0 ? 1 : 0 );
			if ( suma > 120 ) break;
			largo = suma;
			salida.Add( rango );
		}
		if ( salida.Count == 0 ) return "admin";
		return string.Join( ",", salida );
	}

	public static GenturyChatAjustes Leer( string texto )
	{
		GenturyChatAjustes a = new GenturyChatAjustes();
		Dictionary<string, string> pares = Pares( texto );
		a.Reemplazar = Si( pares, "reemplazar", true );
		a.Imagenes = Si( pares, "imagenes", true );
		a.ImagenesSolas = Si( pares, "imagenes_solas", true );
		string valor;
		if ( pares.TryGetValue( "imagenes_rangos", out valor ) ) a.ImagenesRangos = Rangos( valor );
		if ( pares.TryGetValue( "sitios", out valor ) )
		{
			List<string> sitios = GenturyChatImagenes.Sitios( valor );
			if ( sitios.Count > 0 ) a.Sitios = string.Join( ",", sitios );
		}
		a.ImagenMaxLado = Entero( pares, "imagen_max_lado", 2048, LadoMinimo, LadoMaximo );
		a.ImagenAlto = Entero( pares, "imagen_alto", 220, AltoMinimo, AltoMaximo );
		a.Historial = Entero( pares, "historial", 200, HistorialMinimo, HistorialMaximo );
		if ( pares.TryGetValue( "tema", out valor ) ) a.Tema = GenturyChatTema.IdValido( valor );
		return a;
	}

	public string Escribir()
	{
		StringBuilder sb = new StringBuilder();
		sb.Append( "reemplazar=" ).Append( Reemplazar ? "1" : "0" ).Append( '\n' );
		sb.Append( "imagenes=" ).Append( Imagenes ? "1" : "0" ).Append( '\n' );
		sb.Append( "imagenes_solas=" ).Append( ImagenesSolas ? "1" : "0" ).Append( '\n' );
		sb.Append( "imagenes_rangos=" ).Append( ImagenesRangos ).Append( '\n' );
		sb.Append( "sitios=" ).Append( Sitios ).Append( '\n' );
		sb.Append( "imagen_max_lado=" ).Append( ImagenMaxLado ).Append( '\n' );
		sb.Append( "imagen_alto=" ).Append( ImagenAlto ).Append( '\n' );
		sb.Append( "historial=" ).Append( Historial ).Append( '\n' );
		sb.Append( "tema=" ).Append( Tema ).Append( '\n' );
		return sb.ToString();
	}
}
