global using System.Text;

int checks = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    checks++;
}

const string known = "https://i.imgur.com/example.gif";
var taggedHistory = new GenturyChatHistory(12);
var sender = taggedHistory.AddMessage(0, "Guest", "76561198000000001", known, "14:20");
const string tag = "[wave]VIP[/]";
Check(sender.Prefix == "" && sender.PrefixColor == "", "No prefix by default");
sender.SetPrefix(tag, "#bc891a");
Check(sender.Prefix == tag && sender.PrefixColor == "#bc891a", "Keep SUPERUSER formatting and rank ink");
Check(sender.Name == "Guest" && sender.ImageUrl == known &&
    GenturyChatHistory.Line(sender, true) == "[14:20] Guest: " + known, "Prefix is separate from the name, clipboard and image");
var later = taggedHistory.AddMessage(0, "Guest", sender.SteamId, tag, "14:21");
Check(later.Prefix == "", "Typing a tag does not set a prefix");
later.SetPrefix("Helper", null);
Check(later.Prefix == "Helper" && later.PrefixColor == "" && sender.Prefix == tag, "Keep the tag from message arrival");
foreach (var (type, id) in new[] { (0, ""), (0, "0"), (1, sender.SteamId), (2, sender.SteamId) })
{
    var untagged = taggedHistory.AddMessage(type, "Name", id, "Hello", "14:22");
    untagged.SetPrefix(tag, "#bc891a");
    Check(untagged.Prefix == "" && untagged.PrefixColor == "", "No prefix on notices, server or unknown sender");
}
foreach (var source in new[] { null, "", "  ", new string('a', 1025) })
{
    var blank = taggedHistory.AddMessage(0, "Name", sender.SteamId, "Hello", "14:23");
    blank.SetPrefix(source, "#bc891a");
    Check(blank.Prefix == "" && blank.PrefixColor == "", "Skip empty or oversized public tags");
}
Check(GenturyChatLinks.First("https://user@example.org/path") == "", "Credentials aren't clickable");
Check(GenturyChatLinks.First("https://example.org:8443/a%20b") == "https://example.org:8443/a%20b", "Port and escaped space");
foreach (var bad in new[] { "https://@example.org/gif", "https://example.org:/a", "https://example.org/a%2",
    "https://example.org/%", "https://example.org/path\\foo", "https://example.org/\u2066path", "https://example.org/a b" })
    Check(!GenturyChatLinks.CanOpen(bad), "Reject malformed address " + bad);
Check(GenturyChatLinks.First("http://example.org/a_(b).") == "http://example.org/a_(b)", "Balanced parentheses");
const string mixed = "Look <https://example.org?a=2#id> and HTTPS://i.imgur.com/AbC.GIF?x=2!";
var parts = GenturyChatLinks.Split(mixed);
Check(parts.Where(t => t.IsLink).Select(t => t.Text).SequenceEqual(
    new[] { "https://example.org?a=2#id", "HTTPS://i.imgur.com/AbC.GIF?x=2" }), "Individual links");
Check(string.Concat(parts.Select(t => t.Text)) == mixed, "Original copy text");
foreach (var invalid in new[] { "file:///test", "javascript:alert(1)", "https:///a.jpg", "http://localhost",
    "http://192.168.0.1", "https://a.example\\@b.example", "https://a.example\u202e/path",
    "https://a.example:99999/path", "https://bad..org", "https://a.example/%xx" })
    Check(GenturyChatLinks.First(invalid) == "", "Invalid link " + invalid);
foreach (var page in new[] { "https://imgur.com/gallery/abc", "https://tenor.com/view/abc", "https://giphy.com/gifs/abc" })
    Check(GenturyChatLinks.First(page) == page && GenturyChatImages.First(page) == "", "Page " + page);
const string external = "https://images.example.org/pic.JPG?size=200#photo";
var prefs = new GenturyChatPreferences();
const string tenor = "https://tenor.com/view/cat-looking-eyes-emoji-let%27s-take-a-look-gif-16800462008013598153";
const string gif = "https://media1.tenor.com/m/6Sc7LwIYrckAAAAC/cat-looking.gif";
Check(GenturyChatImages.First("Look! " + tenor) == tenor, "Tenor page keeps the original link and %27");
Check(GenturyChatImages.ShouldAutoLoad(tenor), "Tenor with known-source previews enabled");
Check(!GenturyChatImages.IsDirectImage(tenor), "HTML isn't a direct image");
string Meta(string url) => $"<meta class=\"dynamic\" property=\"og:image\" content=\"{url}\">";
const string klipy = "https://klipy.com/gifs/hishi-akebono-beko-pegasus";
const string klipyGif = "https://static.klipy.com/ii/4493325008d34b7bf8cd6813cd5c1619/20/1a/nGoVX9UiiID3GQo8.gif";
Check(GenturyChatImages.First(klipy + "?ref=share") == klipy + "?ref=share", "Klipy page keeps its query");
Check(GenturyChatImages.KlipyGif(Meta(klipyGif)) == klipyGif, "Klipy metadata");
Check(GenturyChatImages.KlipyGif(Meta(gif)) == "" && GenturyChatImages.TenorGif(Meta(klipyGif)) == "", "Media never cross providers");
Check(GenturyChatImages.ShouldAutoLoad(klipyGif) && GenturyChatImages.ShouldAutoLoad(klipy), "Known Klipy links");
Check(!GenturyChatImages.ShouldAutoLoad("https://static.klipy.com/random.gif"), "No guessed CDN paths");
foreach (var page in new[] { "https://klipy.com.fake.org/gifs/test", "https://klipy.com/gifs/../../test", "http://klipy.com/gifs/test", "https://klipy.com/gifs/a%2Fb", "https://klipy.com/explore/gifs" })
    Check(!GenturyChatImages.IsKlipyPage(page), "Unsupported Klipy page " + page);
foreach (var url in new[] { "https://static.klipy.com.host.net/ii/x.gif", "https://static.klipy.com/ii/../x.gif", "https://static.klipy.com/ii/x.mp4", "https://klipy.com/gifs/a.gif", "http://static.klipy.com/ii/x.gif" })
    Check(GenturyChatImages.KlipyGif(Meta(url)) == "", "Reject Klipy media " + url);
var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../.."));
const string catalogPath = "gentury_chat/klipy.txt";
using var project = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "gentury-chat.sbproj")));
var resources = project.RootElement.GetProperty("Resources").GetString() ?? "";
Check(resources.Split('\n', StringSplitOptions.TrimEntries).Contains(catalogPath), "Ship the Klipy catalog in the Workshop package");
var catalog = File.ReadAllText(Path.Combine(root, "Assets", catalogPath));
Check(GenturyChatImages.FindKlipyGif(klipy + "/?ref=share", catalog) == klipyGif, "Reported Klipy page resolves to original GIF");
Check(GenturyChatImages.FindKlipyGif(klipy + "-2", catalog) == "", "Never guess a Klipy CDN URL");
Check(GenturyChatImages.FindKlipyGif(klipy, klipy + " " + gif) == "", "Catalog entries must be Klipy media");
Check(GenturyChatImages.TenorGif(Meta(gif)) == gif, "Tenor og:image from the reported page");
const string cdn = "https://media.tenor.com/6Sc7LwIYrckAAAAC/tenor.gif";
Check(GenturyChatImages.MediaFromTenorPage(tenor) == cdn, "Tenor direct media without Http");
Check(GenturyChatImages.MediaFromTenorPage(tenor + "/?ref=test#share") == cdn, "Only use the path ID");
Check(GenturyChatImages.MediaFromTenorPage("https://tenor.com/view/test-18446744073709551615") ==
    "https://media.tenor.com/__________8AAAAC/tenor.gif", "Unsigned ID and URL-safe encoding");
Check(GenturyChatImages.MediaFromTenorPage("https://tenor.com/view/test-18446744073709551616") == "", "Overflow");
Check(GenturyChatImages.MediaFromTenorPage("https://tenor.com/view/test-1234") == "", "Unknown legacy mapping");
Check(GenturyChatImages.MediaFromTenorPage(gif) == "", "Never reinterpret direct media as page IDs");
const string legacyTenor = "https://tenor.com/view/stickman-hat-dance-cool-gif-14264981";
Check(GenturyChatImages.TenorMedia(tenor) == cdn, "Modern Tenor IDs skip the page");
Check(GenturyChatImages.TenorMedia(legacyTenor) == legacyTenor + ".gif", "Legacy Tenor IDs use the .gif redirect");
Check(GenturyChatImages.TenorMedia(legacyTenor + "/?ref=share#top") == legacyTenor + ".gif", "Redirect drops the query, fragment and slash");
Check(GenturyChatImages.TenorMedia("https://tenor.com/view/let%27s-go-gif-1234") == "https://tenor.com/view/let%27s-go-gif-1234.gif", "Redirect keeps escaped slugs");
Check(GenturyChatImages.IsDirectImage(legacyTenor + ".gif") && !GenturyChatImages.CanRetry(legacyTenor + ".gif"), "Redirect is a direct GIF request without retries");
foreach (var notPage in new[] { gif, "https://tenor.com/search/abc-123", "http://tenor.com/view/abc-123", "https://other.org/view/abc-123" })
    Check(GenturyChatImages.TenorMedia(notPage) == "", "No Tenor media for " + notPage);
Check(GenturyChatImages.TenorGif($"<META content='{gif}?a=1&amp;b=2' property='og:image'>") == gif + "?a=1&b=2", "Attribute order and escaping");
foreach (var unsafeUrl in new[] { "https://media1.tenor.com.other.org/id.gif", "https://media1.tenor.com@other.org/id.gif",
    "https://media1.tenor.com:443/id.gif", "http://media.tenor.com/id.gif", "https://tenor.com/view/test-234",
    "https://media.tenor.com/id.mp4", "https://other.org/id.gif", "file:///test.gif", "//media.tenor.com/foo.gif" })
    Check(GenturyChatImages.TenorGif(Meta(unsafeUrl)) == "", "Untrusted metadata " + unsafeUrl);
foreach (var page in new[] { "https://tenor.com/search/abc-123", "https://tenor.com/view/../other-123",
    "https://tenor.com.other.org/view/abc-123", "https://tenor.com/view/a%2Fb-123",
    "http://tenor.com/view/abc-123", "https://tenor.com/view/abc" })
    Check(!GenturyChatImages.Supports(page), "Not a Tenor GIF page " + page);
Check(GenturyChatImages.TenorGif("<img src='" + gif + "'>") == "", "No arbitrary page scraping");
foreach (var image in new[] { known, gif, "https://media.tenor.com/cat.gif", "https://media.giphy.com/media/id/giphy.webp",
    "https://i.giphy.com/id.JPG?x=1", "https://media4.giphy.com/media/id/giphy.gif" })
    Check(GenturyChatImages.CanRetry(image), "Direct image retry " + image);
foreach (var url in new[] { external, tenor, "https://media4.giphy.com.fake.site/file.gif", "http://i.imgur.com/id.jpg" })
    Check(!GenturyChatImages.CanRetry(url), "No retry " + url);
Check(GenturyChatImages.DetectFormat("GIF89a......"u8.ToArray()) == ".gif", "GIF bytes");
Check(GenturyChatImages.DetectFormat("RIFF....WEBP"u8.ToArray()) == ".webp", "WebP bytes");
Check(GenturyChatImages.DetectFormat([137,80,78,71,13,10,26,10,0,0,0,0]) == ".png", "PNG bytes");
Check(GenturyChatImages.DetectFormat([255,216,255,224,0,0,0,0,0,0,0,0]) == ".jpg", "JPEG bytes");
Check(GenturyChatImages.DetectFormat("<html>error</html>"u8.ToArray()) == "", "HTML isn't an image");
var payload = new byte[65537];
Check((await GenturyChatImages.Read(new MemoryStream(payload), payload.Length, default)).Length == payload.Length, "Multiple blocks");
Check(await GenturyChatImages.Read(new MemoryStream(payload), payload.Length-1, default) == null, "Download bound");
try {
    await GenturyChatImages.Read(new MemoryStream(payload), payload.Length, new CancellationToken(true));
    Check(false, "Expected cancellation");
} catch (OperationCanceledException) { Check(true, "Cancelled"); }
var history = new GenturyChatHistory(50);
var shared = history.AddMessage(0, "Guest", "123", tenor, "14:19");
Check(shared.ImageUrl == tenor && shared.ShouldAutoLoad(prefs), "Page preview");
Check(!shared.ShouldAutoLoad(new GenturyChatPreferences { AutoLoadImages = false }), "Tenor manual mode");
Check(!shared.ShouldAutoLoad(new GenturyChatPreferences { ShowImages = false }), "Tenor disabled");
shared.ImageState = 3;
Check(GenturyChatRules.HiddenLink(shared, true, true) == "", "Failed Tenor page restores original URL");
shared.ImageState = 4;
Check(GenturyChatRules.HiddenLink(shared, false, false) == tenor, "Removed Tenor image stays removed");
var first = history.AddMessage(0, "Guest", "123", known, "14:20");
var second = history.AddMessage(0, "Guest", "123", known, "14:20");
Check(first.ImageUrl == known && second.ImageUrl == known, "Consecutive images");
Check(first.ImageId == 0 && first.ShouldAutoLoad(prefs), "No server ID required");
Check(GenturyChatRules.HiddenLink(first, true, first.ShouldAutoLoad(prefs)) == known, "Auto preview");
Check(history.WithoutImageId("123", known, 0) == first, "First moderation ID");
first.ImageId = 1;
Check(history.WithoutImageId("123", known, 0) == second, "Repeated URL");
Check(history.ByImageId(1) == first, "Moderation targets one message");
var other = history.AddMessage(0, "Guest", "456", "https://example.org and " + external, "14:20");
Check(other.ImageUrl == external && !other.ShouldAutoLoad(prefs), "Other sites require a click");
Check(GenturyChatRules.HiddenLink(other, true, false) == "", "URL before manual load");
other.ImageRequested = true;
Check(GenturyChatRules.HiddenLink(other, true, false) == external, "Manual preview");
other.ImageState = 3;
Check(GenturyChatRules.HiddenLink(other, true, false) == "", "Failed download restores URL");
prefs.ShowImages = false;
Check(!second.ShouldAutoLoad(prefs) && second.ImageUrl == known, "Local opt-out keeps the link");
Check(history.AddMessage(1, "", "", known, "").ImageUrl == "", "No preview for notices");
foreach (string format in new[] { "png", "jpg", "jpeg", "webp", "gif" })
    Check(GenturyChatImages.IsDirectImage("https://pictures.example.com/file." + format), format);
foreach (string url in new[] { "http://i.imgur.com/a.jpg", "https://127.0.0.1/a.jpg",
    "https://device.local/a.png", "https://example.org/a.svg", "https://i.imgur.com@other.org/a.png",
    "https://i.imgur.com:443/a.png", "https://i.imgur.com/bad\\path.gif", "https://host/file.jpg" })
    Check(!GenturyChatImages.IsDirectImage(url), url);
Check(!GenturyChatImages.ShouldAutoLoad("https://i.imgur.com.example.org/file.png"), "Exact host");
Check(GenturyChatImages.LoadError(false, 1, 1, 4096) == "error", "Placeholder isn't proof of an empty HTTP response");
Check(GenturyChatImages.LoadError(false, 1, 4097, 4096) == "too_large", "Size limit takes priority over retry");
Check(GenturyChatImages.LoadError(false, 4096, 2, 4096) == "", "Valid decoded texture");
Check(GenturyChatImages.LoadError(false, 4097, 400, GenturyChatImages.MaxDimension) == "too_large", "Dimension limit");
Check(!GenturyChatRules.ShouldSuppress(true, false, false, true, true, true), "Host does not suppress multiplayer chat");
Check(GenturyChatPreferences.Read("tema_fondo=40").Theme.EffectiveRowOpacity() == 32, "Legacy opacity");
var saved = GenturyChatPreferences.Read("tema_radio=22\ntema_filas=0\nimagen_alto=500\nsegundos=0\nhistorial=300\nimagenes_solas=0\nreemplazar=0");
Check(saved.Theme.Radius == 20 && saved.ImageHeight == 240, "Clamp preferences");
Check(!saved.ReplaceDefaultChat && !saved.AutoLoadImages && saved.FadeSeconds == 0, "Personal controls");
Check(saved.Theme.Values()["radius"] == "20px" && saved.Theme.EffectiveRowOpacity() == 0, "Style values");
Check(GenturyChatPreferences.Read(saved.Write()).Write() == saved.Write(), "Preferences round trip");
Check(saved.Theme.Copy().Matches(saved.Theme), "Theme copy");
saved.ResetAppearance();
Check(saved.Theme.Matches(new GenturyChatTheme()) && saved.HistoryLimit == 300 && !saved.AutoLoadImages, "Reset appearance only");
Check(GenturyChatEnglish.Entries.Keys.ToHashSet().SetEquals(GenturyChatSpanish.Entries.Keys), "Translation keys");
Check(GenturyChatStrings.Translate("en", "menu_copy") == "Copy message" &&
    GenturyChatStrings.Translate("es", "menu_copy") == "Copiar mensaje", "Localized menu actions");
Check(GenturyChatStrings.Format("es", "image_from", "Alex") == "Imagen de Alex", "Localized image caption");
Check(GenturyChatRules.TranslateNotice("👋 Alex has joined the game", "es") == "👋 Alex entró al servidor" &&
    GenturyChatRules.TranslateNotice("👋 Alex left the game", "es") == "👋 Alex se fue del servidor", "Spanish game notices");
Check(GenturyChatEmojis.ExpandShortcodes(":joy: :risa:") == "😂 😂", "Bilingual emoji aliases");
var legacy = GenturyChatPreferences.Read("idioma=es\nletra=2\nhoras=1\nimagenes=0\nrecientes=😂\ntema_acento=3");
Check(legacy.Language == "es" && legacy.TextSize == 2 && legacy.ShowTimestamps && !legacy.ShowImages &&
    legacy.RecentEmojis == "😂" && legacy.Theme.Accent == 3, "Load preferences saved by previous releases");
Check(legacy.Write().Contains("idioma=es\n") && legacy.Write().Contains("tema_acento=3\n"), "Preserve existing preference keys");
foreach (var key in GenturyChatTheme.Ids.Select(id => "theme_" + id)
    .Concat(GenturyChatTheme.Accents.Select(id => "accent_" + id)))
{
    Check(GenturyChatEnglish.Entries.ContainsKey(key) && GenturyChatSpanish.Entries.ContainsKey(key), "Localized " + key);
}
var custom = new GenturyChatTheme { BackgroundOpacity = 70, Base = 1, Radius = 4, RowOpacity = 35 };
var copy = custom.Copy();
copy.Base = 0;
Check(custom.Signature() != copy.Signature() && copy.BackgroundOpacity == 70 && copy.EffectiveRowOpacity() == 35 && copy.Radius == 4, "Color mode preserves customization");
foreach (var id in GenturyChatTheme.Ids)
{
    var preset = GenturyChatTheme.Preset(id);
    Check(preset.PresetIndex() == GenturyChatTheme.IndexOf(id), id);
    Check(GenturyChatTheme.Tokens.ToHashSet().SetEquals(preset.Values().Keys), "Theme tokens for " + id);
}
Console.WriteLine($"{checks} checks passed");

// A fixed clock simulates back-to-back messages.
static class RealTime
{
    public const float Now = 1f;
}
