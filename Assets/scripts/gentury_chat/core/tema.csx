// Tema local. Cada cambio visual genera una hoja para la ventana y el menú.
public sealed class GenturyChatTema
{
	// El fondo es la opacidad de la ventana abierta, en por ciento. Cerrada, cada fila lleva su propio fondo:
	// el del tema por FactorFilas (de fábrica, 95 % abierta y 76 % en cada fila).
	public const int FondoMinimo = 10;
	public const int FondoMaximo = 100;
	public const int PasoFondo = 5;
	public const int FactorFilas = 80;
	// Contraste mínimo del texto y de los nombres sobre lo que queda detrás, en el peor mapa. Por debajo, el texto
	// lleva un halo (ver NecesitaHalo).
	public const float ContrasteTexto = 4.5f;
	public const float ContrasteNombre = 3f;

	// 0 oscura, 1 clara.
	public int Base;
	public int Fondo = 95;
	// La opacidad de las filas es independiente de la del panel abierto.
	public int OpacidadFilas = 76;
	public int Radio = 10;
	public int Acento;
	// 0 cómoda, 1 compacta.
	public int Densidad;
	public int Fuente;

	// Los temas armados, en el orden en que se ofrecen. El primero es el de fábrica.
	public static readonly string[] Ids = { "oscuro", "claro", "vidrio", "compacto" };
	// Las fuentes que trae el motor (core/fonts). Roboto Condensed también viene, pero el motor no la encuentra por nombre.
	public static readonly string[] Fuentes = { "Poppins", "Inter", "Roboto", "Roboto Mono" };
	// Los acentos: el nombre (clave de texto acento_<nombre>), y sus tonos: vivo y suave sobre la base oscura,
	// hondo y hondo suave sobre la clara. Todos con contraste de 4,5 o más sobre su base y con su texto encima.
	public static readonly string[] Acentos = { "azul", "turquesa", "verde", "amarillo", "naranja", "rosa", "violeta", "gris" };
	private static readonly string[] Vivos = { "#3fa9f5", "#2ec4b6", "#5cc96b", "#f2c230", "#f5894b", "#f0679e", "#a98bf5", "#b8c4cf" };
	private static readonly string[] Suaves = { "#8fd0ff", "#8eeadf", "#a6e8ae", "#f8dc85", "#fbbf99", "#f7a8c8", "#d2c3fb", "#e2e8ee" };
	private static readonly string[] Hondos = { "#1563a8", "#0a7268", "#25742f", "#7d5c00", "#a8441a", "#b0275f", "#6a42c4", "#4d5b69" };
	private static readonly string[] HondosSuaves = { "#0d4a80", "#06564e", "#1a5a23", "#5f4600", "#853412", "#8a1c49", "#52309e", "#3a4652" };

	// Las fichas de la plantilla que dependen de la base, en este orden; cada base tiene sus valores en el mismo orden.
	private static readonly string[] FichasDeBase = { "fondo_rgb", "superficie", "superficie_rgb", "campo", "borde", "borde_fuerte",
		"texto", "texto2", "texto3", "texto4", "tenue", "peligro", "halo" };
	private static readonly string[] Oscura = { "20, 26, 33", "#1b2733", "27, 39, 51", "#0e1318", "#2c3743", "#3d4c5c",
		"#e8eef4", "#c3d0dc", "#9fb0c0", "#8a9bad", "#6b7d8f", "#ff9a8f", "0px 1px 3px rgba( 0, 0, 0, 0.95 )" };
	private static readonly string[] Clara = { "244, 246, 248", "#ffffff", "255, 255, 255", "#ffffff", "#c9d3dc", "#9aa9b7",
		"#121a22", "#2b3947", "#45556a", "#56677a", "#7d8c9b", "#b3261e", "0px 0px 3px rgba( 255, 255, 255, 1 )" };
	// Todas las fichas que la plantilla puede usar. verificar.py controla que no use otra.
	public static readonly string[] Fichas = { "fondo_rgb", "superficie", "superficie_rgb", "campo", "borde", "borde_fuerte",
		"texto", "texto2", "texto3", "texto4", "tenue", "peligro", "halo", "fondo_abierta", "fondo_fila",
		"acento", "acento_suave", "acento_rgb", "sobre_acento", "fuente", "radio", "radio_interior" };

	public static string IdValido( string id )
	{
		string buscado = ( id ?? "" ).Trim().ToLowerInvariant();
		for ( int i = 0; i < Ids.Length; i++ )
		{
			if ( Ids[i] == buscado ) return buscado;
		}
		return Ids[0];
	}

	public static int Indice( string id )
	{
		string valido = IdValido( id );
		for ( int i = 0; i < Ids.Length; i++ )
		{
			if ( Ids[i] == valido ) return i;
		}
		return 0;
	}

	// Un tema armado. Un id que no está da el de fábrica.
	public static GenturyChatTema Armado( string id )
	{
		GenturyChatTema t = new GenturyChatTema();
		string valido = IdValido( id );
		if ( valido == "claro" )
		{
			t.Base = 1;
			t.Fuente = 1;
		}
		else if ( valido == "vidrio" ) t.Fondo = 40;
		else if ( valido == "compacto" )
		{
			t.Fondo = 85;
			t.Densidad = 1;
			t.Fuente = 2;
		}
		t.OpacidadFilas = ( t.Fondo * FactorFilas + 50 ) / 100;
		return t;
	}

	// El fondo en un paso del deslizador, dentro del rango.
	public static int FondoValido( int fondo )
	{
		int f = fondo < FondoMinimo ? FondoMinimo : ( fondo > FondoMaximo ? FondoMaximo : fondo );
		return ( f + PasoFondo / 2 ) / PasoFondo * PasoFondo;
	}

	public GenturyChatTema Copia()
	{
		GenturyChatTema t = new GenturyChatTema();
		t.Base = Base;
		t.Fondo = Fondo;
		t.Radio = Radio;
		t.OpacidadFilas = OpacidadFilas;
		t.Acento = Acento;
		t.Densidad = Densidad;
		t.Fuente = Fuente;
		return t;
	}

	public bool Igual( GenturyChatTema otro )
	{
		return otro != null && otro.Radio == Radio && otro.OpacidadFilas == OpacidadFilas && otro.Base == Base && otro.Fondo == Fondo && otro.Acento == Acento && otro.Densidad == Densidad && otro.Fuente == Fuente;
	}

	// El tema armado que es igual a este, o -1.
	public int Cual()
	{
		for ( int i = 0; i < Ids.Length; i++ )
		{
			if ( Armado( Ids[i] ).Igual( this ) ) return i;
		}
		return -1;
	}

	// Los valores fuera de rango quedan en el límite.
	public void Acotar()
	{
		Base = Base == 1 ? 1 : 0;
		Fondo = FondoValido( Fondo );
		Radio = Radio < 0 ? 0 : ( Radio > 20 ? 20 : Radio );
		OpacidadFilas = OpacidadFilas < 0 ? 0 : ( OpacidadFilas > 100 ? 100 : OpacidadFilas );
		Acento = Acento < 0 || Acento >= Acentos.Length ? 0 : Acento;
		Densidad = Densidad == 1 ? 1 : 0;
		Fuente = Fuente < 0 || Fuente >= Fuentes.Length ? 0 : Fuente;
	}

	// Lo que cambia la hoja de estilos: dos temas con la misma firma comparten hoja. La densidad va por clase.
	public string Firma()
	{
		return "genturychat-tema-" + Base + "-" + Fondo + "-" + Acento + "-" + Fuente + "-" + Radio + "-" + FondoDeFila();
	}

	public string ColorAcento()
	{
		return Base == 1 ? Hondos[Acento] : Vivos[Acento];
	}

	public string ColorAcentoSuave()
	{
		return Base == 1 ? HondosSuaves[Acento] : Suaves[Acento];
	}

	public string ColorTexto()
	{
		return Base == 1 ? Clara[6] : Oscura[6];
	}

	public string ColorFondo()
	{
		return Base == 1 ? "#f4f6f8" : "#141a21";
	}

	// El color de muestra de un acento en «Diseño»: el tono que se va a ver con la base de este tema.
	public string Muestra( int acento )
	{
		if ( acento < 0 || acento >= Acentos.Length ) return Vivos[0];
		return Base == 1 ? Hondos[acento] : Vivos[acento];
	}

	// Cuánto fondo lleva cada fila con la ventana cerrada, en centésimos.
	public int FondoDeFila()
	{
		return OpacidadFilas;
	}

	// Con mucha transparencia, lo que se ve detrás del texto es el mapa. Se mira el peor: blanco detrás del texto
	// claro, negro detrás del oscuro y la menor de las dos opacidades. Si el texto o el nombre no llegan
	// al contraste mínimo, el texto lleva un halo de la base que lo separa del mapa.
	public bool NecesitaHalo()
	{
		string fondo = ColorFondo();
		string mapa = Base == 1 ? "#000000" : "#ffffff";
		int alfa = Math.Min( Fondo, FondoDeFila() );
		int r = Mezcla( Canal( fondo, 0 ), Canal( mapa, 0 ), alfa );
		int g = Mezcla( Canal( fondo, 1 ), Canal( mapa, 1 ), alfa );
		int b = Mezcla( Canal( fondo, 2 ), Canal( mapa, 2 ), alfa );
		float detras = Luminancia( r, g, b );
		float texto = LuminanciaDe( ColorTexto() );
		float nombre = LuminanciaDe( ColorAcento() );
		return Contraste( texto, detras ) < ContrasteTexto || Contraste( nombre, detras ) < ContrasteNombre;
	}

	private static int Mezcla( int arriba, int abajo, int alfa )
	{
		return ( arriba * alfa + abajo * ( 100 - alfa ) + 50 ) / 100;
	}

	// Un canal (0 rojo, 1 verde, 2 azul) de un color #rrggbb.
	public static int Canal( string hex, int canal )
	{
		string h = ( hex ?? "" ).TrimStart( '#' );
		if ( h.Length != 6 || canal < 0 || canal > 2 ) return 0;
		return Digito( h[canal * 2] ) * 16 + Digito( h[canal * 2 + 1] );
	}

	private static int Digito( char c )
	{
		if ( c >= '0' && c <= '9' ) return c - '0';
		if ( c >= 'a' && c <= 'f' ) return c - 'a' + 10;
		if ( c >= 'A' && c <= 'F' ) return c - 'A' + 10;
		return 0;
	}

	// Luminancia relativa (WCAG 2) de un color de 0 a 255 por canal.
	public static float Luminancia( int r, int g, int b )
	{
		return 0.2126f * Lineal( r ) + 0.7152f * Lineal( g ) + 0.0722f * Lineal( b );
	}

	public static float LuminanciaDe( string hex )
	{
		return Luminancia( Canal( hex, 0 ), Canal( hex, 1 ), Canal( hex, 2 ) );
	}

	private static float Lineal( int canal )
	{
		float c = canal / 255f;
		if ( c <= 0.03928f ) return c / 12.92f;
		return MathF.Pow( ( c + 0.055f ) / 1.055f, 2.4f );
	}

	public static float Contraste( float una, float otra )
	{
		float clara = MathF.Max( una, otra );
		float oscura = MathF.Min( una, otra );
		return ( clara + 0.05f ) / ( oscura + 0.05f );
	}

	// Centésimos como número de CSS, sin depender del idioma de la máquina: 76 da «0.76», 100 da «1».
	public static string Alfa( int centesimos )
	{
		int c = centesimos < 0 ? 0 : ( centesimos > 100 ? 100 : centesimos );
		if ( c == 100 ) return "1";
		return "0." + ( c < 10 ? "0" : "" ) + c;
	}

	// El valor de cada ficha para este tema.
	public Dictionary<string, string> Valores()
	{
		Dictionary<string, string> v = new Dictionary<string, string>();
		string[] baseElegida = Base == 1 ? Clara : Oscura;
		for ( int i = 0; i < FichasDeBase.Length; i++ ) v[FichasDeBase[i]] = baseElegida[i];
		v["fondo_abierta"] = "rgba( " + baseElegida[0] + ", " + Alfa( Fondo ) + " )";
		v["fondo_fila"] = "rgba( " + baseElegida[0] + ", " + Alfa( FondoDeFila() ) + " )";
		string acento = ColorAcento();
		v["acento"] = acento;
		v["acento_suave"] = ColorAcentoSuave();
		v["acento_rgb"] = Canal( acento, 0 ) + ", " + Canal( acento, 1 ) + ", " + Canal( acento, 2 );
		v["sobre_acento"] = Base == 1 ? "#ffffff" : "#0d1319";
		v["fuente"] = Fuentes[Fuente];
		v["radio"] = Radio + "px";
		v["radio_interior"] = ( Radio * 3 / 5 ) + "px";
		return v;
	}
}
