// gentury-chat: el panel de ajustes, al costado de la ventana abierta. Se abre con el engranaje de la cabecera.
// Cada cambio se aplica al momento y se guarda en la máquina del jugador.
public sealed class GenturyChatAjustesPanel : Sandbox.UI.Panel
{
	public const float Ancho = 440f;
	public const float Alto = 560f;

	private static readonly string[] Letras = { "ajustes_letra0", "ajustes_letra1", "ajustes_letra2" };
	private static readonly string[] Idiomas = { "ajustes_idioma_auto", "ajustes_idioma_es", "ajustes_idioma_en" };
	// En el orden de GenturyChatPreferencias.Teclas.
	private static readonly string[] Teclas = { "tecla_j", "tecla_o", "tecla_i" };
	private static readonly string[] Densidades = { "ajustes_densidad0", "ajustes_densidad1" };

	public bool Abierto { get; private set; }
	public string Pestana { get; private set; }

	private GenturyChatVentana ventana;
	private GenturyChatSistema sistema;
	private Sandbox.UI.Label titulo;
	private Sandbox.UI.Panel botonCerrar;
	private Sandbox.UI.Panel pestanas;
	private Sandbox.UI.Panel cuerpo;
	private string idiomaPintado = "";
	private int armados;
	private string pestanaArmada = "";
	// Los botones armados, por una clave que sobrevive al rearmado: el que tenía el teclado lo vuelve a tener.
	private readonly Dictionary<string, GenturyChatBoton> botones = new Dictionary<string, GenturyChatBoton>();
	private readonly List<GenturyChatBoton> enOrden = new List<GenturyChatBoton>();
	// Al arrastrar un deslizador se actualiza la selección sin reconstruir el panel.
	private readonly List<Sandbox.UI.Panel> temasArmados = new List<Sandbox.UI.Panel>();

	public void Enlazar( GenturyChatVentana ventana, GenturyChatSistema sistema )
	{
		this.ventana = ventana;
		this.sistema = sistema;
		Pestana = "estilo";
		Sandbox.UI.Panel cabeza = AddChild<Sandbox.UI.Panel>( "genturychat-ajustes-cabeza" );
		titulo = cabeza.AddChild<Sandbox.UI.Label>( "genturychat-ajustes-titulo" );
		GenturyChatBoton cerrar = cabeza.AddChild<GenturyChatBoton>( "genturychat-boton genturychat-ajustes-cerrar" );
		cerrar.Enlazar( () => Cerrar() );
		botonCerrar = cerrar;
		Sandbox.UI.IconPanel cruz = botonCerrar.AddChild<Sandbox.UI.IconPanel>( "genturychat-boton-icono" );
		cruz.Text = "close";
		pestanas = AddChild<Sandbox.UI.Panel>( "genturychat-ajustes-pestanas" );
		cuerpo = AddChild<Sandbox.UI.Panel>( "genturychat-ajustes-cuerpo" );
	}

	private string Idioma()
	{
		return sistema != null ? sistema.Idioma() : "en";
	}

	private string T( string clave )
	{
		return GenturyChatTextos.T( Idioma(), clave );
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

	public void Cerrar()
	{
		try
		{
			if ( !Abierto ) return;
			Abierto = false;
			SoltarFoco();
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
		if ( !GenturyChatVentana.Enfoca( this ) ) return;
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
		foreach ( Sandbox.UI.Panel p in Descendants )
		{
			if ( p.HasFocus ) p.Blur();
		}
		if ( HasFocus ) Blur();
	}

	public void Rehacer()
	{
		if ( !Abierto ) return;
		if ( Idioma() == idiomaPintado ) return;
		Armar();
	}

	public void ElegirPestana( string pestana )
	{
		try
		{
			if ( pestana == Pestana ) return;
			Pestana = pestana;
			Armar();
		}
		catch ( Exception e )
		{
			Roto( "cambiar de pestaña", e );
		}
	}

	private void Armar()
	{
		string pestanaAntes = pestanaArmada;
		Vector2 desplazado = cuerpo.ScrollOffset;
		string boton = BotonEnfocado();
		if ( boton.Length == 0 ) SoltarFoco();
		botones.Clear();
		enOrden.Clear();
		temasArmados.Clear();
		// El botón con el teclado se retira (ver GenturyChatVentana.Retirar) y el teclado pasa al botón nuevo, al final.
		Vaciar( pestanas );
		Vaciar( cuerpo );
		idiomaPintado = Idioma();
		armados++;
		titulo.Text = T( "ajustes_titulo" );
		botonCerrar.Tooltip = T( "ajustes_cerrar" );
		BotonDePestana( "estilo", "ajustes_estilo" );
		BotonDePestana( "imagenes", "ajustes_imagenes" );
		BotonDePestana( "chat", "titulo" );
		GenturyChatPreferencias p = sistema != null ? sistema.Preferencias : new GenturyChatPreferencias();
		if ( Pestana == "imagenes" ) ArmarImagenes( p );
		else if ( Pestana == "chat" ) ArmarChat( p );
		else ArmarApariencia( p );
		// Al rearmar la misma pestaña (otra opción elegida) queda donde estaba; otra pestaña empieza arriba.
		pestanaArmada = Pestana;
		cuerpo.ScrollOffset = pestanaAntes == Pestana ? desplazado : Vector2.Zero;
		if ( boton.Length > 0 ) EnfocarBoton( boton );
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

	// Los cambios de tema se previsualizan mientras se arrastra. Guardar solo al soltar.
	private void Deslizar( string clave, int min, int max, int paso, int actual, string unidad, Action<int> cambiar, bool tema )
	{
		Sandbox.UI.Panel fila = Grupo( T( clave ) ).AddChild<Sandbox.UI.Panel>( "genturychat-deslizador" );
		GenturyChatDeslizador control = fila.AddChild<GenturyChatDeslizador>( "genturychat-deslizador-pista" );
		Sandbox.UI.Label valor = Etiqueta( fila, "genturychat-deslizador-valor", actual + unidad );
		control.Enlazar( min, max, paso, actual, v =>
		{
			valor.Text = v + unidad;
			if ( !tema || sistema == null ) return;
			cambiar( v );
			ventana.PonerTema();
			MarcarTema();
		}, v =>
		{
			if ( sistema == null ) return;
			cambiar( v );
			valor.Text = v + unidad;
			if ( tema )
			{
				ventana.PonerTema();
				MarcarTema();
				sistema.GuardarPreferencias();
			}
			else Aplicar();
		} );
	}

	private void ArmarImagenes( GenturyChatPreferencias p )
	{
		Sandbox.UI.Panel casillas = Grupo( "" );
		Etiqueta( casillas, "genturychat-ajustes-nota", T( "ajustes_enviar" ) );
		Casilla( casillas, "genturychat-ajustes-imagenes-vos", T( "ajustes_imagenes_vos" ), T( "ajustes_imagenes_vos_nota" ), p.Imagenes, () => AlternarImagenes() );
		Casilla( casillas, "genturychat-ajustes-solas", T( "ajustes_solas" ), T( "ajustes_solas_nota" ), p.ImagenesSolas, () =>
		{
			p.ImagenesSolas = !p.ImagenesSolas;
			Aplicar();
			return p.ImagenesSolas;
		} );
		Deslizar( "ajustes_alto", 80, 240, 10, p.ImagenAlto, " px", v => p.ImagenAlto = v, false );
	}

	private void ArmarChat( GenturyChatPreferencias p )
	{
		Sandbox.UI.Panel modo = Grupo( "" );
		Casilla( modo, "genturychat-ajustes-reemplazar", T( "ajustes_reemplazar" ), "", p.Reemplazar, () =>
		{
			p.Reemplazar = !p.Reemplazar;
			AplicarYMarcar();
			return p.Reemplazar;
		} );
		if ( !p.Reemplazar ) ArmarTecla( p );
		Sandbox.UI.Panel casillas = Grupo( "" );
		Casilla( casillas, "genturychat-ajustes-horas", T( "ajustes_horas" ), "", p.Horas, () => AlternarHoras() );
		Deslizar( "ajustes_segundos", 0, 60, 1, p.Segundos, " s", v => p.Segundos = v, false );
		Deslizar( "ajustes_historial", 50, 500, 10, p.Historial, "", v =>
		{
			p.Historial = v;
			sistema.Historial.CambiarTope( v );
		}, false );
		int idioma = p.Idioma == "es" ? 1 : ( p.Idioma == "en" ? 2 : 0 );
		Opciones( Grupo( T( "ajustes_idioma" ) ), Idiomas, idioma, 3, i => CambiarIdioma( i ) );
		Sandbox.UI.Panel lugar = Grupo( "" );
		GenturyChatBoton reponer = Boton( lugar, "genturychat-accion genturychat-ajustes-fabrica", "fabrica", () => Tocar( () => VolverAFabrica() ) );
		Etiqueta( reponer, "genturychat-accion-texto", T( "ajustes_fabrica" ) );
	}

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

		Opciones( Grupo( T( "ajustes_base" ) ), new string[] { "base_oscura", "base_clara" }, t.Base, 2, i =>
		{
			if ( sistema == null ) return;
			p.Tema.Base = i;
			AplicarTema();
		} );
		Deslizar( "ajustes_fondo", GenturyChatTema.FondoMinimo, GenturyChatTema.FondoMaximo, GenturyChatTema.PasoFondo, t.Fondo, "%", v => p.Tema.Fondo = v, true );
		Deslizar( "ajustes_filas", 0, 100, 1, t.FondoDeFila(), "%", v => p.Tema.OpacidadFilas = v, true );
		Deslizar( "ajustes_radio", 0, 20, 1, t.Radio, " px", v => p.Tema.Radio = v, true );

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
		GenturyChatTema t = sistema.Preferencias.Tema.Copia();
		t.Acotar();
		return t;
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
		AplicarTema();
	}

	private void ElegirAcento( int indice )
	{
		if ( sistema == null || indice < 0 || indice >= GenturyChatTema.Acentos.Length ) return;
		sistema.Preferencias.Tema.Acento = indice;
		AplicarTema();
	}

	private void ElegirFuente( int indice )
	{
		if ( sistema == null || indice < 0 || indice >= GenturyChatTema.Fuentes.Length ) return;
		sistema.Preferencias.Tema.Fuente = indice;
		AplicarTema();
	}

	private void ElegirDensidad( int indice )
	{
		if ( sistema == null ) return;
		sistema.Preferencias.Tema.Densidad = indice == 1 ? 1 : 0;
		AplicarTema();
	}

	private void MarcarTema()
	{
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

	private void AparienciaDeFabrica()
	{
		if ( sistema == null ) return;
		sistema.Preferencias.AparienciaDeFabrica();
		AplicarYMarcar();
	}

	private void ArmarTecla( GenturyChatPreferencias p )
	{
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

}
