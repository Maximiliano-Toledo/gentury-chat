// Lectura tolerante de las preferencias locales.
public static class GenturyChatAjustes
{
	// Las líneas clave=valor de un texto. Ignora lo que no tiene «=» y corta en el primero.
	public static Dictionary<string, string> Pares( string texto )
	{
		Dictionary<string, string> salida = new Dictionary<string, string>();
		if ( string.IsNullOrEmpty( texto ) ) return salida;
		string[] lineas = texto.Split( '\n' );
		for ( int i = 0; i < lineas.Length; i++ )
		{
			string linea = lineas[i].Trim();
			int igual = linea.IndexOf( '=' );
			if ( igual <= 0 ) continue;
			string clave = linea.Substring( 0, igual ).Trim().ToLowerInvariant();
			if ( clave.Length == 0 ) continue;
			salida[clave] = linea.Substring( igual + 1 ).Trim();
		}
		return salida;
	}

	public static bool Si( Dictionary<string, string> pares, string clave, bool deFabrica )
	{
		string valor;
		if ( !pares.TryGetValue( clave, out valor ) ) return deFabrica;
		if ( valor == "1" ) return true;
		if ( valor == "0" ) return false;
		return deFabrica;
	}

	public static int Entero( Dictionary<string, string> pares, string clave, int deFabrica, int minimo, int maximo )
	{
		string valor;
		if ( !pares.TryGetValue( clave, out valor ) ) return deFabrica;
		int numero;
		if ( !int.TryParse( valor, out numero ) ) return deFabrica;
		if ( numero < minimo ) return minimo;
		if ( numero > maximo ) return maximo;
		return numero;
	}
}
