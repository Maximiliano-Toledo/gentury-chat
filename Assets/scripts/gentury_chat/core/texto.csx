// gentury-chat: texto de una línea, recorte y pegado. Funciones puras, sin motor.
public static class GenturyChatTexto
{
	// Los mismos caracteres que quita el motor al sanear un mensaje, más los de control.
	private static bool Invisible( char c )
	{
		int n = (int)c;
		if ( n <= 0x1F || n == 0x7F ) return true;
		if ( n >= 0x200B && n <= 0x200F ) return true;
		if ( n >= 0x202A && n <= 0x202E ) return true;
		return n == 0x2028 || n == 0x2029 || n == 0xFEFF;
	}

	// Saltos y tabulaciones pasan a un espacio, se van los invisibles y varios espacios quedan en uno.
	// No recorta los bordes: sirve para pegar en el medio de un texto.
	public static string Aplanar( string texto )
	{
		if ( string.IsNullOrEmpty( texto ) ) return "";
		StringBuilder sb = new StringBuilder();
		bool espacio = false;
		for ( int i = 0; i < texto.Length; i++ )
		{
			char c = texto[i];
			if ( c == ' ' || c == '\n' || c == '\r' || c == '\t' )
			{
				if ( !espacio ) sb.Append( ' ' );
				espacio = true;
				continue;
			}
			if ( Invisible( c ) ) continue;
			sb.Append( c );
			espacio = false;
		}
		return sb.ToString();
	}

	public static string UnaLinea( string texto )
	{
		return Aplanar( texto ).Trim();
	}

	// A lo sumo `maximo` unidades UTF-16, sin dejar medio emoji al final.
	public static string Recortar( string texto, int maximo )
	{
		if ( string.IsNullOrEmpty( texto ) || maximo <= 0 ) return "";
		if ( texto.Length <= maximo ) return texto;
		int fin = maximo;
		if ( char.IsHighSurrogate( texto[fin - 1] ) ) fin--;
		return texto.Substring( 0, fin );
	}

	// Lo que de verdad se manda: una línea, dentro del largo máximo y sin espacio colgando.
	public static string ParaEnviar( string texto, int maximo )
	{
		return Recortar( UnaLinea( texto ), maximo ).TrimEnd();
	}

	// Lo que entra de un pegado cuando quedan `lugar` caracteres libres en la caja.
	public static string ParaPegar( string pegado, int lugar )
	{
		if ( lugar <= 0 ) return "";
		return Recortar( Aplanar( pegado ), lugar );
	}

	// ---- Signos a la vista ----
	// El cursor de una caja de texto cuenta signos como se ven; el texto, caracteres. Un emoji puede ser
	// varios caracteres: par sustituto, selector de variante, tono de piel, uniones con ZWJ, banderas.

	private static int Paso( string texto, int i )
	{
		return char.IsHighSurrogate( texto[i] ) && i + 1 < texto.Length ? 2 : 1;
	}

	private static bool EsBandera( string texto, int i )
	{
		return i + 1 < texto.Length && texto[i] == '\uD83C' && texto[i + 1] >= '\uDDE6' && texto[i + 1] <= '\uDDFF';
	}

	private static int FinDeSigno( string texto, int i )
	{
		int n = texto.Length;
		bool bandera = EsBandera( texto, i );
		i += Paso( texto, i );
		if ( bandera && EsBandera( texto, i ) ) i += 2;
		while ( i < n )
		{
			char c = texto[i];
			if ( c == '\u200D' )
			{
				i++;
				if ( i < n ) i += Paso( texto, i );
				continue;
			}
			if ( c == '\uFE0F' || c == '\uFE0E' || c == '\u20E3' || ( c >= '\u0300' && c <= '\u036F' ) )
			{
				i++;
				continue;
			}
			if ( c == '\uD83C' && i + 1 < n && texto[i + 1] >= '\uDFFB' && texto[i + 1] <= '\uDFFF' )
			{
				i += 2;
				continue;
			}
			break;
		}
		return i;
	}

	// El índice del carácter donde empieza el signo número `signo` (contando desde 0).
	public static int IndiceDeSigno( string texto, int signo )
	{
		if ( string.IsNullOrEmpty( texto ) || signo <= 0 ) return 0;
		int i = 0;
		for ( int k = 0; k < signo && i < texto.Length; k++ ) i = FinDeSigno( texto, i );
		return i;
	}

	// Cuántos signos hay antes del carácter `indice`.
	public static int SignosHasta( string texto, int indice )
	{
		if ( string.IsNullOrEmpty( texto ) || indice <= 0 ) return 0;
		int i = 0;
		int signos = 0;
		while ( i < texto.Length && i < indice )
		{
			i = FinDeSigno( texto, i );
			signos++;
		}
		return signos;
	}
}
