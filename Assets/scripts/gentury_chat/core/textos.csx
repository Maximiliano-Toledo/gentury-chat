// gentury-chat: todo texto a la vista sale de acá, en castellano rioplatense o en inglés.
public static class GenturyChatTextos
{
	public static string T( string idioma, string clave )
	{
		Dictionary<string, string> tabla = idioma == "es" ? GenturyChatTextosEs.Tabla : GenturyChatTextosEn.Tabla;
		string valor;
		if ( clave != null && tabla.TryGetValue( clave, out valor ) ) return valor;
		return clave ?? "";
	}

	// Un texto con un dato: cambia {0} por `a`.
	public static string T1( string idioma, string clave, string a )
	{
		return T( idioma, clave ).Replace( "{0}", a ?? "" );
	}

	// El idioma en que se muestra: el que eligió el jugador o, en automático, el que se detectó.
	public static string Idioma( string preferencia, string detectado )
	{
		if ( preferencia == "es" || preferencia == "en" ) return preferencia;
		if ( string.IsNullOrEmpty( detectado ) ) return "es";
		return detectado.ToLowerInvariant().StartsWith( "es", StringComparison.Ordinal ) ? "es" : "en";
	}
}
