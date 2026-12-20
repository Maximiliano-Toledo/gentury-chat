// Los mensajes viajan por Chat.Say. Cada cliente reconoce y muestra sus propias imágenes.
// Solo se asigna un identificador de moderación a mensajes públicos, después de los demás addons.
public sealed class GenturyChatPendiente
{
	public ChatMessageEvent Evento;
	public Connection Quien;
	public string Url;
}

// Un número de moderación que llegó antes que su mensaje.
public sealed class GenturyChatIdentificacion
{
	public string SteamId;
	public string Url;
	public int Numero;
	public float Hasta;
	public bool Quitada;
}

public sealed class GenturyChatSistema : GameObjectSystem, IChatEvent
{
	public const string ArchivoPreferencias = "preferencias.txt";
	private const int MaxPendientes = 64;
	// Una identificación que llega antes que su mensaje espera hasta 5 segundos; nunca más de 32 a la vez.
	public const float EsperaIdentificacion = 5f;
	private const int MaxIdentificaciones = 32;

	// Verdadero desde la primera excepción en el camino del chat: el addon deja de suprimir y de tomar la tecla.
	public bool Roto { get; private set; }
	// Cuántos cuadros del juego pasaron: dos llegadas de una misma tecla en el mismo cuadro son una pulsación.
	public int Cuadro { get; private set; }
	public GenturyChatHistorial Historial { get; private set; }
	public GenturyChatPreferencias Preferencias { get; private set; }
	// La ventana enlazada (la del HUD, o una suelta). Nula mientras no hay.
	public GenturyChatVentana Ventana { get; private set; }

	// Costuras del laboratorio: el addon nunca las prende ni las lee; las pruebas las tocan por reflexión.
	// labCliente recibe como un cliente y labSolo hace de anfitrión solo, aunque corra en el servidor; labEnvio y
	// labDicho guardan lo último que se mandó por la red y lo último que pasó por Enviar.
	private bool labCliente;
	private bool labSolo;
	private string labEnvio;
	private string labDicho;

	private GenturyChatRed red;
	private bool preferenciasLeidas;
	private bool avisoSinGuardar;
	private string idioma;
	private string idiomaDe;
	private float proximoHud;
	private float proximaBusqueda;
	private int ultimaImagen;
	private readonly List<GenturyChatPendiente> pendientes = new List<GenturyChatPendiente>();
	private readonly List<GenturyChatIdentificacion> identificaciones = new List<GenturyChatIdentificacion>();
	// Quien juega solo: el oyente que va último, el mensaje que tiene que suprimir y el que ya suprimió.
	private GenturyChatUltimo ultimo;
	private ChatMessageEvent porSuprimir;
	private ChatMessageEvent suprimido;

	public GenturyChatSistema( Scene scene ) : base( scene )
	{
		Preferencias = new GenturyChatPreferencias();
		Historial = new GenturyChatHistorial( Preferencias.Historial );
		Action cuadro = AlCuadro;
		Listen( GameObjectSystem.Stage.StartUpdate, 0, cuadro, "GenturyChatSistema.AlCuadro" );
	}

	// El motor crea el sistema en toda escena (también vistas previas): solo trabaja en la de juego.
	private bool EnJuego()
	{
		return Game.IsPlaying && Scene == Game.ActiveScene && !Scene.IsEditor;
	}

	private bool EsAnfitrion()
	{
		return !labCliente && ( !Networking.IsActive || Networking.IsHost );
	}

	// Este proceso es el servidor dedicado: no tiene pantalla ni teclado. En la máquina de un jugador da falso
	// aunque la partida corra en un servidor dedicado. No mira labCliente: en el laboratorio tampoco hay pantalla.
	private bool SinPantalla()
	{
		return GenturyChatReglas.EsServidorDedicado( Networking.IsDedicatedServer, Networking.IsHost );
	}

	// Un servidor dedicado no tiene pantalla ni jugador: no muestra ni guarda mensajes.
	private bool EsDedicado()
	{
		return !labCliente && !labSolo && SinPantalla();
	}

	// Si hay alguien conectado además de esta máquina. También cuenta a quien todavía está entrando.
	private bool HayOtros()
	{
		if ( labSolo ) return false;
		Connection local = Connection.Local;
		foreach ( Connection c in Connection.All )
		{
			if ( local == null || c.Id != local.Id ) return true;
		}
		return false;
	}

	// Para lo que no es el camino del chat pero igual deja al jugador sin poder escribir.
	public void Fallar( string donde, string motivo )
	{
		if ( !Roto ) Log.Warning( "gentury-chat: falla en " + donde + " (" + motivo + "). Vuelve el chat original." );
		Roto = true;
	}

	public void Conectar( GenturyChatVentana ventana )
	{
		Ventana = ventana;
	}

	private bool VentanaViva()
	{
		return Ventana != null && Ventana.IsValid() && Ventana.Viva;
	}

	// «es» o «en»: la preferencia del jugador o, en automático, el idioma del juego.
	public string Idioma()
	{
		if ( idioma == null || idiomaDe != Preferencias.Idioma )
		{
			idiomaDe = Preferencias.Idioma;
			idioma = GenturyChatTextos.Idioma( Preferencias.Idioma, GenturyChatPuentes.IdiomaDetectado() );
		}
		return idioma;
	}

	// Si no se pudo, se avisa una vez, hasta que vuelva a andar.
	public void GuardarPreferencias()
	{
		if ( GenturyChatArchivos.Guardar( ArchivoPreferencias, Preferencias.Escribir() ) )
		{
			avisoSinGuardar = false;
			return;
		}
		if ( avisoSinGuardar || !VentanaViva() ) return;
		avisoSinGuardar = true;
		Ventana.AvisarRato( GenturyChatTextos.T( Idioma(), "preferencias_no_guardadas" ) );
	}

	private void Romper( string donde, Exception e )
	{
		if ( !Roto ) Log.Warning( "gentury-chat: falla en " + donde + " (" + e.Message + "). Vuelve el chat original." );
		Roto = true;
	}

	private void AlCuadro()
	{
		Cuadro++;
		try
		{
			Devolver();
			if ( !EnJuego() ) return;
			if ( EsAnfitrion() ) CuadroDelAnfitrion();
			if ( !EsDedicado() ) CuadroDelCliente();
		}
		catch ( Exception e )
		{
			Romper( "el cuadro", e );
		}
	}

	public void OnChatMessage( ChatMessageEvent e )
	{
		try
		{
			if ( e == null || !EnJuego() ) return;
			if ( EsAnfitrion() ) AnotarImagen( e );
			if ( !EsDedicado() && !Roto ) Recibir( e );
		}
		catch ( Exception error )
		{
			Romper( "un mensaje", error );
		}
	}

	// Lo que de verdad se manda: una línea, dentro del largo máximo del motor y sin partir un emoji.
	public void Enviar( string texto )
	{
		string limpio = GenturyChatTexto.ParaEnviar( texto, Sandbox.Platform.Chat.MaxMessageLength );
		if ( limpio.Length == 0 ) return;
		labDicho = limpio;
		if ( EsAnfitrion() && !EsDedicado() && !HayOtros() ) AsegurarUltimo();
		Sandbox.Platform.Chat.Say( limpio );
		Devolver();
	}

	// ---- Quien juega solo ----

	// Un addon que escucha después que este tiene que ver el mensaje sin suprimir: SUPERUSER no mira los que ya lo
	// están, y «!menu» no andaría. Por eso suprime un oyente aparte, que antes de cada envío se comprueba que sea el
	// último. Uno nuevo puede caer en el hueco que dejó otro borrado, antes que los demás: se agregan hasta que uno
	// queda al final y los que sobran se borran.
	private void AsegurarUltimo()
	{
		if ( EsElUltimo() ) return;
		GameObject objeto = new GameObject( true, "gentury_chat_ultimo" );
		objeto.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked | GameObjectFlags.Hidden;
		objeto.NetworkMode = NetworkMode.Never;
		for ( int i = 0; i < 16; i++ )
		{
			ultimo = objeto.AddComponent<GenturyChatUltimo>();
			if ( EsElUltimo() ) break;
		}
		List<GenturyChatUltimo> sobran = new List<GenturyChatUltimo>();
		foreach ( GenturyChatUltimo visto in Scene.GetAllComponents<GenturyChatUltimo>() )
		{
			if ( visto != ultimo ) sobran.Add( visto );
		}
		foreach ( GenturyChatUltimo viejo in sobran )
		{
			if ( viejo.GameObject == objeto ) viejo.Destroy();
			else viejo.GameObject.Destroy();
		}
	}

	private bool EsElUltimo()
	{
		if ( ultimo == null || !ultimo.IsValid() ) return false;
		IChatEvent final = null;
		Scene.RunEvent<IChatEvent>( x => final = x );
		return final == ultimo;
	}

	// Ya lo vieron todos. Si otro addon lo cortó o lo mostró solo a algunos, no se toca.
	public void AlFinal( GenturyChatUltimo quien, ChatMessageEvent e )
	{
		if ( quien != ultimo || e == null || e != porSuprimir ) return;
		porSuprimir = null;
		if ( e.Suppress || e.RecipientFilter != null ) return;
		Marcar( e, true );
		suprimido = e;
	}

	// El chat original ya no lo mostró: la marca vuelve a como la dejaron los demás, que la miran después (el registro
	// de SUPERUSER, y la moderación acá).
	private void Devolver()
	{
		if ( suprimido != null ) Marcar( suprimido, false );
		suprimido = null;
	}

	// El único lugar que toca la marca: lo comprueba verificar.py. Cuándo, lo dice GenturyChatReglas.DebeSuprimir.
	private static void Marcar( ChatMessageEvent e, bool suprimir )
	{
		e.Suppress = suprimir;
	}

	// ---- Anfitrión ----

	private void CuadroDelAnfitrion()
	{
		if ( !EsDedicado() && ( ultimo == null || !ultimo.IsValid() ) ) AsegurarUltimo();
		if ( pendientes.Count == 0 && red != null && red.IsValid() ) return;
		// Si falla la red de moderación, el chat y las vistas previas siguen disponibles.
		try
		{
			AsegurarRed();
			foreach ( GenturyChatPendiente p in pendientes ) Numerar( p );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: numerar imágenes: " + e.Message );
		}
		finally
		{
			pendientes.Clear();
		}
	}

	// El objeto de red lo crea el anfitrión, sin dueño y escondido para que sobreviva a la limpieza del mapa.
	// Si desaparece, se vuelve a crear.
	private void AsegurarRed()
	{
		if ( red != null && red.IsValid() ) return;
		if ( RealTime.Now < proximaBusqueda ) return;
		proximaBusqueda = RealTime.Now + 1f;
		red = GenturyChatRed.Buscar( Scene );
		if ( red == null )
		{
			GameObject objeto = new GameObject( true, "gentury_chat" );
			objeto.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
			red = objeto.AddComponent<GenturyChatRed>();
			objeto.NetworkSpawn( true, null );
		}
	}

	private void AnotarImagen( ChatMessageEvent e )
	{
		if ( e.Sender == null || string.IsNullOrEmpty( e.Message ) ) return;
		string url = GenturyChatImagenes.Primera( e.Message );
		if ( url.Length == 0 ) return;
		if ( pendientes.Count >= MaxPendientes ) return;
		GenturyChatPendiente p = new GenturyChatPendiente();
		p.Evento = e;
		p.Quien = e.Sender;
		p.Url = url;
		pendientes.Add( p );
	}

	private void Numerar( GenturyChatPendiente p )
	{
		if ( p.Quien == null || p.Evento.Suppress || p.Evento.RecipientFilter != null ) return;
		if ( red == null || !red.IsValid() ) return;
		red.Identificar( "" + p.Quien.SteamId, p.Url, ++ultimaImagen );
	}

	// El trabajo de GenturyChatRed.PedirQuitar: un admin saca una imagen a todos.
	public void AplicarQuitar( Connection quien, int imagenNumero )
	{
		if ( !EsAnfitrion() || quien == null || !GenturyChatPuentes.EsAdmin( quien ) ) return;
		if ( imagenNumero < 1 || imagenNumero > ultimaImagen ) return;
		labEnvio = "quitar|" + imagenNumero;
		if ( red != null && red.IsValid() ) red.Quitar( imagenNumero );
	}

	// ---- Cliente ----

	private void CuadroDelCliente()
	{
		if ( !preferenciasLeidas )
		{
			preferenciasLeidas = true;
			Preferencias = GenturyChatPreferencias.Leer( GenturyChatArchivos.Leer( ArchivoPreferencias ) );
			Historial.CambiarTope( Preferencias.Historial );
			if ( VentanaViva() ) Ventana.Rehacer();
		}
		PodarIdentificaciones();
		if ( SinPantalla() ) return;
		AsegurarHud();
		Teclas();
	}

	// El objeto de la ventana vive solo en esta máquina: ni se guarda ni viaja por la red.
	// Se busca en la escena en vez de guardar la referencia, porque una recarga de scripts cambia el sistema.
	private void AsegurarHud()
	{
		if ( VentanaViva() && Ventana.Sistema == this ) return;
		if ( RealTime.Now < proximoHud ) return;
		proximoHud = RealTime.Now + 1f;
		GenturyChatHud hud = null;
		foreach ( GenturyChatHud visto in Scene.GetAllComponents<GenturyChatHud>() )
		{
			if ( visto.IsValid() ) hud = visto;
		}
		if ( hud == null )
		{
			GameObject objeto = new GameObject( true, "gentury_chat_hud" );
			objeto.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			objeto.NetworkMode = NetworkMode.Never;
			ScreenPanel pantalla = objeto.AddComponent<ScreenPanel>();
			pantalla.ZIndex = 150;
			objeto.AddComponent<GenturyChatHud>();
			return;
		}
		if ( hud.Ventana != null && hud.Ventana.IsValid() && hud.Ventana.Sistema != this ) hud.Ventana.Enlazar( this );
	}

	// La misma tecla que el chat original. Si se reemplaza, se consume para que el original no se abra;
	// si no, la tecla de chat queda para el original y el addon se abre con la de las preferencias del jugador.
	// Esa se mira al soltarla: si se abriera al apretarla, la letra quedaría escrita en la caja.
	private void Teclas()
	{
		if ( !VentanaViva() || Roto ) return;
		if ( Ventana.Abierta )
		{
			Input.AnalogLook = Angles.Zero;
			Input.EscapePressed = false;
			return;
		}
		bool pausa = Game.IsMainMenuVisible;
		if ( !Preferencias.Reemplazar )
		{
			bool soltada = Input.Keyboard.Released( GenturyChatPreferencias.TeclaValida( Preferencias.Tecla ) );
			if ( GenturyChatReglas.AbrirConOtraTecla( soltada, true, false, false, Roto, pausa ) ) Ventana.Abrir();
			return;
		}
		if ( GenturyChatReglas.TomarTecla( Input.Pressed( "chat" ), true, false, true, Roto, pausa ) )
		{
			Input.Clear( "chat" );
			Input.ReleaseAction( "chat" );
			Ventana.Abrir();
		}
	}

	// Un mensaje en esta máquina. El orden importa: primero se muestra y después se suprime;
	// si mostrar falla, la excepción sube y el chat original lo recibe.
	private void Recibir( ChatMessageEvent e )
	{
		Connection de = e.Sender;
		int tipo = 0;
		string nombre = "";
		string steamId = "";
		string texto = e.Message ?? "";
		if ( de == null )
		{
			tipo = 1;
			texto = GenturyChatReglas.Aviso( texto, Idioma() );
		}
		else if ( de.IsDedicatedServer )
		{
			tipo = 2;
			nombre = GenturyChatTextos.T( Idioma(), "servidor" );
		}
		else
		{
			nombre = de.DisplayName ?? "";
			steamId = "" + de.SteamId;
		}
		GenturyChatMensaje m = Historial.Agregar( tipo, nombre, steamId, texto, DateTime.Now.ToString( "HH:mm" ) );
		GenturyChatPuentes.ConsultarPrefijo( Scene, m );
		AplicarIdentificaciones( m );
		bool viva = VentanaViva();
		if ( viva ) Ventana.Agregar( m );
		if ( GenturyChatReglas.DebeSuprimir( EsAnfitrion(), EsDedicado(), de == null, HayOtros(), viva, Preferencias.Reemplazar ) )
		{
			if ( EsAnfitrion() && de != null ) porSuprimir = e;
			else Marcar( e, true );
		}
	}

	// La imagen ya es visible sin número. El número permite quitarla puntualmente si hace falta.
	public void AlIdentificar( string steamId, string url, int imagenNumero )
	{
		if ( !IdentificacionValida( steamId, url, imagenNumero ) ) return;
		if ( Historial.PorImagen( imagenNumero ) != null ) return;
		PodarIdentificaciones();
		foreach ( GenturyChatIdentificacion c in identificaciones )
		{
			if ( c.Numero == imagenNumero ) return;
		}
		GenturyChatMensaje m = Historial.SinNumero( steamId, url, RealTime.Now - EsperaIdentificacion );
		if ( m != null )
		{
			m.ImagenNumero = imagenNumero;
			return;
		}
		if ( identificaciones.Count >= MaxIdentificaciones ) identificaciones.RemoveAt( 0 );
		GenturyChatIdentificacion nueva = new GenturyChatIdentificacion();
		nueva.SteamId = steamId;
		nueva.Url = url;
		nueva.Numero = imagenNumero;
		nueva.Hasta = RealTime.Now + EsperaIdentificacion;
		identificaciones.Add( nueva );
	}

	private bool IdentificacionValida( string steamId, string url, int imagenNumero )
	{
		if ( imagenNumero < 1 || string.IsNullOrEmpty( steamId ) || steamId.Length > 20 ) return false;
		if ( string.IsNullOrEmpty( url ) || url.Length > Sandbox.Platform.Chat.MaxMessageLength ) return false;
		return GenturyChatImagenes.Admite( url );
	}

	private void PodarIdentificaciones()
	{
		float ahora = RealTime.Now;
		for ( int i = identificaciones.Count - 1; i >= 0; i-- )
		{
			if ( identificaciones[i].Hasta < ahora ) identificaciones.RemoveAt( i );
		}
	}

	private void AplicarIdentificaciones( GenturyChatMensaje m )
	{
		if ( m.Imagen.Length == 0 || identificaciones.Count == 0 ) return;
		PodarIdentificaciones();
		for ( int i = 0; i < identificaciones.Count; i++ )
		{
			GenturyChatIdentificacion c = identificaciones[i];
			if ( c.SteamId != m.SteamId || c.Url != m.Imagen ) continue;
			m.ImagenNumero = c.Numero;
			if ( c.Quitada ) m.ImagenEstado = 4;
			identificaciones.RemoveAt( i );
			return;
		}
	}

	// Un admin la quitó: deja de verse para todos, también si se estaba cargando o si todavía esperaba su mensaje.
	public void AlQuitar( int imagenNumero )
	{
		if ( imagenNumero < 1 ) return;
		for ( int i = identificaciones.Count - 1; i >= 0; i-- )
		{
			if ( identificaciones[i].Numero == imagenNumero ) identificaciones[i].Quitada = true;
		}
		GenturyChatMensaje m = Historial.PorImagen( imagenNumero );
		if ( m == null ) return;
		m.ImagenEstado = 4;
		m.ImagenMotivo = "";
		if ( VentanaViva() ) Ventana.ActualizarImagen( m );
	}

	// «No mostrar imágenes»: se guarda, las imágenes se van (al borrarse sueltan su textura) y vuelven los enlaces. Lo
	// anotado en los mensajes queda, para cuando el jugador las prenda de nuevo.
	public void ApagarImagenes()
	{
		Preferencias.Imagenes = false;
		GuardarPreferencias();
		for ( int i = 0; i < Historial.Cantidad; i++ )
		{
			GenturyChatMensaje m = Historial.En( i );
			if ( m.ImagenEstado == 1 || m.ImagenEstado == 2 ) m.ImagenEstado = 0;
			m.ImagenPedida = false;
		}
		if ( VentanaViva() ) Ventana.Rehacer();
	}
}
