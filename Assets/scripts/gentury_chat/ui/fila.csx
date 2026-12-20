// gentury-chat: una fila del historial. Jugador: avatar, nombre y texto. Aviso: ícono y letra más apagada.
// Servidor: etiqueta. El texto va como un párrafo (etiquetas en línea), con los enlaces en otro color;
// el clic sobre un enlace pide abrirlo. El resto copia el texto (en una selección,
// marca o desmarca; con Mayúsculas, marca un tramo) y clic derecho abre el menú.
public sealed class GenturyChatFila : Sandbox.UI.Panel
{
	public GenturyChatMensaje Mensaje { get; private set; }
	// Cuándo llegó, para irse de la vista con la ventana cerrada.
	public float Llegada { get; private set; }
	public bool Vieja { get; private set; }
	public Sandbox.UI.Panel Contenido { get; private set; }
	// La imagen del mensaje, debajo del texto. Nula si no tiene o si el jugador apagó las imágenes.
	public GenturyChatImagen Imagen { get; private set; }

	private Sandbox.UI.Panel cuerpo;
	private bool autorConPrefijo;
	// La dirección que el texto pintado deja afuera; nula sin pintar.
	private string escondido;
	private GenturyChatSistema sistema;
	private GenturyChatVentana ventana;

	public void Envejecer()
	{
		Vieja = true;
		SetClass( "genturychat-vieja", true );
	}

	public void Mostrar( GenturyChatMensaje m, GenturyChatSistema sistema, GenturyChatVentana ventana )
	{
		Mensaje = m;
		this.sistema = sistema;
		this.ventana = ventana;
		Llegada = m.Llegada;
		DeleteChildren( true );
		Imagen = null;
		string idioma = sistema != null ? sistema.Idioma() : "en";
		SetClass( "genturychat-aviso", m.Tipo == 1 );
		SetClass( "genturychat-servidor", m.Tipo == 2 );

		// Sin la foto (el jugador la apagó en «Diseño») el nombre queda al principio de la fila.
		if ( m.Tipo == 0 )
		{
			if ( sistema == null || sistema.Preferencias.Avatares )
			{
				Sandbox.UI.Panel avatar = AddChild<Sandbox.UI.Panel>( "genturychat-avatar" );
				PonerAvatar( avatar, m.SteamId );
			}
		}
		else if ( m.Tipo == 1 )
		{
			Sandbox.UI.IconPanel icono = AddChild<Sandbox.UI.IconPanel>( "genturychat-icono" );
			icono.Text = "info";
		}
		else
		{
			Sandbox.UI.Label chip = AddChild<Sandbox.UI.Label>( "genturychat-chip" );
			chip.Text = GenturyChatTextos.T( idioma, "servidor" );
		}

		// El contenido es una columna: el párrafo del mensaje y, debajo, lo que se le agregue (una imagen).
		Contenido = AddChild<Sandbox.UI.Panel>( "genturychat-contenido" );
		autorConPrefijo = PonerAutorConPrefijo( m );
		cuerpo = Contenido.AddChild<Sandbox.UI.Panel>( "genturychat-cuerpo" );
		escondido = null;
		PonerImagen();
	}

	// Mantener la etiqueta y el nombre juntos. Una imagen que termina de cargar no reinicia los efectos.
	private bool PonerAutorConPrefijo( GenturyChatMensaje m )
	{
		if ( string.IsNullOrEmpty( m.Prefijo ) ) return false;
		var autor = Contenido.AddChild<Sandbox.UI.Panel>( "genturychat-autor" );
		if ( sistema != null && sistema.Preferencias.Horas && m.Hora.Length > 0 )
			Tramo( autor, "genturychat-hora", m.Hora );
		if ( !GenturyChatPuentes.DibujarPrefijo( autor, m ) )
		{
			autor.Delete( true );
			return false;
		}
		Tramo( autor, "genturychat-nombre", m.Nombre );
		return true;
	}

	// El párrafo del mensaje, sin el enlace de la imagen mientras se carga o está a la vista. Solo se rearma si
	// cambió lo que hay que esconder. También lo llama la imagen cada vez que cambia de estado.
	public void PonerTexto()
	{
		if ( Mensaje == null || cuerpo == null ) return;
		GenturyChatMensaje m = Mensaje;
		string sinEste = sistema != null ? GenturyChatReglas.EnlaceEscondido( m, sistema.Preferencias.Imagenes, m.Automatica( sistema.Preferencias ) ) : "";
		if ( sinEste == escondido ) return;
		escondido = sinEste;
		cuerpo.DeleteChildren( true );
		bool horas = sistema != null && sistema.Preferencias.Horas;
		if ( !autorConPrefijo && horas && m.Hora.Length > 0 ) Tramo( cuerpo, "genturychat-in genturychat-hora", m.Hora + " " );
		if ( !autorConPrefijo && m.Tipo == 0 )
		{
			Tramo( cuerpo, "genturychat-in genturychat-nombre", m.Nombre );
			Tramo( cuerpo, "genturychat-in", " " );
		}
		List<GenturyChatTramo> tramos = sinEste.Length > 0 ? GenturyChatEnlaces.SinEnlace( m.Texto, sinEste ) : GenturyChatEnlaces.Partir( m.Texto );
		for ( int i = 0; i < tramos.Count; i++ )
		{
			Tramo( cuerpo, tramos[i].EsEnlace ? "genturychat-in genturychat-tramo genturychat-enlace" : "genturychat-in genturychat-tramo", tramos[i].Texto );
		}
	}

	// Arma (o vuelve a armar) la imagen según el mensaje, y el texto con o sin su enlace. Oculta o con las imágenes
	// apagadas no se arma nada y queda el enlace. El «la quitó un admin» se dice siempre: ahí el enlace no vuelve.
	public void PonerImagen()
	{
		ArmarImagen();
		PonerTexto();
	}

	private void ArmarImagen()
	{
		if ( Imagen != null && Imagen.IsValid() ) BorrarImagen();
		Imagen = null;
		if ( Mensaje == null || Contenido == null || string.IsNullOrEmpty( Mensaje.Imagen ) ) return;
		if ( Mensaje.ImagenOculta && Mensaje.ImagenEstado != 4 ) return;
		if ( sistema == null || ( !sistema.Preferencias.Imagenes && Mensaje.ImagenEstado != 4 ) )
		{
			if ( Mensaje.ImagenEstado == 1 || Mensaje.ImagenEstado == 2 ) Mensaje.ImagenEstado = 0;
			return;
		}
		// Si la imagen falla, el mensaje igual se muestra: queda solo el texto.
		try
		{
			Imagen = Contenido.AddChild<GenturyChatImagen>( "genturychat-imagen" );
			Imagen.Mostrar( Mensaje, sistema, ventana, this );
		}
		catch ( Exception e )
		{
			if ( Imagen != null && Imagen.IsValid() ) BorrarImagen();
			Imagen = null;
			if ( Mensaje.ImagenEstado != 4 )
			{
				Mensaje.ImagenEstado = 3;
				Mensaje.ImagenMotivo = "otro";
			}
			Log.Warning( "gentury-chat: la imagen de un mensaje: " + e.Message );
		}
	}

	// Con el teclado en un botón de la imagen, la ventana lo devuelve a la caja.
	private void BorrarImagen()
	{
		if ( ventana != null ) ventana.Borrar( Imagen );
		else Imagen.Delete( true );
	}

	public void Marcar( bool marcada )
	{
		SetClass( "genturychat-marcada", marcada );
	}

	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		try
		{
			if ( ventana == null || !ventana.Abierta || GenturyChatVentana.Retirado( this ) ) return;
			string url = "";
			Sandbox.UI.Label etiqueta = e.Target as Sandbox.UI.Label;
			if ( etiqueta != null && etiqueta.Parent == cuerpo && etiqueta.HasClass( "genturychat-enlace" ) )
				url = etiqueta.Text;
			else if ( Imagen != null && Mensaje.ImagenEstado == 2 && e.Target != null && e.Target.HasClass( "genturychat-imagen-foto" ) )
				url = Mensaje.Imagen;
			ventana.ClicEnFila( Mensaje, e.HasShift, url );
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: clic en una fila: " + error.Message );
		}
	}

	protected override void OnRightClick( Sandbox.UI.MousePanelEvent e )
	{
		try
		{
			if ( ventana != null && ventana.Abierta ) ventana.AbrirMenu( Mensaje );
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: clic derecho en una fila: " + error.Message );
		}
	}

	private static void Tramo( Sandbox.UI.Panel cuerpo, string clases, string texto )
	{
		Sandbox.UI.Label etiqueta = cuerpo.AddChild<Sandbox.UI.Label>( clases );
		etiqueta.Text = texto;
	}

	// El avatar es un adorno: si no carga, queda el recuadro.
	private static void PonerAvatar( Sandbox.UI.Panel avatar, string steamId )
	{
		if ( string.IsNullOrEmpty( steamId ) ) return;
		try
		{
			avatar.Style.SetBackgroundImage( "avatar:" + steamId );
		}
		catch ( Exception )
		{
			avatar.SetClass( "genturychat-sin-avatar", true );
		}
	}
}
