// gentury-chat: el último en escuchar un mensaje, para quien juega solo. Ver GenturyChatSistema.AsegurarUltimo.
public sealed class GenturyChatUltimo : Component, IChatEvent
{
	public void OnChatMessage( ChatMessageEvent e )
	{
		try
		{
			GenturyChatSistema sistema = Scene.GetSystem<GenturyChatSistema>();
			if ( sistema != null ) sistema.AlFinal( this, e );
		}
		catch ( Exception error )
		{
			Log.Warning( "gentury-chat: suprimir un mensaje: " + error.Message );
		}
	}
}
