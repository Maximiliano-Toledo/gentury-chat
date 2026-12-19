// gentury-chat: el sistema de escena. Escucha el chat del motor, decide en el anfitrión qué imágenes se
// conceden y guarda los ajustes. Todo sale por Chat.Say, el mismo camino que el chat original.
// Regla de oro: si algo falla en el camino del chat, queda Roto y el chat original sigue como siempre.

// Una imagen que alguien pegó, a decidir en el cuadro siguiente (cuando los demás addons ya miraron el mensaje).
public sealed class GenturyChatPendiente
{
	public ChatMessageEvent Evento;
	public Connection Quien;
	public string Url;
}

// Una imagen concedida cuyo mensaje todavía no llegó a esta máquina. Se aplica si llega antes de «Hasta».
public sealed class GenturyChatConcesion
{
	public string SteamId;
	public string Url;
	public int Numero;
	public float Hasta;
}

public sealed class GenturyChatSistema : GameObjectSystem, IChatEvent
{
	public const string ArchivoAjustes = "ajustes.txt";
	public const string ArchivoPreferencias = "preferencias.txt";
	// Un pedido de ajustes por segundo y una imagen cada diez, por conexión.
	public const float EsperaAjustes = 1f;
	public const float EsperaImagen = 10f;
	private const int MaxPendientes = 64;
	// Una concesión que llega antes que su mensaje espera hasta 5 segundos; nunca más de 32 a la vez.
	public const float EsperaConcesion = 5f;
	private const int MaxConcesiones = 32;

	// Verdadero desde la primera excepción en el camino del chat: el addon deja de suprimir y de tomar la tecla.
	public bool Roto { get; private set; }
	// Cuántos cuadros del juego pasaron: dos llegadas de una misma tecla en el mismo cuadro son una pulsación.
	public int Cuadro { get; private set; }
	public GenturyChatAjustes Ajustes { get; private set; }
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
	private bool cargado;
	private bool preferenciasLeidas;
	private bool avisoSinGuardar;
	private string ajustesVistos;
	private string idioma;
	private string idiomaDe;
	private float proximoHud;
	private float proximaBusqueda;
	private int ultimaImagen;
	private readonly List<GenturyChatPendiente> pendientes = new List<GenturyChatPendiente>();
	private readonly Dictionary<Guid, float> pedidos = new Dictionary<Guid, float>();
	private readonly Dictionary<Guid, float> imagenes = new Dictionary<Guid, float>();
	private readonly List<GenturyChatConcesion> concesiones = new List<GenturyChatConcesion>();
	// Quien juega solo: el oyente que va último, el mensaje que tiene que suprimir y el que ya suprimió.
	private GenturyChatUltimo ultimo;
	private ChatMessageEvent porSuprimir;
	private ChatMessageEvent suprimido;
	// Los mensajes con el enlace escondido, a la espera de la respuesta del anfitrión.
	private readonly List<GenturyChatMensaje> esperando = new List<GenturyChatMensaje>();

	public GenturyChatSistema( Scene scene ) : base( scene )
	{
		Ajustes = new GenturyChatAjustes();
		Historial = new GenturyChatHistorial( Ajustes.Historial );
		Preferencias = new GenturyChatPreferencias();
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
	// de SUPERUSER, y la imagen acá).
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
		if ( !cargado )
		{
			cargado = true;
			Ajustes = GenturyChatAjustes.Leer( GenturyChatArchivos.Leer( ArchivoAjustes ) );
			Historial.CambiarTope( Ajustes.Historial );
		}
		AsegurarRed();
		if ( !EsDedicado() && ( ultimo == null || !ultimo.IsValid() ) ) AsegurarUltimo();
		while ( pendientes.Count > 0 )
		{
			GenturyChatPendiente p = pendientes[0];
			pendientes.RemoveAt( 0 );
			Decidir( p );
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
		red.Ajustes = Ajustes.Escribir();
	}

	private bool HayRed()
	{
		return red != null && red.IsValid();
	}

	private void AnotarImagen( ChatMessageEvent e )
	{
		if ( e.Sender == null || string.IsNullOrEmpty( e.Message ) ) return;
		string url = GenturyChatEnlaces.Primero( e.Message );
		if ( url.Length == 0 || !GenturyChatImagenes.PareceImagen( url ) ) return;
		if ( pendientes.Count >= MaxPendientes ) return;
		GenturyChatPendiente p = new GenturyChatPendiente();
		p.Evento = e;
		p.Quien = e.Sender;
		p.Url = url;
		pendientes.Add( p );
	}

	private void Decidir( GenturyChatPendiente p )
	{
		// Si otro addon lo suprimió (un silenciado) o lo mostró solo a algunos, la imagen no se concede.
		Connection quien = p.Quien;
		if ( quien == null ) return;
		if ( p.Evento.Suppress ) return;
		if ( p.Evento.RecipientFilter != null )
		{
			Negar( p );
			return;
		}
		bool admin = GenturyChatPuentes.EsAdmin( quien );
		string rangos = admin ? "" : GenturyChatPuentes.Rangos( quien );
		if ( !GenturyChatReglas.PuedeImagen( Ajustes.Imagenes, admin, rangos, Ajustes.ImagenesRangos ) )
		{
			Rechazar( quien, "permiso", p.Url );
			Negar( p );
			return;
		}
		string motivo = GenturyChatImagenes.Motivo( p.Url, Ajustes.Sitios );
		if ( motivo.Length > 0 )
		{
			Rechazar( quien, motivo, p.Url );
			return;
		}
		float ahora = RealTime.Now;
		float ultima;
		if ( imagenes.TryGetValue( quien.Id, out ultima ) && GenturyChatReglas.MuyPronto( ahora, ultima, EsperaImagen ) )
		{
			Rechazar( quien, "espera", p.Url );
			Negar( p );
			return;
		}
		if ( imagenes.Count > 256 ) imagenes.Clear();
		imagenes[quien.Id] = ahora;
		ultimaImagen++;
		string steamId = "" + quien.SteamId;
		labEnvio = "concesion|" + steamId + "|" + p.Url + "|" + ultimaImagen;
		if ( HayRed() ) red.Concesion( steamId, p.Url, ultimaImagen );
	}

	// Les avisa a los que recibieron el mensaje que no habrá imagen, para que muestren el enlace ya. Solo hace falta
	// cuando lo tienen escondido. Si el mensaje fue para algunos, el aviso (que lleva la dirección) va solo a esos.
	private void Negar( GenturyChatPendiente p )
	{
		if ( !HayRed() || GenturyChatReglas.EsperaImagen( p.Url, Ajustes, true ).Length == 0 ) return;
		string steamId = "" + p.Quien.SteamId;
		if ( p.Evento.RecipientFilter == null )
		{
			red.SinImagen( steamId, p.Url );
			return;
		}
		foreach ( Connection c in Connection.All )
		{
			if ( !p.Evento.RecipientFilter( c ) ) continue;
			if ( Connection.Local != null && c.Id == Connection.Local.Id )
			{
				AlNegar( steamId, p.Url );
				continue;
			}
			using ( Rpc.FilterInclude( c ) )
			{
				red.SinImagen( steamId, p.Url );
			}
		}
	}

	// El rechazo se le avisa solo a quien mandó.
	private void Rechazar( Connection quien, string motivo, string url )
	{
		labEnvio = "rechazo|" + motivo + "|" + url;
		if ( Connection.Local != null && quien.Id == Connection.Local.Id )
		{
			AlRechazar( motivo, url );
			return;
		}
		if ( !HayRed() ) return;
		using ( Rpc.FilterInclude( quien ) )
		{
			red.Rechazo( motivo, url );
		}
	}

	// El trabajo de GenturyChatRed.PedirAjustes: permiso primero, tope de largo, límite de frecuencia y valores acotados.
	public void AplicarAjustes( Connection quien, string valores )
	{
		if ( !EsAnfitrion() || quien == null || !GenturyChatPuentes.EsAdmin( quien ) ) return;
		if ( valores == null || valores.Length > 2000 ) return;
		float ahora = RealTime.Now;
		float ultimo;
		if ( pedidos.TryGetValue( quien.Id, out ultimo ) && GenturyChatReglas.MuyPronto( ahora, ultimo, EsperaAjustes ) ) return;
		if ( pedidos.Count > 256 ) pedidos.Clear();
		pedidos[quien.Id] = ahora;
		Ajustes = GenturyChatAjustes.Leer( valores );
		Historial.CambiarTope( Ajustes.Historial );
		GenturyChatArchivos.Guardar( ArchivoAjustes, Ajustes.Escribir() );
		if ( HayRed() ) red.Ajustes = Ajustes.Escribir();
		// El anfitrión no sigue la cadena (ver SeguirAjustes): su ventana se rehace acá, como la de los demás.
		if ( VentanaViva() ) Ventana.Rehacer();
	}

	// El trabajo de GenturyChatRed.PedirQuitar: un admin saca una imagen a todos.
	public void AplicarQuitar( Connection quien, int imagenNumero )
	{
		if ( !EsAnfitrion() || quien == null || !GenturyChatPuentes.EsAdmin( quien ) ) return;
		if ( imagenNumero < 1 || imagenNumero > ultimaImagen ) return;
		labEnvio = "quitar|" + imagenNumero;
		if ( HayRed() ) red.Quitar( imagenNumero );
	}

	// ---- Cliente ----

	private void CuadroDelCliente()
	{
		if ( !preferenciasLeidas )
		{
			preferenciasLeidas = true;
			Preferencias = GenturyChatPreferencias.Leer( GenturyChatArchivos.Leer( ArchivoPreferencias ) );
			if ( VentanaViva() ) Ventana.Rehacer();
		}
		if ( !EsAnfitrion() ) SeguirAjustes();
		PodarConcesiones();
		VencerEsperas();
		if ( SinPantalla() ) return;
		AsegurarHud();
		Teclas();
	}

	// Los ajustes llegan por la cadena sincronizada del objeto de red; cuando cambia, se vuelven a leer.
	private void SeguirAjustes()
	{
		if ( !HayRed() )
		{
			if ( RealTime.Now < proximaBusqueda ) return;
			proximaBusqueda = RealTime.Now + 1f;
			red = GenturyChatRed.Buscar( Scene );
			if ( red == null ) return;
		}
		string cadena = red.Ajustes;
		if ( cadena == null || cadena == ajustesVistos ) return;
		ajustesVistos = cadena;
		Ajustes = GenturyChatAjustes.Leer( cadena );
		Historial.CambiarTope( Ajustes.Historial );
		if ( VentanaViva() ) Ventana.Rehacer();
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
		if ( !Ajustes.Reemplazar )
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
		if ( tipo == 0 )
		{
			m.Espera = GenturyChatReglas.EsperaImagen( texto, Ajustes, Preferencias.Imagenes );
			if ( m.Espera.Length > 0 ) esperando.Add( m );
		}
		AplicarConcesiones( m );
		bool viva = VentanaViva();
		if ( viva ) Ventana.Agregar( m );
		if ( GenturyChatReglas.DebeSuprimir( EsAnfitrion(), EsDedicado(), de == null, HayOtros(), viva, Ajustes.Reemplazar ) )
		{
			if ( EsAnfitrion() && de != null ) porSuprimir = e;
			else Marcar( e, true );
		}
	}

	// ---- Lo que llega del anfitrión ----

	// El anfitrión concedió la imagen de un mensaje. Acá se vuelve a validar con los ajustes de esta máquina: si
	// algo no cierra, el mensaje queda como texto. Solo se pone en un mensaje de ese jugador recién llegado (dentro
	// de EsperaConcesion), que todavía no tiene imagen y que contiene esa dirección; si no hay, la concesión espera
	// a que llegue. Un mensaje más viejo con la misma dirección (uno rechazado por «espera») no la recibe.
	// La preferencia «mostrar imágenes» no se mira acá: la imagen se anota igual en el mensaje (para que un admin la
	// pueda quitar y para que, si el jugador las vuelve a prender, aparezca el recuadro), pero con las imágenes
	// apagadas la fila no arma nada y nada se baja.
	public void AlConceder( string steamId, string url, int imagenNumero )
	{
		if ( !ConcesionValida( steamId, url, imagenNumero ) ) return;
		if ( Historial.PorImagen( imagenNumero ) != null ) return;
		PodarConcesiones();
		foreach ( GenturyChatConcesion c in concesiones )
		{
			if ( c.Numero == imagenNumero ) return;
		}
		GenturyChatMensaje m = Historial.UltimoDe( steamId, url );
		if ( m != null && RealTime.Now - m.Llegada <= EsperaConcesion )
		{
			PonerImagen( m, url, imagenNumero );
			return;
		}
		if ( concesiones.Count >= MaxConcesiones ) concesiones.RemoveAt( 0 );
		GenturyChatConcesion nueva = new GenturyChatConcesion();
		nueva.SteamId = steamId;
		nueva.Url = url;
		nueva.Numero = imagenNumero;
		nueva.Hasta = RealTime.Now + EsperaConcesion;
		concesiones.Add( nueva );
	}

	private bool ConcesionValida( string steamId, string url, int imagenNumero )
	{
		if ( imagenNumero < 1 || string.IsNullOrEmpty( steamId ) || steamId.Length > 20 ) return false;
		if ( string.IsNullOrEmpty( url ) || url.Length > Sandbox.Platform.Chat.MaxMessageLength ) return false;
		return Ajustes.Imagenes && GenturyChatImagenes.Motivo( url, Ajustes.Sitios ) == "";
	}

	private void PodarConcesiones()
	{
		float ahora = RealTime.Now;
		for ( int i = concesiones.Count - 1; i >= 0; i-- )
		{
			if ( concesiones[i].Hasta < ahora ) concesiones.RemoveAt( i );
		}
	}

	// Un mensaje que acaba de llegar: si tiene una concesión esperando, se le pone. Si algo falla, el mensaje
	// queda como texto y el chat sigue.
	private void AplicarConcesiones( GenturyChatMensaje m )
	{
		try
		{
			if ( concesiones.Count == 0 || m.Tipo != 0 || m.SteamId.Length == 0 ) return;
			PodarConcesiones();
			for ( int i = 0; i < concesiones.Count; i++ )
			{
				GenturyChatConcesion c = concesiones[i];
				if ( c.SteamId != m.SteamId || m.Texto.IndexOf( c.Url, StringComparison.Ordinal ) < 0 ) continue;
				concesiones.RemoveAt( i );
				if ( ConcesionValida( c.SteamId, c.Url, c.Numero ) && Historial.PorImagen( c.Numero ) == null )
				{
					PonerImagen( m, c.Url, c.Numero );
				}
				return;
			}
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: aplicar una imagen concedida: " + e.Message );
		}
	}

	// El anfitrión no concedió la imagen: el enlace vuelve.
	public void AlNegar( string steamId, string url )
	{
		GenturyChatMensaje m = Historial.EsperandoDe( steamId, url );
		if ( m != null ) DejarDeEsperar( m );
	}

	private void DejarDeEsperar( GenturyChatMensaje m )
	{
		esperando.Remove( m );
		if ( m.Espera.Length == 0 ) return;
		m.Espera = "";
		if ( VentanaViva() ) Ventana.ActualizarImagen( m );
	}

	// Si el anfitrión no contestó, el enlace vuelve justo cuando la concesión ya no se aceptaría (EsperaConcesion):
	// así nunca se ve y después desaparece.
	private void VencerEsperas()
	{
		for ( int i = esperando.Count - 1; i >= 0; i-- )
		{
			if ( RealTime.Now - esperando[i].Llegada > EsperaConcesion ) DejarDeEsperar( esperando[i] );
		}
	}

	private void PonerImagen( GenturyChatMensaje m, string url, int imagenNumero )
	{
		esperando.Remove( m );
		m.Espera = "";
		m.Imagen = url;
		m.ImagenNumero = imagenNumero;
		m.ImagenEstado = 0;
		m.ImagenMotivo = "";
		if ( VentanaViva() ) Ventana.ActualizarImagen( m );
	}

	// Solo le llega a quien mandó la imagen: un aviso que dice qué pasó y qué hacer.
	public void AlRechazar( string motivo, string url )
	{
		if ( string.IsNullOrEmpty( motivo ) || !VentanaViva() ) return;
		Ventana.AvisarRato( GenturyChatImagen.TextoDeRechazo( Idioma(), motivo, Ajustes.Sitios, (int)EsperaImagen ) );
	}

	// Un admin la quitó: deja de verse para todos, también si se estaba cargando o si todavía esperaba su mensaje.
	public void AlQuitar( int imagenNumero )
	{
		if ( imagenNumero < 1 ) return;
		for ( int i = concesiones.Count - 1; i >= 0; i-- )
		{
			if ( concesiones[i].Numero == imagenNumero ) concesiones.RemoveAt( i );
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
