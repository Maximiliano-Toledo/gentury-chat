// gentury-chat: la imagen de un mensaje, debajo del texto. Los estados son los del mensaje: 0 sin pedir, 1 cargando,
// 2 a la vista, 3 no se pudo mostrar, 4 la quitó un admin. Con «mostrar las imágenes solas» (de fábrica) se pide
// apenas la fila está a la vista y hay turno; sin eso, el 0 es un recuadro con «Ver».
// El marco de la foto mide lo mismo desde que se espera hasta que se ve: la lista no salta cuando termina de cargar.
// Solo se carga automáticamente desde sitios conocidos, según la preferencia local.
// «Soltar» la textura es dejar de usarla: no se llama a Dispose, porque el motor la guarda en una caché por
// dirección y la misma textura la puede estar usando otra fila (o la misma, al volver a tocar «Ver»).
public sealed class GenturyChatImagen : Sandbox.UI.Panel
{
	// Se cancelan las lecturas propias. La descarga interna de Texture.Load solo se puede dejar de esperar.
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
	private string directa;
	private bool reintentada;
	private System.Threading.CancellationTokenSource cancelacion;
	private System.Threading.Tasks.Task<byte[]> descarga;
	private System.IO.Stream entrada;

	private GenturyChatSistema sistema;
	private GenturyChatVentana ventana;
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
		return Mensaje.ImagenEstado == 0 && sistema != null && ( Mensaje.ImagenPedida || Mensaje.Automatica( sistema.Preferencias ) );
	}

	public void Mostrar( GenturyChatMensaje m, GenturyChatSistema sistema, GenturyChatVentana ventana, GenturyChatFila fila )
	{
		Mensaje = m;
		this.sistema = sistema;
		this.ventana = ventana;
		this.fila = fila;
		Soltar();
		if ( m == null || sistema == null ) return;
		// Al rehacer la ventana, se respeta si se pidió a mano o dependía de la carga automática.
		if ( m.ImagenEstado == 1 || m.ImagenEstado == 2 )
		{
			m.ImagenEstado = 0;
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

	private bool Permitida()
	{
		return sistema != null && sistema.Preferencias.Imagenes && Mensaje != null && !Mensaje.ImagenOculta && GenturyChatImagenes.Admite( Mensaje.Imagen );
	}

	// Falso si la imagen ya no está permitida: entonces la suelta y la deja en 3, sin pintar.
	private bool Revisar()
	{
		if ( Mensaje.ImagenEstado > 2 ) return true;
		if ( Permitida() ) return true;
		Soltar();
		Mensaje.ImagenEstado = 3;
		Mensaje.ImagenMotivo = "otro";
		return false;
	}

	private void Soltar()
	{
		CerrarDescarga();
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
		if ( !Permitida() || GenturyChatReglas.EsServidorDedicado( Networking.IsDedicatedServer, Networking.IsHost ) )
		{
			Fallar( "otro" );
			return;
		}
		reintentada = false;
		directa = Mensaje.Imagen;
		if ( GenturyChatImagenes.EsPaginaKlipy( directa ) )
		{
			string archivo = "gentury_chat/klipy.txt";
			string catalogo = FileSystem.Mounted.FileExists( archivo ) ? FileSystem.Mounted.ReadAllText( archivo ) : "";
			directa = GenturyChatImagenes.BuscarKlipy( Mensaje.Imagen, catalogo );
			if ( directa.Length > 0 ) PedirTextura();
			else if ( HayHttp() ) Descargar( Mensaje.Imagen, true );
			else Fallar( "klipy" );
			return;
		}
		if ( GenturyChatImagenes.EsPaginaTenor( directa ) )
		{
			if ( HayHttp() )
			{
				directa = "";
				Descargar( Mensaje.Imagen, true );
			}
			else PedirPorId();
			return;
		}
		PedirTextura();
	}

	// Algunos entornos de scripts exponen Texture.Load pero no la clase Http.
	private static bool HayHttp()
	{
		return Game.TypeLibrary.GetType( "Sandbox.Http" ) != null;
	}

	private void PedirPorId()
	{
		directa = GenturyChatImagenes.MedioDePaginaTenor( Mensaje.Imagen );
		if ( directa.Length == 0 ) Fallar( "error" );
		else PedirTextura();
	}

	private void PedirTextura()
	{
		try
		{
			Textura = Texture.Load( directa );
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

	// Breen no admite await dentro de try. Tick recoge el resultado y también libera el stream
	// cuando vence el plazo, se oculta la imagen o se retira la fila.
	private void Descargar( string url, bool pagina )
	{
		int restantes = (int)( ( SegundosDeCarga - ( RealTime.Now - CargaDesde ) ) * 1000f );
		if ( restantes <= 0 )
		{
			Fallar( "tiempo" );
			return;
		}
		cancelacion = new System.Threading.CancellationTokenSource( restantes );
		descarga = LeerWeb( url, pagina, cancelacion.Token );
	}

	private async System.Threading.Tasks.Task<byte[]> LeerWeb( string url, bool pagina, System.Threading.CancellationToken token )
	{
		Dictionary<string, string> cabeceras = new Dictionary<string, string>();
		cabeceras["Accept"] = pagina ? "text/html" : "image/gif, image/webp, image/png, image/jpeg";
		System.Threading.Tasks.Task<System.IO.Stream> peticion = Sandbox.Http.RequestStreamAsync( url, "GET", null, cabeceras, token );
		System.IO.Stream flujo = await peticion;
		if ( token.IsCancellationRequested )
		{
			flujo.Dispose();
			return null;
		}
		entrada = flujo;
		int limite = pagina ? GenturyChatImagenes.MaxBytesPagina : GenturyChatImagenes.MaxBytesReintento;
		System.Threading.Tasks.Task<byte[]> lectura = GenturyChatImagenes.Leer( flujo, limite, token );
		return await lectura;
	}

	private void CerrarDescarga()
	{
		if ( cancelacion == null ) return;
		cancelacion.Cancel();
		cancelacion.Dispose();
		cancelacion = null;
		if ( entrada != null ) entrada.Dispose();
		entrada = null;
		descarga = null;
	}

	private void Recibir()
	{
		if ( !descarga.IsCompleted ) return;
		if ( descarga.IsCanceled )
		{
			Fallar( "tiempo" );
			return;
		}
		byte[] datos = descarga.Exception == null ? descarga.Result : null;
		CerrarDescarga();
		if ( directa.Length == 0 )
		{
			bool klipy = GenturyChatImagenes.EsPaginaKlipy( Mensaje.Imagen );
			string html = datos == null ? "" : Encoding.UTF8.GetString( datos );
			directa = klipy ? GenturyChatImagenes.GifKlipy( html ) : GenturyChatImagenes.GifTenor( html );
			if ( directa.Length > 0 ) PedirTextura();
			else if ( klipy ) Fallar( "klipy" );
			else PedirPorId();
			return;
		}
		if ( datos == null || datos.Length == 0 )
		{
			Fallar( "error" );
			return;
		}
		string extension = GenturyChatImagenes.Formato( datos );
		if ( extension.Length == 0 )
		{
			Fallar( "error" );
			return;
		}
		// El decodificador nativo conserva los cuadros de GIF y WebP. El nombre es local y fijo,
		// en un sistema de archivos nuevo para no reutilizar la textura web provisoria en caché.
		BaseFileSystem memoria = FileSystem.CreateMemoryFileSystem();
		string nombre = "imagen" + extension;
		memoria.WriteAllBytes( nombre, datos );
		Textura = Texture.LoadFromFileSystem( nombre, memoria );
		if ( Textura == null ) Fallar( "error" );
	}

	// Un solo plazo para la página, la textura y el eventual segundo intento.
	private void Sondear()
	{
		if ( Mensaje == null || Mensaje.ImagenEstado != 1 ) return;
		if ( RealTime.Now - CargaDesde > SegundosDeCarga )
		{
			Fallar( "tiempo" );
			return;
		}
		if ( Mensaje.ImagenOculta || ( !Mensaje.ImagenPedida && !Mensaje.Automatica( sistema.Preferencias ) ) )
		{
			Soltar();
			Mensaje.ImagenEstado = 0;
			Pintar();
			return;
		}
		if ( descarga != null )
		{
			Recibir();
			return;
		}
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
	}

	// Terminó la carga: se muestra solo si sigue permitida y pasa MotivoCarga (sin error, no vacía, dentro del tope).
	public void AlCargar( bool error, int ancho, int alto )
	{
		if ( roto || Mensaje == null || sistema == null || Mensaje.ImagenEstado != 1 ) return;
		if ( !Permitida() )
		{
			Fallar( "otro" );
			return;
		}
		string motivo = GenturyChatImagenes.MotivoCarga( error, ancho, alto, GenturyChatImagenes.MaxLado );
		if ( motivo == "error" && !reintentada && GenturyChatImagenes.AdmiteReintento( directa )
			&& ( Mensaje.ImagenPedida || Mensaje.Automatica( sistema.Preferencias ) ) )
		{
			reintentada = true;
			Textura = null;
			if ( HayHttp() ) Descargar( directa, false );
			else
			{
				// Una segunda clave estable evita reutilizar el marcador 1 × 1 en caché.
				int ancla = directa.IndexOf( '#' );
				if ( ancla >= 0 ) directa = directa.Substring( 0, ancla );
				directa += directa.IndexOf( '?' ) < 0 ? "?gentury_retry=1" : "&gentury_retry=1";
				PedirTextura();
			}
			return;
		}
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
				Texto( textos, "genturychat-imagen-texto", TextoDeFallo( idioma, Mensaje.ImagenMotivo, GenturyChatImagenes.MaxLado ) );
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
		float tope = sistema != null ? (float)sistema.Preferencias.ImagenAlto : 220f;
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
		CerrarDescarga();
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
		CerrarDescarga();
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
			case "klipy": que = GenturyChatTextos.T( idioma, "carga_klipy" ); break;
			case "grande": que = GenturyChatTextos.T1( idioma, "carga_grande", "" + maxLado ); break;
			case "tiempo": que = GenturyChatTextos.T1( idioma, "carga_tiempo", "" + (int)SegundosDeCarga ); break;
			default: que = GenturyChatTextos.T( idioma, "carga_otro" ); break;
		}
		return GenturyChatTextos.T1( idioma, "imagen_no_se_pudo", que );
	}
}
