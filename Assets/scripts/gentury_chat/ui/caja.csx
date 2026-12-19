// gentury-chat: la caja donde se escribe. Lo pegado queda en una línea y dentro del largo máximo;
// los atajos :nombre: se cambian por su emoji; Enter manda. Con sugerencias a la vista, las flechas eligen y Tab
// completa; sin ellas, Tab pasa al botón que sigue.
// El largo máximo se cuenta en caracteres, como lo cuenta el motor al mandar: lo que se ve es lo que sale.
public sealed class GenturyChatCaja : Sandbox.UI.TextEntry
{
	public int Maximo { get; private set; }

	private GenturyChatVentana ventana;
	private GenturyChatSistema sistema;
	// Verdadero mientras la caja se cambia el texto a sí misma, para no volver a entrar.
	private bool cambiando;
	private readonly GenturyChatEnter enter = new GenturyChatEnter();

	public void Enlazar( GenturyChatVentana ventana, GenturyChatSistema sistema )
	{
		this.ventana = ventana;
		this.sistema = sistema;
		Maximo = Sandbox.Platform.Chat.MaxMessageLength;
		MaxLength = Maximo;
	}

	private string Idioma()
	{
		return sistema != null ? sistema.Idioma() : "en";
	}

	private void Avisar( string clave )
	{
		if ( ventana != null ) ventana.Avisar( GenturyChatTextos.T( Idioma(), clave ) );
	}

	protected override void OnPaste( Sandbox.UI.PasteEvent e )
	{
		try
		{
			string valor = e.ClipboardValue ?? "";
			string elegido = GetClipboardValue( false ) ?? "";
			int lugar = Maximo - ( Text ?? "" ).Length + elegido.Length;
			string limpio = GenturyChatTexto.ParaPegar( valor, lugar );
			bool cortado = limpio.Length < GenturyChatTexto.Aplanar( valor ).Length;
			e.ClipboardValue = limpio;
			if ( cortado ) Avisar( "pegado_cortado" );
		}
		catch ( Exception )
		{
			e.ClipboardValue = "";
		}
		base.OnPaste( e );
	}

	public override void OnValueChanged()
	{
		base.OnValueChanged();
		if ( cambiando ) return;
		cambiando = true;
		try
		{
			string actual = Text ?? "";
			string nuevo = GenturyChatTexto.Recortar( GenturyChatEmojis.Reemplazar( actual ), Maximo );
			if ( nuevo != actual ) Poner( nuevo, CaretPosition - ( TextLength - GenturyChatTexto.SignosHasta( nuevo, nuevo.Length ) ) );
			if ( ventana != null ) ventana.AlEscribir();
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: al escribir: " + e.Message );
		}
		cambiando = false;
	}

	// Cambia el texto y deja el cursor en un signo dado (el cursor cuenta signos a la vista, no caracteres).
	private void Poner( string nuevo, int cursor )
	{
		bool antes = cambiando;
		cambiando = true;
		Text = nuevo;
		int tope = GenturyChatTexto.SignosHasta( nuevo, nuevo.Length );
		CaretPosition = cursor < 0 ? 0 : ( cursor > tope ? tope : cursor );
		cambiando = antes;
	}

	// En el cursor, respetando el largo máximo. Si no entra, no cambia nada y lo dice.
	public void Insertar( string texto )
	{
		if ( string.IsNullOrEmpty( texto ) ) return;
		string actual = Text ?? "";
		if ( actual.Length + texto.Length > Maximo )
		{
			Avisar( "sin_lugar" );
			return;
		}
		int cursor = CaretPosition;
		int indice = GenturyChatTexto.IndiceDeSigno( actual, cursor );
		Poner( actual.Substring( 0, indice ) + texto + actual.Substring( indice ), cursor + GenturyChatTexto.SignosHasta( texto, texto.Length ) );
		if ( ventana != null ) ventana.AlEscribir();
	}

	// Los emojis que propone el atajo abierto justo antes del cursor (hasta 6), o ninguno.
	public List<GenturyChatEmoji> Sugerencias()
	{
		string actual = Text ?? "";
		string atajo = GenturyChatEmojis.AtajoAbierto( actual, GenturyChatTexto.IndiceDeSigno( actual, CaretPosition ) );
		if ( atajo.Length == 0 ) return new List<GenturyChatEmoji>();
		return GenturyChatEmojis.Buscar( atajo, 6 );
	}

	public void Completar( string signo )
	{
		string actual = Text ?? "";
		int indice = GenturyChatTexto.IndiceDeSigno( actual, CaretPosition );
		string nuevo = GenturyChatEmojis.Completar( actual, indice, signo );
		if ( nuevo == actual || nuevo.Length > Maximo ) return;
		Poner( nuevo, GenturyChatTexto.SignosHasta( nuevo, nuevo.Length - ( actual.Length - indice ) ) );
		if ( ventana != null ) ventana.AlEscribir();
	}

	// Enter: con texto, lo manda; siempre vacía la caja y cierra la ventana.
	public void Confirmar()
	{
		string texto = Text ?? "";
		Poner( "", 0 );
		if ( ventana != null ) ventana.AlEscribir();
		try
		{
			if ( sistema != null && GenturyChatTexto.UnaLinea( texto ).Length > 0 ) sistema.Enviar( texto );
		}
		catch ( Exception e )
		{
			if ( sistema != null ) sistema.Fallar( "mandar un mensaje", e.Message );
		}
		if ( ventana != null ) ventana.Cerrar();
	}

	// Una sola pulsación de Escape puede llegar por dos caminos del motor, y la segunda puede caer acá
	// después de que la primera cerró algo de la ventana: cuenta una vez, con la hora que lleva la ventana.
	// También lo usa el buscador de emojis.
	public void Escape()
	{
		if ( ventana != null ) ventana.AtenderEscape();
	}

	public bool ConVentana()
	{
		return ventana != null;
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
			if ( sistema != null ) sistema.Fallar( "Escape en la caja", error.Message );
		}
	}

	public void EnterViejo()
	{
		enter.AlTomarElFoco();
	}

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
		string boton = e.Button;
		bool sugiere = ventana != null && ventana.HaySugerencias();
		bool atajo = sugiere && ( ( boton == "tab" && !e.HasShift ) || boton == "up" || boton == "down" );
		if ( !atajo && !GenturyChatEnter.Es( boton ) && boton != "escape" )
		{
			base.OnButtonTyped( e );
			return;
		}
		e.StopPropagation = true;
		try
		{
			if ( boton == "tab" ) ventana.CompletarSugerida();
			else if ( boton == "up" ) ventana.MoverSugerencia( -1 );
			else if ( boton == "down" ) ventana.MoverSugerencia( 1 );
			else if ( boton == "escape" ) Escape();
			else if ( enter.Vale() ) Confirmar();
		}
		catch ( Exception error )
		{
			if ( sistema != null ) sistema.Fallar( "una tecla de la caja", error.Message );
		}
	}
}
