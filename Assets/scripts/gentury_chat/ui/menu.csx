// gentury-chat: el menú de clic derecho de una fila, hecho con paneles. Es una capa que cubre la pantalla
// (un clic en ella, fuera de la lista, lo cierra) con la lista de opciones donde está el ratón, sin salirse.
// Se cierra al elegir, con Escape o con un clic afuera. Con el teclado: flechas o Tab para moverse, Enter
// o espacio para elegir.
public sealed class GenturyChatMenu : Sandbox.UI.Panel
{
	// Medidas de la lista, las mismas que la hoja de estilos: con ellas se ubica antes de dibujarse.
	private const float Ancho = 280f;
	private const float AltoOpcion = 32f;
	private const float Relleno = 5f;
	private const float AltoSeparador = 9f;
	private const float Margen = 8f;

	public bool Abierto { get; private set; }
	public int Opciones { get; private set; }

	private GenturyChatVentana ventana;
	private GenturyChatMensaje mensaje;
	private Sandbox.UI.Panel lista;
	private readonly List<Sandbox.UI.Panel> paneles = new List<Sandbox.UI.Panel>();
	private readonly List<string> acciones = new List<string>();
	private int enfocada = -1;
	private int separadores;
	// A quién vuelve el teclado al cerrar: la lista si se abrió con el teclado; si no, la caja.
	private Sandbox.UI.Panel volver;
	private readonly GenturyChatHojaTema hojaTema = new GenturyChatHojaTema();

	public GenturyChatMenu()
	{
		hojaTema.Poner( this, new GenturyChatTema() );
		AddClass( "genturychat-menu" );
		AcceptsFocus = true;
		TabIndex = -1;
		lista = AddChild<Sandbox.UI.Panel>( "genturychat-menu-lista" );
	}

	// El de la ventana: lo cambia ella cuando cambia el suyo.
	public void PonerTema( GenturyChatTema tema )
	{
		hojaTema.Poner( this, tema );
	}

	// Donde está el ratón.
	public void Abrir( GenturyChatVentana ventana, GenturyChatMensaje m, bool esAdmin )
	{
		AbrirDesde( ventana, m, esAdmin, null, Vector2.Zero, false );
	}

	// Abierto con el teclado, en el punto que se pasa (en píxeles de pantalla) y con la primera opción marcada; al
	// cerrar, el teclado vuelve a `volver`.
	public void AbrirDesde( GenturyChatVentana ventana, GenturyChatMensaje m, bool esAdmin, Sandbox.UI.Panel volver, Vector2 punto, bool conTeclado )
	{
		if ( ventana == null || m == null ) return;
		this.ventana = ventana;
		this.volver = volver;
		mensaje = m;
		Armar( ventana.Idioma(), m, esAdmin );
		Ubicar( conTeclado ? punto : ( Parent != null ? Parent.MousePosition : punto ) );
		Abierto = true;
		SetClass( "genturychat-visible", true );
		if ( conTeclado ) Mover( 1 );
		Focus();
	}

	public void Cerrar()
	{
		if ( !Abierto ) return;
		Abierto = false;
		SetClass( "genturychat-visible", false );
		Blur();
		if ( ventana == null || !ventana.Abierta ) return;
		if ( volver != null && volver.IsValid() && volver.IsVisible ) volver.Focus();
		else ventana.Caja.Focus();
	}

	// Las opciones, en este orden. «Quitar la imagen» solo para un admin, con una imagen pública que no esté ya
	// quitada, esté o no a la vista: para quitar una imagen dudosa no hace falta abrirla.
	private void Armar( string idioma, GenturyChatMensaje m, bool esAdmin )
	{
		lista.DeleteChildren( true );
		paneles.Clear();
		acciones.Clear();
		enfocada = -1;
		separadores = 0;
		bool jugador = m.Tipo == 0;
		Opcion( "copiar", "content_copy", GenturyChatTextos.T( idioma, "menu_copiar" ), false, false );
		Opcion( "hora", "schedule", GenturyChatTextos.T( idioma, "menu_copiar_hora" ), false, false );
		if ( jugador && m.Nombre.Length > 0 ) Opcion( "nombre", "person", GenturyChatTextos.T( idioma, "menu_copiar_nombre" ), false, false );
		if ( jugador && m.SteamId.Length > 0 ) Opcion( "steamid", "badge", GenturyChatTextos.T( idioma, "menu_copiar_steamid" ), false, false );
		if ( GenturyChatEnlaces.Primero( m.Texto ).Length > 0 ) Opcion( "enlace", "link", GenturyChatTextos.T( idioma, "menu_copiar_enlace" ), false, false );
		if ( OfreceOcultar( m ) ) Opcion( m.ImagenOculta ? "mostrar" : "ocultar", m.ImagenOculta ? "image" : "visibility_off", GenturyChatTextos.T( idioma, m.ImagenOculta ? "menu_mostrar_imagen" : "menu_ocultar_imagen" ), false, false );
		Opcion( "seleccionar", "checklist", GenturyChatTextos.T( idioma, "menu_seleccionar" ), true, false );
		if ( esAdmin && m.ImagenNumero > 0 && m.ImagenEstado != 4 ) Opcion( "quitar", "hide_image", GenturyChatTextos.T( idioma, "menu_quitar_imagen" ), true, true );
		Opciones = paneles.Count;
	}

	// Con una imagen que se ve, se carga o se ocultó. Con todas apagadas, con error o todavía con «Ver», no hay qué.
	private bool OfreceOcultar( GenturyChatMensaje m )
	{
		GenturyChatSistema sistema = ventana.Sistema;
		if ( sistema == null || !sistema.Preferencias.Imagenes || string.IsNullOrEmpty( m.Imagen ) || m.ImagenEstado > 2 ) return false;
		return m.ImagenOculta || m.ImagenEstado > 0 || m.ImagenPedida || m.Automatica( sistema.Preferencias );
	}

	private void Opcion( string accion, string icono, string texto, bool separador, bool peligro )
	{
		if ( separador )
		{
			lista.AddChild<Sandbox.UI.Panel>( "genturychat-menu-separador" );
			separadores++;
		}
		Sandbox.UI.Panel opcion = lista.AddChild<Sandbox.UI.Panel>( peligro ? "genturychat-menu-opcion genturychat-peligro" : "genturychat-menu-opcion" );
		Sandbox.UI.IconPanel dibujo = opcion.AddChild<Sandbox.UI.IconPanel>( "genturychat-menu-icono" );
		dibujo.Text = icono;
		Sandbox.UI.Label etiqueta = opcion.AddChild<Sandbox.UI.Label>( "genturychat-menu-texto" );
		etiqueta.Text = texto;
		int indice = paneles.Count;
		opcion.AddEventListener( "onclick", () => Elegir( indice ) );
		paneles.Add( opcion );
		acciones.Add( accion );
	}

	// En el punto (píxeles de pantalla); si no entra a la derecha o abajo, se abre hacia el otro lado. Hacia arriba o
	// a la izquierda se ancla por abajo o por la derecha: el borde queda en el punto aunque la letra cambie el alto.
	private void Ubicar( Vector2 punto )
	{
		Sandbox.UI.Panel pantalla = Parent;
		if ( pantalla == null ) return;
		// La escala de la ventana, que ya se dispuso: la del menú recién creado todavía no está calculada.
		float escala = ventana.ScaleFromScreen;
		float anchoPantalla = pantalla.Box.Rect.Width * escala;
		float altoPantalla = pantalla.Box.Rect.Height * escala;
		Vector2 p = punto * escala;
		float alto = 2f * Relleno + AltoOpcion * Opciones + AltoSeparador * separadores;
		// Una pantalla que todavía no se dispuso mide cero: no hay contra qué acomodar.
		bool izquierda = anchoPantalla > 0f && p.x + Ancho > anchoPantalla - Margen && p.x - Ancho >= Margen;
		bool arriba = altoPantalla > 0f && p.y + alto > altoPantalla - Margen && p.y - alto >= Margen;
		float x = p.x;
		float y = p.y;
		// Entera en la pantalla aunque no entre de ninguno de los dos lados.
		if ( anchoPantalla > 0f ) x = MathF.Min( x, anchoPantalla - Margen - Ancho );
		if ( altoPantalla > 0f ) y = MathF.Min( y, altoPantalla - Margen - alto );
		if ( x < Margen ) x = Margen;
		if ( y < Margen ) y = Margen;
		lista.Style.Left = izquierda ? null : Sandbox.UI.Length.Pixels( x );
		lista.Style.Right = izquierda ? Sandbox.UI.Length.Pixels( anchoPantalla - p.x ) : null;
		lista.Style.Top = arriba ? null : Sandbox.UI.Length.Pixels( y );
		lista.Style.Bottom = arriba ? Sandbox.UI.Length.Pixels( altoPantalla - p.y ) : null;
	}

	public void Mover( int paso )
	{
		if ( Opciones == 0 ) return;
		if ( enfocada < 0 ) MarcarOpcion( paso > 0 ? 0 : Opciones - 1 );
		else MarcarOpcion( ( enfocada + paso + Opciones ) % Opciones );
	}

	private void MarcarOpcion( int indice )
	{
		if ( indice < 0 || indice >= Opciones ) return;
		enfocada = indice;
		for ( int i = 0; i < paneles.Count; i++ ) paneles[i].SetClass( "genturychat-enfocada", i == enfocada );
	}

	// Cierra primero y después hace lo elegido: copiar sin puente toma el foco y no hay que quitárselo.
	public void Elegir( int indice )
	{
		try
		{
			if ( !Abierto || indice < 0 || indice >= acciones.Count ) return;
			string accion = acciones[indice];
			GenturyChatMensaje m = mensaje;
			Cerrar();
			Hacer( accion, m );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: una opción del menú: " + e.Message );
		}
	}

	private void Hacer( string accion, GenturyChatMensaje m )
	{
		if ( ventana == null || m == null ) return;
		switch ( accion )
		{
			case "copiar": ventana.Copiar( m.Texto ); break;
			case "hora": ventana.Copiar( GenturyChatHistorial.Linea( m, true ) ); break;
			case "nombre": ventana.Copiar( m.Nombre ); break;
			case "steamid": ventana.Copiar( m.SteamId ); break;
			case "enlace": ventana.Copiar( m.Imagen.Length > 0 ? m.Imagen : GenturyChatEnlaces.Primero( m.Texto ) ); break;
			case "ocultar": ventana.OcultarImagen( m ); break;
			case "mostrar": ventana.MostrarImagen( m ); break;
			case "seleccionar": ventana.EmpezarSeleccion( m.Numero ); break;
			case "quitar": ventana.QuitarImagen( m ); break;
		}
	}

	// Un clic en la capa, fuera de la lista, cierra sin elegir.
	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		try
		{
			if ( e.Target == this ) Cerrar();
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: clic fuera del menú: " + error.Message );
		}
	}

	protected override void OnRightClick( Sandbox.UI.MousePanelEvent e )
	{
		try
		{
			if ( e.Target == this ) Cerrar();
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: clic derecho fuera del menú: " + error.Message );
		}
	}

	// Escape pasa por la ventana, que atiende una sola vez cada pulsación: cierra el menú y le da el teclado a la
	// caja, y si la misma pulsación llega otra vez a la caja no cierra el chat.
	private void Escape()
	{
		if ( ventana != null ) ventana.AtenderEscape();
		else Cerrar();
	}

	protected override void OnEscape( Sandbox.UI.PanelEvent e )
	{
		try
		{
			e.StopPropagation();
			Escape();
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: Escape en el menú: " + error.Message );
		}
	}

	// Elegir, solo con la pulsación: el Enter sostenido que lo abrió no elige.
	public override void OnButtonEvent( Sandbox.UI.ButtonEvent e )
	{
		if ( !e.Pressed || !GenturyChatBoton.EsTocar( e.Button ) )
		{
			base.OnButtonEvent( e );
			return;
		}
		e.StopPropagation = true;
		try
		{
			Elegir( enfocada );
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: una tecla del menú: " + error.Message );
		}
	}

	// Moverse, con repetición. Tab no sale del menú: se mueve como las flechas.
	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		string boton = e.Button;
		bool mueve = boton == "down" || boton == "up" || boton == "tab" || boton == "home" || boton == "end";
		if ( !mueve && !GenturyChatBoton.EsTocar( boton ) && boton != "escape" )
		{
			base.OnButtonTyped( e );
			return;
		}
		e.StopPropagation = true;
		try
		{
			if ( boton == "down" || ( boton == "tab" && !e.HasShift ) ) Mover( 1 );
			else if ( boton == "up" || boton == "tab" ) Mover( -1 );
			else if ( boton == "home" ) MarcarOpcion( 0 );
			else if ( boton == "end" ) MarcarOpcion( Opciones - 1 );
			else if ( boton == "escape" ) Escape();
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: una tecla del menú: " + error.Message );
		}
	}
}
