global using System.Text;

int checks = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    checks++;
}

const string known = "https://i.imgur.com/example.gif";
var taggedHistory = new GenturyChatHistorial(12);
var sender = taggedHistory.Agregar(0, "Guest", "76561198000000001", known, "14:20");
const string tag = "[wave]VIP[/]";
Check(sender.Prefijo == "" && sender.ColorPrefijo == "", "No prefix by default");
sender.PonerPrefijo(tag, "#bc891a");
Check(sender.Prefijo == tag && sender.ColorPrefijo == "#bc891a", "Keep SUPERUSER formatting and rank ink");
Check(sender.Nombre == "Guest" && sender.Imagen == known &&
    GenturyChatHistorial.Linea(sender, true) == "[14:20] Guest: " + known, "Prefix is separate from the name, clipboard and image");
var later = taggedHistory.Agregar(0, "Guest", sender.SteamId, tag, "14:21");
Check(later.Prefijo == "", "Typing a tag does not set a prefix");
later.PonerPrefijo("Helper", null);
Check(later.Prefijo == "Helper" && later.ColorPrefijo == "" && sender.Prefijo == tag, "Keep the tag from message arrival");
foreach (var (type, id) in new[] { (0, ""), (0, "0"), (1, sender.SteamId), (2, sender.SteamId) })
{
    var untagged = taggedHistory.Agregar(type, "Name", id, "Hello", "14:22");
    untagged.PonerPrefijo(tag, "#bc891a");
    Check(untagged.Prefijo == "" && untagged.ColorPrefijo == "", "No prefix on notices, server or unknown sender");
}
foreach (var source in new[] { null, "", "  ", new string('a', 1025) })
{
    var blank = taggedHistory.Agregar(0, "Name", sender.SteamId, "Hello", "14:23");
    blank.PonerPrefijo(source, "#bc891a");
    Check(blank.Prefijo == "" && blank.ColorPrefijo == "", "Skip empty or oversized public tags");
}
Check(GenturyChatEnlaces.Primero("https://user@example.org/path") == "", "Credentials aren't clickable");
Check(GenturyChatEnlaces.Primero("https://example.org:8443/a%20b") == "https://example.org:8443/a%20b", "Port and escaped space");
foreach (var bad in new[] { "https://@example.org/gif", "https://example.org:/a", "https://example.org/a%2",
    "https://example.org/%", "https://example.org/path\\foo", "https://example.org/\u2066path", "https://example.org/a b" })
    Check(!GenturyChatEnlaces.Abrible(bad), "Reject malformed address " + bad);
Check(GenturyChatEnlaces.Primero("http://example.org/a_(b).") == "http://example.org/a_(b)", "Balanced parentheses");
const string mixed = "Mirá <https://example.org?a=2#id> y HTTPS://i.imgur.com/AbC.GIF?x=2!";
var parts = GenturyChatEnlaces.Partir(mixed);
Check(parts.Where(t => t.EsEnlace).Select(t => t.Texto).SequenceEqual(
    new[] { "https://example.org?a=2#id", "HTTPS://i.imgur.com/AbC.GIF?x=2" }), "Individual links");
Check(string.Concat(parts.Select(t => t.Texto)) == mixed, "Original copy text");
foreach (var invalid in new[] { "file:///test", "javascript:alert(1)", "https:///a.jpg", "http://localhost",
    "http://192.168.0.1", "https://a.example\\@b.example", "https://a.example\u202e/path",
    "https://a.example:99999/path", "https://bad..org", "https://a.example/%xx" })
    Check(GenturyChatEnlaces.Primero(invalid) == "", "Invalid link " + invalid);
foreach (var page in new[] { "https://imgur.com/gallery/abc", "https://tenor.com/view/abc", "https://giphy.com/gifs/abc" })
    Check(GenturyChatEnlaces.Primero(page) == page && GenturyChatImagenes.Primera(page) == "", "Page " + page);
const string external = "https://images.example.org/pic.JPG?size=200#photo";
var prefs = new GenturyChatPreferencias();
const string tenor = "https://tenor.com/view/cat-looking-eyes-emoji-let%27s-take-a-look-gif-16800462008013598153";
const string gif = "https://media1.tenor.com/m/6Sc7LwIYrckAAAAC/cat-looking.gif";
Check(GenturyChatImagenes.Primera("Look! " + tenor) == tenor, "Tenor page keeps the original link and %27");
Check(GenturyChatImagenes.Automatica(tenor), "Tenor with known-source previews enabled");
Check(!GenturyChatImagenes.Valida(tenor), "HTML isn't a direct image");
string Meta(string url) => $"<meta class=\"dynamic\" property=\"og:image\" content=\"{url}\">";
const string klipy = "https://klipy.com/gifs/hishi-akebono-beko-pegasus";
const string klipyGif = "https://static.klipy.com/ii/4493325008d34b7bf8cd6813cd5c1619/20/1a/nGoVX9UiiID3GQo8.gif";
Check(GenturyChatImagenes.Primera(klipy + "?ref=share") == klipy + "?ref=share", "Klipy page keeps its query");
Check(GenturyChatImagenes.GifKlipy(Meta(klipyGif)) == klipyGif, "Klipy metadata");
Check(GenturyChatImagenes.GifKlipy(Meta(gif)) == "" && GenturyChatImagenes.GifTenor(Meta(klipyGif)) == "", "Media never cross providers");
Check(GenturyChatImagenes.Automatica(klipyGif) && GenturyChatImagenes.Automatica(klipy), "Known Klipy links");
Check(!GenturyChatImagenes.Automatica("https://static.klipy.com/random.gif"), "No guessed CDN paths");
foreach (var page in new[] { "https://klipy.com.fake.org/gifs/test", "https://klipy.com/gifs/../../test", "http://klipy.com/gifs/test", "https://klipy.com/gifs/a%2Fb", "https://klipy.com/explore/gifs" })
    Check(!GenturyChatImagenes.EsPaginaKlipy(page), "Unsupported Klipy page " + page);
foreach (var url in new[] { "https://static.klipy.com.host.net/ii/x.gif", "https://static.klipy.com/ii/../x.gif", "https://static.klipy.com/ii/x.mp4", "https://klipy.com/gifs/a.gif", "http://static.klipy.com/ii/x.gif" })
    Check(GenturyChatImagenes.GifKlipy(Meta(url)) == "", "Reject Klipy media " + url);
var catalog = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../Assets/gentury_chat/klipy.txt"));
Check(GenturyChatImagenes.BuscarKlipy(klipy + "/?ref=share", catalog) == klipyGif, "Reported Klipy page resolves to original GIF");
Check(GenturyChatImagenes.BuscarKlipy(klipy + "-2", catalog) == "", "Never guess a Klipy CDN URL");
Check(GenturyChatImagenes.BuscarKlipy(klipy, klipy + " " + gif) == "", "Catalog entries must be Klipy media");
Check(GenturyChatImagenes.GifTenor(Meta(gif)) == gif, "Tenor og:image from the reported page");
const string cdn = "https://media.tenor.com/6Sc7LwIYrckAAAAC/tenor.gif";
Check(GenturyChatImagenes.MedioDePaginaTenor(tenor) == cdn, "Tenor direct media without Http");
Check(GenturyChatImagenes.MedioDePaginaTenor(tenor + "/?ref=test#share") == cdn, "Only use the path ID");
Check(GenturyChatImagenes.MedioDePaginaTenor("https://tenor.com/view/test-18446744073709551615") ==
    "https://media.tenor.com/__________8AAAAC/tenor.gif", "Unsigned ID and URL-safe encoding");
Check(GenturyChatImagenes.MedioDePaginaTenor("https://tenor.com/view/test-18446744073709551616") == "", "Overflow");
Check(GenturyChatImagenes.MedioDePaginaTenor("https://tenor.com/view/test-1234") == "", "Unknown legacy mapping");
Check(GenturyChatImagenes.MedioDePaginaTenor(gif) == "", "Never reinterpret direct media as page IDs");
Check(GenturyChatImagenes.GifTenor($"<META content='{gif}?a=1&amp;b=2' property='og:image'>") == gif + "?a=1&b=2", "Attribute order and escaping");
foreach (var unsafeUrl in new[] { "https://media1.tenor.com.other.org/id.gif", "https://media1.tenor.com@other.org/id.gif",
    "https://media1.tenor.com:443/id.gif", "http://media.tenor.com/id.gif", "https://tenor.com/view/test-234",
    "https://media.tenor.com/id.mp4", "https://other.org/id.gif", "file:///test.gif", "//media.tenor.com/foo.gif" })
    Check(GenturyChatImagenes.GifTenor(Meta(unsafeUrl)) == "", "Untrusted metadata " + unsafeUrl);
foreach (var page in new[] { "https://tenor.com/search/abc-123", "https://tenor.com/view/../other-123",
    "https://tenor.com.other.org/view/abc-123", "https://tenor.com/view/a%2Fb-123",
    "http://tenor.com/view/abc-123", "https://tenor.com/view/abc" })
    Check(!GenturyChatImagenes.Admite(page), "Not a Tenor GIF page " + page);
Check(GenturyChatImagenes.GifTenor("<img src='" + gif + "'>") == "", "No arbitrary page scraping");
foreach (var image in new[] { known, gif, "https://media.tenor.com/cat.gif", "https://media.giphy.com/media/id/giphy.webp",
    "https://i.giphy.com/id.JPG?x=1", "https://media4.giphy.com/media/id/giphy.gif" })
    Check(GenturyChatImagenes.AdmiteReintento(image), "Direct image retry " + image);
foreach (var url in new[] { external, tenor, "https://media4.giphy.com.fake.site/file.gif", "http://i.imgur.com/id.jpg" })
    Check(!GenturyChatImagenes.AdmiteReintento(url), "No retry " + url);
Check(GenturyChatImagenes.Formato("GIF89a......"u8.ToArray()) == ".gif", "GIF bytes");
Check(GenturyChatImagenes.Formato("RIFF....WEBP"u8.ToArray()) == ".webp", "WebP bytes");
Check(GenturyChatImagenes.Formato([137,80,78,71,13,10,26,10,0,0,0,0]) == ".png", "PNG bytes");
Check(GenturyChatImagenes.Formato([255,216,255,224,0,0,0,0,0,0,0,0]) == ".jpg", "JPEG bytes");
Check(GenturyChatImagenes.Formato("<html>error</html>"u8.ToArray()) == "", "HTML isn't an image");
var payload = new byte[65537];
Check((await GenturyChatImagenes.Leer(new MemoryStream(payload), payload.Length, default)).Length == payload.Length, "Multiple blocks");
Check(await GenturyChatImagenes.Leer(new MemoryStream(payload), payload.Length-1, default) == null, "Download bound");
try {
    await GenturyChatImagenes.Leer(new MemoryStream(payload), payload.Length, new CancellationToken(true));
    Check(false, "Expected cancellation");
} catch (OperationCanceledException) { Check(true, "Cancelled"); }
var history = new GenturyChatHistorial(50);
var shared = history.Agregar(0, "Guest", "123", tenor, "14:19");
Check(shared.Imagen == tenor && shared.Automatica(prefs), "Page preview");
Check(!shared.Automatica(new GenturyChatPreferencias { ImagenesSolas = false }), "Tenor manual mode");
Check(!shared.Automatica(new GenturyChatPreferencias { Imagenes = false }), "Tenor disabled");
shared.ImagenEstado = 3;
Check(GenturyChatReglas.EnlaceEscondido(shared, true, true) == "", "Failed Tenor page restores original URL");
shared.ImagenEstado = 4;
Check(GenturyChatReglas.EnlaceEscondido(shared, false, false) == tenor, "Removed Tenor image stays removed");
var first = history.Agregar(0, "Guest", "123", known, "14:20");
var second = history.Agregar(0, "Guest", "123", known, "14:20");
Check(first.Imagen == known && second.Imagen == known, "Consecutive images");
Check(first.ImagenNumero == 0 && first.Automatica(prefs), "No server ID required");
Check(GenturyChatReglas.EnlaceEscondido(first, true, first.Automatica(prefs)) == known, "Auto preview");
Check(history.SinNumero("123", known, 0) == first, "First moderation ID");
first.ImagenNumero = 1;
Check(history.SinNumero("123", known, 0) == second, "Repeated URL");
Check(history.PorImagen(1) == first, "Moderation targets one message");
var other = history.Agregar(0, "Guest", "456", "https://example.org and " + external, "14:20");
Check(other.Imagen == external && !other.Automatica(prefs), "Other sites require a click");
Check(GenturyChatReglas.EnlaceEscondido(other, true, false) == "", "URL before manual load");
other.ImagenPedida = true;
Check(GenturyChatReglas.EnlaceEscondido(other, true, false) == external, "Manual preview");
other.ImagenEstado = 3;
Check(GenturyChatReglas.EnlaceEscondido(other, true, false) == "", "Failed download restores URL");
prefs.Imagenes = false;
Check(!second.Automatica(prefs) && second.Imagen == known, "Local opt-out keeps the link");
Check(history.Agregar(1, "", "", known, "").Imagen == "", "No preview for notices");
foreach (string format in new[] { "png", "jpg", "jpeg", "webp", "gif" })
    Check(GenturyChatImagenes.Valida("https://pictures.example.com/file." + format), format);
foreach (string url in new[] { "http://i.imgur.com/a.jpg", "https://127.0.0.1/a.jpg",
    "https://device.local/a.png", "https://example.org/a.svg", "https://i.imgur.com@other.org/a.png",
    "https://i.imgur.com:443/a.png", "https://i.imgur.com/bad\\path.gif", "https://host/file.jpg" })
    Check(!GenturyChatImagenes.Valida(url), url);
Check(!GenturyChatImagenes.Automatica("https://i.imgur.com.example.org/file.png"), "Exact host");
Check(GenturyChatImagenes.MotivoCarga(false, 1, 1, 4096) == "error", "Placeholder isn't proof of an empty HTTP response");
Check(GenturyChatImagenes.MotivoCarga(false, 1, 4097, 4096) == "grande", "Size limit takes priority over retry");
Check(GenturyChatImagenes.MotivoCarga(false, 4096, 2, 4096) == "", "Valid decoded texture");
Check(GenturyChatImagenes.MotivoCarga(false, 4097, 400, GenturyChatImagenes.MaxLado) == "grande", "Dimension limit");
Check(!GenturyChatReglas.DebeSuprimir(true, false, false, true, true, true), "Host does not suppress multiplayer chat");
Check(GenturyChatPreferencias.Leer("tema_fondo=40").Tema.FondoDeFila() == 32, "Legacy opacity");
var saved = GenturyChatPreferencias.Leer("tema_radio=22\ntema_filas=0\nimagen_alto=500\nsegundos=0\nhistorial=300\nimagenes_solas=0\nreemplazar=0");
Check(saved.Tema.Radio == 20 && saved.ImagenAlto == 240, "Clamp preferences");
Check(!saved.Reemplazar && !saved.ImagenesSolas && saved.Segundos == 0, "Personal controls");
Check(saved.Tema.Valores()["radio"] == "20px" && saved.Tema.FondoDeFila() == 0, "Style values");
Check(GenturyChatPreferencias.Leer(saved.Escribir()).Escribir() == saved.Escribir(), "Preferences round trip");
Check(saved.Tema.Copia().Igual(saved.Tema), "Theme copy");
saved.AparienciaDeFabrica();
Check(saved.Tema.Igual(new GenturyChatTema()) && saved.Historial == 300 && !saved.ImagenesSolas, "Reset appearance only");
Check(GenturyChatTextosEn.Tabla.Keys.ToHashSet().SetEquals(GenturyChatTextosEs.Tabla.Keys), "Translation keys");
var custom = new GenturyChatTema { Fondo = 70, Base = 1, Radio = 4, OpacidadFilas = 35 };
var copy = custom.Copia();
copy.Base = 0;
Check(custom.Firma() != copy.Firma() && copy.Fondo == 70 && copy.FondoDeFila() == 35 && copy.Radio == 4, "Color mode preserves customization");
foreach (var id in GenturyChatTema.Ids)
{
    var preset = GenturyChatTema.Armado(id);
    Check(preset.Cual() == GenturyChatTema.Indice(id), id);
}
Console.WriteLine($"{checks} checks passed");

// A fixed clock simulates back-to-back messages.
static class RealTime
{
    public const float Now = 1f;
}
