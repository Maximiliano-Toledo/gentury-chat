// The host assigns image IDs for moderation. Chat and local preferences work independently of this component.
public sealed class GenturyChatNetwork : Component
{
	public static GenturyChatNetwork Find( Scene scene )
	{
		if ( scene == null ) return null;
		foreach ( GenturyChatNetwork network in scene.GetAllComponents<GenturyChatNetwork>() )
		{
			if ( network.IsValid() ) return network;
		}
		return null;
	}

	private GenturyChatSystem GetChatSystem()
	{
		return Scene.GetSystem<GenturyChatSystem>();
	}

	// Accept moderation events from the host only.
	private static bool FromHost()
	{
		return Rpc.Caller == null || Rpc.Caller.IsHost;
	}

	[Rpc.Host]
	public void RequestImageRemoval( int imageId )
	{
		try
		{
			GenturyChatSystem chatSystem = GetChatSystem();
			if ( chatSystem != null ) chatSystem.ApplyImageRemoval( Rpc.Caller ?? Connection.Local, imageId );
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Image removal request failed. " + e.Message );
		}
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void AssignImageId( string steamId, string url, int imageId )
	{
		try
		{
			if ( !FromHost() ) return;
			GenturyChatSystem chatSystem = GetChatSystem();
			if ( chatSystem != null ) chatSystem.OnImageAssigned( steamId, url, imageId );
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Image assignment failed. " + e.Message );
		}
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void RemoveImage( int imageId )
	{
		try
		{
			if ( !FromHost() ) return;
			GenturyChatSystem chatSystem = GetChatSystem();
			if ( chatSystem != null ) chatSystem.OnImageRemoved( imageId );
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Image removal failed. " + e.Message );
		}
	}
}
