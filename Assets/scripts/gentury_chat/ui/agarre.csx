// gentury-chat: de dónde se agarra la ventana con el ratón. La cabecera la mueve y la manija de la esquina la agranda.
// El arrastre es el del motor: empieza a los 5 px, sigue aunque el cursor salga del panel y corta solo si se pierde
// el ratón. Acá no se decide nada: todo pasa a la ventana.
public sealed class GenturyChatAgarre : Sandbox.UI.Panel
{
	private GenturyChatVentana ventana;
	private bool agranda;
	// Lo de adentro que se toca y no arrastra (el engranaje de la cabecera).
	private Sandbox.UI.Panel boton;

	public void Enlazar( GenturyChatVentana ventana, bool agranda, Sandbox.UI.Panel boton )
	{
		this.ventana = ventana;
		this.agranda = agranda;
		this.boton = boton;
	}

	private bool EnElBoton()
	{
		return boton != null && boton.HasHovered;
	}

	public override bool WantsDrag
	{
		get { return ventana != null && ventana.Abierta && !EnElBoton(); }
	}

	protected override void OnDragStart( Sandbox.UI.DragEvent e )
	{
		try
		{
			e.StopPropagation();
			if ( ventana != null ) ventana.EmpezarArrastre( agranda, e.ScreenPosition );
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: empezar a mover la ventana: " + error.Message );
		}
	}

	protected override void OnDrag( Sandbox.UI.DragEvent e )
	{
		try
		{
			e.StopPropagation();
			if ( ventana != null ) ventana.SeguirArrastre( e.ScreenPosition );
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: mover la ventana: " + error.Message );
		}
	}

	protected override void OnDragEnd( Sandbox.UI.DragEvent e )
	{
		Terminar( e );
	}

	// El motor cortó el arrastre (se perdió el ratón, Escape): la ventana queda donde estaba en ese momento.
	protected override void OnDragCancel( Sandbox.UI.DragEvent e )
	{
		Terminar( e );
	}

	private void Terminar( Sandbox.UI.DragEvent e )
	{
		try
		{
			e.StopPropagation();
			if ( ventana != null ) ventana.TerminarArrastre();
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: soltar la ventana: " + error.Message );
		}
	}

	protected override void OnDoubleClick( Sandbox.UI.MousePanelEvent e )
	{
		try
		{
			e.StopPropagation();
			if ( ventana != null && !agranda && !EnElBoton() ) ventana.LugarDeFabrica();
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: doble clic en la cabecera: " + error.Message );
		}
	}
}
