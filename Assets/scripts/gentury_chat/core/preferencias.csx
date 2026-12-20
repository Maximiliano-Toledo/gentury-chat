// gentury-chat: preferencias de cada jugador. Se guardan en su máquina, en gentury_chat/preferencias.txt.
public sealed class GenturyChatPreferencias
{
	public const int MaxRecientes = 24;

	// 0 chica, 1 normal, 2 grande.
	public int Letra = 1;
	public bool Horas;
	// La esquina de la pantalla de la que cuelga la ventana: 0 abajo a la izquierda, 1 arriba a la izquierda,
	// 2 abajo a la derecha, 3 arriba a la derecha. Lo demás se mide desde ahí (ver GenturyChatLugar).
	public int Posicion;
	// Distancia a esa esquina y tamaño, en cienmilésimas de la pantalla; -1, el de fábrica. Van en enteros porque
	// un número con decimales se escribe distinto según el idioma de la máquina.
	public int LugarX = -1;
	public int LugarY = -1;
	public int Ancho = -1;
	public int Alto = -1;
	public bool Imagenes = true;
	public bool ImagenesSolas = true;
	public int ImagenAlto = 220;
	public int Segundos = 8;
	public int Historial = 200;
	public bool Reemplazar = true;
	// «auto», «es» o «en».
	public string Idioma = "auto";
	// Emojis usados hace poco, separados por espacios.
	public string Recientes = "";
	// La tecla que abre este chat cuando el jugador no reemplaza al original. Una de `Teclas`.
	public string Tecla = "j";
	// Mostrar la foto de cada jugador junto a su nombre.
	public bool Avatares = true;
	public GenturyChatTema Tema = new GenturyChatTema();

	// Teclas que ni el juego base ni los addons más usados tienen tomadas, con el nombre que les da el motor.
	// Ninguna de F1 a F12: el motor se las queda y no se las entrega al juego. Inicio no: PICASSO la usa en su modo foto.
	public static readonly string[] Teclas = { "j", "o", "i" };

	// La tecla tal cual está en la lista, o la de fábrica si no está.
	public static string TeclaValida( string texto )
	{
		string buscada = ( texto ?? "" ).Trim().ToLowerInvariant();
		for ( int i = 0; i < Teclas.Length; i++ )
		{
			if ( Teclas[i] == buscada ) return buscada;
		}
		return Teclas[0];
	}

	public void AparienciaDeFabrica()
	{
		Tema = new GenturyChatTema();
		Avatares = true;
		Letra = 1;
	}

	public static int LetraPx( int letra )
	{
		if ( letra == 0 ) return 13;
		if ( letra == 2 ) return 18;
		return 15;
	}

	private static string LimpiarRecientes( string texto )
	{
		string[] partes = GenturyChatTexto.UnaLinea( texto ).Split( ' ' );
		List<string> salida = new List<string>();
		for ( int i = 0; i < partes.Length && salida.Count < MaxRecientes; i++ )
		{
			if ( partes[i].Length == 0 || partes[i].Length > 8 || salida.Contains( partes[i] ) ) continue;
			salida.Add( partes[i] );
		}
		return string.Join( " ", salida );
	}

	public static GenturyChatPreferencias Leer( string texto )
	{
		GenturyChatPreferencias p = new GenturyChatPreferencias();
		Dictionary<string, string> pares = GenturyChatAjustes.Pares( texto );
		p.Letra = GenturyChatAjustes.Entero( pares, "letra", 1, 0, 2 );
		p.Horas = GenturyChatAjustes.Si( pares, "horas", false );
		p.Posicion = GenturyChatAjustes.Entero( pares, "posicion", 0, 0, 3 );
		p.LugarX = GenturyChatAjustes.Entero( pares, "lugar_x", -1, -1, GenturyChatLugar.Unidad );
		p.LugarY = GenturyChatAjustes.Entero( pares, "lugar_y", -1, -1, GenturyChatLugar.Unidad );
		p.Ancho = GenturyChatAjustes.Entero( pares, "ancho", -1, -1, GenturyChatLugar.Unidad );
		p.Alto = GenturyChatAjustes.Entero( pares, "alto", -1, -1, GenturyChatLugar.Unidad );
		p.Imagenes = GenturyChatAjustes.Si( pares, "imagenes", true );
		string valor;
		if ( pares.TryGetValue( "idioma", out valor ) )
		{
			valor = valor.ToLowerInvariant();
			if ( valor == "es" || valor == "en" ) p.Idioma = valor;
		}
		if ( pares.TryGetValue( "recientes", out valor ) ) p.Recientes = LimpiarRecientes( valor );
		if ( pares.TryGetValue( "tecla", out valor ) ) p.Tecla = TeclaValida( valor );
		p.Avatares = GenturyChatAjustes.Si( pares, "avatares", true );
		p.ImagenesSolas = GenturyChatAjustes.Si( pares, "imagenes_solas", true );
		p.Reemplazar = GenturyChatAjustes.Si( pares, "reemplazar", true );
		p.ImagenAlto = GenturyChatAjustes.Entero( pares, "imagen_alto", 220, 80, 240 );
		p.Segundos = GenturyChatAjustes.Entero( pares, "segundos", 8, 0, 60 );
		p.Historial = GenturyChatAjustes.Entero( pares, "historial", 200, 50, 500 );
		p.Tema.Radio = GenturyChatAjustes.Entero( pares, "tema_radio", 10, 0, 20 );
		p.Tema.Base = GenturyChatAjustes.Entero( pares, "tema_base", 0, 0, 1 );
		p.Tema.Fondo = GenturyChatAjustes.Entero( pares, "tema_fondo", 95, GenturyChatTema.FondoMinimo, GenturyChatTema.FondoMaximo );
		p.Tema.Acento = GenturyChatAjustes.Entero( pares, "tema_acento", 0, 0, GenturyChatTema.Acentos.Length - 1 );
		p.Tema.Densidad = GenturyChatAjustes.Entero( pares, "tema_densidad", 0, 0, 1 );
		p.Tema.Fuente = GenturyChatAjustes.Entero( pares, "tema_fuente", 0, 0, GenturyChatTema.Fuentes.Length - 1 );
		int filas = ( GenturyChatTema.FondoValido( p.Tema.Fondo ) * GenturyChatTema.FactorFilas + 50 ) / 100;
		p.Tema.OpacidadFilas = GenturyChatAjustes.Entero( pares, "tema_filas", filas, 0, 100 );
		p.Tema.Acotar();
		return p;
	}

	public string Escribir()
	{
		StringBuilder sb = new StringBuilder();
		sb.Append( "letra=" ).Append( Letra ).Append( '\n' );
		sb.Append( "horas=" ).Append( Horas ? "1" : "0" ).Append( '\n' );
		sb.Append( "posicion=" ).Append( Posicion ).Append( '\n' );
		sb.Append( "lugar_x=" ).Append( LugarX ).Append( '\n' );
		sb.Append( "lugar_y=" ).Append( LugarY ).Append( '\n' );
		sb.Append( "ancho=" ).Append( Ancho ).Append( '\n' );
		sb.Append( "alto=" ).Append( Alto ).Append( '\n' );
		sb.Append( "imagenes=" ).Append( Imagenes ? "1" : "0" ).Append( '\n' );
		sb.Append( "idioma=" ).Append( Idioma ).Append( '\n' );
		sb.Append( "recientes=" ).Append( Recientes ).Append( '\n' );
		sb.Append( "tecla=" ).Append( Tecla ).Append( '\n' );
		sb.Append( "avatares=" ).Append( Avatares ? "1" : "0" ).Append( '\n' );
		sb.Append( "imagenes_solas=" ).Append( ImagenesSolas ? "1" : "0" ).Append( '\n' );
		sb.Append( "reemplazar=" ).Append( Reemplazar ? "1" : "0" ).Append( '\n' );
		sb.Append( "imagen_alto=" ).Append( ImagenAlto ).Append( '\n' );
		sb.Append( "segundos=" ).Append( Segundos ).Append( '\n' );
		sb.Append( "historial=" ).Append( Historial ).Append( '\n' );
		sb.Append( "tema_radio=" ).Append( Tema.Radio ).Append( '\n' );
		sb.Append( "tema_filas=" ).Append( Tema.OpacidadFilas ).Append( '\n' );
		sb.Append( "tema_base=" ).Append( Tema.Base ).Append( '\n' );
		sb.Append( "tema_fondo=" ).Append( Tema.Fondo ).Append( '\n' );
		sb.Append( "tema_acento=" ).Append( Tema.Acento ).Append( '\n' );
		sb.Append( "tema_densidad=" ).Append( Tema.Densidad ).Append( '\n' );
		sb.Append( "tema_fuente=" ).Append( Tema.Fuente ).Append( '\n' );
		return sb.ToString();
	}
}
