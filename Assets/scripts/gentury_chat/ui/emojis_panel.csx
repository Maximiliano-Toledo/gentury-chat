// gentury-chat: el panel de emojis. Buscador arriba (en castellano y en inglés), los usados hace poco
// y la tabla entera con desplazamiento. Se arma la primera vez que se abre. Con el teclado: Tab pasa del buscador
// a los recientes y a la tabla, una parada cada uno; las flechas mueven la marca y Enter o espacio elige.
public sealed class GenturyChatEmojisPanel : Sandbox.UI.Panel
{
	public const float Ancho = 336f;
	public const float Alto = 388f;

	public bool Abierto { get; private set; }

	private GenturyChatCaja caja;
	private GenturyChatSistema sistema;
	private GenturyChatBuscador buscador;
	private Sandbox.UI.Label rotuloRecientes;
	private GenturyChatGrilla recientes;
	private Sandbox.UI.Label rotuloTodos;
	private GenturyChatGrilla grilla;
	private Sandbox.UI.Label vacio;
	private string consulta = "";
	private bool conNombres = true;

	public GenturyChatEmojisPanel()
	{
		buscador = AddChild<GenturyChatBuscador>( "genturychat-campo genturychat-emojis-buscador" );
		buscador.MaxLength = 32;
		Action<string> alBuscar = Buscar;
		buscador.OnTextEdited = alBuscar;
		Action alCancelar = AlCancelar;
		buscador.AddEventListener( "oncancel", alCancelar );
		Action alEnter = ElegirPrimero;
		buscador.AddEventListener( "onsubmit", alEnter );
		rotuloRecientes = AddChild<Sandbox.UI.Label>( "genturychat-emojis-rotulo" );
		recientes = AddChild<GenturyChatGrilla>( "genturychat-emojis-recientes" );
		recientes.Enlazar( signo => Elegir( signo ) );
		rotuloTodos = AddChild<Sandbox.UI.Label>( "genturychat-emojis-rotulo" );
		grilla = AddChild<GenturyChatGrilla>( "genturychat-emojis-grilla" );
		grilla.Enlazar( signo => Elegir( signo ) );
		vacio = AddChild<Sandbox.UI.Label>( "genturychat-emojis-vacio" );
	}

	public void Enlazar( GenturyChatCaja caja, GenturyChatSistema sistema )
	{
		this.caja = caja;
		this.sistema = sistema;
		Rehacer();
	}

	private string Idioma()
	{
		return sistema != null ? sistema.Idioma() : "en";
	}

	// Textos, recientes y tabla: al armarse y cuando cambia el idioma.
	public void Rehacer()
	{
		string idioma = Idioma();
		buscador.Placeholder = GenturyChatTextos.T( idioma, "emojis_buscar" );
		rotuloRecientes.Text = GenturyChatTextos.T( idioma, "emojis_recientes" );
		rotuloTodos.Text = GenturyChatTextos.T( idioma, "emojis_todos" );
		vacio.Text = GenturyChatTextos.T( idioma, "emojis_vacio" );
		PintarRecientes();
		PintarGrilla();
	}

	public void Alternar()
	{
		if ( Abierto ) Cerrar();
		else Abrir();
	}

	public void Abrir()
	{
		Abierto = true;
		SetClass( "genturychat-visible", true );
		PintarRecientes();
		buscador.Focus();
	}

	public void Cerrar()
	{
		if ( !Abierto ) return;
		Abierto = false;
		SetClass( "genturychat-visible", false );
		// Escondido, lo que tenía el teclado lo pierde: vuelve a la caja.
		if ( GenturyChatVentana.Enfoca( this ) && caja != null ) caja.Focus();
	}

	// Escape en el buscador pasa por la ventana, que atiende una sola vez cada pulsación: cierra el panel y le
	// da el teclado a la caja, y si la misma pulsación llega otra vez a la caja no cierra el chat.
	private void AlCancelar()
	{
		try
		{
			if ( caja != null && caja.ConVentana() )
			{
				caja.Escape();
				return;
			}
			Cerrar();
			if ( caja != null ) caja.Focus();
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: Escape en los emojis: " + e.Message );
		}
	}

	public void Buscar( string texto )
	{
		try
		{
			consulta = ( texto ?? "" ).Trim();
			PintarGrilla();
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: al buscar un emoji: " + e.Message );
		}
	}

	// Enter en el buscador: el primero que se ve, y se vuelve a escribir.
	private void ElegirPrimero()
	{
		List<GenturyChatEmoji> lista = Lista();
		if ( lista.Count > 0 ) Elegir( lista[0].Signo );
		Cerrar();
		if ( caja != null ) caja.Focus();
	}

	public void Elegir( string signo )
	{
		try
		{
			if ( caja != null ) caja.Insertar( signo );
			if ( sistema != null )
			{
				sistema.Preferencias.Recientes = GenturyChatEmojis.Reciente( sistema.Preferencias.Recientes, signo, GenturyChatPreferencias.MaxRecientes );
				sistema.GuardarPreferencias();
			}
			PintarRecientes();
			if ( caja != null ) caja.Focus();
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: al elegir un emoji: " + e.Message );
		}
	}

	private List<GenturyChatEmoji> Lista()
	{
		return consulta.Length == 0 ? GenturyChatEmojis.Todos() : GenturyChatEmojis.Buscar( consulta, 400 );
	}

	private void PintarGrilla()
	{
		grilla.Vaciar();
		List<GenturyChatEmoji> lista = Lista();
		string idioma = Idioma();
		for ( int i = 0; i < lista.Count; i++ )
		{
			Nombrar( grilla.Sumar( lista[i].Signo ), ":" + GenturyChatEmojis.Nombre( lista[i], idioma ) + ":" );
		}
		vacio.SetClass( "genturychat-visible", lista.Count == 0 );
		// Sin resultados, la grilla (ya vaciada arriba, sin hijos) no ocupa lugar: el aviso queda bajo el buscador.
		grilla.SetClass( "genturychat-oculto", lista.Count == 0 );
		rotuloTodos.SetClass( "genturychat-oculto", consulta.Length > 0 );
	}

	private void PintarRecientes()
	{
		recientes.Vaciar();
		string guardados = sistema != null ? sistema.Preferencias.Recientes : "";
		string[] partes = ( guardados ?? "" ).Split( ' ' );
		int puestos = 0;
		for ( int i = 0; i < partes.Length && puestos < 16; i++ )
		{
			if ( partes[i].Length == 0 ) continue;
			recientes.Sumar( partes[i] );
			puestos++;
		}
		rotuloRecientes.SetClass( "genturychat-oculto", puestos == 0 );
		recientes.SetClass( "genturychat-oculto", puestos == 0 );
	}

	// El nombre al pasar el ratón enseña el atajo. Es un adorno: si el motor no lo acepta, se deja de intentar.
	private void Nombrar( Sandbox.UI.Label celda, string nombre )
	{
		if ( !conNombres ) return;
		try
		{
			celda.Tooltip = nombre;
		}
		catch ( Exception )
		{
			conNombres = false;
		}
	}
}

// El buscador de emojis: Enter elige el primero, salvo el Enter que ya venía apretado al tomar el teclado.
public sealed class GenturyChatBuscador : Sandbox.UI.TextEntry
{
	private readonly GenturyChatEnter enter = new GenturyChatEnter();

	protected override void OnFocus( Sandbox.UI.PanelEvent e )
	{
		enter.AlTomarElFoco();
		base.OnFocus( e );
	}

	public override void OnButtonEvent( Sandbox.UI.ButtonEvent e )
	{
		enter.AlEvento( e );
		base.OnButtonEvent( e );
	}

	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		if ( GenturyChatEnter.Es( e.Button ) && !enter.Vale() )
		{
			e.StopPropagation = true;
			return;
		}
		base.OnButtonTyped( e );
	}
}

// Una grilla de emojis que es una sola parada de Tab: las flechas mueven la marca y Enter o espacio elige la
// marcada. La marca se ve solo con la grilla enfocada.
public sealed class GenturyChatGrilla : Sandbox.UI.Panel
{
	private readonly List<Sandbox.UI.Label> celdas = new List<Sandbox.UI.Label>();
	private Action<string> alElegir;
	private int marcada;

	public GenturyChatGrilla()
	{
		AcceptsFocus = true;
		FocusOnClick = false;
	}

	public void Enlazar( Action<string> alElegir )
	{
		this.alElegir = alElegir;
	}

	public void Vaciar()
	{
		bool tenia = GenturyChatVentana.HijoEnfocado( this );
		DeleteChildren( true );
		celdas.Clear();
		marcada = 0;
		if ( tenia ) Focus();
	}

	public Sandbox.UI.Label Sumar( string signo )
	{
		Sandbox.UI.Label celda = AddChild<Sandbox.UI.Label>( celdas.Count == 0 ? "genturychat-emoji genturychat-marcada" : "genturychat-emoji" );
		celda.Text = signo;
		celda.AddEventListener( "onclick", () => Elegir( signo ) );
		celdas.Add( celda );
		return celda;
	}

	private void Elegir( string signo )
	{
		Action<string> llamar = alElegir;
		if ( llamar != null ) llamar( signo );
	}

	// Las que entran en la primera fila, según cómo quedó dispuesta.
	private int Columnas()
	{
		int columnas = 1;
		float arriba = celdas[0].Box.Rect.Top;
		while ( columnas < celdas.Count && MathF.Abs( celdas[columnas].Box.Rect.Top - arriba ) < 2f ) columnas++;
		return columnas;
	}

	private void Marcar( int indice )
	{
		if ( indice < 0 ) indice = 0;
		if ( indice >= celdas.Count ) indice = celdas.Count - 1;
		celdas[marcada].SetClass( "genturychat-marcada", false );
		marcada = indice;
		celdas[marcada].SetClass( "genturychat-marcada", true );
		ScrollIntoView( celdas[marcada].Box.Rect );
	}

	// Solo la pulsación elige: un Enter sostenido no elige uno tras otro.
	public override void OnButtonEvent( Sandbox.UI.ButtonEvent e )
	{
		if ( e.Pressed && GenturyChatBoton.EsTocar( e.Button ) && celdas.Count > 0 )
		{
			e.StopPropagation = true;
			Elegir( celdas[marcada].Text );
			return;
		}
		base.OnButtonEvent( e );
	}

	// Las flechas, con repetición al sostenerlas.
	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		string boton = e.Button;
		if ( GenturyChatBoton.EsTocar( boton ) || ( boton == "escape" && GenturyChatVentana.EscapeDesde( this ) ) )
		{
			e.StopPropagation = true;
			return;
		}
		int paso = 0;
		if ( boton == "left" ) paso = -1;
		else if ( boton == "right" ) paso = 1;
		else if ( boton == "up" || boton == "down" ) paso = celdas.Count == 0 ? 0 : ( boton == "up" ? -Columnas() : Columnas() );
		if ( paso == 0 || celdas.Count == 0 )
		{
			base.OnButtonTyped( e );
			return;
		}
		e.StopPropagation = true;
		Marcar( marcada + paso );
	}
}
