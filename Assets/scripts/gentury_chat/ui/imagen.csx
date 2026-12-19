// gentury-chat: la imagen de un mensaje, debajo del texto. Los estados son los del mensaje: 0 sin pedir, 1 cargando,
// 2 a la vista, 3 no se pudo mostrar, 4 la quitó un admin. Con «mostrar las imágenes solas» (de fábrica) se pide
// apenas la fila está a la vista y hay turno; sin eso, el 0 es un recuadro con «Ver».
// El marco de la foto mide lo mismo desde que se espera hasta que se ve: la lista no salta cuando termina de cargar.
// Antes de pedir y al terminar de cargar se vuelve a validar contra los ajustes de ahora: si el admin sacó el
// sitio o apagó las imágenes, se suelta y no se carga.
// «Soltar» la textura es dejar de usarla: no se llama a Dispose, porque el motor la guarda en una caché por
// dirección y la misma textura la puede estar usando otra fila (o la misma, al volver a tocar «Ver»).
public sealed class GenturyChatImagen : Sandbox.UI.Panel
{
	// Tope de espera de una carga. El tiempo agotado no cancela la descarga del motor (no hay cómo): solo deja de
	// esperarla, suelta la textura y no la muestra.
	public const float SegundosDeCarga = 15f;
	// Lo más alto que se ve una foto, diga lo que diga imagen_alto. Con la ventana achicada
	// es menos: ver GenturyChatVentana.TopeDeImagen.
	public const float TopeDeLaVentana = GenturyChatLugar.TopeDeImagenes;
	// Una foto chiquita o muy finita no achica el marco a menos de esto.
	private const float AnchoMinimo = 120f;

	public GenturyChatMensaje Mensaje { get; private set; }
	// La textura que se está cargando o mostrando; nula en los demás estados.
	public Texture Textura { get; private set; }
	// Cuándo empezó la carga: el tope de 15 segundos se cuenta desde acá.
	public float CargaDesde { get; private set; }

	private GenturyChatSistema sistema;
	private GenturyChatVentana ventana;
	private GenturyChatAjustes ajustesVistos;
	private GenturyChatFila fila;
	// El marco de la foto: existe desde que se espera la imagen.
	private Sandbox.UI.Panel marco;
	private Sandbox.UI.Panel foto;
	private int fotoAncho;
	private int fotoAlto;
	private float puestoAncho;
	// Rota y sin poder pintarse: no se vuelve a probar antes de esta hora.
	private float reintentoRoto;
	private int fallosPintando;
	private float puestoTope;
	private int pintado = -1;
	// Después de una falla queda en el estado 3 («algo falló») y no hace nada más: ni botones, ni carga, ni avisos
	// en cada cuadro. El texto del mensaje sigue ahí.
	private bool roto;

	public bool Cargando
	{
		get { return Mensaje != null && Mensaje.ImagenEstado == 1; }
	}

	// Sin pedir todavía pero se va a pedir sola: ya ocupa su lugar.
	private bool EnEspera()
	{
		return Mensaje.ImagenEstado == 0 && sistema != null && ( Mensaje.ImagenPedida || sistema.Ajustes.ImagenesSolas );
	}

	public void Mostrar( GenturyChatMensaje m, GenturyChatSistema sistema, GenturyChatVentana ventana, GenturyChatFila fila )
	{
		Mensaje = m;
		this.sistema = sistema;
		this.ventana = ventana;
		this.fila = fila;
		Soltar();
		if ( m == null || sistema == null ) return;
		ajustesVistos = sistema.Ajustes;
		// Una imagen que se estaba cargando o mirando (la ventana se rehízo) vuelve a pedir su turno. Si estaba
		// cargada, el motor la devuelve de su caché sin volver a bajarla.
		if ( m.ImagenEstado == 1 || m.ImagenEstado == 2 )
		{
			m.ImagenEstado = 0;
			m.ImagenPedida = true;
		}
		if ( Revisar() ) Avanzar( false );
		Pintar();
	}

	private string Idioma()
	{
		return ventana != null ? ventana.Idioma() : "en";
	}

	private string Sitio()
	{
		return Mensaje != null ? GenturyChatImagenes.Sitio( Mensaje.Imagen ) : "";
	}

	// Con los ajustes de ahora: imágenes prendidas en el servidor, https, sitio de la lista y extensión permitida.
	private bool Permitida()
	{
		if ( sistema == null || Mensaje == null || sistema.Ajustes == null ) return false;
		GenturyChatAjustes a = sistema.Ajustes;
		return a.Imagenes && GenturyChatImagenes.Motivo( Mensaje.Imagen, a.Sitios ) == "";
	}

	// Falso si la imagen ya no está permitida: entonces la suelta y la deja en 3, sin pintar.
	private bool Revisar()
	{
		if ( Mensaje.ImagenEstado > 2 ) return true;
		if ( Permitida() ) return true;
		Soltar();
		Mensaje.ImagenEstado = 3;
		Mensaje.ImagenMotivo = MotivoNoPermitida();
		return false;
	}

	// «apagadas» si el servidor apagó todas las imágenes; «permitida» si dejó de permitir ese sitio o esa dirección.
	private string MotivoNoPermitida()
	{
		return sistema != null && sistema.Ajustes != null && !sistema.Ajustes.Imagenes ? "apagadas" : "permitida";
	}

	private void Soltar()
	{
		Textura = null;
		if ( foto != null && foto.IsValid() ) foto.Style.BackgroundImage = null;
	}

	// Pide la imagen si le toca: se espera, está a la vista (o la acaban de tocar) y hay turno (tres a la vez).
	private void Avanzar( bool tocada )
	{
		if ( !EnEspera() ) return;
		if ( ventana != null && ( ( !tocada && !ventana.ALaVista( fila ) ) || !ventana.PedirTurno( this ) ) ) return;
		Pedir();
	}

	// Empieza a cargar. Un servidor dedicado no muestra nada y no tiene por qué ir a buscar lo que pegó un jugador.
	private void Pedir()
	{
		Soltar();
		Mensaje.ImagenEstado = 1;
		Mensaje.ImagenMotivo = "";
		CargaDesde = RealTime.Now;
		if ( GenturyChatReglas.EsServidorDedicado( Networking.IsDedicatedServer, Networking.IsHost ) ) return;
		try
		{
			Textura = Texture.Load( Mensaje.Imagen );
		}
		catch ( Exception e )
		{
			Textura = null;
			Log.Warning( "gentury-chat: pedir una imagen: " + e.Message );
		}
		if ( Textura == null )
		{
			AlCargar( true, 0, 0 );
			return;
		}
		Sondear();
	}

	// Mira cómo va la textura. El motor la devuelve enseguida como provisoria (1 x 1, sin cargar) y la completa después.
	private void Sondear()
	{
		if ( Mensaje == null || Mensaje.ImagenEstado != 1 ) return;
		if ( Textura != null )
		{
			if ( !Textura.IsValid() || Textura.IsError )
			{
				AlCargar( true, 0, 0 );
				return;
			}
			if ( Textura.IsLoaded )
			{
				AlCargar( false, Textura.Width, Textura.Height );
				return;
			}
		}
		if ( RealTime.Now - CargaDesde > SegundosDeCarga ) Fallar( "tiempo" );
	}

	// Terminó la carga: se muestra solo si sigue permitida y pasa MotivoCarga (sin error, no vacía, dentro del tope).
	public void AlCargar( bool error, int ancho, int alto )
	{
		if ( roto || Mensaje == null || sistema == null || Mensaje.ImagenEstado != 1 ) return;
		if ( !Permitida() )
		{
			Fallar( MotivoNoPermitida() );
			return;
		}
		string motivo = GenturyChatImagenes.MotivoCarga( error, ancho, alto, sistema.Ajustes.ImagenMaxLado );
		if ( motivo.Length > 0 )
		{
			Fallar( motivo );
			return;
		}
		Mensaje.ImagenEstado = 2;
		fotoAncho = ancho;
		fotoAlto = alto;
		Pintar();
	}

	private void Fallar( string motivo )
	{
		Soltar();
		Mensaje.ImagenEstado = 3;
		Mensaje.ImagenMotivo = motivo;
		Pintar();
	}

	// ---- Botones ----

	private void Accion( string que )
	{
		try
		{
			if ( roto || Mensaje == null || sistema == null ) return;
			if ( que == "ver" ) Ver();
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: un botón de la imagen: " + e.Message );
		}
	}

	private void Ver()
	{
		if ( Mensaje.ImagenEstado != 0 || !sistema.Preferencias.Imagenes ) return;
		if ( Revisar() ) Encargar();
		Pintar();
	}

	private void Encargar()
	{
		Mensaje.ImagenPedida = true;
		Avanzar( true );
	}

	// ---- Dibujo ----

	// Si el teclado estaba en un botón de la imagen, pasa al primer botón nuevo o, sin botones, a la caja.
	private void Pintar()
	{
		bool teniaFoco = GenturyChatVentana.Enfoca( this );
		PintarAdentro();
		if ( !teniaFoco ) return;
		// Lo que tenía el teclado quedó retirado al repintar (ver GenturyChatVentana.Retirar).
		foreach ( Sandbox.UI.Panel p in Descendants )
		{
			GenturyChatBoton boton = p as GenturyChatBoton;
			if ( boton == null || GenturyChatVentana.Retirado( boton ) ) continue;
			boton.Focus();
			return;
		}
		if ( ventana != null ) ventana.VolverALaCaja();
	}

	private void PintarAdentro()
	{
		if ( Mensaje == null )
		{
			Vaciar();
			return;
		}
		int estado = Mensaje.ImagenEstado;
		// Queda en -1 si algo falla a mitad de camino, para volver a pintar.
		pintado = -1;
		string idioma = Idioma();
		bool conMarco = estado == 1 || estado == 2 || EnEspera();
		SetClass( "genturychat-imagen-sola", conMarco );
		SetClass( "genturychat-imagen-apagada", estado >= 3 );
		if ( conMarco ) PintarMarco( idioma, estado );
		else
		{
			Vaciar();
			if ( estado == 0 )
			{
				Sandbox.UI.Panel renglon = Renglon( "image" );
				Sandbox.UI.Panel textos = renglon.GetChild( 1 );
				Texto( textos, "genturychat-imagen-titulo", GenturyChatTextos.T1( idioma, "imagen_de", Mensaje.Nombre ) );
				Texto( textos, "genturychat-imagen-sitio", Sitio() );
				Boton( renglon, true, GenturyChatTextos.T( idioma, "imagen_ver" ), "ver" );
			}
			else if ( estado == 3 )
			{
				Sandbox.UI.Panel textos = Renglon( "broken_image" ).GetChild( 1 );
				Texto( textos, "genturychat-imagen-texto", TextoDeFallo( idioma, Mensaje.ImagenMotivo, sistema != null ? sistema.Ajustes.ImagenMaxLado : 2048 ) );
			}
			else
			{
				Sandbox.UI.Panel textos = Renglon( "hide_image" ).GetChild( 1 );
				Texto( textos, "genturychat-imagen-texto", GenturyChatTextos.T( idioma, "imagen_quitada" ) );
			}
		}
		// El enlace vuelve o se va junto con el cambio, en el mismo cuadro.
		if ( fila != null ) fila.PonerTexto();
		pintado = estado;
	}

	private void Vaciar()
	{
		if ( ventana != null ) ventana.RetirarHijos( this );
		else DeleteChildren( true );
		marco = null;
		foto = null;
		puestoAncho = 0f;
		puestoTope = 0f;
	}

	// El marco queda puesto de la espera a la foto: el ícono late mientras carga y la foto aparece encima.
	private void PintarMarco( string idioma, int estado )
	{
		if ( marco == null )
		{
			Vaciar();
			marco = AddChild<Sandbox.UI.Panel>( "genturychat-imagen-marco" );
			Sandbox.UI.IconPanel dibujo = marco.AddChild<Sandbox.UI.IconPanel>( "genturychat-imagen-hueco" );
			dibujo.Text = "image";
		}
		if ( foto != null && estado != 2 )
		{
			foto.Delete( true );
			foto = null;
			puestoTope = 0f;
		}
		if ( foto == null && estado == 2 )
		{
			foto = marco.AddChild<Sandbox.UI.Panel>( "genturychat-imagen-foto" );
			if ( Textura != null ) foto.Style.SetBackgroundImage( Textura );
			puestoTope = 0f;
		}
		marco.SetClass( "genturychat-cargada", estado == 2 );
		Ajustar();
	}

	// Un renglón con ícono y una columna de textos (el hijo 1).
	private Sandbox.UI.Panel Renglon( string icono )
	{
		Sandbox.UI.Panel renglon = AddChild<Sandbox.UI.Panel>( "genturychat-imagen-fila" );
		Sandbox.UI.IconPanel dibujo = renglon.AddChild<Sandbox.UI.IconPanel>( "genturychat-imagen-icono" );
		dibujo.Text = icono;
		renglon.AddChild<Sandbox.UI.Panel>( "genturychat-imagen-textos" );
		return renglon;
	}

	private static void Texto( Sandbox.UI.Panel donde, string clase, string texto )
	{
		Sandbox.UI.Label etiqueta = donde.AddChild<Sandbox.UI.Label>( clase );
		etiqueta.Text = texto;
	}

	// Los botones son los mismos que los de la barra de selección. El clic no sigue hasta la fila (que copiaría).
	private void Boton( Sandbox.UI.Panel donde, bool principal, string texto, string que )
	{
		// El botón corta el clic: no llega a la fila, que copiaría el mensaje.
		GenturyChatBoton boton = donde.AddChild<GenturyChatBoton>( principal ? "genturychat-accion genturychat-principal" : "genturychat-accion" );
		boton.Enlazar( () => Accion( que ) );
		Texto( boton, "genturychat-accion-texto", texto );
	}

	// El marco mide siempre el tope de alto, haya o no foto. La foto va adentro con su proporción: sin estirarla ni
	// pasar del ancho de la ventana.
	private void Ajustar()
	{
		if ( marco == null ) return;
		float tope = sistema != null ? (float)sistema.Ajustes.ImagenAlto : 220f;
		float lugar = ventana != null ? ventana.TopeDeImagen() : TopeDeLaVentana;
		if ( tope > lugar ) tope = lugar;
		float disponible = ventana != null ? ventana.AnchoDeImagen() : 512f;
		if ( tope == puestoTope && disponible == puestoAncho ) return;
		puestoTope = tope;
		puestoAncho = disponible;
		float ancho = tope * 4f / 3f;
		if ( foto != null && fotoAncho > 0 && fotoAlto > 0 )
		{
			float alto = fotoAlto < tope ? fotoAlto : tope;
			ancho = (float)fotoAncho * alto / fotoAlto;
			if ( ancho > disponible )
			{
				ancho = disponible;
				alto = (float)fotoAlto * ancho / fotoAncho;
			}
			foto.Style.Width = Sandbox.UI.Length.Pixels( MathF.Max( 1f, MathF.Floor( ancho ) ) );
			foto.Style.Height = Sandbox.UI.Length.Pixels( MathF.Max( 1f, MathF.Floor( alto ) ) );
		}
		marco.Style.Width = Sandbox.UI.Length.Pixels( MathF.Floor( MathF.Min( disponible, MathF.Max( AnchoMinimo, ancho ) ) ) );
		marco.Style.Height = Sandbox.UI.Length.Pixels( MathF.Floor( tope ) );
	}

	public override void Tick()
	{
		try
		{
			if ( Mensaje == null || sistema == null || GenturyChatVentana.Retirado( this ) ) return;
			// Apagadas sin rehacer la ventana: se suelta y el recuadro se va, también el de una rota.
			if ( !sistema.Preferencias.Imagenes && Mensaje.ImagenEstado != 4 )
			{
				Soltar();
				if ( Mensaje.ImagenEstado == 1 || Mensaje.ImagenEstado == 2 ) Mensaje.ImagenEstado = 0;
				if ( ventana != null ) ventana.Borrar( this );
				else Delete();
				if ( fila != null ) fila.PonerTexto();
				return;
			}
			if ( roto )
			{
				// Rota no vuelve a cargar: si algo la volvió a poner en 0, 1 o 2, vuelve a «algo falló».
				if ( Mensaje.ImagenEstado < 3 )
				{
					Mensaje.ImagenEstado = 3;
					Mensaje.ImagenMotivo = "otro";
				}
				if ( pintado != Mensaje.ImagenEstado && RealTime.Now >= reintentoRoto ) PintarSinFallar();
				return;
			}
			// Los ajustes se cambian siempre por uno nuevo: si cambió, se vuelve a validar.
			if ( sistema.Ajustes != ajustesVistos )
			{
				ajustesVistos = sistema.Ajustes;
				if ( !Revisar() )
				{
					Pintar();
					return;
				}
				Pintar();
			}
			Avanzar( false );
			int estado = Mensaje.ImagenEstado;
			if ( estado != pintado )
			{
				if ( estado != 1 && estado != 2 ) Soltar();
				Pintar();
			}
			if ( estado == 1 ) Sondear();
			Ajustar();
		}
		catch ( Exception e )
		{
			Romper( e );
		}
	}

	// Una falla en el cuadro: suelta la textura y queda en un estado final («algo falló», o quitada si ya lo estaba).
	private void Romper( Exception e )
	{
		roto = true;
		Log.Warning( "gentury-chat: la imagen de un mensaje: " + e.Message );
		Textura = null;
		if ( Mensaje != null && Mensaje.ImagenEstado != 4 )
		{
			Mensaje.ImagenEstado = 3;
			Mensaje.ImagenMotivo = "otro";
		}
		PintarSinFallar();
	}

	// Si no se puede pintar, queda vacío y se vuelve a probar en el cuadro siguiente; si sigue fallando, cada 2 segundos.
	private void PintarSinFallar()
	{
		try
		{
			Pintar();
			fallosPintando = 0;
		}
		catch ( Exception )
		{
			pintado = -1;
			fallosPintando++;
			reintentoRoto = fallosPintando > 1 ? RealTime.Now + 2f : 0f;
			try
			{
				Vaciar();
			}
			catch ( Exception e )
			{
				Log.Warning( "gentury-chat: vaciar una imagen rota: " + e.Message );
			}
		}
	}

	// Al borrarse, los hijos (la foto) ya se borraron: solo se suelta la textura.
	public override void OnDeleted()
	{
		Textura = null;
		marco = null;
		foto = null;
		base.OnDeleted();
	}

	// ---- Textos ----

	// «No se pudo mostrar: …», según el motivo.
	public static string TextoDeFallo( string idioma, string motivo, int maxLado )
	{
		string que;
		switch ( motivo )
		{
			case "error": que = GenturyChatTextos.T( idioma, "carga_error" ); break;
			case "vacia": que = GenturyChatTextos.T( idioma, "carga_vacia" ); break;
			case "grande": que = GenturyChatTextos.T1( idioma, "carga_grande", "" + maxLado ); break;
			case "tiempo": que = GenturyChatTextos.T1( idioma, "carga_tiempo", "" + (int)SegundosDeCarga ); break;
			case "permitida": que = GenturyChatTextos.T( idioma, "carga_permitida" ); break;
			case "apagadas": que = GenturyChatTextos.T( idioma, "carga_apagadas" ); break;
			default: que = GenturyChatTextos.T( idioma, "carga_otro" ); break;
		}
		return GenturyChatTextos.T1( idioma, "imagen_no_se_pudo", que );
	}

	// Lo que se le avisa a quien mandó una imagen que el servidor no concedió.
	public static string TextoDeRechazo( string idioma, string motivo, string sitios, int espera )
	{
		switch ( motivo )
		{
			case "permiso": return GenturyChatTextos.T( idioma, "rechazo_permiso" );
			case "sitio": return GenturyChatTextos.T1( idioma, "rechazo_sitio", string.Join( ", ", GenturyChatImagenes.Sitios( sitios ) ) );
			case "extension": return GenturyChatTextos.T( idioma, "rechazo_extension" );
			case "esquema": return GenturyChatTextos.T( idioma, "rechazo_esquema" );
			case "forma": return GenturyChatTextos.T( idioma, "rechazo_forma" );
			case "espera": return GenturyChatTextos.T1( idioma, "rechazo_espera", "" + espera );
			default: return GenturyChatTextos.T( idioma, "rechazo_otro" );
		}
	}
}
