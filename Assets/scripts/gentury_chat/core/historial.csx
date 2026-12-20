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
	// Etiqueta pública al recibir el mensaje. No forma parte del nombre, del texto ni de la copia.
	public string Prefijo { get; private set; } = "";
	public string ColorPrefijo { get; private set; } = "";

	public void PonerPrefijo( string fuente, string color )
	{
		if ( Tipo != 0 || string.IsNullOrEmpty( SteamId ) || SteamId == "0" ) return;
		// El límite de texto con formato de SUPERUSER es de 1024 caracteres.
		if ( string.IsNullOrWhiteSpace( fuente ) || fuente.Length > 1024 ) return;
		Prefijo = fuente;
		ColorPrefijo = color ?? "";
	}

	// Enlace detectado localmente. El número solo sirve para moderación.
	public string Imagen { get; private set; } = "";
	private bool sitioConocido;

	public void DetectarImagen()
	{
		Imagen = Tipo == 0 ? GenturyChatImagenes.Primera( Texto ) : "";
		sitioConocido = Imagen.Length > 0 && GenturyChatImagenes.Automatica( Imagen );
	}

	public int ImagenNumero;
	// 0 sin pedir, 1 cargando, 2 a la vista, 3 no se pudo mostrar, 4 quitada por un admin.
	public int ImagenEstado;
	public string ImagenMotivo = "";
	// El jugador pidió verla (con «Ver» o desde el menú): se carga aunque la carga automática esté apagada.
	public bool ImagenPedida;
	// El jugador la ocultó desde el menú: vuelve el enlace hasta que pida verla.
	public bool ImagenOculta;
	public bool Automatica( GenturyChatPreferencias p )
	{
		return p.Imagenes && p.ImagenesSolas && sitioConocido;
	}
	// Cuándo llegó a esta máquina (RealTime): la identificación para moderación solo se pone en un mensaje recién llegado.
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
		m.DetectarImagen();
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

	// Los números de moderación llegan por separado. Emparejar en orden incluso si se repite la URL.
	public GenturyChatMensaje SinNumero( string steamId, string url, float desde )
	{
		foreach ( GenturyChatMensaje m in lista )
		{
			if ( m.Llegada >= desde && m.SteamId == steamId && m.ImagenNumero == 0 && m.Imagen == url ) return m;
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
