// Chat.Say delivers messages. Each client resolves its own previews. Wait for the other addons before assigning
// moderation IDs to public messages.
public sealed class GenturyChatPendingImage
{
	public ChatMessageEvent ChatEvent;
	public Connection Sender;
	public string Url;
}

// An image ID can reach the client before the matching message.
public sealed class GenturyChatImageAssignment
{
	public string SteamId;
	public string Url;
	public int Number;
	public float ExpiresAt;
	public bool Removed;
}

public sealed class GenturyChatSystem : GameObjectSystem, IChatEvent
{
	public const string PreferencesFile = "preferencias.txt";
	private const int MaxPending = 64;
	// Keep at most 32 early assignments for up to five seconds.
	public const float AssignmentTimeout = 5f;
	private const int MaxAssignments = 32;

	// Once chat handling fails, leave the chat key and messages to the default chat.
	public bool Failed { get; private set; }
	// Count game frames so repeated events in the same frame represent a single key press.
	public int FrameNumber { get; private set; }
	public GenturyChatHistory History { get; private set; }
	public GenturyChatPreferences Preferences { get; private set; }
	// The currently bound window, either on the HUD or standalone. Null until one connects.
	public GenturyChatWindow Window { get; private set; }

	// Tests use reflection to simulate client and solo-host behavior, inspect the last network operation and
	// capture the last text passed to Send.
	private bool testClient;
	private bool testSolo;
	private string testNetworkMessage;
	private string testSentText;

	private GenturyChatNetwork network;
	private bool preferencesLoaded;
	private bool saveWarningPending;
	private string language;
	private string languagePreference;
	private float nextHudCheck;
	private float nextLookup;
	private int lastImageId;
	private readonly List<GenturyChatPendingImage> pendingImages = new List<GenturyChatPendingImage>();
	private readonly List<GenturyChatImageAssignment> assignments = new List<GenturyChatImageAssignment>();
	// In solo play, track the last listener, the event awaiting suppression and the event already suppressed.
	private GenturyChatLastListener lastListener;
	private ChatMessageEvent pendingSuppression;
	private ChatMessageEvent suppressed;

	public GenturyChatSystem( Scene scene ) : base( scene )
	{
		Preferences = new GenturyChatPreferences();
		History = new GenturyChatHistory( Preferences.HistoryLimit );
		Action frame = OnFrame;
		Listen( GameObjectSystem.Stage.StartUpdate, 0, frame, "GenturyChatSystem.OnFrame" );
	}

	// The engine creates a system for every scene, including previews. Only run in the active game scene.
	private bool InGame()
	{
		return Game.IsPlaying && Scene == Game.ActiveScene && !Scene.IsEditor;
	}

	private bool IsHost()
	{
		return !testClient && ( !Networking.IsActive || Networking.IsHost );
	}

	// Check the actual headless process even in tests. A client on a dedicated server still has a screen and
	// keyboard.
	private bool IsHeadless()
	{
		return GenturyChatRules.IsDedicatedServer( Networking.IsDedicatedServer, Networking.IsHost );
	}

	// A dedicated server has no local player and needs no message history.
	private bool IsDedicated()
	{
		return !testClient && !testSolo && IsHeadless();
	}

	// Include remote players who are still joining.
	private bool HasOtherPlayers()
	{
		if ( testSolo ) return false;
		Connection local = Connection.Local;
		foreach ( Connection c in Connection.All )
		{
			if ( local == null || c.Id != local.Id ) return true;
		}
		return false;
	}

	// Report failures outside message handling that would otherwise leave the player unable to type.
	public void Fail( string context, string reason )
	{
		if ( !Failed ) Log.Warning( "[gentury-chat] Failed during " + context + " (" + reason + "). Restoring the default chat." );
		Failed = true;
	}

	public void ConnectWindow( GenturyChatWindow window )
	{
		Window = window;
	}

	private bool IsWindowReady()
	{
		return Window != null && Window.IsValid() && Window.IsReady;
	}

	// Resolve the selected language or look up the game's language in automatic mode.
	public string Language()
	{
		if ( language == null || languagePreference != Preferences.Language )
		{
			languagePreference = Preferences.Language;
			language = GenturyChatStrings.Language( Preferences.Language, GenturyChatIntegrations.DetectedLanguage() );
		}
		return language;
	}

	// Warn once per failure until a save succeeds.
	public void SavePreferences()
	{
		if ( GenturyChatFiles.Save( PreferencesFile, Preferences.Write() ) )
		{
			saveWarningPending = false;
			return;
		}
		if ( saveWarningPending || !IsWindowReady() ) return;
		saveWarningPending = true;
		Window.ShowNotification( GenturyChatStrings.Translate( Language(), "preferences_not_saved" ) );
	}

	private void HandleError( string context, Exception e )
	{
		if ( !Failed ) Log.Warning( "[gentury-chat] Failed during " + context + " (" + e.Message + "). Restoring the default chat." );
		Failed = true;
	}

	private void OnFrame()
	{
		FrameNumber++;
		try
		{
			RestoreSuppression();
			if ( !InGame() ) return;
			if ( IsHost() ) UpdateHost();
			if ( !IsDedicated() ) UpdateClient();
		}
		catch ( Exception e )
		{
			HandleError( "frame update", e );
		}
	}

	public void OnChatMessage( ChatMessageEvent e )
	{
		try
		{
			if ( e == null || !InGame() ) return;
			if ( IsHost() ) TrackImage( e );
			if ( !IsDedicated() && !Failed ) Receive( e );
		}
		catch ( Exception error )
		{
			HandleError( "message handling", error );
		}
	}

	// Send one line within the engine's limit, keeping whole emoji together.
	public void Send( string text )
	{
		string cleaned = GenturyChatText.ForSending( text, Sandbox.Platform.Chat.MaxMessageLength );
		if ( cleaned.Length == 0 ) return;
		testSentText = cleaned;
		if ( IsHost() && !IsDedicated() && !HasOtherPlayers() ) EnsureLastListener();
		Sandbox.Platform.Chat.Say( cleaned );
		RestoreSuppression();
	}

	// Solo play

	// Delay suppression until every listener has seen the message. SUPERUSER ignores suppressed messages,
	// including !menu. A new listener can reuse an earlier slot, so verify the order before each send and remove
	// surplus listeners.
	private void EnsureLastListener()
	{
		if ( IsLastListener() ) return;
		GameObject gameObject = new GameObject( true, "gentury_chat_last_listener" );
		gameObject.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked | GameObjectFlags.Hidden;
		gameObject.NetworkMode = NetworkMode.Never;
		for ( int i = 0; i < 16; i++ )
		{
			lastListener = gameObject.AddComponent<GenturyChatLastListener>();
			if ( IsLastListener() ) break;
		}
		List<GenturyChatLastListener> extras = new List<GenturyChatLastListener>();
		foreach ( GenturyChatLastListener candidate in Scene.GetAllComponents<GenturyChatLastListener>() )
		{
			if ( candidate != lastListener ) extras.Add( candidate );
		}
		foreach ( GenturyChatLastListener stale in extras )
		{
			if ( stale.GameObject == gameObject ) stale.Destroy();
			else stale.GameObject.Destroy();
		}
	}

	private bool IsLastListener()
	{
		if ( lastListener == null || !lastListener.IsValid() ) return false;
		IChatEvent final = null;
		Scene.RunEvent<IChatEvent>( x => final = x );
		return final == lastListener;
	}

	// Leave the event alone if another addon suppressed it or restricted its recipients.
	public void OnLastChatEvent( GenturyChatLastListener caller, ChatMessageEvent e )
	{
		if ( caller != lastListener || e == null || e != pendingSuppression ) return;
		pendingSuppression = null;
		if ( e.Suppress || e.RecipientFilter != null ) return;
		SetSuppression( e, true );
		suppressed = e;
	}

	// Once the default chat has skipped the event, restore the suppression flag for late readers such as SUPERUSER
	// logs and image moderation.
	private void RestoreSuppression()
	{
		if ( suppressed != null ) SetSuppression( suppressed, false );
		suppressed = null;
	}

	// Only this method changes the flag. GenturyChatRules.ShouldSuppress controls when to set it.
	private static void SetSuppression( ChatMessageEvent e, bool suppress )
	{
		e.Suppress = suppress;
	}

	// Host

	private void UpdateHost()
	{
		if ( !IsDedicated() && ( lastListener == null || !lastListener.IsValid() ) ) EnsureLastListener();
		if ( pendingImages.Count == 0 && network != null && network.IsValid() ) return;
		// Keep chat and previews available if the moderation network fails.
		try
		{
			EnsureNetwork();
			foreach ( GenturyChatPendingImage p in pendingImages ) AssignId( p );
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Failed to assign image IDs. " + e.Message );
		}
		finally
		{
			pendingImages.Clear();
		}
	}

	// Hide the unowned network object so it survives map cleanup. The host recreates it if needed.
	private void EnsureNetwork()
	{
		if ( network != null && network.IsValid() ) return;
		if ( RealTime.Now < nextLookup ) return;
		nextLookup = RealTime.Now + 1f;
		network = GenturyChatNetwork.Find( Scene );
		if ( network == null )
		{
			GameObject gameObject = new GameObject( true, "gentury_chat" );
			gameObject.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
			network = gameObject.AddComponent<GenturyChatNetwork>();
			gameObject.NetworkSpawn( true, null );
		}
	}

	private void TrackImage( ChatMessageEvent e )
	{
		if ( e.Sender == null || string.IsNullOrEmpty( e.Message ) ) return;
		string url = GenturyChatImages.First( e.Message );
		if ( url.Length == 0 ) return;
		if ( pendingImages.Count >= MaxPending ) return;
		GenturyChatPendingImage p = new GenturyChatPendingImage();
		p.ChatEvent = e;
		p.Sender = e.Sender;
		p.Url = url;
		pendingImages.Add( p );
	}

	private void AssignId( GenturyChatPendingImage p )
	{
		if ( p.Sender == null || p.ChatEvent.Suppress || p.ChatEvent.RecipientFilter != null ) return;
		if ( network == null || !network.IsValid() ) return;
		network.AssignImageId( "" + p.Sender.SteamId, p.Url, ++lastImageId );
	}

	// Process an administrator's request to remove a single image for everyone.
	public void ApplyImageRemoval( Connection caller, int imageId )
	{
		if ( !IsHost() || caller == null || !GenturyChatIntegrations.IsAdmin( caller ) ) return;
		if ( imageId < 1 || imageId > lastImageId ) return;
		testNetworkMessage = "remove|" + imageId;
		if ( network != null && network.IsValid() ) network.RemoveImage( imageId );
	}

	// Client

	private void UpdateClient()
	{
		if ( !preferencesLoaded )
		{
			preferencesLoaded = true;
			Preferences = GenturyChatPreferences.Read( GenturyChatFiles.Read( PreferencesFile ) );
			History.SetLimit( Preferences.HistoryLimit );
			if ( IsWindowReady() ) Window.Rebuild();
		}
		PruneAssignments();
		if ( IsHeadless() ) return;
		EnsureHud();
		HandleKeys();
	}

	// The HUD belongs to this client and is never saved or replicated. Look it up in the scene because hot reload
	// replaces the system.
	private void EnsureHud()
	{
		if ( IsWindowReady() && Window.ChatSystem == this ) return;
		if ( RealTime.Now < nextHudCheck ) return;
		nextHudCheck = RealTime.Now + 1f;
		GenturyChatHud hud = null;
		foreach ( GenturyChatHud candidate in Scene.GetAllComponents<GenturyChatHud>() )
		{
			if ( candidate.IsValid() ) hud = candidate;
		}
		if ( hud == null )
		{
			GameObject gameObject = new GameObject( true, "gentury_chat_hud" );
			gameObject.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			gameObject.NetworkMode = NetworkMode.Never;
			ScreenPanel screenSize = gameObject.AddComponent<ScreenPanel>();
			screenSize.ZIndex = 150;
			gameObject.AddComponent<GenturyChatHud>();
			return;
		}
		if ( hud.Window != null && hud.Window.IsValid() && hud.Window.ChatSystem != this ) hud.Window.Bind( this );
	}

	// Consume the normal chat key only in replacement mode. Check the alternate key on release so its character
	// stays out of the input.
	private void HandleKeys()
	{
		if ( !IsWindowReady() || Failed ) return;
		if ( Window.IsOpen )
		{
			Input.AnalogLook = Angles.Zero;
			Input.EscapePressed = false;
			return;
		}
		bool paused = Game.IsMainMenuVisible;
		if ( !Preferences.ReplaceDefaultChat )
		{
			bool released = Input.Keyboard.Released( GenturyChatPreferences.ValidKey( Preferences.ChatKey ) );
			if ( GenturyChatRules.ShouldOpenWithAlternateKey( released, true, false, false, Failed, paused ) ) Window.Open();
			return;
		}
		if ( GenturyChatRules.ShouldHandleChatKey( Input.Pressed( "chat" ), true, false, true, Failed, paused ) )
		{
			Input.Clear( "chat" );
			Input.ReleaseAction( "chat" );
			Window.Open();
		}
	}

	// Display the message before suppressing it. If rendering throws, the default chat still gets the event.
	private void Receive( ChatMessageEvent e )
	{
		Connection sender = e.Sender;
		int type = 0;
		string name = "";
		string steamId = "";
		string text = e.Message ?? "";
		if ( sender == null )
		{
			type = 1;
			text = GenturyChatRules.TranslateNotice( text, Language() );
		}
		else if ( sender.IsDedicatedServer )
		{
			type = 2;
			name = GenturyChatStrings.Translate( Language(), "server" );
		}
		else
		{
			name = sender.DisplayName ?? "";
			steamId = "" + sender.SteamId;
		}
		GenturyChatMessage m = History.AddMessage( type, name, steamId, text, DateTime.Now.ToString( "HH:mm" ) );
		GenturyChatIntegrations.ResolvePrefix( Scene, m );
		ApplyImageAssignments( m );
		bool ready = IsWindowReady();
		if ( ready ) Window.AddMessage( m );
		if ( GenturyChatRules.ShouldSuppress( IsHost(), IsDedicated(), sender == null, HasOtherPlayers(), ready, Preferences.ReplaceDefaultChat ) )
		{
			if ( IsHost() && sender != null ) pendingSuppression = e;
			else SetSuppression( e, true );
		}
	}

	// Previews do not need a moderation ID to appear. The ID lets an admin remove an individual image.
	public void OnImageAssigned( string steamId, string url, int imageId )
	{
		if ( !IsValidAssignment( steamId, url, imageId ) ) return;
		if ( History.ByImageId( imageId ) != null ) return;
		PruneAssignments();
		foreach ( GenturyChatImageAssignment c in assignments )
		{
			if ( c.Number == imageId ) return;
		}
		GenturyChatMessage m = History.WithoutImageId( steamId, url, RealTime.Now - AssignmentTimeout );
		if ( m != null )
		{
			m.ImageId = imageId;
			return;
		}
		if ( assignments.Count >= MaxAssignments ) assignments.RemoveAt( 0 );
		GenturyChatImageAssignment assignment = new GenturyChatImageAssignment();
		assignment.SteamId = steamId;
		assignment.Url = url;
		assignment.Number = imageId;
		assignment.ExpiresAt = RealTime.Now + AssignmentTimeout;
		assignments.Add( assignment );
	}

	private bool IsValidAssignment( string steamId, string url, int imageId )
	{
		if ( imageId < 1 || string.IsNullOrEmpty( steamId ) || steamId.Length > 20 ) return false;
		if ( string.IsNullOrEmpty( url ) || url.Length > Sandbox.Platform.Chat.MaxMessageLength ) return false;
		return GenturyChatImages.Supports( url );
	}

	private void PruneAssignments()
	{
		float now = RealTime.Now;
		for ( int i = assignments.Count - 1; i >= 0; i-- )
		{
			if ( assignments[i].ExpiresAt < now ) assignments.RemoveAt( i );
		}
	}

	private void ApplyImageAssignments( GenturyChatMessage m )
	{
		if ( m.ImageUrl.Length == 0 || assignments.Count == 0 ) return;
		PruneAssignments();
		for ( int i = 0; i < assignments.Count; i++ )
		{
			GenturyChatImageAssignment c = assignments[i];
			if ( c.SteamId != m.SteamId || c.Url != m.ImageUrl ) continue;
			m.ImageId = c.Number;
			if ( c.Removed ) m.ImageState = 4;
			assignments.RemoveAt( i );
			return;
		}
	}

	// Remove the preview even if the image is still loading or its message has yet to arrive.
	public void OnImageRemoved( int imageId )
	{
		if ( imageId < 1 ) return;
		for ( int i = assignments.Count - 1; i >= 0; i-- )
		{
			if ( assignments[i].Number == imageId ) assignments[i].Removed = true;
		}
		GenturyChatMessage m = History.ByImageId( imageId );
		if ( m == null ) return;
		m.ImageState = 4;
		m.ImageError = "";
		if ( IsWindowReady() ) Window.RefreshImage( m );
	}

	// Restore links and release textures when previews are disabled. Keep message metadata so the player can
	// enable previews again.
	public void DisableImages()
	{
		Preferences.ShowImages = false;
		SavePreferences();
		for ( int i = 0; i < History.Count; i++ )
		{
			GenturyChatMessage m = History.At( i );
			if ( m.ImageState == 1 || m.ImageState == 2 ) m.ImageState = 0;
			m.ImageRequested = false;
		}
		if ( IsWindowReady() ) Window.Rebuild();
	}
}
