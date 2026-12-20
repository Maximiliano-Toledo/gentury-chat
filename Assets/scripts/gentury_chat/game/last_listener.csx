// Last listener for solo chat. See GenturyChatSystem.EnsureLastListener.
public sealed class GenturyChatLastListener : Component, IChatEvent
{
	public void OnChatMessage( ChatMessageEvent e )
	{
		try
		{
			GenturyChatSystem chatSystem = Scene.GetSystem<GenturyChatSystem>();
			if ( chatSystem != null ) chatSystem.OnLastChatEvent( this, e );
		}
		catch ( Exception error )
		{
			Log.Warning( "[gentury-chat] Message suppression failed. " + error.Message );
		}
	}
}
