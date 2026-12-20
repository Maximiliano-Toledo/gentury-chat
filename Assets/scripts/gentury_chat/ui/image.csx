// Render an image below its message. The message owns the idle, loading, visible, failed and removed states.
// Known hosts can load when the row becomes visible and a slot opens. Other previews require View. Reserve the
// final height before loading to keep the list steady. Release references without disposing textures because
// the engine caches them by URL and other rows may share them.
public sealed class GenturyChatImage : Sandbox.UI.Panel
{
	// Cancel our stream reads directly. For Texture.Load we can only stop waiting.
	public const float LoadTimeout = 15f;
	// Cap preview height even if the user requested more. GenturyChatWindow.ImageHeightLimit also accounts for
	// small windows.
	public const float WindowLimit = GenturyChatLayout.MaxImageHeight;
	// Keep a minimum frame width for narrow images.
	private const float MinWidth = 120f;

	public GenturyChatMessage Message { get; private set; }
	// Hold a texture only while loading or displaying it.
	public Texture ImageTexture { get; private set; }
	// Start the 15-second timeout when loading begins.
	public float LoadStartedAt { get; private set; }
	private string directUrl;
	private bool retried;
	private System.Threading.CancellationTokenSource cancellation;
	private System.Threading.Tasks.Task<byte[]> download;
	private System.IO.Stream inputStream;

	private GenturyChatSystem chatSystem;
	private GenturyChatWindow window;
	private GenturyChatRow row;
	// Reserve the frame while the image waits for a slot.
	private Sandbox.UI.Panel framePanel;
	private Sandbox.UI.Panel photo;
	private int photoWidth;
	private int photoHeight;
	private float appliedWidth;
	// Delay further render attempts until this time after a failure.
	private float nextRenderRetry;
	private int renderFailures;
	private float appliedLimit;
	private int renderedState = -1;
	// A broken preview stays in the failed state without handling buttons, starting downloads or producing
	// warnings every frame. Keep the message text visible.
	private bool renderFailed;

	public bool IsLoading
	{
		get { return Message != null && Message.ImageState == 1; }
	}

	// An automatic preview reserves space before requesting a texture.
	private bool IsWaiting()
	{
		return Message.ImageState == 0 && chatSystem != null && ( Message.ImageRequested || Message.ShouldAutoLoad( chatSystem.Preferences ) );
	}

	public void Show( GenturyChatMessage m, GenturyChatSystem chatSystem, GenturyChatWindow window, GenturyChatRow row )
	{
		Message = m;
		this.chatSystem = chatSystem;
		this.window = window;
		this.row = row;
		ReleaseResources();
		if ( m == null || chatSystem == null ) return;
		// Preserve the choice between explicit and automatic loading across window rebuilds.
		if ( m.ImageState == 1 || m.ImageState == 2 )
		{
			m.ImageState = 0;
		}
		if ( CheckLoad() ) Advance( false );
		RenderState();
	}

	private string Language()
	{
		return window != null ? window.Language() : "en";
	}

	private string GetHost()
	{
		return Message != null ? GenturyChatImages.GetHost( Message.ImageUrl ) : "";
	}

	private bool IsAllowed()
	{
		return chatSystem != null && chatSystem.Preferences.ShowImages && Message != null && !Message.ImageHidden && GenturyChatImages.Supports( Message.ImageUrl );
	}

	// Release a disallowed texture and move to the failed state without rendering.
	private bool CheckLoad()
	{
		if ( Message.ImageState > 2 ) return true;
		if ( IsAllowed() ) return true;
		ReleaseResources();
		Message.ImageState = 3;
		Message.ImageError = "other";
		return false;
	}

	private void ReleaseResources()
	{
		CloseDownload();
		ImageTexture = null;
		if ( photo != null && photo.IsValid() ) photo.Style.BackgroundImage = null;
	}

	// Start a waiting preview only when visible or explicitly requested and a slot is available. Allow three
	// concurrent loads.
	private void Advance( bool clicked )
	{
		if ( !IsWaiting() ) return;
		if ( window != null && ( ( !clicked && !window.IsRowVisible( row ) ) || !window.TryStartLoad( this ) ) ) return;
		Request();
	}

	// Avoid fetching player URLs on a dedicated server with no display.
	private void Request()
	{
		ReleaseResources();
		Message.ImageState = 1;
		Message.ImageError = "";
		LoadStartedAt = RealTime.Now;
		if ( !IsAllowed() || GenturyChatRules.IsDedicatedServer( Networking.IsDedicatedServer, Networking.IsHost ) )
		{
			Fail( "other" );
			return;
		}
		retried = false;
		directUrl = Message.ImageUrl;
		if ( GenturyChatImages.IsKlipyPage( directUrl ) )
		{
			string file = "gentury_chat/klipy.txt";
			string catalog = FileSystem.Mounted.FileExists( file ) ? FileSystem.Mounted.ReadAllText( file ) : "";
			directUrl = GenturyChatImages.FindKlipyGif( Message.ImageUrl, catalog );
			if ( directUrl.Length > 0 ) RequestTexture();
			else if ( HasHttp() ) Download( Message.ImageUrl, true );
			else Fail( "klipy" );
			return;
		}
		if ( GenturyChatImages.IsTenorPage( directUrl ) )
		{
			if ( HasHttp() )
			{
				directUrl = "";
				Download( Message.ImageUrl, true );
			}
			else RequestById();
			return;
		}
		RequestTexture();
	}

	// Some script environments expose Texture.Load without Http.
	private static bool HasHttp()
	{
		return Game.TypeLibrary.GetType( "Sandbox.Http" ) != null;
	}

	private void RequestById()
	{
		directUrl = GenturyChatImages.MediaFromTenorPage( Message.ImageUrl );
		if ( directUrl.Length == 0 ) Fail( "error" );
		else RequestTexture();
	}

	private void RequestTexture()
	{
		try
		{
			ImageTexture = Texture.Load( directUrl );
		}
		catch ( Exception e )
		{
			ImageTexture = null;
			Log.Warning( "[gentury-chat] Image request failed. " + e.Message );
		}
		if ( ImageTexture == null )
		{
			OnLoaded( true, 0, 0 );
			return;
		}
		Poll();
	}

	// Breen disallows await inside try. Tick collects the result and releases the stream on timeout, hide or row
	// removal.
	private void Download( string url, bool isPage )
	{
		int remaining = (int)( ( LoadTimeout - ( RealTime.Now - LoadStartedAt ) ) * 1000f );
		if ( remaining <= 0 )
		{
			Fail( "timeout" );
			return;
		}
		cancellation = new System.Threading.CancellationTokenSource( remaining );
		download = ReadResponse( url, isPage, cancellation.Token );
	}

	private async System.Threading.Tasks.Task<byte[]> ReadResponse( string url, bool isPage, System.Threading.CancellationToken token )
	{
		Dictionary<string, string> headers = new Dictionary<string, string>();
		headers["Accept"] = isPage ? "text/html" : "image/gif, image/webp, image/png, image/jpeg";
		System.Threading.Tasks.Task<System.IO.Stream> request = Sandbox.Http.RequestStreamAsync( url, "GET", null, headers, token );
		System.IO.Stream stream = await request;
		if ( token.IsCancellationRequested )
		{
			stream.Dispose();
			return null;
		}
		inputStream = stream;
		int limit = isPage ? GenturyChatImages.MaxPageBytes : GenturyChatImages.MaxRetryBytes;
		System.Threading.Tasks.Task<byte[]> read = GenturyChatImages.Read( stream, limit, token );
		return await read;
	}

	private void CloseDownload()
	{
		if ( cancellation == null ) return;
		cancellation.Cancel();
		cancellation.Dispose();
		cancellation = null;
		if ( inputStream != null ) inputStream.Dispose();
		inputStream = null;
		download = null;
	}

	private void ProcessDownload()
	{
		if ( !download.IsCompleted ) return;
		if ( download.IsCanceled )
		{
			Fail( "timeout" );
			return;
		}
		byte[] data = download.Exception == null ? download.Result : null;
		CloseDownload();
		if ( directUrl.Length == 0 )
		{
			bool klipy = GenturyChatImages.IsKlipyPage( Message.ImageUrl );
			string html = data == null ? "" : Encoding.UTF8.GetString( data );
			directUrl = klipy ? GenturyChatImages.KlipyGif( html ) : GenturyChatImages.TenorGif( html );
			if ( directUrl.Length > 0 ) RequestTexture();
			else if ( klipy ) Fail( "klipy" );
			else RequestById();
			return;
		}
		if ( data == null || data.Length == 0 )
		{
			Fail( "error" );
			return;
		}
		string extension = GenturyChatImages.DetectFormat( data );
		if ( extension.Length == 0 )
		{
			Fail( "error" );
			return;
		}
		// The native decoder preserves animated GIF and WebP frames. Use a fresh memory filesystem and a fixed local
		// name to avoid reusing the cached web placeholder.
		BaseFileSystem memory = FileSystem.CreateMemoryFileSystem();
		string name = "image" + extension;
		memory.WriteAllBytes( name, data );
		ImageTexture = Texture.LoadFromFileSystem( name, memory );
		if ( ImageTexture == null ) Fail( "error" );
	}

	// Apply one deadline to the page, texture and any retry.
	private void Poll()
	{
		if ( Message == null || Message.ImageState != 1 ) return;
		if ( RealTime.Now - LoadStartedAt > LoadTimeout )
		{
			Fail( "timeout" );
			return;
		}
		if ( Message.ImageHidden || ( !Message.ImageRequested && !Message.ShouldAutoLoad( chatSystem.Preferences ) ) )
		{
			ReleaseResources();
			Message.ImageState = 0;
			RenderState();
			return;
		}
		if ( download != null )
		{
			ProcessDownload();
			return;
		}
		if ( ImageTexture != null )
		{
			if ( !ImageTexture.IsValid() || ImageTexture.IsError )
			{
				OnLoaded( true, 0, 0 );
				return;
			}
			if ( ImageTexture.IsLoaded )
			{
				OnLoaded( false, ImageTexture.Width, ImageTexture.Height );
				return;
			}
		}
	}

	// Display the texture only if the preview remains allowed and passes the error, placeholder and size checks.
	public void OnLoaded( bool error, int width, int height )
	{
		if ( renderFailed || Message == null || chatSystem == null || Message.ImageState != 1 ) return;
		if ( !IsAllowed() )
		{
			Fail( "other" );
			return;
		}
		string reason = GenturyChatImages.LoadError( error, width, height, GenturyChatImages.MaxDimension );
		if ( reason == "error" && !retried && GenturyChatImages.CanRetry( directUrl )
			&& ( Message.ImageRequested || Message.ShouldAutoLoad( chatSystem.Preferences ) ) )
		{
			retried = true;
			ImageTexture = null;
			if ( HasHttp() ) Download( directUrl, false );
			else
			{
				// A second stable cache key avoids reusing the 1 × 1 placeholder.
				int anchor = directUrl.IndexOf( '#' );
				if ( anchor >= 0 ) directUrl = directUrl.Substring( 0, anchor );
				directUrl += directUrl.IndexOf( '?' ) < 0 ? "?gentury_retry=1" : "&gentury_retry=1";
				RequestTexture();
			}
			return;
		}
		if ( reason.Length > 0 )
		{
			Fail( reason );
			return;
		}
		Message.ImageState = 2;
		photoWidth = width;
		photoHeight = height;
		RenderState();
	}

	private void Fail( string reason )
	{
		ReleaseResources();
		Message.ImageState = 3;
		Message.ImageError = reason;
		RenderState();
	}

	// Button actions

	private void HandleAction( string action )
	{
		try
		{
			if ( renderFailed || Message == null || chatSystem == null ) return;
			if ( action == "view" ) ViewImage();
		}
		catch ( Exception e )
		{
			Log.Warning( "[gentury-chat] Image button failed. " + e.Message );
		}
	}

	private void ViewImage()
	{
		if ( Message.ImageState != 0 || !chatSystem.Preferences.ShowImages ) return;
		if ( CheckLoad() ) StartLoad();
		RenderState();
	}

	private void StartLoad()
	{
		Message.ImageRequested = true;
		Advance( true );
	}

	// Rendering

	// Move focus from the old image button to its replacement or back to the input.
	private void RenderState()
	{
		bool hadFocus = GenturyChatWindow.ContainsFocus( this );
		RenderContent();
		if ( !hadFocus ) return;
		// The focused control was retired during rendering. See GenturyChatWindow.Retire.
		foreach ( Sandbox.UI.Panel p in Descendants )
		{
			GenturyChatButton button = p as GenturyChatButton;
			if ( button == null || GenturyChatWindow.IsRetired( button ) ) continue;
			button.Focus();
			return;
		}
		if ( window != null ) window.FocusInput();
	}

	private void RenderContent()
	{
		if ( Message == null )
		{
			ClearContent();
			return;
		}
		int state = Message.ImageState;
		// Keep the rendered state at -1 after a partial failure so a later frame can retry.
		renderedState = -1;
		string language = Language();
		bool framed = state == 1 || state == 2 || IsWaiting();
		SetClass( "genturychat-image-standalone", framed );
		SetClass( "genturychat-image-disabled", state >= 3 );
		if ( framed ) RenderFrame( language, state );
		else
		{
			ClearContent();
			if ( state == 0 )
			{
				Sandbox.UI.Panel line = AddRow( "image" );
				Sandbox.UI.Panel labels = line.GetChild( 1 );
				AddText( labels, "genturychat-image-title", GenturyChatStrings.Format( language, "image_from", Message.Name ) );
				AddText( labels, "genturychat-image-site", GetHost() );
				AddButton( line, true, GenturyChatStrings.Translate( language, "image_view" ), "view" );
			}
			else if ( state == 3 )
			{
				Sandbox.UI.Panel labels = AddRow( "broken_image" ).GetChild( 1 );
				AddText( labels, "genturychat-image-text", ErrorText( language, Message.ImageError, GenturyChatImages.MaxDimension ) );
			}
			else
			{
				Sandbox.UI.Panel labels = AddRow( "hide_image" ).GetChild( 1 );
				AddText( labels, "genturychat-image-text", GenturyChatStrings.Translate( language, "image_removed" ) );
			}
		}
		// Update link visibility in the same frame as the preview.
		if ( row != null ) row.UpdateText();
		renderedState = state;
	}

	private void ClearContent()
	{
		if ( window != null ) window.RetireChildren( this );
		else DeleteChildren( true );
		framePanel = null;
		photo = null;
		appliedWidth = 0f;
		appliedLimit = 0f;
	}

	// Keep the frame in place from the loading animation through the final image.
	private void RenderFrame( string language, int state )
	{
		if ( framePanel == null )
		{
			ClearContent();
			framePanel = AddChild<Sandbox.UI.Panel>( "genturychat-image-frame" );
			Sandbox.UI.IconPanel drawing = framePanel.AddChild<Sandbox.UI.IconPanel>( "genturychat-image-placeholder" );
			drawing.Text = "image";
		}
		if ( photo != null && state != 2 )
		{
			photo.Delete( true );
			photo = null;
			appliedLimit = 0f;
		}
		if ( photo == null && state == 2 )
		{
			photo = framePanel.AddChild<Sandbox.UI.Panel>( "genturychat-image-photo" );
			if ( ImageTexture != null ) photo.Style.SetBackgroundImage( ImageTexture );
			appliedLimit = 0f;
		}
		framePanel.SetClass( "genturychat-loaded", state == 2 );
		ResizePreview();
	}

	// Child 0 holds the icon and child 1 contains the text column.
	private Sandbox.UI.Panel AddRow( string icon )
	{
		Sandbox.UI.Panel line = AddChild<Sandbox.UI.Panel>( "genturychat-image-row" );
		Sandbox.UI.IconPanel drawing = line.AddChild<Sandbox.UI.IconPanel>( "genturychat-image-icon" );
		drawing.Text = icon;
		line.AddChild<Sandbox.UI.Panel>( "genturychat-image-labels" );
		return line;
	}

	private static void AddText( Sandbox.UI.Panel parent, string className, string text )
	{
		Sandbox.UI.Label label = parent.AddChild<Sandbox.UI.Label>( className );
		label.Text = text;
	}

	// Use the same buttons as the selection bar and prevent clicks from copying the row.
	private void AddButton( Sandbox.UI.Panel parent, bool primary, string text, string action )
	{
		// Consume button clicks before the row receives them.
		GenturyChatButton button = parent.AddChild<GenturyChatButton>( primary ? "genturychat-action genturychat-primary" : "genturychat-action" );
		button.Bind( () => HandleAction( action ) );
		AddText( button, "genturychat-action-text", text );
	}

	// Reserve the maximum height throughout loading. Fit the image inside the available width while preserving its
	// aspect ratio.
	private void ResizePreview()
	{
		if ( framePanel == null ) return;
		float limit = chatSystem != null ? (float)chatSystem.Preferences.ImageHeight : 220f;
		float spaceLeft = window != null ? window.ImageHeightLimit() : WindowLimit;
		if ( limit > spaceLeft ) limit = spaceLeft;
		float available = window != null ? window.ImageWidth() : 512f;
		if ( limit == appliedLimit && available == appliedWidth ) return;
		appliedLimit = limit;
		appliedWidth = available;
		float width = limit * 4f / 3f;
		if ( photo != null && photoWidth > 0 && photoHeight > 0 )
		{
			float height = photoHeight < limit ? photoHeight : limit;
			width = (float)photoWidth * height / photoHeight;
			if ( width > available )
			{
				width = available;
				height = (float)photoHeight * width / photoWidth;
			}
			photo.Style.Width = Sandbox.UI.Length.Pixels( MathF.Max( 1f, MathF.Floor( width ) ) );
			photo.Style.Height = Sandbox.UI.Length.Pixels( MathF.Max( 1f, MathF.Floor( height ) ) );
		}
		framePanel.Style.Width = Sandbox.UI.Length.Pixels( MathF.Floor( MathF.Min( available, MathF.Max( MinWidth, width ) ) ) );
		framePanel.Style.Height = Sandbox.UI.Length.Pixels( MathF.Floor( limit ) );
	}

	public override void Tick()
	{
		try
		{
			if ( Message == null || chatSystem == null || GenturyChatWindow.IsRetired( this ) ) return;
			// Release textures and hide every frame, including broken previews, when images are disabled without a full
			// rebuild.
			if ( !chatSystem.Preferences.ShowImages && Message.ImageState != 4 )
			{
				ReleaseResources();
				if ( Message.ImageState == 1 || Message.ImageState == 2 ) Message.ImageState = 0;
				if ( window != null ) window.DeletePanel( this );
				else Delete();
				if ( row != null ) row.UpdateText();
				return;
			}
			if ( renderFailed )
			{
				// A broken preview stays failed even if something resets it to idle, loading or visible.
				if ( Message.ImageState < 3 )
				{
					Message.ImageState = 3;
					Message.ImageError = "other";
				}
				if ( renderedState != Message.ImageState && RealTime.Now >= nextRenderRetry ) TryRender();
				return;
			}
			Advance( false );
			int state = Message.ImageState;
			if ( state != renderedState )
			{
				if ( state != 1 && state != 2 ) ReleaseResources();
				RenderState();
			}
			if ( state == 1 ) Poll();
			ResizePreview();
		}
		catch ( Exception e )
		{
			HandleError( e );
		}
	}

	// On a frame error, release the texture and keep the failed or removed state.
	private void HandleError( Exception e )
	{
		CloseDownload();
		renderFailed = true;
		Log.Warning( "[gentury-chat] Failed to display an image. " + e.Message );
		ImageTexture = null;
		if ( Message != null && Message.ImageState != 4 )
		{
			Message.ImageState = 3;
			Message.ImageError = "other";
		}
		TryRender();
	}

	// Retry drawing on the next frame after a failure, then every two seconds if the problem persists.
	private void TryRender()
	{
		try
		{
			RenderState();
			renderFailures = 0;
		}
		catch ( Exception )
		{
			renderedState = -1;
			renderFailures++;
			nextRenderRetry = renderFailures > 1 ? RealTime.Now + 2f : 0f;
			try
			{
				ClearContent();
			}
			catch ( Exception e )
			{
				Log.Warning( "[gentury-chat] Could not clear a broken image. " + e.Message );
			}
		}
	}

	// The child panels are already gone when this runs. Release the remaining references.
	public override void OnDeleted()
	{
		CloseDownload();
		ImageTexture = null;
		framePanel = null;
		photo = null;
		base.OnDeleted();
	}

	// Localized errors

	// Format the failure message for this reason.
	public static string ErrorText( string language, string reason, int maxDimension )
	{
		string action;
		switch ( reason )
		{
			case "error": action = GenturyChatStrings.Translate( language, "load_error" ); break;
			case "klipy": action = GenturyChatStrings.Translate( language, "load_klipy" ); break;
			case "too_large": action = GenturyChatStrings.Format( language, "load_too_large", "" + maxDimension ); break;
			case "timeout": action = GenturyChatStrings.Format( language, "load_timeout", "" + (int)LoadTimeout ); break;
			default: action = GenturyChatStrings.Translate( language, "load_other" ); break;
		}
		return GenturyChatStrings.Format( language, "image_unavailable", action );
	}
}
