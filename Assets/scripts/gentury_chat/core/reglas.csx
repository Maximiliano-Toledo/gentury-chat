// gentury-chat: las decisiones que no se pueden probar con un jugador, sacadas a funciones puras.
public static class GenturyChatReglas
{
	private const string Mano = "👋 ";
	private const string Entro = " has joined the game";
	private const string SeFue = " left the game";

	// Cuándo el mensaje no tiene que llegar al chat original. En el anfitrión, suprimir un mensaje de jugador lo
	// corta para todos: solo se puede si no hay nadie más (quien juega solo). En un servidor dedicado, nunca.
	public static bool DebeSuprimir( bool esAnfitrion, bool esDedicado, bool sinRemitente, bool hayOtros, bool ventanaViva, bool reemplazar )
	{
		return ventanaViva && reemplazar && !esDedicado && ( !esAnfitrion || sinRemitente || !hayOtros );
	}

	// La dirección que hay que esconder mientras el anfitrión contesta si concede la imagen, o "". Sin esto el
	// enlace se vería un instante y después desaparecería.
	public static string EsperaImagen( string mensaje, GenturyChatAjustes ajustes, bool imagenesDelJugador )
	{
		if ( ajustes == null || !imagenesDelJugador || !ajustes.Imagenes || !ajustes.ImagenesSolas ) return "";
		string url = GenturyChatEnlaces.Primero( mensaje );
		if ( url.Length == 0 || GenturyChatImagenes.Motivo( url, ajustes.Sitios ).Length > 0 ) return "";
		return url;
	}

	// La dirección que no se muestra en un mensaje, o "". Se esconde mientras la imagen se espera, se carga o está a la
	// vista; vuelve si no se pudo mostrar, si el jugador la ocultó o si apagó todas. La que quitó un admin no vuelve.
	public static string EnlaceEscondido( GenturyChatMensaje m, bool imagenesDelJugador, bool solas )
	{
		if ( m == null ) return "";
		if ( m.ImagenNumero < 1 ) return imagenesDelJugador ? m.Espera : "";
		if ( m.ImagenEstado == 4 ) return m.Imagen;
		if ( !imagenesDelJugador || m.ImagenOculta || m.ImagenEstado == 3 ) return "";
		if ( m.ImagenEstado == 0 && !solas && !m.ImagenPedida ) return "";
		return m.Imagen;
	}

	private static bool EstaEn( string lista, string buscado )
	{
		if ( string.IsNullOrEmpty( lista ) ) return false;
		string[] partes = lista.Split( ',' );
		for ( int i = 0; i < partes.Length; i++ )
		{
			if ( partes[i].Trim().ToLowerInvariant() == buscado ) return true;
		}
		return false;
	}

	// Quién puede mandar imágenes. «admin» en la lista no es un rango: quiere decir «nadie más que los admins».
	public static bool PuedeImagen( bool prendidas, bool esAdmin, string rangosDelJugador, string rangosPermitidos )
	{
		if ( !prendidas ) return false;
		if ( esAdmin ) return true;
		if ( EstaEn( rangosPermitidos, "todos" ) ) return true;
		if ( string.IsNullOrEmpty( rangosDelJugador ) ) return false;
		string[] suyos = rangosDelJugador.Split( ',' );
		for ( int i = 0; i < suyos.Length; i++ )
		{
			string rango = suyos[i].Trim().ToLowerInvariant();
			if ( rango.Length == 0 || rango == "admin" || rango == "todos" ) continue;
			if ( EstaEn( rangosPermitidos, rango ) ) return true;
		}
		return false;
	}

	// Los avisos de entrada y salida del motor vienen fijos en inglés: en castellano se traducen al mostrarlos.
	public static string Aviso( string texto, string idioma )
	{
		if ( texto == null ) return "";
		if ( idioma != "es" || !texto.StartsWith( Mano, StringComparison.Ordinal ) ) return texto;
		if ( texto.EndsWith( Entro, StringComparison.Ordinal ) && texto.Length > Mano.Length + Entro.Length )
			return Mano + texto.Substring( Mano.Length, texto.Length - Mano.Length - Entro.Length ) + " entró al servidor";
		if ( texto.EndsWith( SeFue, StringComparison.Ordinal ) && texto.Length > Mano.Length + SeFue.Length )
			return Mano + texto.Substring( Mano.Length, texto.Length - Mano.Length - SeFue.Length ) + " se fue del servidor";
		return texto;
	}

	public static bool MuyPronto( float ahora, float ultima, float espera )
	{
		return ahora - ultima < espera;
	}

	// Cuándo el addon consume la tecla de chat y abre su ventana.
	public static bool TomarTecla( bool apretada, bool ventanaViva, bool abierta, bool reemplazar, bool roto, bool menuDePausa )
	{
		return apretada && ventanaViva && !abierta && reemplazar && !roto && !menuDePausa;
	}

	// Cuándo la otra tecla (la de las preferencias) abre la ventana: solo si el addon convive con el chat original.
	public static bool AbrirConOtraTecla( bool soltada, bool ventanaViva, bool abierta, bool reemplazar, bool roto, bool menuDePausa )
	{
		return soltada && ventanaViva && !abierta && !reemplazar && !roto && !menuDePausa;
	}

	// Si este proceso es el servidor dedicado (sin pantalla ni jugador). «La partida corre en un servidor dedicado»
	// también es verdadero en la máquina de cada jugador conectado: el servidor es el que, además, es el anfitrión.
	public static bool EsServidorDedicado( bool partidaDedicada, bool esAnfitrion )
	{
		return partidaDedicada && esAnfitrion;
	}
}
