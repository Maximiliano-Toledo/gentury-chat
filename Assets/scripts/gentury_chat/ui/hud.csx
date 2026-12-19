// gentury-chat: el componente de pantalla. Solo cuelga la ventana y la enlaza al sistema de la escena.
// Lo crea GenturyChatSistema en el cliente; una recarga de scripts cambia el sistema, así que se vuelve a enlazar.
public sealed class GenturyChatHud : PanelComponent
{
	public GenturyChatVentana Ventana { get; private set; }

	protected override void OnTreeFirstBuilt()
	{
		try
		{
			Panel.StyleSheet.Parse( GenturyChatEstilos.Hud );
			Panel.AddClass( "genturychat-hud" );
			Ventana = Panel.AddChild<GenturyChatVentana>();
			Ventana.Enlazar( Scene.GetSystem<GenturyChatSistema>() );
		}
		catch ( Exception e )
		{
			Log.Warning( "gentury-chat: no se pudo armar la ventana (" + e.Message + "). Queda el chat original." );
		}
	}

	protected override int BuildHash()
	{
		return 0;
	}
}
