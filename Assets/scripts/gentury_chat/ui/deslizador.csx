// gentury-chat: un deslizador de números. Con el ratón: clic o arrastre en la pista. Con el teclado: flechas, Inicio y
// Fin. Cada cambio se avisa con `alMover` (para verlo al momento) y, al soltar el ratón o con cada tecla, con
// `alSoltar` (ahí se guarda).
public sealed class GenturyChatDeslizador : Sandbox.UI.Panel
{
	public int Valor { get; private set; }
	public int Minimo { get; private set; }
	public int Maximo { get; private set; }
	public int Paso { get; private set; }
	public bool Arrastrando { get; private set; }

	private Sandbox.UI.Panel lleno;
	private Sandbox.UI.Panel perilla;
	private Action<int> alMover;
	private Action<int> alSoltar;

	public GenturyChatDeslizador()
	{
		AcceptsFocus = true;
		FocusOnClick = false;
		AddChild<Sandbox.UI.Panel>( "genturychat-deslizador-riel" );
		lleno = AddChild<Sandbox.UI.Panel>( "genturychat-deslizador-lleno" );
		perilla = AddChild<Sandbox.UI.Panel>( "genturychat-deslizador-perilla" );
	}

	public void Enlazar( int minimo, int maximo, int paso, int valor, Action<int> alMover, Action<int> alSoltar )
	{
		Minimo = minimo;
		Maximo = maximo > minimo ? maximo : minimo + 1;
		Paso = paso > 0 ? paso : 1;
		this.alMover = alMover;
		this.alSoltar = alSoltar;
		Valor = Acotar( valor );
		Pintar();
	}

	// Un valor dentro del rango, en un paso.
	public int Acotar( int valor )
	{
		int v = valor < Minimo ? Minimo : ( valor > Maximo ? Maximo : valor );
		return Minimo + ( v - Minimo + Paso / 2 ) / Paso * Paso;
	}

	// El valor que corresponde a una fracción de la pista (0 a la izquierda, 1 a la derecha).
	public int ValorEn( float fraccion )
	{
		float f = fraccion < 0f ? 0f : ( fraccion > 1f ? 1f : fraccion );
		return Acotar( Minimo + (int)MathF.Round( f * ( Maximo - Minimo ) ) );
	}

	// Lo pone y lo avisa si cambió. `soltar`: además se da por terminado (se guarda).
	public void Poner( int valor, bool soltar )
	{
		int nuevo = Acotar( valor );
		bool cambio = nuevo != Valor;
		Valor = nuevo;
		Pintar();
		if ( cambio ) Avisar( alMover );
		if ( soltar ) Avisar( alSoltar );
	}

	private void Avisar( Action<int> aviso )
	{
		try
		{
			Action<int> llamar = aviso;
			if ( llamar != null ) llamar( Valor );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: el deslizador: " + e.Message );
		}
	}

	private void Pintar()
	{
		float porcentaje = ( Valor - Minimo ) * 100f / ( Maximo - Minimo );
		lleno.Style.Width = Sandbox.UI.Length.Percent( porcentaje );
		perilla.Style.Left = Sandbox.UI.Length.Percent( porcentaje );
	}

	private float Fraccion( float xPantalla )
	{
		float ancho = Box.Rect.Width;
		if ( ancho <= 0f ) return 0f;
		return ( xPantalla - Box.Rect.Left ) / ancho;
	}

	public override bool WantsDrag
	{
		get { return true; }
	}

	protected override void OnDragStart( Sandbox.UI.DragEvent e )
	{
		try
		{
			e.StopPropagation();
			Arrastrando = true;
			Poner( ValorEn( Fraccion( e.ScreenPosition.x ) ), false );
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: empezar a deslizar: " + error.Message );
		}
	}

	protected override void OnDrag( Sandbox.UI.DragEvent e )
	{
		try
		{
			e.StopPropagation();
			Poner( ValorEn( Fraccion( e.ScreenPosition.x ) ), false );
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: deslizar: " + error.Message );
		}
	}

	protected override void OnDragEnd( Sandbox.UI.DragEvent e )
	{
		Terminar( e );
	}

	protected override void OnDragCancel( Sandbox.UI.DragEvent e )
	{
		Terminar( e );
	}

	private void Terminar( Sandbox.UI.DragEvent e )
	{
		try
		{
			e.StopPropagation();
			Arrastrando = false;
			Poner( Valor, true );
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: soltar el deslizador: " + error.Message );
		}
	}

	// Un clic sin arrastre lleva la perilla ahí.
	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		try
		{
			e.StopPropagation();
			if ( Arrastrando ) return;
			float ancho = Box.Rect.Width;
			Poner( ValorEn( ancho > 0f ? e.LocalPosition.x / ancho : 0f ), true );
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: clic en el deslizador: " + error.Message );
		}
	}

	// Las flechas mueven un paso (con repetición al sostenerlas); Inicio y Fin van a las puntas.
	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		string boton = e.Button;
		if ( boton == "escape" && GenturyChatVentana.EscapeDesde( this ) )
		{
			e.StopPropagation = true;
			return;
		}
		int destino = Valor;
		if ( boton == "left" || boton == "down" ) destino = Valor - Paso;
		else if ( boton == "right" || boton == "up" ) destino = Valor + Paso;
		else if ( boton == "home" ) destino = Minimo;
		else if ( boton == "end" ) destino = Maximo;
		else
		{
			base.OnButtonTyped( e );
			return;
		}
		e.StopPropagation = true;
		Poner( destino, true );
	}
}
