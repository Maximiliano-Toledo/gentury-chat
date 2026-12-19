// gentury-chat: partir un mensaje en texto y enlaces. Los enlaces se muestran y se copian; nada los abre.
public sealed class GenturyChatTramo
{
	public bool EsEnlace;
	public string Texto;

	public GenturyChatTramo( bool esEnlace, string texto )
	{
		EsEnlace = esEnlace;
		Texto = texto;
	}
}

public static class GenturyChatEnlaces
{
	// Signos que suelen quedar pegados al final de un enlace y no son parte de él.
	private const string Finales = ".,;:!?)]}\"'";

	// Largo de «http://» o «https://» si el mensaje lo tiene en esa posición; si no, 0.
	private static int Esquema( string mensaje, int i )
	{
		char c = mensaje[i];
		if ( c != 'h' && c != 'H' ) return 0;
		if ( i + 8 <= mensaje.Length && mensaje.Substring( i, 8 ).ToLowerInvariant() == "https://" ) return 8;
		if ( i + 7 <= mensaje.Length && mensaje.Substring( i, 7 ).ToLowerInvariant() == "http://" ) return 7;
		return 0;
	}

	public static List<GenturyChatTramo> Partir( string mensaje )
	{
		List<GenturyChatTramo> salida = new List<GenturyChatTramo>();
		if ( string.IsNullOrEmpty( mensaje ) ) return salida;
		int desde = 0;
		int i = 0;
		while ( i < mensaje.Length )
		{
			int largo = Esquema( mensaje, i );
			if ( largo == 0 )
			{
				i++;
				continue;
			}
			int fin = i + largo;
			while ( fin < mensaje.Length && !char.IsWhiteSpace( mensaje[fin] ) ) fin++;
			while ( fin > i + largo && Finales.IndexOf( mensaje[fin - 1] ) >= 0 ) fin--;
			if ( fin == i + largo )
			{
				i += largo;
				continue;
			}
			if ( i > desde ) salida.Add( new GenturyChatTramo( false, mensaje.Substring( desde, i - desde ) ) );
			salida.Add( new GenturyChatTramo( true, mensaje.Substring( i, fin - i ) ) );
			desde = fin;
			i = fin;
		}
		if ( desde < mensaje.Length ) salida.Add( new GenturyChatTramo( false, mensaje.Substring( desde ) ) );
		return salida;
	}

	// El mensaje sin ese enlace (la primera vez que aparece) y sin los espacios que dejaría: «mirá X y decime» queda
	// «mirá y decime». Sin nada más que el enlace, la lista queda vacía.
	public static List<GenturyChatTramo> SinEnlace( string mensaje, string url )
	{
		List<GenturyChatTramo> tramos = Partir( mensaje );
		int lugar = -1;
		for ( int i = 0; i < tramos.Count && lugar < 0; i++ )
		{
			if ( tramos[i].EsEnlace && tramos[i].Texto == url ) lugar = i;
		}
		if ( lugar < 0 ) return tramos;
		tramos.RemoveAt( lugar );
		if ( lugar < tramos.Count && !tramos[lugar].EsEnlace )
		{
			bool hayAntes = lugar > 0 && tramos[lugar - 1].Texto.Trim().Length > 0;
			if ( !hayAntes ) tramos[lugar].Texto = tramos[lugar].Texto.TrimStart();
		}
		if ( lugar > 0 && !tramos[lugar - 1].EsEnlace ) tramos[lugar - 1].Texto = tramos[lugar - 1].Texto.TrimEnd();
		for ( int i = tramos.Count - 1; i >= 0; i-- )
		{
			if ( tramos[i].Texto.Length == 0 ) tramos.RemoveAt( i );
		}
		return tramos;
	}

	public static string Primero( string mensaje )
	{
		List<GenturyChatTramo> tramos = Partir( mensaje );
		for ( int i = 0; i < tramos.Count; i++ )
		{
			if ( tramos[i].EsEnlace ) return tramos[i].Texto;
		}
		return "";
	}
}
