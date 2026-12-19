// gentury-chat: los mensajes que se ven, con tope, y los formatos de copia. Vive solo en el cliente.
public sealed class GenturyChatMensaje
{
	public int Numero;
	// 0 jugador, 1 aviso, 2 servidor.
	public int Tipo;
	public string Nombre = "";
	public string SteamId = "";
	public string Texto = "";
	public string Hora = "";
	// Dirección de imagen que concedió el servidor, o "".
	public string Imagen = "";
	public int ImagenNumero;
	// 0 sin pedir, 1 cargando, 2 a la vista, 3 no se pudo mostrar, 4 quitada por un admin.
	public int ImagenEstado;
	// En el estado 3, por qué: los de GenturyChatImagenes.MotivoCarga, «tiempo», «permitida» (el servidor dejó de permitir
	// ese sitio), «apagadas» (el servidor apagó las imágenes) u «otro» (falló el addon).
	public string ImagenMotivo = "";
	// El jugador pidió verla (con «Ver» o desde el menú): se carga aunque el servidor no las muestre solas.
	public bool ImagenPedida;
	// El jugador la ocultó desde el menú: vuelve el enlace hasta que pida verla.
	public bool ImagenOculta;
	// La dirección que no se muestra mientras el anfitrión contesta si concede la imagen, o "".
	public string Espera = "";
	// Cuándo llegó a esta máquina (RealTime): una concesión solo se pone en un mensaje recién llegado.
	public float Llegada;
}

public sealed class GenturyChatHistorial
{
	private readonly List<GenturyChatMensaje> lista = new List<GenturyChatMensaje>();
	private int tope;
	private int siguiente = 1;

	public GenturyChatHistorial( int tope )
	{
		this.tope = tope < 1 ? 1 : tope;
	}

	public int Cantidad
	{
		get { return lista.Count; }
	}

	private void Descartar()
	{
		while ( lista.Count > tope ) lista.RemoveAt( 0 );
	}

	public void CambiarTope( int nuevo )
	{
		tope = nuevo < 1 ? 1 : nuevo;
		Descartar();
	}

	public GenturyChatMensaje Agregar( int tipo, string nombre, string steamId, string texto, string hora )
	{
		GenturyChatMensaje m = new GenturyChatMensaje();
		m.Numero = siguiente;
		siguiente++;
		m.Tipo = tipo;
		m.Nombre = nombre ?? "";
		m.SteamId = steamId ?? "";
		m.Texto = texto ?? "";
		m.Hora = hora ?? "";
		m.Llegada = RealTime.Now;
		lista.Add( m );
		Descartar();
		return m;
	}

	public GenturyChatMensaje En( int indice )
	{
		if ( indice < 0 || indice >= lista.Count ) return null;
		return lista[indice];
	}

	public GenturyChatMensaje PorNumero( int numero )
	{
		for ( int i = lista.Count - 1; i >= 0; i-- )
		{
			if ( lista[i].Numero == numero ) return lista[i];
		}
		return null;
	}

	// El mensaje más nuevo de ese jugador que contiene la cadena y todavía no tiene imagen.
	public GenturyChatMensaje UltimoDe( string steamId, string contiene )
	{
		if ( string.IsNullOrEmpty( steamId ) || string.IsNullOrEmpty( contiene ) ) return null;
		for ( int i = lista.Count - 1; i >= 0; i-- )
		{
			GenturyChatMensaje m = lista[i];
			if ( m.SteamId == steamId && m.Imagen.Length == 0 && m.Texto.Contains( contiene ) ) return m;
		}
		return null;
	}

	// El mensaje más nuevo de ese jugador que espera la respuesta por esa dirección.
	public GenturyChatMensaje EsperandoDe( string steamId, string url )
	{
		if ( string.IsNullOrEmpty( steamId ) || string.IsNullOrEmpty( url ) ) return null;
		for ( int i = lista.Count - 1; i >= 0; i-- )
		{
			if ( lista[i].SteamId == steamId && lista[i].Espera == url ) return lista[i];
		}
		return null;
	}

	public GenturyChatMensaje PorImagen( int imagenNumero )
	{
		if ( imagenNumero <= 0 ) return null;
		for ( int i = lista.Count - 1; i >= 0; i-- )
		{
			if ( lista[i].ImagenNumero == imagenNumero ) return lista[i];
		}
		return null;
	}

	// Los mensajes entre dos números, con los extremos y en orden, aunque vengan invertidos.
	public List<GenturyChatMensaje> Entre( int numeroA, int numeroB )
	{
		int menor = numeroA < numeroB ? numeroA : numeroB;
		int mayor = numeroA < numeroB ? numeroB : numeroA;
		List<GenturyChatMensaje> salida = new List<GenturyChatMensaje>();
		for ( int i = 0; i < lista.Count; i++ )
		{
			if ( lista[i].Numero >= menor && lista[i].Numero <= mayor ) salida.Add( lista[i] );
		}
		return salida;
	}

	// «Nombre: texto», con «[21:04] » adelante si se pide. En un aviso, solo el texto.
	public static string Linea( GenturyChatMensaje m, bool conHora )
	{
		if ( m == null ) return "";
		string hora = conHora && m.Hora.Length > 0 ? "[" + m.Hora + "] " : "";
		if ( m.Tipo == 1 || m.Nombre.Length == 0 ) return hora + m.Texto;
		return hora + m.Nombre + ": " + m.Texto;
	}

	public static string Varias( List<GenturyChatMensaje> mensajes )
	{
		StringBuilder sb = new StringBuilder();
		for ( int i = 0; i < mensajes.Count; i++ )
		{
			if ( i > 0 ) sb.Append( '\n' );
			sb.Append( Linea( mensajes[i], true ) );
		}
		return sb.ToString();
	}
}
