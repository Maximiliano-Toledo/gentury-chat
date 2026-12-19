// gentury-chat: el botón de la interfaz, que se usa con el ratón y con el teclado. Tab llega a él, Enter o espacio
// lo tocan y el clic no le da el foco, así el anillo de foco aparece solo cuando se usa el teclado.
public sealed class GenturyChatBoton : Sandbox.UI.Panel
{
	private Action alTocar;

	public GenturyChatBoton()
	{
		AcceptsFocus = true;
		FocusOnClick = false;
	}

	public void Enlazar( Action alTocar )
	{
		this.alTocar = alTocar;
	}

	public void Tocar()
	{
		Action llamar = alTocar;
		if ( llamar != null ) llamar();
	}

	public static bool EsTocar( string boton )
	{
		return boton == "enter" || boton == "pad_enter" || boton == "space";
	}

	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		e.StopPropagation();
		Tocar();
	}

	// Solo la pulsación: Enter sostenido repite como escrito, y eso no toca el botón otra vez.
	public override void OnButtonEvent( Sandbox.UI.ButtonEvent e )
	{
		if ( e.Pressed && EsTocar( e.Button ) )
		{
			e.StopPropagation = true;
			Tocar();
			return;
		}
		base.OnButtonEvent( e );
	}

	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		if ( EsTocar( e.Button ) )
		{
			e.StopPropagation = true;
			return;
		}
		if ( e.Button == "escape" && GenturyChatVentana.EscapeDesde( this ) )
		{
			e.StopPropagation = true;
			return;
		}
		base.OnButtonTyped( e );
	}
}

// Un Enter que ya venía apretado cuando el campo tomó el teclado (el que abrió la ventana, o el de un botón que le
// pasó el foco) sigue llegando como escrito, sin pulsación nueva. No cuenta hasta que se suelte o se apriete otra
// vez. Si el motor no avisa que se soltó, 1,1 s sin repeticiones cuenta como pulsación nueva: Enter nunca deja de
// mandar.
public sealed class GenturyChatEnter
{
	private const float Respaldo = 1.1f;
	private bool viejo;
	private float ultimo;

	public static bool Es( string boton )
	{
		return boton == "enter" || boton == "pad_enter";
	}

	public void AlTomarElFoco()
	{
		viejo = true;
		ultimo = RealTime.Now;
	}

	public void AlEvento( Sandbox.UI.ButtonEvent e )
	{
		if ( Es( e.Button ) ) viejo = false;
	}

	// Verdadero si el Enter escrito que acaba de llegar vale.
	public bool Vale()
	{
		if ( !viejo ) return true;
		float ahora = RealTime.Now;
		bool seguido = ahora - ultimo < Respaldo;
		ultimo = ahora;
		if ( seguido ) return false;
		viejo = false;
		return true;
	}
}
