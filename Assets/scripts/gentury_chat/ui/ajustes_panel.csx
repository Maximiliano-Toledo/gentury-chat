// gentury-chat: el panel de ajustes, al costado de la ventana abierta. Se abre con el engranaje de la cabecera.
// «Para vos» tiene las preferencias de este jugador: cada cambio se aplica al momento y se guarda en su máquina.
// «Servidor», solo para admins, junta los cambios y los manda con «Guardar»; el anfitrión vuelve a validar todo.
// Existe solo mientras está abierto (cerrado se borra) y la pestaña que no se ve no tiene nada armado: así no
// quedan partes ocultas adentro de la ventana.
public sealed class GenturyChatAjustesPanel : Sandbox.UI.Panel
{
	public const float Ancho = 440f;
	public const float Alto = 560f;
	// Si la cadena sincronizada no cambió a los 3 segundos de «Guardar», no se guardó.
	public const float SegundosDeGuardado = 3f;
	// El anfitrión acepta un pedido de ajustes por segundo: entre dos, el panel espera un poco más.
	private const float EsperaEntrePedidos = 1.1f;
	private const float SegundosDePermiso = 1f;
	private const float SegundosDeRevision = 0.1f;
	// Cuánto se cree en un foco pedido que el motor todavía no dio.
	private const float SegundosDeFocoPedido = 0.5f;

	private static readonly string[] Letras = { "ajustes_letra0", "ajustes_letra1", "ajustes_letra2" };
	private static readonly string[] Idiomas = { "ajustes_idioma_auto", "ajustes_idioma_es", "ajustes_idioma_en" };
	private static readonly string[] Quienes = { "ajustes_quien_admin", "ajustes_quien_todos", "ajustes_quien_rangos" };
	// En el orden de GenturyChatPreferencias.Teclas.
	private static readonly string[] Teclas = { "tecla_j", "tecla_o", "tecla_i" };
	private static readonly string[] Densidades = { "ajustes_densidad0", "ajustes_densidad1" };

	public bool Abierto { get; private set; }
	// Lo que se vio la última vez que se preguntó: con falso, la pestaña «Servidor» no existe.
	public bool EsAdmin { get; private set; }
	// «vos» o «servidor».
	public string Pestana { get; private set; }
	// El estado del guardado: "", "guardando", "guardado", "fallo" (el servidor no lo tomó) o "error" (falló el panel).
	public string Estado { get; private set; }

	private GenturyChatVentana ventana;
	private GenturyChatSistema sistema;
	private Sandbox.UI.Label titulo;
	private Sandbox.UI.Panel botonCerrar;
	private Sandbox.UI.Panel pestanas;
	private Sandbox.UI.Panel cuerpo;
	private Sandbox.UI.Panel pie;
	private string idiomaPintado = "";
	private int armados;
	// Si «Para vos» se armó con la tecla para abrir el chat, que solo se ofrece cuando el servidor no reemplaza.
	private bool teclaPintada;
	private string pestanaArmada = "";
	private bool perdioPermiso;
	private float proximoPermiso;
	private float proximaRevision;

	// ---- Lo que se está editando en «Servidor» ----
	private bool hayBorrador;
	// La cadena de la que salió el borrador, y la de otro admin que llegó con cambios sin guardar.
	private string cadenaBase;
	private string cadenaAjena;
	// Verdadero si el borrador salió de los ajustes de esta máquina porque la cadena todavía no había llegado:
	// la primera que llega no es «otro admin».
	private bool baseSinRed;
	// Lo que el panel puso en cada parte al cargar (ver Crudos): lo que difiere es texto propio.
	private string[] puesto;
	// Falso desde que se cargó un borrador nuevo hasta el próximo armado: los campos a la vista tienen lo de antes.
	private bool leerCampos = true;
	private bool reemplazar;
	private bool imagenes;
	private bool solas;
	// 0 solo admins, 1 todos, 2 admins y rangos.
	private int quien;
	private string textoRangos = "";
	private string textoSitios = "";
	private string textoLado = "";
	private string textoAlto = "";
	private string textoHistorial = "";
	// El tema de fábrica, por su lugar en GenturyChatTema.Ids.
	private int temaServidor;
	private bool esperando;
	private float esperaDesde;
	private float ultimoPedido = -100f;
	private string cadenaAlPedir;
	// Lo que se veía al apretar «Guardar» (como Crudos).
	private string[] enviado;
	private string[] alFallar;
	private string pintado = "";
	// El campo al que el panel le pidió el teclado y cuándo: el motor lo da en el cuadro siguiente, y mientras
	// tanto HasFocus todavía es falso (dos rearmados seguidos no pierden el campo).
	private string focoPedido = "";
	private float focoPedidoEn = -100f;

	// ---- Las partes de «Servidor», mientras está armada ----
	private Sandbox.UI.TextEntry campoRangos;
	private Sandbox.UI.TextEntry campoSitios;
	private Sandbox.UI.TextEntry campoLado;
	private Sandbox.UI.TextEntry campoAlto;
	private Sandbox.UI.TextEntry campoHistorial;
	private Sandbox.UI.Label notaRangos;
	private Sandbox.UI.Panel notasSitios;
	private Sandbox.UI.Label notaLado;
	private Sandbox.UI.Label notaAlto;
	private Sandbox.UI.Label notaHistorial;
	private Sandbox.UI.Panel avisoAjeno;
	// Los botones armados, por una clave que sobrevive al rearmado: el que tenía el teclado lo vuelve a tener.
	private readonly Dictionary<string, GenturyChatBoton> botones = new Dictionary<string, GenturyChatBoton>();
	private readonly List<GenturyChatBoton> enOrden = new List<GenturyChatBoton>();
	private Sandbox.UI.Label estado;
	private Sandbox.UI.Panel guardar;
	// ---- Las partes de «Para vos» que cambian sin rearmar (el deslizador del fondo tiene el ratón o el teclado) ----
	private readonly List<Sandbox.UI.Panel> temasArmados = new List<Sandbox.UI.Panel>();
	private Sandbox.UI.Label valorFondo;

	public void Enlazar( GenturyChatVentana ventana, GenturyChatSistema sistema )
	{
		this.ventana = ventana;
		this.sistema = sistema;
		Pestana = "vos";
		Estado = "";
		EsAdmin = GenturyChatPuentes.EsAdmin( Connection.Local );
		proximoPermiso = RealTime.Now + SegundosDePermiso;
		Sandbox.UI.Panel cabeza = AddChild<Sandbox.UI.Panel>( "genturychat-ajustes-cabeza" );
		titulo = cabeza.AddChild<Sandbox.UI.Label>( "genturychat-ajustes-titulo" );
		GenturyChatBoton cerrar = cabeza.AddChild<GenturyChatBoton>( "genturychat-boton genturychat-ajustes-cerrar" );
		cerrar.Enlazar( () => Cerrar() );
		botonCerrar = cerrar;
		Sandbox.UI.IconPanel cruz = botonCerrar.AddChild<Sandbox.UI.IconPanel>( "genturychat-boton-icono" );
		cruz.Text = "close";
		pestanas = AddChild<Sandbox.UI.Panel>( "genturychat-ajustes-pestanas" );
		cuerpo = AddChild<Sandbox.UI.Panel>( "genturychat-ajustes-cuerpo" );
		// Lo que quedó escrito sin guardar la vez anterior vuelve, en «Servidor».
		GenturyChatAjustesBorrador guardado = ventana != null ? ventana.BorradorDeAjustes : null;
		if ( ventana != null ) ventana.BorradorDeAjustes = null;
		if ( guardado != null && EsAdmin )
		{
			Poner( guardado.Valores );
			puesto = guardado.Puesto;
			cadenaBase = guardado.CadenaBase;
			baseSinRed = guardado.BaseSinRed;
			hayBorrador = true;
			Pestana = "servidor";
			// Se cerró con «Guardando…»: se sigue esperando la respuesta como si no se hubiera cerrado.
			if ( guardado.Enviado != null )
			{
				enviado = guardado.Enviado;
				cadenaAlPedir = guardado.CadenaAlPedir;
				esperaDesde = guardado.EsperaDesde;
				ultimoPedido = guardado.EsperaDesde;
				esperando = true;
				Estado = "guardando";
			}
		}
	}

	private string Idioma()
	{
		return sistema != null ? sistema.Idioma() : "en";
	}

	private string T( string clave )
	{
		return GenturyChatTextos.T( Idioma(), clave );
	}

	public bool TieneFoco()
	{
		return HasFocus || Enfocado( campoRangos ) || Enfocado( campoSitios ) || Enfocado( campoLado ) || Enfocado( campoAlto ) || Enfocado( campoHistorial );
	}

	private static bool Enfocado( Sandbox.UI.TextEntry campo )
	{
		return campo != null && campo.IsValid() && campo.HasFocus;
	}

	public void Alternar()
	{
		if ( Abierto ) Cerrar();
		else Abrir();
	}

	public void Abrir()
	{
		if ( Abierto || ventana == null ) return;
		Abierto = true;
		Armar();
	}

	// Lo escrito en «Servidor» sin guardar queda en la ventana para la próxima vez. El teclado vuelve a la caja
	// antes de borrar nada.
	public void Cerrar()
	{
		try
		{
			if ( !Abierto ) return;
			Abierto = false;
			try
			{
				GuardarBorrador();
			}
			catch ( Exception e )
			{
				Log.Warning( "gentury-chat: guardar lo escrito en los ajustes: " + e.Message );
			}
			SoltarFoco();
			OlvidarCampos();
			if ( ventana != null ) ventana.SoltarAjustes( this );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: cerrar los ajustes: " + e.Message );
		}
	}

	// Un panel borrado con el teclado se lo queda para siempre: antes de borrar, el teclado va a la caja.
	// Con la ventana cerrándose, la caja no puede recibirlo: se suelta nomás.
	private void SoltarFoco()
	{
		// Un foco pedido que el motor todavía no dio también cuenta: llegaría a un campo borrado.
		if ( !TieneFoco() && CampoEnfocado().Length == 0 ) return;
		focoPedido = "";
		if ( ventana != null && ventana.Abierta )
		{
			ventana.Caja.Focus();
			return;
		}
		SoltarTeclado();
	}

	// Suelta el teclado sin dárselo a nadie: lo usa también la ventana antes de borrar un panel roto.
	public void SoltarTeclado()
	{
		Sandbox.UI.TextEntry pendiente = CampoDe( focoPedido );
		focoPedido = "";
		if ( pendiente != null && pendiente.IsValid() ) pendiente.Blur();
		Sandbox.UI.TextEntry[] campos = { campoRangos, campoSitios, campoLado, campoAlto, campoHistorial };
		for ( int i = 0; i < campos.Length; i++ )
		{
			if ( Enfocado( campos[i] ) ) campos[i].Blur();
		}
		if ( HasFocus ) Blur();
	}

	// Con texto propio sin guardar, o con «Guardando…» (si el servidor no lo acepta, lo escrito no se pierde),
	// el borrador pasa a la ventana.
	private void GuardarBorrador()
	{
		if ( ventana == null ) return;
		ventana.BorradorDeAjustes = null;
		if ( !hayBorrador || !EsAdmin ) return;
		Capturar();
		if ( !esperando && !Propio() ) return;
		GenturyChatAjustesBorrador borrador = new GenturyChatAjustesBorrador();
		borrador.Valores = Crudos();
		borrador.Puesto = puesto;
		borrador.CadenaBase = cadenaBase;
		borrador.BaseSinRed = baseSinRed;
		if ( esperando )
		{
			borrador.Enviado = enviado;
			borrador.CadenaAlPedir = cadenaAlPedir;
			borrador.EsperaDesde = esperaDesde;
		}
		ventana.BorradorDeAjustes = borrador;
	}

	// Cambió el idioma: se vuelve a armar con los textos nuevos. Si no cambió, nada (lo que se escribe queda).
	// Sin try propio: si falla, la ventana lo cierra y sigue (GenturyChatVentana.RehacerAjustes).
	public void Rehacer()
	{
		if ( !Abierto ) return;
		// «Para vos» no tiene campos de texto: también se rearma si el servidor empezó o dejó de reemplazar.
		bool cambioLaTecla = pestanaArmada == "vos" && teclaPintada != OfreceTecla();
		if ( Idioma() == idiomaPintado && !cambioLaTecla ) return;
		Armar();
	}

	// Si el permiso cambió, se rearma. Al perderlo con «Servidor» a la vista, se vuelve a «Para vos» y se avisa.
	public void Permiso( bool esAdmin )
	{
		try
		{
			if ( esAdmin == EsAdmin ) return;
			EsAdmin = esAdmin;
			// De vuelta admin, el aviso de que lo perdió ya no es cierto.
			if ( esAdmin ) perdioPermiso = false;
			else
			{
				if ( Pestana == "servidor" ) perdioPermiso = true;
				Pestana = "vos";
				hayBorrador = false;
				esperando = false;
				Estado = "";
				if ( ventana != null ) ventana.BorradorDeAjustes = null;
			}
			if ( Abierto ) Armar();
		}
		catch ( Exception e )
		{
			Roto( "permiso de los ajustes", e );
		}
	}

	public void ElegirPestana( string pestana )
	{
		try
		{
			if ( pestana != "vos" && pestana != "servidor" ) return;
			if ( pestana == "servidor" && !EsAdmin ) return;
			if ( pestana == Pestana ) return;
			Capturar();
			Pestana = pestana;
			if ( pestana == "servidor" ) perdioPermiso = false;
			Armar();
		}
		catch ( Exception e )
		{
			Roto( "cambiar de pestaña", e );
		}
	}

	// Todo lo de adentro se vuelve a armar: la pestaña que no se ve queda sin nada. Si se estaba escribiendo
	// en un campo (llegó un cambio o la respuesta de «Guardar»), el campo nuevo vuelve a tener el teclado con
	// el cursor en el mismo lugar: lo que se sigue tecleando no cae en la caja del chat.
	private void Armar()
	{
		string pestanaAntes = pestanaArmada;
		Vector2 desplazado = cuerpo.ScrollOffset;
		string enfocado = CampoEnfocado();
		int cursor = enfocado.Length > 0 ? Cursor( CampoDe( enfocado ) ) : 0;
		string boton = enfocado.Length > 0 ? "" : BotonEnfocado();
		Capturar();
		// Un panel borrado con el teclado se lo queda para siempre: se suelta antes de borrar. Si se estaba
		// escribiendo, el campo nuevo lo vuelve a pedir al final; con un botón, el botón nuevo; si no, va a la caja.
		if ( enfocado.Length > 0 ) CampoDe( enfocado ).Blur();
		else if ( boton.Length == 0 ) SoltarFoco();
		OlvidarCampos();
		botones.Clear();
		enOrden.Clear();
		temasArmados.Clear();
		valorFondo = null;
		// El botón con el teclado se retira (ver GenturyChatVentana.Retirar) y el teclado pasa al botón nuevo, al final.
		Vaciar( pestanas );
		Vaciar( cuerpo );
		if ( pie != null )
		{
			if ( ventana != null ) ventana.Retirar( pie );
			else pie.Delete( true );
			pie = null;
		}
		idiomaPintado = Idioma();
		armados++;
		titulo.Text = T( "ajustes_titulo" );
		botonCerrar.Tooltip = T( "ajustes_cerrar" );
		pestanas.SetClass( "genturychat-oculto", !EsAdmin );
		if ( EsAdmin )
		{
			BotonDePestana( "vos", "ajustes_vos" );
			BotonDePestana( "servidor", "ajustes_servidor" );
		}
		if ( Pestana == "servidor" ) ArmarServidor();
		else ArmarVos();
		// Al rearmar la misma pestaña (otra opción elegida) queda donde estaba; otra pestaña empieza arriba.
		pestanaArmada = Pestana;
		cuerpo.ScrollOffset = pestanaAntes == Pestana ? desplazado : Vector2.Zero;
		leerCampos = true;
		if ( enfocado.Length > 0 ) Reenfocar( enfocado, cursor );
		else if ( boton.Length > 0 ) EnfocarBoton( boton );
	}

	// Sin ventana se borra nomás. Un p nulo falla como antes, a medio armar, y lo atrapa quien rearma.
	private void Vaciar( Sandbox.UI.Panel p )
	{
		if ( ventana != null && p != null ) ventana.RetirarHijos( p );
		else p.DeleteChildren( true );
	}

	// Un botón nuevo con su clave; los de la cabeza no se rearman y no pasan por acá.
	private GenturyChatBoton Boton( Sandbox.UI.Panel donde, string clases, string clave, Action alTocar )
	{
		GenturyChatBoton boton = donde.AddChild<GenturyChatBoton>( clases );
		boton.Enlazar( alTocar );
		botones[clave] = boton;
		enOrden.Add( boton );
		return boton;
	}

	private string BotonEnfocado()
	{
		foreach ( KeyValuePair<string, GenturyChatBoton> par in botones )
		{
			if ( GenturyChatVentana.Enfoca( par.Value ) ) return par.Key;
		}
		return "";
	}

	// El botón de esa clave o, si ya no está (otra pestaña), el primero del panel.
	private void EnfocarBoton( string clave )
	{
		GenturyChatBoton boton;
		if ( !botones.TryGetValue( clave, out boton ) ) boton = enOrden.Count > 0 ? enOrden[0] : null;
		if ( boton != null ) boton.Focus();
		else if ( ventana != null ) ventana.VolverALaCaja();
	}

	// Abierto con el teclado: el teclado pasa al primer control.
	public void EnfocarPrimero()
	{
		if ( enOrden.Count > 0 ) enOrden[0].Focus();
		else if ( botonCerrar != null ) botonCerrar.Focus();
	}

	private static readonly string[] Campos = { "rangos", "sitios", "lado", "alto", "historial" };

	private Sandbox.UI.TextEntry CampoDe( string clave )
	{
		if ( clave == "rangos" ) return campoRangos;
		if ( clave == "sitios" ) return campoSitios;
		if ( clave == "lado" ) return campoLado;
		if ( clave == "alto" ) return campoAlto;
		if ( clave == "historial" ) return campoHistorial;
		return null;
	}

	// El campo de «Servidor» que tiene el teclado, o "".
	private string CampoEnfocado()
	{
		for ( int i = 0; i < Campos.Length; i++ )
		{
			if ( Enfocado( CampoDe( Campos[i] ) ) ) return Campos[i];
		}
		// Pedido hace un momento y el motor todavía no lo dio.
		if ( focoPedido.Length > 0 && RealTime.Now - focoPedidoEn < SegundosDeFocoPedido )
		{
			Sandbox.UI.TextEntry campo = CampoDe( focoPedido );
			if ( campo != null && campo.IsValid() ) return focoPedido;
		}
		return "";
	}

	// Si el campo ya no está (otra pestaña, otra opción de «quién»), el teclado va a la caja.
	private void Reenfocar( string clave, int cursor )
	{
		Sandbox.UI.TextEntry campo = CampoDe( clave );
		if ( campo == null )
		{
			focoPedido = "";
			if ( ventana != null && ventana.Abierta ) ventana.Caja.Focus();
			return;
		}
		campo.Focus();
		focoPedido = clave;
		focoPedidoEn = RealTime.Now;
		// Si poner el cursor falla, se pierde solo el cursor.
		try
		{
			int tope = ( campo.Text ?? "" ).Length;
			campo.CaretPosition = cursor < 0 ? 0 : ( cursor > tope ? tope : cursor );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: el cursor de un ajuste: " + e.Message );
		}
	}

	// Dónde está el cursor del campo; si no se puede leer, al final.
	private static int Cursor( Sandbox.UI.TextEntry campo )
	{
		try
		{
			return campo.CaretPosition;
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: leer el cursor de un ajuste: " + e.Message );
			return ( campo.Text ?? "" ).Length;
		}
	}

	// Algo falló a medio armar: la ventana cierra el panel, avisa y le da el teclado a la caja.
	private void Roto( string donde, Exception e )
	{
		Log.Warning( "gentury-chat: " + donde + ": " + e.Message );
		if ( ventana != null ) ventana.FallaronLosAjustes();
	}

	private void BotonDePestana( string pestana, string clave )
	{
		GenturyChatBoton boton = Boton( pestanas, pestana == Pestana ? "genturychat-pestana genturychat-activa" : "genturychat-pestana", "pestana:" + pestana, () => ElegirPestana( pestana ) );
		Sandbox.UI.Label texto = boton.AddChild<Sandbox.UI.Label>( "genturychat-pestana-texto" );
		texto.Text = T( clave );
	}

	private void OlvidarCampos()
	{
		campoRangos = null;
		campoSitios = null;
		campoLado = null;
		campoAlto = null;
		campoHistorial = null;
		notaRangos = null;
		notasSitios = null;
		notaLado = null;
		notaAlto = null;
		notaHistorial = null;
		avisoAjeno = null;
		estado = null;
		guardar = null;
		pintado = "";
	}

	// ---- Piezas ----

	private Sandbox.UI.Panel Grupo( string rotulo )
	{
		Sandbox.UI.Panel grupo = cuerpo.AddChild<Sandbox.UI.Panel>( "genturychat-ajustes-grupo" );
		if ( rotulo.Length > 0 ) Etiqueta( grupo, "genturychat-ajustes-rotulo", rotulo );
		return grupo;
	}

	private static Sandbox.UI.Label Etiqueta( Sandbox.UI.Panel donde, string clase, string texto )
	{
		Sandbox.UI.Label etiqueta = donde.AddChild<Sandbox.UI.Label>( clase );
		etiqueta.Text = texto;
		return etiqueta;
	}

	// Un selector: una fila de opciones (o varias filas, de `porFila` opciones cada una).
	private void Opciones( Sandbox.UI.Panel donde, string[] claves, int elegida, int porFila, Action<int> alElegir )
	{
		List<GenturyChatBoton> opciones = OpcionesSinTexto( donde, claves, elegida, porFila, alElegir );
		for ( int i = 0; i < opciones.Count; i++ ) Etiqueta( opciones[i], "genturychat-opcion-texto", T( claves[i] ) );
	}

	// Los botones del selector, vacíos: quien llama pone lo de adentro. `claves` los nombra para no perder el teclado.
	private List<GenturyChatBoton> OpcionesSinTexto( Sandbox.UI.Panel donde, string[] claves, int elegida, int porFila, Action<int> alElegir )
	{
		List<GenturyChatBoton> salida = new List<GenturyChatBoton>();
		Sandbox.UI.Panel marco = donde.AddChild<Sandbox.UI.Panel>( porFila == 1 ? "genturychat-opciones genturychat-opciones-lista" : "genturychat-opciones" );
		Sandbox.UI.Panel fila = null;
		for ( int i = 0; i < claves.Length; i++ )
		{
			if ( i % porFila == 0 ) fila = marco.AddChild<Sandbox.UI.Panel>( "genturychat-opciones-fila" );
			int indice = i;
			salida.Add( Boton( fila, i == elegida ? "genturychat-opcion genturychat-elegida" : "genturychat-opcion", "opcion:" + claves[i], () => Elegir( alElegir, indice ) ) );
		}
		return salida;
	}

	private void Elegir( Action<int> alElegir, int indice )
	{
		try
		{
			Action<int> llamar = alElegir;
			llamar( indice );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: una opción de los ajustes: " + e.Message );
		}
	}

	// Una casilla: `alTocar` cambia el valor y devuelve cómo quedó, y la casilla se marca o desmarca.
	private void Casilla( Sandbox.UI.Panel donde, string clase, string texto, string nota, bool marcada, Func<bool> alTocar )
	{
		GenturyChatBoton casilla = Boton( donde, "genturychat-casilla " + clase + ( marcada ? " genturychat-marcada" : "" ), "casilla:" + clase, null );
		casilla.Enlazar( () => Marcar( casilla, alTocar ) );
		Sandbox.UI.Panel caja = casilla.AddChild<Sandbox.UI.Panel>( "genturychat-casilla-caja" );
		Sandbox.UI.IconPanel marca = caja.AddChild<Sandbox.UI.IconPanel>( "genturychat-casilla-marca" );
		marca.Text = "check";
		Sandbox.UI.Panel textos = casilla.AddChild<Sandbox.UI.Panel>( "genturychat-casilla-textos" );
		Etiqueta( textos, "genturychat-casilla-texto", texto );
		if ( nota.Length > 0 ) Etiqueta( textos, "genturychat-ajustes-nota", nota );
	}

	private void Marcar( Sandbox.UI.Panel casilla, Func<bool> alTocar )
	{
		try
		{
			Func<bool> llamar = alTocar;
			bool marcada = llamar();
			if ( casilla.IsValid() ) casilla.SetClass( "genturychat-marcada", marcada );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: una casilla de los ajustes: " + e.Message );
		}
	}

	private void Tocar( Action alTocar )
	{
		try
		{
			Action llamar = alTocar;
			llamar();
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: un botón de los ajustes: " + e.Message );
		}
	}

	private Sandbox.UI.TextEntry Campo( Sandbox.UI.Panel donde, string clase, string texto, int largo )
	{
		Sandbox.UI.TextEntry campo = donde.AddChild<Sandbox.UI.TextEntry>( "genturychat-campo " + clase );
		campo.MaxLength = largo;
		campo.Text = texto;
		Action<string> alEditar = AlEditar;
		campo.OnTextEdited = alEditar;
		Action alCancelar = AlCancelar;
		campo.AddEventListener( "oncancel", alCancelar );
		return campo;
	}

	private void AlEditar( string texto )
	{
		try
		{
			Revisar();
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: al escribir un ajuste: " + e.Message );
		}
	}

	// Escape en un campo: cierra el panel y el chat sigue abierto.
	private void AlCancelar()
	{
		try
		{
			if ( ventana != null ) ventana.AtenderEscape();
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: Escape en los ajustes: " + e.Message );
		}
	}

	protected override void OnEscape( Sandbox.UI.PanelEvent e )
	{
		try
		{
			e.StopPropagation();
			AlCancelar();
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: Escape en los ajustes: " + error.Message );
		}
	}

	private void Aviso( Sandbox.UI.Panel donde, string texto, string accion, Action alTocar )
	{
		Sandbox.UI.Panel aviso = donde.AddChild<Sandbox.UI.Panel>( "genturychat-ajustes-aviso" );
		Etiqueta( aviso, "genturychat-ajustes-aviso-texto", texto );
		if ( accion == null ) return;
		GenturyChatBoton boton = Boton( aviso, "genturychat-accion genturychat-ajustes-traer", "traer", () => Tocar( alTocar ) );
		Etiqueta( boton, "genturychat-accion-texto", accion );
	}

	// ---- «Para vos» ----

	private void ArmarVos()
	{
		GenturyChatPreferencias p = sistema != null ? sistema.Preferencias : new GenturyChatPreferencias();
		if ( perdioPermiso ) Aviso( cuerpo, T( "ajustes_perdio_permiso" ), null, null );
		ArmarTecla( p );
		ArmarApariencia( p );
		Sandbox.UI.Panel casillas = Grupo( "" );
		Casilla( casillas, "genturychat-ajustes-horas", T( "ajustes_horas" ), "", p.Horas, () => AlternarHoras() );
		Casilla( casillas, "genturychat-ajustes-imagenes-vos", T( "ajustes_imagenes_vos" ), T( "ajustes_imagenes_vos_nota" ), p.Imagenes, () => AlternarImagenes() );
		int idioma = p.Idioma == "es" ? 1 : ( p.Idioma == "en" ? 2 : 0 );
		Opciones( Grupo( T( "ajustes_idioma" ) ), Idiomas, idioma, 3, i => CambiarIdioma( i ) );
		// Al final, lejos de «Volver a lo de fábrica» de la apariencia: los dos textos se parecen.
		Sandbox.UI.Panel lugar = Grupo( "" );
		GenturyChatBoton reponer = Boton( lugar, "genturychat-accion genturychat-ajustes-fabrica", "fabrica", () => Tocar( () => VolverAFabrica() ) );
		Etiqueta( reponer, "genturychat-accion-texto", T( "ajustes_fabrica" ) );
	}

	// El tema y lo demás que cambia cómo se ve el chat. Cada cambio se ve al momento y se guarda; el primero que se
	// toca hace propio el tema (hasta «Volver a lo de fábrica», que vuelve al del servidor).
	private void ArmarApariencia( GenturyChatPreferencias p )
	{
		GenturyChatTema t = TemaVisto();
		// Los temas armados, cada uno con su muestra: la base y su acento.
		string[] claves = new string[GenturyChatTema.Ids.Length];
		for ( int i = 0; i < claves.Length; i++ ) claves[i] = "tema_" + GenturyChatTema.Ids[i];
		Sandbox.UI.Panel grupoTema = Grupo( T( "ajustes_tema" ) );
		List<GenturyChatBoton> temas = OpcionesSinTexto( grupoTema, claves, t.Cual(), 4, i => ElegirTema( i ) );
		temas[0].Parent.Parent.AddClass( "genturychat-temas" );
		for ( int i = 0; i < temas.Count; i++ )
		{
			GenturyChatTema armado = GenturyChatTema.Armado( GenturyChatTema.Ids[i] );
			Sandbox.UI.Panel muestra = temas[i].AddChild<Sandbox.UI.Panel>( "genturychat-tema-muestra" );
			// Con la transparencia del tema: así «Vidrio» se distingue de «Oscuro».
			Color fondo = Color.Parse( armado.ColorFondo() ) ?? Color.Black;
			muestra.Style.BackgroundColor = fondo.WithAlpha( armado.Fondo / 100f );
			Sandbox.UI.Panel texto = muestra.AddChild<Sandbox.UI.Panel>( "genturychat-tema-punto" );
			texto.Style.BackgroundColor = Color.Parse( armado.ColorTexto() );
			Sandbox.UI.Panel acento = muestra.AddChild<Sandbox.UI.Panel>( "genturychat-tema-punto" );
			acento.Style.BackgroundColor = Color.Parse( armado.ColorAcento() );
			Etiqueta( temas[i], "genturychat-opcion-texto", T( claves[i] ) );
			temasArmados.Add( temas[i] );
		}

		// El fondo: de casi invisible a opaco. Mientras se arrastra solo cambia la hoja; al soltar se guarda.
		Sandbox.UI.Panel grupoFondo = Grupo( T( "ajustes_fondo" ) );
		Sandbox.UI.Panel filaFondo = grupoFondo.AddChild<Sandbox.UI.Panel>( "genturychat-deslizador" );
		GenturyChatDeslizador deslizador = filaFondo.AddChild<GenturyChatDeslizador>( "genturychat-deslizador-pista genturychat-ajustes-fondo" );
		valorFondo = Etiqueta( filaFondo, "genturychat-deslizador-valor", "" );
		deslizador.Enlazar( GenturyChatTema.FondoMinimo, GenturyChatTema.FondoMaximo, GenturyChatTema.PasoFondo, t.Fondo, v => MoverFondo( v ), v => SoltarFondo( v ) );
		PintarFondo( deslizador.Valor );

		// El color de acento: una muestra por color, con su nombre al pasar el ratón.
		Sandbox.UI.Panel muestras = Grupo( T( "ajustes_color" ) ).AddChild<Sandbox.UI.Panel>( "genturychat-muestras" );
		for ( int i = 0; i < GenturyChatTema.Acentos.Length; i++ )
		{
			int indice = i;
			GenturyChatBoton boton = Boton( muestras, i == t.Acento ? "genturychat-muestra genturychat-elegida" : "genturychat-muestra", "acento:" + i, () => Tocar( () => ElegirAcento( indice ) ) );
			string nombre = "acento_" + GenturyChatTema.Acentos[i];
			boton.Tooltip = T( nombre );
			Sandbox.UI.Panel color = boton.AddChild<Sandbox.UI.Panel>( "genturychat-muestra-color" );
			color.Style.BackgroundColor = Color.Parse( t.Muestra( i ) );
			Sandbox.UI.IconPanel marca = boton.AddChild<Sandbox.UI.IconPanel>( "genturychat-muestra-marca" );
			marca.Text = "check";
		}

		// La fuente: cada opción escrita con la suya.
		string[] fuentes = new string[GenturyChatTema.Fuentes.Length];
		for ( int i = 0; i < fuentes.Length; i++ ) fuentes[i] = "fuente_" + i;
		List<GenturyChatBoton> conFuente = OpcionesSinTexto( Grupo( T( "ajustes_fuente" ) ), fuentes, t.Fuente, 2, i => ElegirFuente( i ) );
		conFuente[0].Parent.Parent.AddClass( "genturychat-fuentes" );
		for ( int i = 0; i < conFuente.Count; i++ )
		{
			Sandbox.UI.Label nombre = Etiqueta( conFuente[i], "genturychat-opcion-texto", GenturyChatTema.Fuentes[i] );
			nombre.Style.FontFamily = GenturyChatTema.Fuentes[i];
		}

		Opciones( Grupo( T( "ajustes_letra" ) ), Letras, p.Letra, 3, i => CambiarLetra( i ) );
		Opciones( Grupo( T( "ajustes_densidad" ) ), Densidades, t.Densidad, 2, i => ElegirDensidad( i ) );
		Sandbox.UI.Panel apariencia = Grupo( "" );
		Casilla( apariencia, "genturychat-ajustes-avatares", T( "ajustes_avatares" ), "", p.Avatares, () => AlternarAvatares() );
		GenturyChatBoton deFabrica = Boton( apariencia, "genturychat-accion genturychat-ajustes-fabrica genturychat-ajustes-apariencia", "apariencia", () => Tocar( () => AparienciaDeFabrica() ) );
		Etiqueta( deFabrica, "genturychat-accion-texto", T( "ajustes_apariencia_fabrica" ) );
	}

	// El tema que se ve ahora.
	private GenturyChatTema TemaVisto()
	{
		if ( sistema == null ) return new GenturyChatTema();
		GenturyChatTema t = sistema.Preferencias.TemaEn( sistema.Ajustes );
		t.Acotar();
		return t;
	}

	// El tema propio, para cambiarle una parte: si el jugador no había elegido nada, parte del que ve.
	private GenturyChatTema TemaPropio()
	{
		sistema.Preferencias.TomarTema( sistema.Ajustes );
		return sistema.Preferencias.Tema;
	}

	// Un cambio del tema: se guarda, la ventana cambia de hoja y el panel se rearma para marcar lo elegido.
	private void AplicarTema()
	{
		sistema.GuardarPreferencias();
		if ( ventana != null ) ventana.PonerTema();
		Armar();
	}

	private void ElegirTema( int indice )
	{
		if ( sistema == null || indice < 0 || indice >= GenturyChatTema.Ids.Length ) return;
		sistema.Preferencias.Tema = GenturyChatTema.Armado( GenturyChatTema.Ids[indice] );
		sistema.Preferencias.TemaPropio = true;
		AplicarTema();
	}

	private void ElegirAcento( int indice )
	{
		if ( sistema == null || indice < 0 || indice >= GenturyChatTema.Acentos.Length ) return;
		TemaPropio().Acento = indice;
		AplicarTema();
	}

	private void ElegirFuente( int indice )
	{
		if ( sistema == null || indice < 0 || indice >= GenturyChatTema.Fuentes.Length ) return;
		TemaPropio().Fuente = indice;
		AplicarTema();
	}

	private void ElegirDensidad( int indice )
	{
		if ( sistema == null ) return;
		TemaPropio().Densidad = indice == 1 ? 1 : 0;
		AplicarTema();
	}

	// Mientras se mueve: la ventana cambia al momento, sin guardar ni rearmar (el deslizador sigue en la mano).
	private void MoverFondo( int valor )
	{
		if ( sistema == null ) return;
		TemaPropio().Fondo = GenturyChatTema.FondoValido( valor );
		if ( ventana != null ) ventana.PonerTema();
		PintarFondo( valor );
	}

	private void SoltarFondo( int valor )
	{
		if ( sistema == null ) return;
		TemaPropio().Fondo = GenturyChatTema.FondoValido( valor );
		sistema.GuardarPreferencias();
		if ( ventana != null ) ventana.PonerTema();
		PintarFondo( valor );
	}

	// El número al lado del deslizador y qué tema armado queda marcado.
	private void PintarFondo( int valor )
	{
		if ( valorFondo != null ) valorFondo.Text = GenturyChatTextos.T1( Idioma(), "ajustes_fondo_valor", "" + valor );
		int cual = TemaVisto().Cual();
		for ( int i = 0; i < temasArmados.Count; i++ )
		{
			if ( temasArmados[i].IsValid() ) temasArmados[i].SetClass( "genturychat-elegida", i == cual );
		}
	}

	private bool AlternarAvatares()
	{
		if ( sistema == null ) return true;
		sistema.Preferencias.Avatares = !sistema.Preferencias.Avatares;
		Aplicar();
		return sistema.Preferencias.Avatares;
	}

	// La apariencia vuelve a la de fábrica: el tema del servidor, la foto y la letra normal.
	private void AparienciaDeFabrica()
	{
		if ( sistema == null ) return;
		sistema.Preferencias.AparienciaDeFabrica();
		AplicarYMarcar();
	}

	// Va primera en «Para vos»: mientras el servidor no reemplaza, es lo que el jugador necesita saber para abrir el chat.
	private void ArmarTecla( GenturyChatPreferencias p )
	{
		teclaPintada = OfreceTecla();
		if ( !teclaPintada ) return;
		string tecla = GenturyChatPreferencias.TeclaValida( p.Tecla );
		int elegida = 0;
		for ( int i = 0; i < GenturyChatPreferencias.Teclas.Length; i++ )
		{
			if ( GenturyChatPreferencias.Teclas[i] == tecla ) elegida = i;
		}
		Sandbox.UI.Panel grupoTecla = Grupo( T( "ajustes_tecla" ) );
		Opciones( grupoTecla, Teclas, elegida, 3, i => CambiarTecla( i ) );
		Etiqueta( grupoTecla, "genturychat-ajustes-nota", T( "ajustes_tecla_nota" ) );
	}

	// La tecla para abrir este chat solo hace falta cuando el servidor no reemplaza al original: ahí la tecla de
	// chat es del original. Con el reemplazo prendido no se ofrece, porque no haría nada.
	private bool OfreceTecla()
	{
		return sistema != null && !sistema.Ajustes.Reemplazar;
	}

	private void CambiarTecla( int indice )
	{
		if ( sistema == null || indice < 0 || indice >= GenturyChatPreferencias.Teclas.Length ) return;
		sistema.Preferencias.Tecla = GenturyChatPreferencias.Teclas[indice];
		AplicarYMarcar();
	}

	// Cada preferencia se guarda y se aplica al momento (la ventana se rehace con ella).
	private void Aplicar()
	{
		if ( sistema == null ) return;
		sistema.GuardarPreferencias();
		if ( ventana != null ) ventana.Rehacer();
	}

	// Un selector marca lo elegido rearmando el panel, salvo que la ventana ya lo haya rearmado (idioma nuevo).
	private void AplicarYMarcar()
	{
		int antes = armados;
		Aplicar();
		if ( armados == antes ) Armar();
	}

	// Un selector: se aplica y el panel se rearma para marcar lo elegido (y con el idioma nuevo, si cambió).
	private void CambiarLetra( int letra )
	{
		if ( sistema == null ) return;
		sistema.Preferencias.Letra = letra;
		AplicarYMarcar();
	}

	private void VolverAFabrica()
	{
		if ( ventana != null ) ventana.LugarDeFabrica();
	}

	private void CambiarIdioma( int indice )
	{
		if ( sistema == null ) return;
		sistema.Preferencias.Idioma = indice == 1 ? "es" : ( indice == 2 ? "en" : "auto" );
		AplicarYMarcar();
	}

	private bool AlternarHoras()
	{
		if ( sistema == null ) return false;
		sistema.Preferencias.Horas = !sistema.Preferencias.Horas;
		Aplicar();
		return sistema.Preferencias.Horas;
	}

	// Apagarlas hace lo mismo que «No mostrar imágenes» en una imagen: vuelven los enlaces.
	private bool AlternarImagenes()
	{
		if ( sistema == null ) return true;
		if ( sistema.Preferencias.Imagenes )
		{
			sistema.ApagarImagenes();
			return false;
		}
		sistema.Preferencias.Imagenes = true;
		Aplicar();
		return true;
	}

	// ---- «Servidor» ----

	private GenturyChatRed Red()
	{
		if ( sistema == null ) return null;
		GenturyChatRed red = GenturyChatRed.Buscar( sistema.Scene );
		if ( red == null || !red.Active ) return null;
		return red;
	}

	// La cadena sincronizada de los ajustes, o null si todavía no llegó.
	private string Cadena()
	{
		GenturyChatRed red = Red();
		if ( red == null || string.IsNullOrEmpty( red.Ajustes ) ) return null;
		return red.Ajustes;
	}

	private static string Normal( string cadena )
	{
		return GenturyChatAjustes.Leer( cadena ).Escribir();
	}

	// Las partes del borrador tal como se ven, en orden: reemplazar, imágenes, quién, rangos, sitios, lado, alto,
	// historial, mostrarlas solas, tema de fábrica. Es lo que se compara para saber si hay texto propio, antes de limpiar nada.
	private static string[] DeCadena( string cadena )
	{
		GenturyChatAjustes a = GenturyChatAjustes.Leer( cadena );
		int deQuien = 0;
		List<string> rangos = new List<string>();
		string[] partes = a.ImagenesRangos.Split( ',' );
		for ( int i = 0; i < partes.Length; i++ )
		{
			if ( partes[i] == "todos" ) deQuien = 1;
			else if ( partes[i] != "admin" && partes[i].Length > 0 ) rangos.Add( partes[i] );
		}
		string textoDeRangos = "";
		if ( deQuien == 0 && rangos.Count > 0 )
		{
			deQuien = 2;
			textoDeRangos = string.Join( ", ", rangos );
		}
		return new string[] { a.Reemplazar ? "1" : "0", a.Imagenes ? "1" : "0", "" + deQuien, textoDeRangos,
			a.Sitios.Replace( ",", "\n" ), "" + a.ImagenMaxLado, "" + a.ImagenAlto, "" + a.Historial, a.ImagenesSolas ? "1" : "0", "" + GenturyChatTema.Indice( a.Tema ) };
	}

	// El borrador ahora, con lo escrito en los campos.
	private string[] Crudos()
	{
		Capturar();
		return new string[] { reemplazar ? "1" : "0", imagenes ? "1" : "0", "" + quien, textoRangos, textoSitios, textoLado, textoAlto, textoHistorial, solas ? "1" : "0", "" + temaServidor };
	}

	private void Poner( string[] valores )
	{
		reemplazar = valores[0] == "1";
		imagenes = valores[1] == "1";
		int numero;
		quien = int.TryParse( valores[2], out numero ) && numero >= 0 && numero <= 2 ? numero : 0;
		textoRangos = valores[3];
		textoSitios = valores[4];
		textoLado = valores[5];
		textoAlto = valores[6];
		textoHistorial = valores[7];
		solas = valores[8] == "1";
		temaServidor = valores.Length > 9 && int.TryParse( valores[9], out numero ) && numero >= 0 && numero < GenturyChatTema.Ids.Length ? numero : 0;
		// Los campos a la vista tienen lo de antes: que el próximo armado no los vuelva a leer.
		leerCampos = false;
	}

	// Todo el borrador sale de la cadena: lo escrito se descarta.
	private void Cargar( string cadena )
	{
		puesto = DeCadena( cadena );
		Poner( puesto );
		cadenaBase = cadena;
		cadenaAjena = null;
		baseSinRed = false;
		hayBorrador = true;
	}

	// Hay texto propio: algo de lo que se ve difiere de lo que puso el panel, aunque limpio diera lo mismo (una
	// línea de sitio mala, una palabra reservada o un número a medio escribir también cuentan).
	private bool Propio()
	{
		if ( !hayBorrador || puesto == null ) return false;
		string[] ahora = Crudos();
		for ( int i = 0; i < ahora.Length; i++ )
		{
			if ( ahora[i] != puesto[i] ) return true;
		}
		return false;
	}

	private bool CambioDesde( string[] referencia )
	{
		if ( referencia == null ) return false;
		string[] ahora = Crudos();
		for ( int i = 0; i < ahora.Length; i++ )
		{
			if ( ahora[i] != referencia[i] ) return true;
		}
		return false;
	}

	// Toma la cadena en lo que sigue igual a `referencia` y deja lo que se escribió después. Sirve cuando la
	// cadena llega por primera vez sobre un borrador hecho sin ella (no es otro admin; referencia: lo puesto) y
	// cuando llega la respuesta de «Guardar» (referencia: lo enviado).
	private void Mezclar( string cadena, string[] referencia )
	{
		string[] nuevo = DeCadena( cadena );
		string[] ahora = Crudos();
		for ( int i = 0; i < ahora.Length; i++ )
		{
			if ( referencia == null || ahora[i] == referencia[i] ) ahora[i] = nuevo[i];
		}
		Poner( ahora );
		puesto = nuevo;
		cadenaBase = cadena;
		cadenaAjena = null;
		baseSinRed = false;
	}

	// Lo que llegó por la red frente al borrador. Verdadero si el borrador cambió (hay que volver a armar);
	// con texto propio y la cadena de otro admin, no se pisa nada: queda en cadenaAjena para avisar.
	private bool Recibir( string cadena )
	{
		if ( cadena == null ) return false;
		if ( baseSinRed )
		{
			baseSinRed = false;
			if ( cadena == cadenaBase ) return false;
			Mezclar( cadena, puesto );
			return true;
		}
		if ( cadena == cadenaBase || cadena == cadenaAjena ) return false;
		if ( !Propio() )
		{
			Cargar( cadena );
			return true;
		}
		cadenaAjena = cadena;
		return false;
	}

	// Lo escrito en los campos pasa al borrador.
	private void Capturar()
	{
		if ( !leerCampos ) return;
		if ( campoRangos != null ) textoRangos = campoRangos.Text ?? "";
		if ( campoSitios != null ) textoSitios = campoSitios.Text ?? "";
		if ( campoLado != null ) textoLado = campoLado.Text ?? "";
		if ( campoAlto != null ) textoAlto = campoAlto.Text ?? "";
		if ( campoHistorial != null ) textoHistorial = campoHistorial.Text ?? "";
	}

	private void ArmarServidor()
	{
		// Sin borrador se parte de lo publicado (o, si todavía no llegó, de lo que tiene esta máquina). Con uno, lo
		// que llegó mientras tanto: sin texto propio se toma; con texto propio se avisa.
		string cadena = Cadena();
		if ( !hayBorrador )
		{
			Cargar( cadena ?? ( sistema != null ? sistema.Ajustes.Escribir() : "" ) );
			baseSinRed = cadena == null;
		}
		else if ( !esperando ) Recibir( cadena );
		Sandbox.UI.Panel avisos = cuerpo.AddChild<Sandbox.UI.Panel>( "genturychat-ajustes-avisos" );
		if ( cadenaAjena != null ) Aviso( avisos, T( "ajustes_otro_admin" ), T( "ajustes_traer" ), () => TraerAjenos() );
		// Vacío no ocupa lugar: si no, deja un hueco arriba de «Servidor».
		avisos.SetClass( "genturychat-oculto", cadenaAjena == null );
		avisoAjeno = avisos;

		Sandbox.UI.Panel casillas = Grupo( "" );
		Casilla( casillas, "genturychat-ajustes-reemplazar", T( "ajustes_reemplazar" ), T( "ajustes_reemplazar_nota" ), reemplazar, () => AlternarReemplazar() );
		Casilla( casillas, "genturychat-ajustes-imagenes", T( "ajustes_imagenes" ), "", imagenes, () => AlternarImagenesServidor() );
		Casilla( casillas, "genturychat-ajustes-solas", T( "ajustes_solas" ), "", solas, () => AlternarSolas() );

		Sandbox.UI.Panel grupoQuien = Grupo( T( "ajustes_quien" ) );
		// Una opción por fila: los textos son largos en los dos idiomas y con letra grande no entran tres.
		Opciones( grupoQuien, Quienes, quien, 1, i => CambiarQuien( i ) );
		if ( quien == 2 )
		{
			campoRangos = Campo( grupoQuien, "genturychat-ajustes-rangos", textoRangos, 160 );
			notaRangos = Etiqueta( grupoQuien, "genturychat-ajustes-nota", "" );
		}

		Sandbox.UI.Panel grupoSitios = Grupo( T( "ajustes_sitios" ) );
		Sandbox.UI.Panel marco = grupoSitios.AddChild<Sandbox.UI.Panel>( "genturychat-ajustes-marco" );
		campoSitios = Campo( marco, "genturychat-ajustes-sitios", textoSitios, 1400 );
		campoSitios.Multiline = true;
		notasSitios = grupoSitios.AddChild<Sandbox.UI.Panel>( "genturychat-ajustes-notas" );

		campoLado = Numero( T( "ajustes_lado" ), "genturychat-ajustes-lado", textoLado, out notaLado );
		campoAlto = Numero( T( "ajustes_alto" ), "genturychat-ajustes-alto", textoAlto, out notaAlto );
		campoHistorial = Numero( T( "ajustes_historial" ), "genturychat-ajustes-historial", textoHistorial, out notaHistorial );

		string[] temas = new string[GenturyChatTema.Ids.Length];
		for ( int i = 0; i < temas.Length; i++ ) temas[i] = "tema_" + GenturyChatTema.Ids[i];
		Sandbox.UI.Panel grupoTema = Grupo( T( "ajustes_tema_servidor" ) );
		Opciones( grupoTema, temas, temaServidor, 4, i => CambiarTemaServidor( i ) );
		Etiqueta( grupoTema, "genturychat-ajustes-nota", T( "ajustes_tema_servidor_nota" ) );

		pie = AddChild<Sandbox.UI.Panel>( "genturychat-ajustes-pie" );
		estado = Etiqueta( pie, "genturychat-ajustes-estado", "" );
		// Deshabilitado sigue aceptando el teclado: si lo soltara, el chat se cerraría.
		guardar = Boton( pie, "genturychat-accion genturychat-principal genturychat-ajustes-guardar", "guardar", () => Guardar() );
		Etiqueta( guardar, "genturychat-accion-texto", T( "ajustes_guardar" ) );
		Revisar();
	}

	private Sandbox.UI.TextEntry Numero( string rotulo, string clase, string texto, out Sandbox.UI.Label nota )
	{
		Sandbox.UI.Panel grupo = cuerpo.AddChild<Sandbox.UI.Panel>( "genturychat-ajustes-grupo" );
		Sandbox.UI.Panel fila = grupo.AddChild<Sandbox.UI.Panel>( "genturychat-ajustes-numero" );
		Etiqueta( fila, "genturychat-ajustes-rotulo", rotulo );
		Sandbox.UI.TextEntry campo = Campo( fila, "genturychat-ajustes-entrada " + clase, texto, 6 );
		nota = Etiqueta( grupo, "genturychat-ajustes-nota", "" );
		return campo;
	}

	private bool AlternarReemplazar()
	{
		reemplazar = !reemplazar;
		Revisar();
		return reemplazar;
	}

	private bool AlternarImagenesServidor()
	{
		imagenes = !imagenes;
		Revisar();
		return imagenes;
	}

	private bool AlternarSolas()
	{
		solas = !solas;
		Revisar();
		return solas;
	}

	private void CambiarTemaServidor( int indice )
	{
		Capturar();
		temaServidor = indice >= 0 && indice < GenturyChatTema.Ids.Length ? indice : 0;
		Armar();
	}

	private void CambiarQuien( int indice )
	{
		Capturar();
		quien = indice;
		Armar();
	}

	// Otro admin guardó mientras este editaba: se descarta lo propio y se traen los suyos.
	private void TraerAjenos()
	{
		string cadena = Cadena();
		if ( cadena == null ) return;
		Estado = "";
		Cargar( cadena );
		Armar();
	}

	// Solo dígitos: lo demás (espacios, «px») no viaja. Vacío, el anfitrión deja el valor de fábrica.
	private static string Digitos( string texto )
	{
		StringBuilder sb = new StringBuilder();
		string t = texto ?? "";
		for ( int i = 0; i < t.Length && sb.Length < 6; i++ )
		{
			if ( t[i] >= '0' && t[i] <= '9' ) sb.Append( t[i] );
		}
		return sb.ToString();
	}

	// Los rangos escritos, limpios con la misma función que usa el anfitrión y sin las palabras reservadas.
	private string RangosLimpios( out string reservado )
	{
		reservado = "";
		string[] partes = GenturyChatAjustes.Rangos( textoRangos.Replace( '\n', ',' ) ).Split( ',' );
		string[] escritos = textoRangos.Split( ',' );
		for ( int i = 0; i < escritos.Length; i++ )
		{
			string escrito = escritos[i].Trim().ToLowerInvariant();
			if ( escrito == "admin" || escrito == "todos" ) reservado = escrito;
		}
		List<string> salida = new List<string>();
		for ( int i = 0; i < partes.Length; i++ )
		{
			if ( partes[i] != "admin" && partes[i] != "todos" ) salida.Add( partes[i] );
		}
		return string.Join( ",", salida );
	}

	// Cada línea de los sitios, validada con la misma función que usa el anfitrión. Los problemas, a la lista.
	private List<string> SitiosValidos( List<string> problemas )
	{
		List<string> validos = new List<string>();
		string[] lineas = textoSitios.Replace( "\r", "" ).Split( '\n' );
		for ( int i = 0; i < lineas.Length; i++ )
		{
			string nombre = lineas[i].Trim().ToLowerInvariant();
			if ( nombre.Length == 0 ) continue;
			string motivo = "";
			bool espacio = nombre.IndexOf( ' ' ) >= 0 || nombre.IndexOf( '\t' ) >= 0;
			if ( nombre.IndexOf( '/' ) >= 0 || nombre.IndexOf( ':' ) >= 0 ) motivo = T( "ajustes_sitio_forma" );
			else if ( VariosSitios( nombre ) ) motivo = T( "ajustes_sitio_uno" );
			else if ( espacio ) motivo = T( "ajustes_sitio_espacio" );
			else if ( !UnSitio( nombre ) ) motivo = T( "ajustes_sitio_invalido" );
			if ( motivo.Length == 0 && validos.Contains( nombre ) ) motivo = T( "ajustes_sitio_repetido" );
			if ( motivo.Length == 0 && validos.Count >= GenturyChatImagenes.MaxSitios ) motivo = GenturyChatTextos.T1( Idioma(), "ajustes_sitio_tope", "" + GenturyChatImagenes.MaxSitios );
			if ( motivo.Length > 0 ) problemas.Add( GenturyChatTextos.T1( Idioma(), "ajustes_linea", "" + ( i + 1 ) ) + motivo );
			else validos.Add( nombre );
		}
		return validos;
	}

	// Un nombre de sitio que el anfitrión toma tal cual.
	private static bool UnSitio( string nombre )
	{
		List<string> uno = GenturyChatImagenes.Sitios( nombre );
		return uno.Count == 1 && uno[0] == nombre;
	}

	// «a.ejemplo.com b.ejemplo.com»: dos o más sitios buenos en la misma línea. «i.imgur .com» no lo es: es uno
	// con un espacio.
	private static bool VariosSitios( string linea )
	{
		char[] separadores = { ' ', '\t', ',', ';' };
		string[] partes = linea.Split( separadores, StringSplitOptions.None );
		int buenos = 0;
		for ( int i = 0; i < partes.Length; i++ )
		{
			if ( partes[i].Length == 0 ) continue;
			if ( !UnSitio( partes[i] ) ) return false;
			buenos++;
		}
		return buenos >= 2;
	}

	// Lo que se manda con «Guardar», en el formato de ajustes.txt.
	private string Valores()
	{
		string rangos = "admin";
		if ( quien == 1 ) rangos = "todos";
		if ( quien == 2 )
		{
			string reservado;
			rangos = RangosLimpios( out reservado );
			if ( rangos.Length == 0 ) rangos = "admin";
		}
		List<string> problemas = new List<string>();
		StringBuilder sb = new StringBuilder();
		sb.Append( "reemplazar=" ).Append( reemplazar ? "1" : "0" ).Append( '\n' );
		sb.Append( "imagenes=" ).Append( imagenes ? "1" : "0" ).Append( '\n' );
		sb.Append( "imagenes_solas=" ).Append( solas ? "1" : "0" ).Append( '\n' );
		sb.Append( "imagenes_rangos=" ).Append( rangos ).Append( '\n' );
		sb.Append( "sitios=" ).Append( string.Join( ",", SitiosValidos( problemas ) ) ).Append( '\n' );
		sb.Append( "imagen_max_lado=" ).Append( Digitos( textoLado ) ).Append( '\n' );
		sb.Append( "imagen_alto=" ).Append( Digitos( textoAlto ) ).Append( '\n' );
		sb.Append( "historial=" ).Append( Digitos( textoHistorial ) ).Append( '\n' );
		sb.Append( "tema=" ).Append( GenturyChatTema.Ids[temaServidor] ).Append( '\n' );
		return sb.ToString();
	}

	// Hay cambios sin guardar respecto de la cadena de la que salió el borrador.
	private bool Sucio()
	{
		return Normal( Valores() ) != Normal( cadenaBase );
	}

	// Se puede guardar con ajustes recibidos, algo que cambie lo publicado, los sitios bien y sin pedido en curso.
	private bool PuedeGuardar( string cadena, string valores, bool sitiosBien )
	{
		if ( cadena == null || esperando || !sitiosBien ) return false;
		if ( RealTime.Now - ultimoPedido < EsperaEntrePedidos ) return false;
		return Normal( valores ) != Normal( cadena );
	}

	// Notas, estado y «Guardar», a partir de lo escrito. Solo repinta si algo cambió.
	public void Revisar()
	{
		try
		{
			if ( !Abierto || Pestana != "servidor" || guardar == null ) return;
			Capturar();
			string cadena = Cadena();
			string valores = Valores();
			List<string> problemas = new List<string>();
			List<string> sitios = SitiosValidos( problemas );
			bool puede = PuedeGuardar( cadena, valores, problemas.Count == 0 );
			if ( Estado == "guardado" && Sucio() ) Estado = "";
			// «No se pudo» habla de lo escrito cuando falló (se anota en la primera revisión después): si después se
			// cambió, ya no vale.
			if ( Estado == "fallo" || Estado == "error" )
			{
				if ( alFallar == null ) alFallar = Crudos();
				else if ( CambioDesde( alFallar ) ) Estado = "";
			}
			string clave = valores + "|" + textoRangos + "|" + textoSitios + "|" + ( cadena != null ) + "|" + puede + "|" + Estado + "|" + Idioma();
			if ( clave == pintado ) return;
			pintado = clave;
			GenturyChatAjustes queda = GenturyChatAjustes.Leer( valores );
			PintarRangos();
			PintarSitios( problemas, sitios.Count );
			PintarNumero( notaLado, textoLado, queda.ImagenMaxLado, GenturyChatAjustes.LadoMinimo, GenturyChatAjustes.LadoMaximo, true );
			PintarNumero( notaAlto, textoAlto, queda.ImagenAlto, GenturyChatAjustes.AltoMinimo, GenturyChatAjustes.AltoMaximo, true );
			PintarNumero( notaHistorial, textoHistorial, queda.Historial, GenturyChatAjustes.HistorialMinimo, GenturyChatAjustes.HistorialMaximo, false );
			guardar.SetClass( "genturychat-deshabilitada", !puede );
			PintarEstado( cadena != null, problemas.Count == 0 );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: revisar los ajustes: " + e.Message );
		}
	}

	private void PintarRangos()
	{
		if ( notaRangos == null ) return;
		string reservado;
		string limpios = RangosLimpios( out reservado );
		string escritos = textoRangos.Replace( " ", "" ).ToLowerInvariant();
		bool mal = reservado.Length > 0 || limpios.Length == 0;
		if ( reservado.Length > 0 ) notaRangos.Text = GenturyChatTextos.T1( Idioma(), "ajustes_rangos_reservado", reservado );
		else if ( limpios.Length == 0 ) notaRangos.Text = textoRangos.Trim().Length == 0 ? T( "ajustes_rangos_nota" ) : T( "ajustes_rangos_vacio" );
		else if ( limpios != escritos.Trim( ',' ) ) notaRangos.Text = GenturyChatTextos.T1( Idioma(), "ajustes_rangos_queda", limpios.Replace( ",", ", " ) );
		else notaRangos.Text = T( "ajustes_rangos_nota" );
		notaRangos.SetClass( "genturychat-mal", mal && textoRangos.Trim().Length > 0 );
	}

	private void PintarSitios( List<string> problemas, int validos )
	{
		if ( notasSitios == null ) return;
		notasSitios.DeleteChildren( true );
		for ( int i = 0; i < problemas.Count; i++ )
		{
			Etiqueta( notasSitios, "genturychat-ajustes-nota genturychat-mal", problemas[i] );
		}
		if ( problemas.Count == 0 && validos == 0 )
		{
			Etiqueta( notasSitios, "genturychat-ajustes-nota genturychat-cambia", GenturyChatTextos.T1( Idioma(), "ajustes_sitios_vacio", GenturyChatImagenes.SitiosDeFabrica.Replace( ",", ", " ) ) );
		}
	}

	// El rango y, si lo escrito no es lo que va a quedar (fuera de rango o no es un número), lo que queda.
	private void PintarNumero( Sandbox.UI.Label nota, string escrito, int queda, int minimo, int maximo, bool px )
	{
		if ( nota == null ) return;
		string entre = GenturyChatTextos.T1( Idioma(), px ? "ajustes_entre_px" : "ajustes_entre", "" + minimo ).Replace( "{1}", "" + maximo );
		bool cambia = ( escrito ?? "" ).Trim() != "" + queda;
		string texto = cambia ? GenturyChatTextos.T1( Idioma(), "ajustes_queda", "" + queda ) + " " + entre : entre;
		nota.Text = texto;
		nota.SetClass( "genturychat-cambia", cambia );
	}

	private void PintarEstado( bool hayAjustes, bool sitiosBien )
	{
		if ( estado == null ) return;
		string texto = "";
		string clase = "";
		if ( !hayAjustes )
		{
			texto = T( "ajustes_sin_red" );
			clase = "genturychat-mal";
		}
		else if ( esperando ) texto = T( "ajustes_guardando" );
		else if ( !sitiosBien )
		{
			texto = T( "ajustes_corregir" );
			clase = "genturychat-mal";
		}
		else if ( Estado == "guardado" )
		{
			texto = T( "ajustes_guardado" );
			clase = "genturychat-bien";
		}
		else if ( Estado == "fallo" )
		{
			texto = T( "ajustes_no_aceptado" );
			clase = "genturychat-mal";
		}
		else if ( Estado == "error" )
		{
			texto = T( "ajustes_fallo_panel" );
			clase = "genturychat-mal";
		}
		estado.Text = texto;
		estado.SetClass( "genturychat-bien", clase == "genturychat-bien" );
		estado.SetClass( "genturychat-mal", clase == "genturychat-mal" );
	}

	// «Guardar»: lo pide al anfitrión por la red. «Guardado» cuando la cadena sincronizada cambia; si a los 3
	// segundos no cambió, no se pudo. También lo llama el motor (es el botón).
	public void Guardar()
	{
		try
		{
			if ( !Abierto || Pestana != "servidor" || !EsAdmin ) return;
			Capturar();
			string cadena = Cadena();
			string valores = Valores();
			List<string> problemas = new List<string>();
			SitiosValidos( problemas );
			if ( !PuedeGuardar( cadena, valores, problemas.Count == 0 ) ) return;
			GenturyChatRed red = Red();
			if ( red == null ) return;
			esperando = true;
			esperaDesde = RealTime.Now;
			ultimoPedido = esperaDesde;
			cadenaAlPedir = cadena;
			enviado = Crudos();
			Estado = "guardando";
			red.PedirAjustes( valores );
			Seguir();
		}
		catch ( Exception e )
		{
			// Falló acá, no en el servidor: lo escrito queda y se puede volver a probar.
			esperando = false;
			Estado = "error";
			alFallar = null;
			Log.Warning( "gentury-chat: guardar los ajustes: " + e.Message );
			try
			{
				Revisar();
			}
			catch ( Exception otra )
			{
				Log.Warning( "gentury-chat: revisar los ajustes después de una falla: " + otra.Message );
			}
		}
	}

	// Lo que llega por la red mientras «Servidor» está a la vista: la respuesta a «Guardar» o el cambio de otro admin.
	public void Seguir()
	{
		try
		{
			if ( !Abierto || !hayBorrador ) return;
			string cadena = Cadena();
			if ( esperando )
			{
				if ( cadena != null && cadena != cadenaAlPedir )
				{
					// Lo guardado pasa a los campos; lo que se siguió escribiendo mientras tanto queda.
					esperando = false;
					Estado = "guardado";
					Mezclar( cadena, enviado );
					if ( Pestana == "servidor" ) Armar();
					return;
				}
				if ( RealTime.Now - esperaDesde > SegundosDeGuardado )
				{
					esperando = false;
					Estado = "fallo";
					alFallar = null;
				}
				Revisar();
				return;
			}
			if ( Pestana != "servidor" ) return;
			string ajenaAntes = cadenaAjena;
			// Sin texto propio se toma lo nuevo; con texto propio no se pisa nada: se avisa.
			if ( Recibir( cadena ) )
			{
				if ( Estado == "guardado" ) Estado = "";
				Armar();
				return;
			}
			if ( cadenaAjena != ajenaAntes )
			{
				if ( avisoAjeno != null )
				{
					bool teniaTraer = botones.ContainsKey( "traer" ) && GenturyChatVentana.Enfoca( botones["traer"] );
					Vaciar( avisoAjeno );
					Aviso( avisoAjeno, T( "ajustes_otro_admin" ), T( "ajustes_traer" ), () => TraerAjenos() );
					avisoAjeno.SetClass( "genturychat-oculto", false );
					if ( teniaTraer ) EnfocarBoton( "traer" );
				}
			}
			Revisar();
		}
		catch ( Exception e )
		{
			Roto( "seguir los ajustes", e );
		}
	}

	public override void Tick()
	{
		if ( !Abierto ) return;
		try
		{
			float ahora = RealTime.Now;
			if ( ahora >= proximoPermiso )
			{
				proximoPermiso = ahora + SegundosDePermiso;
				Permiso( GenturyChatPuentes.EsAdmin( Connection.Local ) );
			}
			if ( ahora < proximaRevision ) return;
			proximaRevision = ahora + SegundosDeRevision;
			Seguir();
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: el cuadro de los ajustes: " + e.Message );
		}
	}
}

// Lo escrito en «Servidor» sin guardar, guardado en la ventana mientras el panel está cerrado.
public sealed class GenturyChatAjustesBorrador
{
	// Las partes como se veían y como las había puesto el panel (ver GenturyChatAjustesPanel.DeCadena).
	public string[] Valores;
	public string[] Puesto;
	public string CadenaBase;
	public bool BaseSinRed;
	// Se cerró con «Guardando…»: lo pedido (como Crudos), la cadena de entonces y cuándo. Null si no.
	public string[] Enviado;
	public string CadenaAlPedir;
	public float EsperaDesde;
}
