// gentury-chat: la lista de mensajes. Es un panel con desplazamiento que no le mueve la lectura a nadie: si cambia el
// alto de algo que está más arriba (una imagen que falla, una que quita un admin, una fila vieja que se borra), corre
// el desplazamiento lo mismo, en el mismo cuadro. Abajo del todo no hace falta: el motor la deja pegada al final.
//
// Con el teclado es una sola parada de Tab: flechas, Inicio y Fin mueven la fila marcada y Enter abre su menú (o,
// seleccionando, la marca; con Mayús, el tramo).
public sealed class GenturyChatLista : Sandbox.UI.Panel
{
	// La primera fila que se ve y dónde estaba dentro del contenido.
	private Sandbox.UI.Panel ancla;
	private float anclaY;
	private bool avisado;
	private GenturyChatVentana ventana;
	// El número del mensaje marcado con el teclado; 0 mientras no hay (al llegar con Tab se marca el último).
	private int marcado;

	public GenturyChatLista()
	{
		AcceptsFocus = true;
		FocusOnClick = false;
	}

	public void Enlazar( GenturyChatVentana ventana )
	{
		this.ventana = ventana;
	}

	private int IndiceMarcado()
	{
		int ultima = -1;
		for ( int i = 0; i < ChildrenCount; i++ )
		{
			GenturyChatFila fila = GetChild( i ) as GenturyChatFila;
			if ( fila == null || fila.Mensaje == null || fila.HasClass( "genturychat-retirado" ) ) continue;
			if ( fila.Mensaje.Numero == marcado ) return i;
			ultima = i;
		}
		return ultima;
	}

	// De a una fila hacia `paso` (o hasta la punta con Inicio y Fin), sin salirse.
	private void Marcar( int indice, int paso )
	{
		GenturyChatFila elegida = null;
		for ( int i = indice; i >= 0 && i < ChildrenCount; i += paso )
		{
			GenturyChatFila fila = GetChild( i ) as GenturyChatFila;
			if ( fila == null || fila.Mensaje == null || fila.HasClass( "genturychat-retirado" ) ) continue;
			elegida = fila;
			break;
		}
		if ( elegida == null ) return;
		for ( int i = 0; i < ChildrenCount; i++ )
		{
			Sandbox.UI.Panel fila = GetChild( i );
			if ( fila != elegida && fila.HasClass( "genturychat-enfocada" ) ) fila.SetClass( "genturychat-enfocada", false );
		}
		elegida.SetClass( "genturychat-enfocada", true );
		marcado = elegida.Mensaje.Numero;
		ScrollIntoView( elegida.Box.Rect );
	}

	protected override void OnFocus( Sandbox.UI.PanelEvent e )
	{
		try
		{
			int indice = IndiceMarcado();
			if ( indice >= 0 ) Marcar( indice, 1 );
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: marcar una fila: " + error.Message );
		}
		base.OnFocus( e );
	}

	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		string boton = e.Button;
		bool mueve = boton == "up" || boton == "down" || boton == "home" || boton == "end";
		if ( boton == "escape" && GenturyChatVentana.EscapeDesde( this ) )
		{
			e.StopPropagation = true;
			return;
		}
		if ( !mueve && !GenturyChatBoton.EsTocar( boton ) )
		{
			base.OnButtonTyped( e );
			return;
		}
		e.StopPropagation = true;
		if ( !mueve ) return;
		try
		{
			int indice = IndiceMarcado();
			if ( boton == "home" ) Marcar( 0, 1 );
			else if ( boton == "end" ) Marcar( ChildrenCount - 1, -1 );
			else if ( indice >= 0 ) Marcar( indice + ( boton == "up" ? -1 : 1 ), boton == "up" ? -1 : 1 );
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: mover la fila marcada: " + error.Message );
		}
	}

	// Enter o espacio, solo con la pulsación: sostenido no abre un menú detrás de otro.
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
			int indice = IndiceMarcado();
			GenturyChatFila fila = indice >= 0 ? GetChild( indice ) as GenturyChatFila : null;
			if ( fila != null && ventana != null ) ventana.TeclaEnFila( fila.Mensaje, e.HasShift );
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: Enter en una fila: " + error.Message );
		}
	}

	protected override void FinalLayoutChildren( Vector2 offset )
	{
		bool abajo = IsScrollAtBottom;
		base.FinalLayoutChildren( offset );
		try
		{
			if ( !abajo && ancla != null && ancla.IsValid() && ancla.Parent == this )
			{
				float corrida = ancla.Box.Rect.Top - offset.y - anclaY;
				if ( corrida > 0.5f || corrida < -0.5f )
				{
					ScrollOffset = new Vector2( ScrollOffset.x, ScrollOffset.y + corrida );
					offset = new Vector2( offset.x, offset.y - corrida );
					base.FinalLayoutChildren( offset );
				}
			}
			Anclar( offset );
		}
		catch ( Exception e )
		{
			ancla = null;
			if ( !avisado ) Log.Warning( "gentury-chat: el lugar de lectura: " + e.Message );
			avisado = true;
		}
	}

	// Las filas van en orden de arriba a abajo: se busca por mitades, no una por una.
	private void Anclar( Vector2 offset )
	{
		float arriba = Box.Rect.Top;
		int desde = 0;
		int hasta = ChildrenCount - 1;
		ancla = null;
		while ( desde <= hasta )
		{
			int medio = ( desde + hasta ) / 2;
			Sandbox.UI.Panel fila = GetChild( medio );
			// Una fila retirada (ver GenturyChatVentana.Retirar) quedó antes de las nuevas, escondida.
			if ( fila.HasClass( "genturychat-retirado" ) ) desde = medio + 1;
			else if ( !( fila is GenturyChatFila ) ) hasta = medio - 1;
			else if ( fila.Box.Rect.Bottom > arriba )
			{
				ancla = fila;
				hasta = medio - 1;
			}
			else desde = medio + 1;
		}
		if ( ancla != null ) anclaY = ancla.Box.Rect.Top - offset.y;
	}
}
