// gentury-chat: la ventana. Cerrada muestra las últimas filas un rato y no recibe el ratón; abierta
// muestra el historial entero con desplazamiento. Se abre con la tecla de chat (la toma el sistema) y se
// cierra con Escape o al perder el foco. Abierta, un clic en una fila copia su texto y el clic derecho
// abre el menú de copiar; también se pueden marcar varios y copiarlos juntos. El engranaje de la cabecera
// abre los ajustes. Se mueve arrastrando la cabecera y se agranda desde la esquina que da al centro de la pantalla.
public sealed class GenturyChatVentana : Sandbox.UI.Panel
{
	// Con la ventana cerrada, cada fila se va a los 8 segundos, como en el chat original.
	public const float SegundosALaVista = 8f;
	private const float SegundosDeCartel = 1.6f;
	private const float SegundosDeCartelLargo = 7f;
	// Sin el puente del juego, lo copiado espera este tiempo a que el jugador apriete Ctrl+C.
	private const float SegundosDePendiente = 6f;

	// Verdadero cuando terminó de armarse sin excepción. Si no, el sistema no suprime ni toma la tecla.
	public bool Viva { get; private set; }
	public bool Abierta { get; private set; }
	public GenturyChatSistema Sistema { get; private set; }
	public GenturyChatCaja Caja { get; private set; }
	// El panel de emojis se arma la primera vez que se abre. Nulo hasta entonces.
	public GenturyChatEmojisPanel Emojis { get; private set; }
	// El menú de clic derecho se arma la primera vez que se abre, encima de la ventana. Nulo hasta entonces.
	public GenturyChatMenu Menu { get; private set; }
	// El panel de ajustes existe solo mientras está abierto: cerrado se borra. Nulo sin abrir.
	public GenturyChatAjustesPanel AjustesPanel { get; private set; }
	// Lo escrito en «Servidor» sin guardar, mientras el panel está cerrado. Dura lo que dura la sesión.
	public GenturyChatAjustesBorrador BorradorDeAjustes;

	// Costuras del laboratorio: el addon nunca las prende ni las lee; las pruebas las tocan por reflexión.
	// labCopiado es lo último que se mandó a copiar, haya llegado al portapapeles o quedado esperando Ctrl+C;
	// labSinPuente hace como si el puente del juego no pudiera copiar.
	private string labCopiado;
	private bool labSinPuente;

	private Sandbox.UI.Label titulo;
	private GenturyChatAgarre cabecera;
	private GenturyChatLista lista;
	private Sandbox.UI.Panel nuevos;
	private Sandbox.UI.Label nuevosTexto;
	private Sandbox.UI.Panel cartel;
	private Sandbox.UI.Label cartelTexto;
	private Sandbox.UI.Panel sugerencias;
	private Sandbox.UI.Label contador;
	private Sandbox.UI.Panel botonEmojis;
	private Sandbox.UI.Panel botonAjustes;
	private Sandbox.UI.Panel medio;
	// La barra de la selección se arma al empezar a seleccionar y se borra al terminar. Nula sin selección.
	private Sandbox.UI.Panel seleccion;
	private Sandbox.UI.Label seleccionCopiar;
	private readonly List<GenturyChatFila> filas = new List<GenturyChatFila>();
	// Los números de los mensajes marcados; mientras haya alguno, la ventana está seleccionando.
	private readonly List<int> marcados = new List<int>();
	private int ultimoMarcado;
	private readonly List<Sandbox.UI.Panel> fichas = new List<Sandbox.UI.Panel>();
	// Paneles que tenían el teclado al borrarlos: escondidos hasta que el motor le da el foco a otro (ver Retirar).
	private readonly List<Sandbox.UI.Panel> retirados = new List<Sandbox.UI.Panel>();
	private readonly List<string> sugeridos = new List<string>();
	private int sugerida;
	private string pendiente = "";
	private float pendienteHasta;
	private int sinVer;
	private float cartelHasta;
	private float abiertaDesde;
	private int cuadroAbierta;
	private bool tuvoFoco;
	// Una pulsación de Escape puede llegar por dos caminos del motor y a dos paneles distintos (la primera cierra
	// los ajustes y le da el teclado a la caja): la hora y el cuadro del último atendido son uno para toda la ventana.
	private float ultimoEscape = -1f;
	private int cuadroEscape = -1;
	private float cajaPedidaEn = -100f;
	private const float SegundosDePedido = 0.3f;
	private const int CuadrosParaElFoco = 3;

	// Dónde está y cuánto mide, en píxeles de diseño; y la esquina de la pantalla que le toca (ver GenturyChatLugar).
	public GenturyChatMarco Marco { get; private set; }
	public int Esquina { get; private set; }
	public bool Arrastrando { get; private set; }
	private float pantallaAncho;
	private float pantallaAlto;
	private bool agrandando;
	private Vector2 arrastreDesde;
	private GenturyChatMarco arrastreInicio;
	// La hoja de estilos del tema que se ve (ver GenturyChatHojaTema).
	private readonly GenturyChatHojaTema hojaTema = new GenturyChatHojaTema();
	// Las imágenes que se están cargando: a lo sumo GenturyChatImagenes.MaxCargas a la vez.
	private readonly List<GenturyChatImagen> cargas = new List<GenturyChatImagen>();

	public GenturyChatVentana()
	{
		try
		{
			Armar();
			Viva = true;
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: la ventana no se pudo armar (" + e.Message + "). Queda el chat original." );
		}
	}

	private void Armar()
	{
		hojaTema.Poner( this, new GenturyChatTema() );
		AddClass( "genturychat" );
		// Toma el teclado solo para esperar Ctrl+C; Tab no se detiene en ella.
		AcceptsFocus = true;
		TabIndex = -1;

		Marco = new GenturyChatMarco( 0f, 0f, GenturyChatLugar.AnchoDeFabrica, GenturyChatLugar.AltoDeFabrica );
		cabecera = AddChild<GenturyChatAgarre>( "genturychat-cabecera" );
		Sandbox.UI.IconPanel mover = cabecera.AddChild<Sandbox.UI.IconPanel>( "genturychat-cabecera-mover" );
		mover.Text = "drag_indicator";
		titulo = cabecera.AddChild<Sandbox.UI.Label>( "genturychat-titulo" );
		botonAjustes = Boton( cabecera, "genturychat-boton-ajustes", "settings", () => AlternarAjustes() );
		cabecera.Enlazar( this, false, botonAjustes );

		medio = AddChild<Sandbox.UI.Panel>( "genturychat-medio" );
		lista = medio.AddChild<GenturyChatLista>( "genturychat-lista" );
		lista.PreferScrollToBottom = true;
		lista.Enlazar( this );

		GenturyChatBoton botonNuevos = medio.AddChild<GenturyChatBoton>( "genturychat-nuevos" );
		botonNuevos.Enlazar( () => BajarAlFinal() );
		nuevos = botonNuevos;
		// Escondido (transparente) no es una parada de Tab.
		nuevos.TabIndex = -1;
		Sandbox.UI.IconPanel flecha = nuevos.AddChild<Sandbox.UI.IconPanel>( "genturychat-nuevos-icono" );
		flecha.Text = "arrow_downward";
		nuevosTexto = nuevos.AddChild<Sandbox.UI.Label>( "genturychat-nuevos-texto" );

		cartel = medio.AddChild<Sandbox.UI.Panel>( "genturychat-cartel" );
		cartelTexto = cartel.AddChild<Sandbox.UI.Label>( "genturychat-cartel-texto" );

		sugerencias = medio.AddChild<Sandbox.UI.Panel>( "genturychat-sugerencias" );

		Sandbox.UI.Panel pie = AddChild<Sandbox.UI.Panel>( "genturychat-pie" );
		Caja = pie.AddChild<GenturyChatCaja>( "genturychat-campo genturychat-caja" );
		Caja.Enlazar( this, null );
		contador = pie.AddChild<Sandbox.UI.Label>( "genturychat-contador" );
		botonEmojis = Boton( pie, "genturychat-boton-emojis", "mood", () => AlternarEmojis() );

		GenturyChatAgarre esquina = AddChild<GenturyChatAgarre>( "genturychat-esquina" );
		esquina.AddChild<Sandbox.UI.Panel>( "genturychat-esquina-marca" );
		esquina.Enlazar( this, true, null );
		PonerEsquina( 0 );
		Aplicar();
	}

	// Un botón de ícono. Todos los de la ventana salen de acá, para que sean iguales.
	private static Sandbox.UI.Panel Boton( Sandbox.UI.Panel donde, string clase, string icono, Action alTocar )
	{
		GenturyChatBoton boton = donde.AddChild<GenturyChatBoton>( "genturychat-boton " + clase );
		boton.Enlazar( alTocar );
		Sandbox.UI.IconPanel dibujo = boton.AddChild<Sandbox.UI.IconPanel>( "genturychat-boton-icono" );
		dibujo.Text = icono;
		return boton;
	}

	public void Enlazar( GenturyChatSistema sistema )
	{
		Sistema = sistema;
		Caja.Enlazar( this, sistema );
		if ( sistema != null ) sistema.Conectar( this );
		Rehacer();
	}

	public string Idioma()
	{
		return Sistema != null ? Sistema.Idioma() : "en";
	}

	// Lo que depende de las preferencias y de los ajustes: lugar, letra, tema, textos fijos.
	private void Aplicar()
	{
		int letra = Sistema != null ? Sistema.Preferencias.Letra : 1;
		Ubicar( true );
		for ( int i = 0; i < 3; i++ ) SetClass( "genturychat-letra" + i, i == letra );
		PonerTema();
		SetClass( "genturychat-sin-reemplazo", Sistema != null && !Sistema.Ajustes.Reemplazar );
		string idioma = Idioma();
		titulo.Text = GenturyChatTextos.T( idioma, "titulo" );
		nuevosTexto.Text = GenturyChatTextos.T( idioma, "nuevos" );
		Caja.Placeholder = GenturyChatTextos.T( idioma, "escribir" );
		botonEmojis.Tooltip = GenturyChatTextos.T( idioma, "emojis" );
		botonAjustes.Tooltip = GenturyChatTextos.T( idioma, "ajustes_titulo" );
		// La barra de la selección, si está a la vista, se vuelve a armar con los textos del idioma nuevo.
		if ( seleccion != null )
		{
			BorrarBarra();
			PintarSeleccion();
		}
		if ( Emojis != null ) Emojis.Rehacer();
		if ( AjustesPanel != null ) RehacerAjustes();
	}

	// El tema que se ve: la hoja de estilos y las clases de densidad y halo. No rehace las filas: lo llama también el
	// deslizador del fondo mientras se arrastra. Si el menú está armado, cambia con la ventana.
	public GenturyChatTema Tema { get; private set; }

	public void PonerTema()
	{
		GenturyChatTema tema = Sistema != null ? Sistema.Preferencias.TemaEn( Sistema.Ajustes ) : new GenturyChatTema();
		tema.Acotar();
		hojaTema.Poner( this, tema );
		SetClass( "genturychat-compacta", tema.Densidad == 1 );
		SetClass( "genturychat-clara", tema.Base == 1 );
		SetClass( "genturychat-halo", tema.NecesitaHalo() );
		Tema = tema;
		if ( Menu != null && Menu.IsValid() ) Menu.PonerTema( tema );
	}

	// ---- Lugar y tamaño ----

	// Pone la ventana donde dicen las preferencias. Se llama al cambiarlas y, en cada cuadro, mira si cambió la
	// pantalla (resolución o escala): así nunca queda afuera.
	private void Ubicar( bool forzar )
	{
		if ( Parent == null ) return;
		float escala = Parent.ScaleFromScreen;
		float ancho = Parent.Box.Rect.Width * escala;
		float alto = Parent.Box.Rect.Height * escala;
		// Una pantalla que todavía no se dispuso mide cero: no hay contra qué ubicarla.
		if ( ancho < 1f || alto < 1f ) return;
		bool otra = MathF.Abs( ancho - pantallaAncho ) > 0.5f || MathF.Abs( alto - pantallaAlto ) > 0.5f;
		if ( !otra && ( !forzar || Arrastrando ) ) return;
		TerminarArrastre();
		pantallaAncho = ancho;
		pantallaAlto = alto;
		PonerMarco( GenturyChatLugar.Marco( Sistema != null ? Sistema.Preferencias : new GenturyChatPreferencias(), ancho, alto ) );
		PonerEsquina( GenturyChatLugar.Esquina( Marco, ancho, alto ) );
	}

	private void PonerMarco( GenturyChatMarco m )
	{
		Marco = m;
		Style.Left = Sandbox.UI.Length.Pixels( m.X );
		Style.Top = Sandbox.UI.Length.Pixels( m.Y );
		Style.Width = Sandbox.UI.Length.Pixels( m.Ancho );
		Style.Height = Sandbox.UI.Length.Pixels( m.Alto );
		Acomodar( Emojis, GenturyChatEmojisPanel.Ancho, GenturyChatEmojisPanel.Alto );
		Acomodar( AjustesPanel, GenturyChatAjustesPanel.Ancho, GenturyChatAjustesPanel.Alto );
	}

	// De qué lado se apoyan las filas, dónde va la manija y desde dónde crecen los paneles.
	private void PonerEsquina( int esquina )
	{
		Esquina = esquina;
		for ( int i = 0; i < 4; i++ ) SetClass( "genturychat-pos" + i, i == esquina );
	}

	// Un panel del costado: del lado con lugar y entero en la pantalla. Cuelga de la ventana, adentro de su borde.
	private void Acomodar( Sandbox.UI.Panel panel, float ancho, float alto )
	{
		if ( panel == null || !panel.IsValid() || pantallaAncho < 1f ) return;
		GenturyChatMarco c = GenturyChatLugar.Costado( Marco, GenturyChatLugar.Esquina( Marco, pantallaAncho, pantallaAlto ), ancho, alto, pantallaAncho, pantallaAlto );
		panel.Style.Left = Sandbox.UI.Length.Pixels( c.X - Marco.X - 1f );
		panel.Style.Top = Sandbox.UI.Length.Pixels( c.Y - Marco.Y - 1f );
		panel.Style.Width = Sandbox.UI.Length.Pixels( c.Ancho );
		panel.Style.Height = Sandbox.UI.Length.Pixels( c.Alto );
	}

	// Las posiciones del cursor llegan en píxeles de pantalla. Se mide desde donde empezó el arrastre y no desde
	// donde se apretó: los 5 px que el motor espera no se ven como un salto.
	public void EmpezarArrastre( bool agrandar, Vector2 cursor )
	{
		if ( !Viva || !Abierta || Arrastrando || pantallaAncho < 1f ) return;
		Arrastrando = true;
		agrandando = agrandar;
		arrastreDesde = cursor;
		arrastreInicio = Marco;
	}

	public void SeguirArrastre( Vector2 cursor )
	{
		if ( !Arrastrando ) return;
		float escala = Parent != null ? Parent.ScaleFromScreen : 1f;
		float dx = ( cursor.x - arrastreDesde.x ) * escala;
		float dy = ( cursor.y - arrastreDesde.y ) * escala;
		if ( agrandando ) PonerMarco( GenturyChatLugar.Agrandar( arrastreInicio, Esquina, dx, dy, pantallaAncho, pantallaAlto ) );
		else PonerMarco( GenturyChatLugar.Mover( arrastreInicio, dx, dy, pantallaAncho, pantallaAlto ) );
	}

	// Al soltar, al cerrar el chat o si se pierde el ratón: queda donde está y recién ahí se guarda.
	public void TerminarArrastre()
	{
		if ( !Arrastrando ) return;
		Arrastrando = false;
		PonerEsquina( GenturyChatLugar.Esquina( Marco, pantallaAncho, pantallaAlto ) );
		if ( Sistema == null ) return;
		GenturyChatLugar.Guardar( Sistema.Preferencias, Marco, agrandando, pantallaAncho, pantallaAlto );
		Sistema.GuardarPreferencias();
	}

	// Doble clic en la cabecera o el botón de los ajustes: repone lugar y tamaño.
	public void LugarDeFabrica()
	{
		if ( !Viva || Sistema == null ) return;
		TerminarArrastre();
		GenturyChatLugar.DeFabrica( Sistema.Preferencias );
		Sistema.GuardarPreferencias();
		Ubicar( true );
	}

	// ---- Imágenes ----

	// Lo más alto que puede ser una imagen, para que quede lugar para el texto.
	public float TopeDeImagen()
	{
		return GenturyChatLugar.TopeDeImagen( Marco.Alto );
	}

	// Lo más ancho: la ventana sin borde, relleno, avatar ni barra de desplazamiento.
	public float AnchoDeImagen()
	{
		return Marco.Ancho - 88f;
	}

	// Si la fila se ve ahora. Con la ventana cerrada, una fila que ya se fue de la vista no cuenta.
	public bool ALaVista( GenturyChatFila fila )
	{
		if ( fila == null || !fila.IsValid() ) return false;
		if ( !Abierta && ( fila.Vieja || HasClass( "genturychat-sin-reemplazo" ) ) ) return false;
		Rect a = fila.Box.Rect;
		Rect b = lista.Box.Rect;
		return a.Height > 0f && a.Bottom > b.Top && a.Top < b.Bottom;
	}

	// Verdadero si hay turno para cargar otra imagen; en ese caso ya queda anotada.
	public bool PedirTurno( GenturyChatImagen imagen )
	{
		for ( int i = cargas.Count - 1; i >= 0; i-- )
		{
			if ( cargas[i] == null || !cargas[i].IsValid() || !cargas[i].Cargando || cargas[i] == imagen ) cargas.RemoveAt( i );
		}
		if ( cargas.Count >= GenturyChatImagenes.MaxCargas ) return false;
		cargas.Add( imagen );
		return true;
	}

	public void OcultarImagen( GenturyChatMensaje m )
	{
		if ( m == null || m.ImagenNumero < 1 || m.ImagenEstado > 2 ) return;
		m.ImagenOculta = true;
		m.ImagenPedida = false;
		m.ImagenEstado = 0;
		ActualizarImagen( m );
	}

	public void MostrarImagen( GenturyChatMensaje m )
	{
		if ( m == null || m.ImagenNumero < 1 || !m.ImagenOculta ) return;
		m.ImagenOculta = false;
		m.ImagenPedida = Sistema != null;
		ActualizarImagen( m );
	}

	// Si el panel de ajustes falla, se cierra él solo y se avisa: la ventana sigue rehaciéndose.
	private void RehacerAjustes()
	{
		try
		{
			AjustesPanel.Rehacer();
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: los ajustes fallaron al rehacerse: " + e.Message );
			CerrarAjustesRotos( "ajustes_panel_roto" );
		}
	}

	// El panel de ajustes falló a medio camino: se cierra (el teclado vuelve a la caja) y se avisa. El chat sigue.
	public void FallaronLosAjustes()
	{
		CerrarAjustesRotos( "ajustes_panel_roto" );
	}

	private void CerrarAjustesRotos( string clave )
	{
		try
		{
			GenturyChatAjustesPanel panel = AjustesPanel;
			if ( panel != null ) SoltarAjustes( panel );
			Cartel( GenturyChatTextos.T( Idioma(), clave ), SegundosDeCartelLargo );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: cerrar los ajustes rotos: " + e.Message );
			AjustesPanel = null;
		}
	}

	// Vuelve a armar las filas: cambió la letra, las horas, el idioma o el tope.
	public void Rehacer()
	{
		if ( !Viva ) return;
		try
		{
			Aplicar();
			Vaciar( lista );
			filas.Clear();
			sinVer = 0;
			if ( Sistema == null || Sistema.Historial == null ) return;
			for ( int i = marcados.Count - 1; i >= 0; i-- )
			{
				if ( Sistema.Historial.PorNumero( marcados[i] ) == null ) marcados.RemoveAt( i );
			}
			for ( int i = 0; i < Sistema.Historial.Cantidad; i++ )
			{
				GenturyChatFila fila = Sumar( Sistema.Historial.En( i ) );
				if ( !Abierta ) fila.Envejecer();
			}
			PintarSeleccion();
			lista.TryScrollToBottom();
		}
		catch ( Exception e )
		{
			if ( Sistema != null ) Sistema.Fallar( "rehacer la ventana", e.Message );
		}
	}

	private GenturyChatFila Sumar( GenturyChatMensaje m )
	{
		GenturyChatFila fila = lista.AddChild<GenturyChatFila>( "genturychat-fila" );
		fila.Mostrar( m, Sistema, this );
		if ( marcados.Contains( m.Numero ) ) fila.Marcar( true );
		filas.Add( fila );
		int tope = Sistema != null ? Sistema.Ajustes.Historial : 200;
		while ( filas.Count > tope && filas.Count > 1 )
		{
			GenturyChatFila sobra = filas[0];
			filas.RemoveAt( 0 );
			if ( sobra.Mensaje != null && marcados.Remove( sobra.Mensaje.Numero ) ) PintarSeleccion();
			Borrar( sobra );
		}
		return fila;
	}

	// Un mensaje nuevo. Si falla, la excepción sube: el sistema no suprime lo que no se pudo mostrar.
	public void Agregar( GenturyChatMensaje m )
	{
		if ( !Viva || m == null ) return;
		bool leyendoArriba = Abierta && filas.Count > 0 && !lista.IsScrollAtBottom;
		Sumar( m );
		if ( leyendoArriba ) sinVer++;
	}

	public void Abrir()
	{
		if ( !Viva || Abierta ) return;
		Abierta = true;
		abiertaDesde = RealTime.Now;
		cuadroAbierta = Sistema != null ? Sistema.Cuadro : 0;
		tuvoFoco = false;
		sinVer = 0;
		SetClass( "genturychat-abierta", true );
		lista.TryScrollToBottom();
		AlEscribir();
		// El Enter que abrió la ventana sigue apretado: se marca ya, sin esperar el aviso de foco del cuadro siguiente.
		Caja.EnterViejo();
		Caja.Focus();
	}

	public void Cerrar()
	{
		if ( !Abierta ) return;
		TerminarArrastre();
		Abierta = false;
		SetClass( "genturychat-abierta", false );
		nuevos.SetClass( "genturychat-visible", false );
		nuevos.TabIndex = -1;
		sinVer = 0;
		CerrarEmojis();
		CerrarAjustes();
		if ( Menu != null ) Menu.Cerrar();
		CancelarSeleccion();
		OlvidarPendiente();
		Caja.Blur();
		Blur();
		lista.TryScrollToBottom();
	}

	// ---- Caja, sugerencias y emojis ----

	// Lo que cambia con cada letra: las sugerencias del atajo abierto y el contador de lo que queda.
	public void AlEscribir()
	{
		if ( !Viva ) return;
		try
		{
			sugerencias.DeleteChildren( true );
			fichas.Clear();
			sugeridos.Clear();
			sugerida = 0;
			List<GenturyChatEmoji> lista = Caja.Sugerencias();
			string idioma = Idioma();
			for ( int i = 0; i < lista.Count; i++ )
			{
				Sandbox.UI.Panel ficha = sugerencias.AddChild<Sandbox.UI.Panel>( i == 0 ? "genturychat-sugerencia genturychat-primera" : "genturychat-sugerencia" );
				fichas.Add( ficha );
				sugeridos.Add( lista[i].Signo );
				Sandbox.UI.Label signo = ficha.AddChild<Sandbox.UI.Label>( "genturychat-sugerencia-signo" );
				signo.Text = lista[i].Signo;
				Sandbox.UI.Label nombre = ficha.AddChild<Sandbox.UI.Label>( "genturychat-sugerencia-nombre" );
				nombre.Text = ":" + GenturyChatEmojis.Nombre( lista[i], idioma ) + ":";
				string elegido = lista[i].Signo;
				ficha.AddEventListener( "onclick", () => ElegirSugerencia( elegido ) );
			}
			if ( lista.Count > 0 )
			{
				Sandbox.UI.Label pista = sugerencias.AddChild<Sandbox.UI.Label>( "genturychat-sugerencias-pista" );
				pista.Text = "Tab";
			}
			sugerencias.SetClass( "genturychat-visible", lista.Count > 0 );

			int quedan = Caja.Maximo - ( Caja.Text ?? "" ).Length;
			contador.Text = "" + quedan;
			contador.SetClass( "genturychat-visible", quedan <= 40 );
			contador.SetClass( "genturychat-justo", quedan <= 0 );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: sugerencias: " + e.Message );
		}
	}

	// Las flechas de la caja eligen otra sugerencia; Tab completa la elegida.
	public bool HaySugerencias()
	{
		return sugeridos.Count > 0;
	}

	public void MoverSugerencia( int paso )
	{
		if ( sugeridos.Count == 0 ) return;
		sugerida = ( sugerida + paso + sugeridos.Count ) % sugeridos.Count;
		for ( int i = 0; i < fichas.Count; i++ ) fichas[i].SetClass( "genturychat-primera", i == sugerida );
	}

	public void CompletarSugerida()
	{
		if ( sugerida < sugeridos.Count ) Caja.Completar( sugeridos[sugerida] );
	}

	private void ElegirSugerencia( string signo )
	{
		try
		{
			Caja.Completar( signo );
			Caja.Focus();
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: al elegir una sugerencia: " + e.Message );
		}
	}

	public void AlternarEmojis()
	{
		if ( !Viva || !Abierta ) return;
		try
		{
			if ( Emojis == null )
			{
				Emojis = AddChild<GenturyChatEmojisPanel>( "genturychat-emojis genturychat-flota" );
				Emojis.Enlazar( Caja, Sistema );
				Acomodar( Emojis, GenturyChatEmojisPanel.Ancho, GenturyChatEmojisPanel.Alto );
			}
			// Emojis y ajustes van en el mismo lugar, al costado: uno cierra al otro.
			if ( !Emojis.Abierto ) CerrarAjustes();
			Emojis.Alternar();
			botonEmojis.SetClass( "genturychat-activo", Emojis.Abierto );
			if ( !Emojis.Abierto ) Caja.Focus();
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: el panel de emojis no se pudo abrir: " + e.Message );
		}
	}

	private void CerrarEmojis()
	{
		if ( Emojis == null ) return;
		Emojis.Cerrar();
		botonEmojis.SetClass( "genturychat-activo", false );
	}

	// El engranaje: arma el panel de ajustes y lo abre, o lo cierra (y se borra).
	public void AlternarAjustes()
	{
		if ( !Viva || !Abierta ) return;
		bool abriendo = false;
		try
		{
			if ( AjustesPanel != null && AjustesPanel.IsValid() )
			{
				AjustesPanel.Alternar();
				return;
			}
			abriendo = true;
			CerrarEmojis();
			AjustesPanel = AddChild<GenturyChatAjustesPanel>( "genturychat-ajustes genturychat-flota" );
			AjustesPanel.Enlazar( this, Sistema );
			Acomodar( AjustesPanel, GenturyChatAjustesPanel.Ancho, GenturyChatAjustesPanel.Alto );
			bool conTeclado = Enfoca( botonAjustes );
			AjustesPanel.Alternar();
			botonAjustes.SetClass( "genturychat-activo", true );
			if ( conTeclado ) AjustesPanel.EnfocarPrimero();
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: el engranaje de los ajustes: " + e.Message );
			CerrarAjustesRotos( abriendo ? "ajustes_no_abrieron" : "ajustes_panel_roto" );
		}
	}

	private void CerrarAjustes()
	{
		if ( AjustesPanel != null ) AjustesPanel.Cerrar();
	}

	// El panel de ajustes se cerró: se borra y el teclado vuelve a la caja.
	public void SoltarAjustes( GenturyChatAjustesPanel panel )
	{
		if ( panel == null || panel != AjustesPanel ) return;
		AjustesPanel = null;
		botonAjustes.SetClass( "genturychat-activo", false );
		// Cerrada, el teclado se suelta antes de borrar; abierta, vuelve a la caja después de borrar.
		if ( !Abierta )
		{
			try
			{
				panel.SoltarTeclado();
			}
			catch ( Exception e )
			{
				Log.Warning( "gentury-chat: soltar el teclado de los ajustes: " + e.Message );
			}
		}
		Borrar( panel );
		VolverALaCaja();
	}

	// Escape que llega del motor (a la ventana, la caja, un campo o el panel de ajustes): se atiende una sola
	// vez por pulsación, así la segunda llegada no cierra el chat después de que la primera cerró los ajustes.
	// Es la misma pulsación si llega en el mismo cuadro del juego (aunque el cuadro se trabe: RealTime.Now es la
	// hora de reloj y sigue corriendo dentro del cuadro) o antes de 0,1 s. Lo del cuadro vale hasta 1 s, por si el
	// contador no avanza.
	public void AtenderEscape()
	{
		float ahora = RealTime.Now;
		int cuadro = Sistema != null ? Sistema.Cuadro : -1;
		if ( ahora - ultimoEscape < 0.1f ) return;
		if ( cuadro >= 0 && cuadro == cuadroEscape && ahora - ultimoEscape < 1f ) return;
		ultimoEscape = ahora;
		cuadroEscape = cuadro;
		AlEscape();
	}

	// Escape con el teclado en un control que no es un campo (un botón, la lista, la grilla de emojis): el motor
	// solo le saca el foco, así que el control lo trae acá.
	public static bool EscapeDesde( Sandbox.UI.Panel desde )
	{
		for ( Sandbox.UI.Panel q = desde; q != null; q = q.Parent )
		{
			GenturyChatVentana ventana = q as GenturyChatVentana;
			if ( ventana == null ) continue;
			ventana.AtenderEscape();
			return true;
		}
		return false;
	}

	// Escape cierra primero lo que esté abierto encima; si no hay nada, cierra el chat.
	public void AlEscape()
	{
		if ( Menu != null && Menu.Abierto )
		{
			Menu.Cerrar();
			return;
		}
		if ( AjustesPanel != null )
		{
			CerrarAjustes();
			return;
		}
		if ( Emojis != null && Emojis.Abierto )
		{
			CerrarEmojis();
			Caja.Focus();
			return;
		}
		if ( marcados.Count > 0 )
		{
			CancelarSeleccion();
			return;
		}
		Cerrar();
	}

	// Cartel breve: «Copiado» y los errores.
	public void Avisar( string texto )
	{
		Cartel( texto, SegundosDeCartel );
	}

	// Cartel largo, para un aviso que hay que leer entero (por qué no se mostró una imagen).
	public void AvisarRato( string texto )
	{
		Cartel( texto, SegundosDeCartelLargo );
	}

	// La fila de un mensaje, o null si no está a la vista.
	public GenturyChatFila FilaDe( int numero )
	{
		for ( int i = filas.Count - 1; i >= 0; i-- )
		{
			if ( filas[i].Mensaje != null && filas[i].Mensaje.Numero == numero ) return filas[i];
		}
		return null;
	}

	// Cambió la imagen de un mensaje (se concedió o se quitó): se rearma solo esa parte de su fila.
	public void ActualizarImagen( GenturyChatMensaje m )
	{
		if ( !Viva || m == null ) return;
		GenturyChatFila fila = FilaDe( m.Numero );
		if ( fila != null ) fila.PonerImagen();
	}

	private void Cartel( string texto, float segundos )
	{
		if ( !Viva ) return;
		cartelTexto.Text = texto ?? "";
		cartel.SetClass( "genturychat-visible", true );
		cartelHasta = RealTime.Now + segundos;
	}

	// ---- Copiar ----

	// Por el puente del juego. Si no anda, el texto queda esperando: la ventana toma el teclado y, cuando el
	// jugador aprieta Ctrl+C, el motor le pide el texto (GetClipboardValue).
	public void Copiar( string texto )
	{
		if ( !Viva || string.IsNullOrEmpty( texto ) ) return;
		labCopiado = texto;
		string idioma = Idioma();
		if ( !labSinPuente && GenturyChatPuentes.Copiar( texto ) )
		{
			OlvidarPendiente();
			Avisar( GenturyChatTextos.T( idioma, "copiado" ) );
			return;
		}
		pendiente = texto;
		pendienteHasta = RealTime.Now + SegundosDePendiente;
		Focus();
		Cartel( GenturyChatTextos.T( idioma, "copiar_ctrl_c" ), SegundosDePendiente );
	}

	private void OlvidarPendiente()
	{
		pendiente = "";
		pendienteHasta = 0f;
	}

	// Ctrl+C con el teclado en la ventana: lo pendiente, una sola vez. Sin nada pendiente, lo que haga el motor.
	public override string GetClipboardValue( bool cut )
	{
		try
		{
			if ( string.IsNullOrEmpty( pendiente ) ) return base.GetClipboardValue( cut );
			string texto = pendiente;
			OlvidarPendiente();
			Avisar( GenturyChatTextos.T( Idioma(), "copiado" ) );
			return texto;
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: entregar lo copiado: " + e.Message );
			return base.GetClipboardValue( cut );
		}
	}

	// Un clic en una fila: copia su texto o, si se está seleccionando, marca (con Mayúsculas, un tramo).
	public void ClicEnFila( GenturyChatMensaje m, bool mayusculas )
	{
		if ( !Viva || !Abierta || m == null ) return;
		if ( marcados.Count == 0 )
		{
			Copiar( m.Texto );
			return;
		}
		if ( mayusculas ) ExtenderSeleccion( m.Numero );
		else AlternarSeleccion( m.Numero );
	}

	public void AbrirMenu( GenturyChatMensaje m )
	{
		if ( !Viva || !Abierta || m == null ) return;
		ArmarMenu();
		Menu.Abrir( this, m, GenturyChatPuentes.EsAdmin( Connection.Local ) );
	}

	private void ArmarMenu()
	{
		if ( Menu != null && Menu.IsValid() ) return;
		// Encima de todo lo de la pantalla, para poder cubrirla entera y no recortarse con la ventana.
		Sandbox.UI.Panel capa = Parent != null ? Parent : this;
		Menu = capa.AddChild<GenturyChatMenu>();
		Menu.PonerTema( Tema ?? new GenturyChatTema() );
	}

	// Enter en la fila marcada de la lista: seleccionando (o con Mayús), marca como un clic; si no, abre el menú
	// de la fila debajo de ella, y al cerrarlo el teclado vuelve a la lista.
	public void TeclaEnFila( GenturyChatMensaje m, bool mayusculas )
	{
		if ( !Viva || !Abierta || m == null ) return;
		if ( marcados.Count > 0 || mayusculas )
		{
			if ( mayusculas ) ExtenderSeleccion( m.Numero );
			else AlternarSeleccion( m.Numero );
			return;
		}
		GenturyChatFila fila = FilaDe( m.Numero );
		Vector2 punto = fila != null ? new Vector2( fila.Box.Rect.Left + 24f, fila.Box.Rect.Bottom ) : Vector2.Zero;
		ArmarMenu();
		Menu.AbrirDesde( this, m, GenturyChatPuentes.EsAdmin( Connection.Local ), lista, punto, true );
	}

	// Un admin le pide al anfitrión que saque una imagen a todos; el anfitrión vuelve a comprobar el permiso.
	public void QuitarImagen( GenturyChatMensaje m )
	{
		if ( m == null || m.ImagenNumero < 1 || Sistema == null ) return;
		GenturyChatRed red = GenturyChatRed.Buscar( Sistema.Scene );
		if ( red != null ) red.PedirQuitar( m.ImagenNumero );
	}

	// ---- Varios seguidos ----

	private bool EnHistorial( int numero )
	{
		return Sistema != null && Sistema.Historial != null && Sistema.Historial.PorNumero( numero ) != null;
	}

	public void EmpezarSeleccion( int numero )
	{
		if ( !Viva ) return;
		marcados.Clear();
		if ( EnHistorial( numero ) )
		{
			marcados.Add( numero );
			ultimoMarcado = numero;
		}
		PintarSeleccion();
	}

	// Desmarcar el último termina la selección.
	public void AlternarSeleccion( int numero )
	{
		if ( !Viva ) return;
		if ( marcados.Contains( numero ) ) marcados.Remove( numero );
		else if ( EnHistorial( numero ) )
		{
			marcados.Add( numero );
			ultimoMarcado = numero;
		}
		PintarSeleccion();
	}

	// Desde el último marcado hasta este, los dos incluidos.
	public void ExtenderSeleccion( int numero )
	{
		if ( !Viva ) return;
		if ( marcados.Count == 0 )
		{
			EmpezarSeleccion( numero );
			return;
		}
		if ( !EnHistorial( numero ) ) return;
		// El ancla se desmarcó o se fue del historial: el tramo sale del último que sigue marcado.
		if ( !marcados.Contains( ultimoMarcado ) || !EnHistorial( ultimoMarcado ) ) ultimoMarcado = marcados[marcados.Count - 1];
		List<GenturyChatMensaje> tramo = Sistema.Historial.Entre( ultimoMarcado, numero );
		for ( int i = 0; i < tramo.Count; i++ )
		{
			if ( !marcados.Contains( tramo[i].Numero ) ) marcados.Add( tramo[i].Numero );
		}
		ultimoMarcado = numero;
		PintarSeleccion();
	}

	// Los marcados en el orden en que llegaron, uno por línea y con su hora; después termina la selección.
	// También es el botón «Copiar (n)» de la barra: lo llama el motor.
	public void CopiarSeleccion()
	{
		try
		{
			if ( !Viva || marcados.Count == 0 || Sistema == null || Sistema.Historial == null ) return;
			List<GenturyChatMensaje> elegidos = new List<GenturyChatMensaje>();
			for ( int i = 0; i < Sistema.Historial.Cantidad; i++ )
			{
				GenturyChatMensaje m = Sistema.Historial.En( i );
				if ( marcados.Contains( m.Numero ) ) elegidos.Add( m );
			}
			CancelarSeleccion();
			if ( elegidos.Count > 0 ) Copiar( GenturyChatHistorial.Varias( elegidos ) );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: copiar lo marcado: " + e.Message );
		}
	}

	// También es el botón «Cancelar» de la barra: lo llama el motor.
	public void CancelarSeleccion()
	{
		try
		{
			if ( !Viva ) return;
			marcados.Clear();
			PintarSeleccion();
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: cancelar la selección: " + e.Message );
		}
	}

	private void PintarSeleccion()
	{
		if ( !Viva ) return;
		bool hay = marcados.Count > 0;
		for ( int i = 0; i < filas.Count; i++ )
		{
			GenturyChatFila fila = filas[i];
			fila.Marcar( hay && fila.Mensaje != null && marcados.Contains( fila.Mensaje.Numero ) );
		}
		SetClass( "genturychat-seleccionando", hay );
		if ( !hay )
		{
			BorrarBarra();
			return;
		}
		if ( seleccion == null )
		{
			try
			{
				ArmarBarra();
			}
			catch ( Exception )
			{
				// A medio armar no queda: sin barra, la próxima vez se vuelve a probar.
				BorrarBarra();
				throw;
			}
		}
		seleccionCopiar.Text = GenturyChatTextos.T1( Idioma(), "seleccion_copiar", "" + marcados.Count );
	}

	// Debajo de la lista, encima del pie: pista, «Copiar (n)» y «Cancelar».
	private void ArmarBarra()
	{
		string idioma = Idioma();
		seleccion = medio.AddChild<Sandbox.UI.Panel>( "genturychat-seleccion" );
		Sandbox.UI.Label pista = seleccion.AddChild<Sandbox.UI.Label>( "genturychat-seleccion-pista" );
		pista.Text = GenturyChatTextos.T( idioma, "seleccion_pista" );
		GenturyChatBoton copiar = seleccion.AddChild<GenturyChatBoton>( "genturychat-accion genturychat-principal" );
		seleccionCopiar = copiar.AddChild<Sandbox.UI.Label>( "genturychat-accion-texto" );
		copiar.Enlazar( () => CopiarSeleccion() );
		GenturyChatBoton cancelar = seleccion.AddChild<GenturyChatBoton>( "genturychat-accion" );
		Sandbox.UI.Label cancelarTexto = cancelar.AddChild<Sandbox.UI.Label>( "genturychat-accion-texto" );
		cancelarTexto.Text = GenturyChatTextos.T( idioma, "seleccion_cancelar" );
		cancelar.Enlazar( () => CancelarSeleccion() );
	}

	private void BorrarBarra()
	{
		if ( seleccion == null ) return;
		Borrar( seleccion );
		seleccion = null;
		seleccionCopiar = null;
	}

	private void BajarAlFinal()
	{
		sinVer = 0;
		lista.TryScrollToBottom();
	}

	// Si el teclado está en este panel o adentro: el motor prende :focus en el enfocado y en todos sus ancestros.
	// (El foco del motor, InputFocus, no está al alcance de un script.)
	public static bool Enfoca( Sandbox.UI.Panel p )
	{
		return p != null && p.IsValid() && p.HasFocus;
	}

	// Algún hijo directo de p tiene el teclado (o lo tenía, si se borró sin avisar).
	public static bool HijoEnfocado( Sandbox.UI.Panel p )
	{
		if ( p == null || !p.IsValid() ) return false;
		foreach ( Sandbox.UI.Panel hijo in p.Children )
		{
			if ( hijo != null && hijo.HasFocus ) return true;
		}
		return false;
	}

	// Emojis y ajustes son hijos de la ventana; el menú, no.
	private bool TieneFoco()
	{
		return Enfoca( this ) || Enfoca( Menu );
	}

	// El teclado quedó en la ventana misma (un clic en algo que no se escribe, o el enfocado se borró), sin Ctrl+C
	// esperando.
	private bool FocoSuelto()
	{
		return pendiente.Length == 0 && HasFocus && !HijoEnfocado( this );
	}

	public void VolverALaCaja()
	{
		cajaPedidaEn = RealTime.Now;
		if ( Viva && Abierta ) Caja.Focus();
	}

	// El motor apaga :focus recorriendo los padres del panel que tenía el teclado cuando el foco pasa a otro, y uno
	// borrado ya no tiene padres: :focus quedaría prendido en ellos (y PseudoClass no está al alcance de un script
	// para apagarlo a mano). El panel con el teclado no se borra: se esconde, quien lo retira pide el foco en otro
	// lado, y se borra en el primer cuadro en que ya no lo tiene. Devuelve si quedó esperando.
	public bool Retirar( Sandbox.UI.Panel p )
	{
		if ( p == null || !p.IsValid() ) return false;
		if ( !Enfoca( p ) )
		{
			p.Delete( true );
			return false;
		}
		if ( p.HasClass( "genturychat-retirado" ) ) return true;
		p.AddClass( "genturychat-retirado" );
		p.TabIndex = -1;
		retirados.Add( p );
		return true;
	}

	// Borra los hijos de p como Retirar y devuelve si alguno tenía el teclado.
	public bool RetirarHijos( Sandbox.UI.Panel p )
	{
		if ( p == null || !p.IsValid() ) return false;
		if ( !HijoEnfocado( p ) )
		{
			p.DeleteChildren( true );
			return false;
		}
		bool tenia = false;
		foreach ( Sandbox.UI.Panel hijo in new List<Sandbox.UI.Panel>( p.Children ) )
		{
			if ( hijo != null && Retirar( hijo ) ) tenia = true;
		}
		return tenia;
	}

	// Un panel retirado, o adentro de uno: ya no cuenta.
	public static bool Retirado( Sandbox.UI.Panel p )
	{
		for ( Sandbox.UI.Panel q = p; q != null && q.IsValid(); q = q.Parent )
		{
			if ( q.HasClass( "genturychat-retirado" ) ) return true;
		}
		return false;
	}

	private void BorrarRetirados()
	{
		for ( int i = retirados.Count - 1; i >= 0; i-- )
		{
			Sandbox.UI.Panel p = retirados[i];
			if ( p != null && p.IsValid() && p.HasFocus ) continue;
			retirados.RemoveAt( i );
			if ( p != null && p.IsValid() ) p.Delete( true );
		}
	}

	// Borrar o vaciar el panel que tiene el teclado lo deja sin nadie, y la ventana se cerraría: vuelve a la caja.
	public void Borrar( Sandbox.UI.Panel p )
	{
		if ( Retirar( p ) ) VolverALaCaja();
	}

	public void Vaciar( Sandbox.UI.Panel p )
	{
		if ( RetirarHijos( p ) ) VolverALaCaja();
	}

	protected override void OnEscape( Sandbox.UI.PanelEvent e )
	{
		try
		{
			e.StopPropagation();
			AtenderEscape();
		}
		catch ( Exception error )
		{
			if ( Sistema != null ) Sistema.Fallar( "Escape en la ventana", error.Message );
		}
	}

	public override void Tick()
	{
		if ( !Viva ) return;
		try
		{
			float ahora = RealTime.Now;
			Ubicar( false );
			for ( int i = filas.Count - 1; i >= 0; i-- )
			{
				GenturyChatFila fila = filas[i];
				if ( fila.Vieja ) break;
				if ( ahora - fila.Llegada > SegundosALaVista ) fila.Envejecer();
			}
			if ( cartelHasta > 0f && ahora > cartelHasta )
			{
				cartelHasta = 0f;
				cartel.SetClass( "genturychat-visible", false );
			}
			if ( pendienteHasta > 0f && ahora > pendienteHasta )
			{
				OlvidarPendiente();
			}
			BorrarRetirados();
			if ( !Abierta ) return;
			if ( lista.IsScrollAtBottom ) sinVer = 0;
			if ( sinVer == 0 && nuevos.HasClass( "genturychat-visible" ) && Enfoca( nuevos ) ) VolverALaCaja();
			nuevos.SetClass( "genturychat-visible", sinVer > 0 );
			nuevos.TabIndex = sinVer > 0 ? 0 : -1;
			SeguirElFoco( ahora );
		}
		catch ( Exception e )
		{
			if ( Sistema != null ) Sistema.Fallar( "el cuadro de la ventana", e.Message );
		}
	}

	// Abierta, la ventana tiene el teclado. Si lo pierde (un clic afuera), se cierra. Si nunca lo consiguió,
	// nadie puede escribir: se cierra y el addon se da por roto, para que vuelva el chat original.
	private void SeguirElFoco( float ahora )
	{
		// Borrar el panel con el teclado (Escape en un botón de los ajustes) puede tirar el pedido a la caja hecho
		// en el mismo cuadro: mientras el pedido es reciente, se repite en vez de cerrar.
		if ( !TieneFoco() && ahora - cajaPedidaEn < SegundosDePedido )
		{
			Caja.Focus();
			return;
		}
		if ( TieneFoco() )
		{
			tuvoFoco = true;
			if ( FocoSuelto() ) Caja.Focus();
			if ( Emojis != null && botonEmojis.HasClass( "genturychat-activo" ) != Emojis.Abierto ) botonEmojis.SetClass( "genturychat-activo", Emojis.Abierto );
			return;
		}
		if ( tuvoFoco )
		{
			Cerrar();
			return;
		}
		// El motor da el foco en un cuadro: cuenta medio segundo y también unos cuadros, porque el primer uso de cada
		// método traba el cuadro en que se abre (RealTime.Now es la hora de reloj y corre dentro del cuadro).
		int cuadros = Sistema != null ? Sistema.Cuadro - cuadroAbierta : CuadrosParaElFoco;
		if ( ahora - abiertaDesde > 0.5f && cuadros >= CuadrosParaElFoco )
		{
			Cerrar();
			if ( Sistema != null ) Sistema.Fallar( "tomar el teclado", "la ventana no consiguió el foco en " + (int)( ( ahora - abiertaDesde ) * 1000f ) + " ms y " + cuadros + " cuadros" );
		}
	}
}
