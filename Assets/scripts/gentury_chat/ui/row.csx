// Player rows show the avatar, name and message. Notices use a muted icon and server rows have a badge. Click a
// link to request opening it. Other clicks copy or select messages, Shift extends a selection and right-click
// opens the menu.
public sealed class GenturyChatRow : Sandbox.UI.Panel
{
	public GenturyChatMessage Message { get; private set; }
	// Fade the row by its arrival time when chat is closed.
	public float ReceivedAt { get; private set; }
	public bool IsFaded { get; private set; }
	public Sandbox.UI.Panel Content { get; private set; }
	// Optional preview below the message. It stays null when images are disabled.
	public GenturyChatImage ImageView { get; private set; }

	private Sandbox.UI.Panel body;
	private bool hasPrefixedAuthor;
	// The URL currently omitted from the text. Null until the first render.
	private string hiddenUrl;
	private GenturyChatSystem chatSystem;
	private GenturyChatWindow window;

	public void FadeOut()
	{
		IsFaded = true;
		SetClass( "genturychat-faded", true );
	}

	public void Show( GenturyChatMessage m, GenturyChatSystem chatSystem, GenturyChatWindow window )
	{
		Message = m;
		this.chatSystem = chatSystem;
		this.window = window;
		ReceivedAt = m.ReceivedAt;
		DeleteChildren( true );
		ImageView = null;
		string language = chatSystem != null ? chatSystem.Language() : "en";
		SetClass( "genturychat-notice", m.Type == 1 );
		SetClass( "genturychat-server", m.Type == 2 );

		// Start with the player's name when avatars are disabled in Design.
		if ( m.Type == 0 )
		{
			if ( chatSystem == null || chatSystem.Preferences.ShowAvatars )
			{
				Sandbox.UI.Panel avatar = AddChild<Sandbox.UI.Panel>( "genturychat-avatar" );
				SetAvatar( avatar, m.SteamId );
			}
		}
		else if ( m.Type == 1 )
		{
			Sandbox.UI.IconPanel icon = AddChild<Sandbox.UI.IconPanel>( "genturychat-icon" );
			icon.Text = "info";
		}
		else
		{
			Sandbox.UI.Label chip = AddChild<Sandbox.UI.Label>( "genturychat-chip" );
			chip.Text = GenturyChatStrings.Translate( language, "server" );
		}

		// Stack the sender, message text and optional image vertically.
		Content = AddChild<Sandbox.UI.Panel>( "genturychat-content" );
		hasPrefixedAuthor = AddPrefixedAuthor( m );
		body = Content.AddChild<Sandbox.UI.Panel>( "genturychat-body" );
		hiddenUrl = null;
		UpdateImage();
	}

	// Keep the tag next to the name so image loading never restarts its effects.
	private bool AddPrefixedAuthor( GenturyChatMessage m )
	{
		if ( string.IsNullOrEmpty( m.Prefix ) ) return false;
		var author = Content.AddChild<Sandbox.UI.Panel>( "genturychat-author" );
		if ( chatSystem != null && chatSystem.Preferences.ShowTimestamps && m.Timestamp.Length > 0 )
			AddSegment( author, "genturychat-timestamp", m.Timestamp );
		if ( !GenturyChatIntegrations.RenderPrefix( author, m ) )
		{
			author.Delete( true );
			return false;
		}
		AddSegment( author, "genturychat-name", m.Name );
		return true;
	}

	// Omit a link during loading and while its preview is visible. Rebuild the text only if the omitted URL
	// changes.
	public void UpdateText()
	{
		if ( Message == null || body == null ) return;
		GenturyChatMessage m = Message;
		string linkToHide = chatSystem != null ? GenturyChatRules.HiddenLink( m, chatSystem.Preferences.ShowImages, m.ShouldAutoLoad( chatSystem.Preferences ) ) : "";
		if ( linkToHide == hiddenUrl ) return;
		hiddenUrl = linkToHide;
		body.DeleteChildren( true );
		bool timestamps = chatSystem != null && chatSystem.Preferences.ShowTimestamps;
		if ( !hasPrefixedAuthor && timestamps && m.Timestamp.Length > 0 ) AddSegment( body, "genturychat-in genturychat-timestamp", m.Timestamp + " " );
		if ( !hasPrefixedAuthor && m.Type == 0 )
		{
			AddSegment( body, "genturychat-in genturychat-name", m.Name );
			AddSegment( body, "genturychat-in", " " );
		}
		List<GenturyChatSegment> segments = linkToHide.Length > 0 ? GenturyChatLinks.WithoutLink( m.Text, linkToHide ) : GenturyChatLinks.Split( m.Text );
		for ( int i = 0; i < segments.Count; i++ )
		{
			AddSegment( body, segments[i].IsLink ? "genturychat-in genturychat-segment genturychat-link" : "genturychat-in genturychat-segment", segments[i].Text );
		}
	}

	// Restore the link for hidden or disabled previews. An administrator's removal notice always replaces the
	// link.
	public void UpdateImage()
	{
		BuildImage();
		UpdateText();
	}

	private void BuildImage()
	{
		if ( ImageView != null && ImageView.IsValid() ) DeleteImage();
		ImageView = null;
		if ( Message == null || Content == null || string.IsNullOrEmpty( Message.ImageUrl ) ) return;
		if ( Message.ImageHidden && Message.ImageState != 4 ) return;
		if ( chatSystem == null || ( !chatSystem.Preferences.ShowImages && Message.ImageState != 4 ) )
		{
			if ( Message.ImageState == 1 || Message.ImageState == 2 ) Message.ImageState = 0;
			return;
		}
		// Keep the message readable if its preview fails.
		try
		{
			ImageView = Content.AddChild<GenturyChatImage>( "genturychat-image" );
			ImageView.Show( Message, chatSystem, window, this );
		}
		catch ( Exception e )
		{
			if ( ImageView != null && ImageView.IsValid() ) DeleteImage();
			ImageView = null;
			if ( Message.ImageState != 4 )
			{
				Message.ImageState = 3;
				Message.ImageError = "other";
			}
			Log.Warning( "[gentury-chat] Failed to display an image. " + e.Message );
		}
	}

	// Return keyboard focus to the input before removing a focused image button.
	private void DeleteImage()
	{
		if ( window != null ) window.DeletePanel( ImageView );
		else ImageView.Delete( true );
	}

	public void SetSelected( bool selected )
	{
		SetClass( "genturychat-marked", selected );
	}

	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		try
		{
			if ( window == null || !window.IsOpen || GenturyChatWindow.IsRetired( this ) ) return;
			string url = "";
			Sandbox.UI.Label label = e.Target as Sandbox.UI.Label;
			if ( label != null && label.Parent == body && label.HasClass( "genturychat-link" ) )
				url = label.Text;
			else if ( ImageView != null && Message.ImageState == 2 && e.Target != null && e.Target.HasClass( "genturychat-image-photo" ) )
				url = Message.ImageUrl;
			window.OnRowClick( Message, e.HasShift, url );
		}
		catch ( Exception error )
		{
			Log.Warning( "[gentury-chat] Row click failed. " + error.Message );
		}
	}

	protected override void OnRightClick( Sandbox.UI.MousePanelEvent e )
	{
		try
		{
			if ( window != null && window.IsOpen ) window.OpenMenu( Message );
		}
		catch ( Exception error )
		{
			Log.Warning( "[gentury-chat] Row right-click failed. " + error.Message );
		}
	}

	private static void AddSegment( Sandbox.UI.Panel body, string classes, string text )
	{
		Sandbox.UI.Label label = body.AddChild<Sandbox.UI.Label>( classes );
		label.Text = text;
	}

	// Keep the avatar placeholder when the picture cannot load.
	private static void SetAvatar( Sandbox.UI.Panel avatar, string steamId )
	{
		if ( string.IsNullOrEmpty( steamId ) ) return;
		try
		{
			avatar.Style.SetBackgroundImage( "avatar:" + steamId );
		}
		catch ( Exception )
		{
			avatar.SetClass( "genturychat-no-avatar", true );
		}
	}
}
