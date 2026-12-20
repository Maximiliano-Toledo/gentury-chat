// Bounded client-side message history and clipboard formatting.
public sealed class GenturyChatMessage
{
	public int Number;
	// 0 player, 1 notice, 2 server.
	public int Type;
	public string Name = "";
	public string SteamId = "";
	public string Text = "";
	public string Timestamp = "";
	// Capture the public tag on arrival. Keep it separate from the name, message and clipboard.
	public string Prefix { get; private set; } = "";
	public string PrefixColor { get; private set; } = "";

	public void SetPrefix( string source, string color )
	{
		if ( Type != 0 || string.IsNullOrEmpty( SteamId ) || SteamId == "0" ) return;
		// SUPERUSER limits styled text to 1024 characters.
		if ( string.IsNullOrWhiteSpace( source ) || source.Length > 1024 ) return;
		Prefix = source;
		PrefixColor = color ?? "";
	}

	// Detect links locally. The server assigns IDs only for moderation.
	public string ImageUrl { get; private set; } = "";
	private bool knownHost;

	public void DetectImage()
	{
		ImageUrl = Type == 0 ? GenturyChatImages.First( Text ) : "";
		knownHost = ImageUrl.Length > 0 && GenturyChatImages.ShouldAutoLoad( ImageUrl );
	}

	public int ImageId;
	// 0 idle, 1 loading, 2 visible, 3 failed, 4 removed by an admin.
	public int ImageState;
	public string ImageError = "";
	// An explicit request from View or the menu overrides the automatic loading setting.
	public bool ImageRequested;
	// Hiding a preview restores the link until the player requests it again.
	public bool ImageHidden;
	public bool ShouldAutoLoad( GenturyChatPreferences p )
	{
		return p.ShowImages && p.AutoLoadImages && knownHost;
	}
	// Use local arrival time to match moderation IDs only to recently received messages.
	public float ReceivedAt;
}

public sealed class GenturyChatHistory
{
	private readonly List<GenturyChatMessage> list = new List<GenturyChatMessage>();
	private int limit;
	private int nextNumber = 1;

	public GenturyChatHistory( int limit )
	{
		this.limit = limit < 1 ? 1 : limit;
	}

	public int Count
	{
		get { return list.Count; }
	}

	private void TrimHistory()
	{
		while ( list.Count > limit ) list.RemoveAt( 0 );
	}

	public void SetLimit( int updated )
	{
		limit = updated < 1 ? 1 : updated;
		TrimHistory();
	}

	public GenturyChatMessage AddMessage( int type, string name, string steamId, string text, string timestamp )
	{
		GenturyChatMessage m = new GenturyChatMessage();
		m.Number = nextNumber;
		nextNumber++;
		m.Type = type;
		m.Name = name ?? "";
		m.SteamId = steamId ?? "";
		m.Text = text ?? "";
		m.DetectImage();
		m.Timestamp = timestamp ?? "";
		m.ReceivedAt = RealTime.Now;
		list.Add( m );
		TrimHistory();
		return m;
	}

	public GenturyChatMessage At( int index )
	{
		if ( index < 0 || index >= list.Count ) return null;
		return list[index];
	}

	public GenturyChatMessage ByNumber( int number )
	{
		for ( int i = list.Count - 1; i >= 0; i-- )
		{
			if ( list[i].Number == number ) return list[i];
		}
		return null;
	}

	// Moderation IDs arrive separately. Match them in order even when a player repeats a URL.
	public GenturyChatMessage WithoutImageId( string steamId, string url, float fromIndex )
	{
		foreach ( GenturyChatMessage m in list )
		{
			if ( m.ReceivedAt >= fromIndex && m.SteamId == steamId && m.ImageId == 0 && m.ImageUrl == url ) return m;
		}
		return null;
	}

	public GenturyChatMessage ByImageId( int imageId )
	{
		if ( imageId <= 0 ) return null;
		for ( int i = list.Count - 1; i >= 0; i-- )
		{
			if ( list[i].ImageId == imageId ) return list[i];
		}
		return null;
	}

	// Include both endpoints in chronological order regardless of selection direction.
	public List<GenturyChatMessage> Between( int numberA, int numberB )
	{
		int first = numberA < numberB ? numberA : numberB;
		int last = numberA < numberB ? numberB : numberA;
		List<GenturyChatMessage> result = new List<GenturyChatMessage>();
		for ( int i = 0; i < list.Count; i++ )
		{
			if ( list[i].Number >= first && list[i].Number <= last ) result.Add( list[i] );
		}
		return result;
	}

	// Format the sender and message with an optional timestamp. Notices omit the sender.
	public static string Line( GenturyChatMessage m, bool includeTime )
	{
		if ( m == null ) return "";
		string timestamp = includeTime && m.Timestamp.Length > 0 ? "[" + m.Timestamp + "] " : "";
		if ( m.Type == 1 || m.Name.Length == 0 ) return timestamp + m.Text;
		return timestamp + m.Name + ": " + m.Text;
	}

	public static string FormatLines( List<GenturyChatMessage> messages )
	{
		StringBuilder sb = new StringBuilder();
		for ( int i = 0; i < messages.Count; i++ )
		{
			if ( i > 0 ) sb.Append( '\n' );
			sb.Append( Line( messages[i], true ) );
		}
		return sb.ToString();
	}
}
