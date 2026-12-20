// Attach the chat window to the local HUD and bind it to the scene system. Rebind after a script reload
// replaces the system.
public sealed class GenturyChatHud : PanelComponent
{
	public GenturyChatWindow Window { get; private set; }

	protected override void OnTreeFirstBuilt()
	{
		try
		{
			Panel.StyleSheet.Parse( GenturyChatStyles.Hud );
			Panel.AddClass( "genturychat-hud" );
			Window = Panel.AddChild<GenturyChatWindow>();
			Window.Bind( Scene.GetSystem<GenturyChatSystem>() );
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Could not build the chat window (" + e.Message + "). Keeping the default chat." );
		}
	}

	protected override int BuildHash()
	{
		return 0;
	}
}
