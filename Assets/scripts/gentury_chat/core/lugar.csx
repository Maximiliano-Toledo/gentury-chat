// gentury-chat: dónde va la ventana y cuánto mide. Todo en píxeles de diseño (los de la hoja de estilos) y sin
// paneles: entra la pantalla y sale un rectángulo que siempre queda adentro.
// Se guarda la esquina de la que cuelga (la de la mitad de la pantalla donde está) y la distancia a ella, como
// proporción de la pantalla: la lista crece hacia el otro lado y la manija para agrandar va en la esquina opuesta.
public sealed class GenturyChatMarco
{
	public float X;
	public float Y;
	public float Ancho;
	public float Alto;

	public GenturyChatMarco( float x, float y, float ancho, float alto )
	{
		X = x;
		Y = y;
		Ancho = ancho;
		Alto = alto;
	}

	public string Ver()
	{
		return (int)MathF.Round( X ) + " " + (int)MathF.Round( Y ) + " " + (int)MathF.Round( Ancho ) + " " + (int)MathF.Round( Alto );
	}
}

public static class GenturyChatLugar
{
	// Los números guardados son cienmilésimas de la pantalla.
	public const int Unidad = 100000;
	public const float Margen = 8f;
	public const float AnchoDeFabrica = 600f;
	public const float AltoDeFabrica = 446f;
	// Entran la caja con sus botones y unas cuatro filas, también con letra grande.
	public const float AnchoMinimo = 340f;
	public const float AltoMinimo = 256f;
	// La ventana nunca tapa la pantalla entera.
	public const float ParteMaxima = 0.9f;
	// Lo que la ventana ocupa a lo alto fuera de la lista: bordes, relleno, cabecera, pie y separaciones.
	public const float FueraDeLaLista = 106f;
	// Tope de alto de una imagen con la lista de fábrica.
	public const float TopeDeImagenes = 240f;
	private const float CostadoDeFabrica = 64f;
	private const float BordeDeFabrica = 0.2f;
	// Del borde de abajo de la ventana hasta arriba de la caja: borde, relleno, pie y una separación.
	private const float HastaLaCaja = 57f;

	public static bool EsArriba( int esquina )
	{
		return esquina == 1 || esquina == 3;
	}

	public static bool EsDerecha( int esquina )
	{
		return esquina >= 2;
	}

	private static float Entre( float valor, float minimo, float maximo )
	{
		if ( valor > maximo ) valor = maximo;
		if ( valor < minimo ) valor = minimo;
		return valor;
	}

	// El medido, entre el mínimo y el máximo de esa pantalla. Si la pantalla no llega al mínimo, gana la pantalla.
	private static float Medida( float valor, float minimo, float pantalla )
	{
		float maximo = pantalla * ParteMaxima;
		if ( minimo > maximo ) minimo = maximo;
		return Entre( valor, minimo, maximo );
	}

	private static GenturyChatMarco Adentro( float x, float y, float ancho, float alto, float pantallaAncho, float pantallaAlto )
	{
		return new GenturyChatMarco( Entre( x, Margen, MathF.Max( Margen, pantallaAncho - Margen - ancho ) ),
			Entre( y, Margen, MathF.Max( Margen, pantallaAlto - Margen - alto ) ), ancho, alto );
	}

	// El rectángulo de la ventana con esas preferencias en esa pantalla.
	public static GenturyChatMarco Marco( GenturyChatPreferencias p, float pantallaAncho, float pantallaAlto )
	{
		float ancho = Medida( p.Ancho < 0 ? AnchoDeFabrica : pantallaAncho * p.Ancho / Unidad, AnchoMinimo, pantallaAncho );
		float alto = Medida( p.Alto < 0 ? AltoDeFabrica : pantallaAlto * p.Alto / Unidad, AltoMinimo, pantallaAlto );
		float costado = p.LugarX < 0 ? CostadoDeFabrica : pantallaAncho * p.LugarX / Unidad;
		float borde = p.LugarY < 0 ? pantallaAlto * BordeDeFabrica : pantallaAlto * p.LugarY / Unidad;
		float x = EsDerecha( p.Posicion ) ? pantallaAncho - costado - ancho : costado;
		float y = EsArriba( p.Posicion ) ? borde : pantallaAlto - borde - alto;
		return Adentro( x, y, ancho, alto, pantallaAncho, pantallaAlto );
	}

	public static GenturyChatMarco Mover( GenturyChatMarco inicio, float dx, float dy, float pantallaAncho, float pantallaAlto )
	{
		return Adentro( inicio.X + dx, inicio.Y + dy, inicio.Ancho, inicio.Alto, pantallaAncho, pantallaAlto );
	}

	// Tirar de la esquina opuesta a la anclada, que no se mueve.
	public static GenturyChatMarco Agrandar( GenturyChatMarco inicio, int esquina, float dx, float dy, float pantallaAncho, float pantallaAlto )
	{
		bool derecha = EsDerecha( esquina );
		bool arriba = EsArriba( esquina );
		float derechaFija = inicio.X + inicio.Ancho;
		float abajoFijo = inicio.Y + inicio.Alto;
		float lugarAncho = derecha ? derechaFija - Margen : pantallaAncho - Margen - inicio.X;
		float lugarAlto = arriba ? pantallaAlto - Margen - inicio.Y : abajoFijo - Margen;
		float ancho = MathF.Min( Medida( inicio.Ancho + ( derecha ? -dx : dx ), AnchoMinimo, pantallaAncho ), lugarAncho );
		float alto = MathF.Min( Medida( inicio.Alto + ( arriba ? dy : -dy ), AltoMinimo, pantallaAlto ), lugarAlto );
		return new GenturyChatMarco( derecha ? derechaFija - ancho : inicio.X, arriba ? inicio.Y : abajoFijo - alto, ancho, alto );
	}

	// La esquina de la mitad donde está el centro de la ventana.
	public static int Esquina( GenturyChatMarco m, float pantallaAncho, float pantallaAlto )
	{
		int esquina = m.X + m.Ancho / 2f > pantallaAncho / 2f ? 2 : 0;
		if ( m.Y + m.Alto / 2f < pantallaAlto / 2f ) esquina++;
		return esquina;
	}

	private static int Parte( float valor, float pantalla )
	{
		return (int)MathF.Round( Entre( valor / pantalla, 0f, 1f ) * Unidad );
	}

	// Deja el lugar en las preferencias, y el tamaño solo si el jugador lo cambió.
	public static void Guardar( GenturyChatPreferencias p, GenturyChatMarco m, bool tamano, float pantallaAncho, float pantallaAlto )
	{
		if ( pantallaAncho < 1f || pantallaAlto < 1f ) return;
		p.Posicion = Esquina( m, pantallaAncho, pantallaAlto );
		p.LugarX = Parte( EsDerecha( p.Posicion ) ? pantallaAncho - m.X - m.Ancho : m.X, pantallaAncho );
		p.LugarY = Parte( EsArriba( p.Posicion ) ? m.Y : pantallaAlto - m.Y - m.Alto, pantallaAlto );
		if ( !tamano ) return;
		p.Ancho = Parte( m.Ancho, pantallaAncho );
		p.Alto = Parte( m.Alto, pantallaAlto );
	}

	public static void DeFabrica( GenturyChatPreferencias p )
	{
		p.Posicion = 0;
		p.LugarX = -1;
		p.LugarY = -1;
		p.Ancho = -1;
		p.Alto = -1;
	}

	// Un panel que acompaña a la ventana (emojis, ajustes): al costado que da al centro, alineado con el borde
	// anclado. Si ahí no entra, encima de la ventana y sin tapar la caja. Siempre entero en la pantalla.
	public static GenturyChatMarco Costado( GenturyChatMarco v, int esquina, float ancho, float alto, float pantallaAncho, float pantallaAlto )
	{
		alto = MathF.Min( alto, pantallaAlto - 2f * Margen );
		ancho = MathF.Min( ancho, pantallaAncho - 2f * Margen );
		bool derecha = EsDerecha( esquina );
		float x = derecha ? v.X - Margen - ancho : v.X + v.Ancho + Margen;
		float y = EsArriba( esquina ) ? v.Y : v.Y + v.Alto - alto;
		if ( x < Margen || x + ancho > pantallaAncho - Margen )
		{
			x = derecha ? v.X : v.X + v.Ancho - ancho;
			y = v.Y + v.Alto - HastaLaCaja - alto;
		}
		return Adentro( x, y, ancho, alto, pantallaAncho, pantallaAlto );
	}

	// El alto que puede ocupar una imagen: 240 con la lista de fábrica, y menos en una más baja, para que siempre
	// quede lugar para el texto.
	public static float TopeDeImagen( float altoDeLaVentana )
	{
		return Entre( altoDeLaVentana - FueraDeLaLista - 100f, 48f, TopeDeImagenes );
	}
}
