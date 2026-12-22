// src/LocalShot.Core/Settings/SettingsStore.cs
using System.Drawing;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LocalShot.Core.Settings;

/// <summary>Читає та записує settings.json.</summary>
public sealed class SettingsStore(string filePath)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,

        // Кирилиця в шаблоні назви й шляхах лишається читабельною. Файл локальний, у HTML не потрапляє.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(), new HexColorConverter() },
    };

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LocalShot", "settings.json");

    public AppSettings Load()
    {
        try
        {
            return (JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(filePath), Options) ?? new()).Normalized();
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return new AppSettings();
        }
        catch (JsonException)
        {
            // Пошкоджений файл зберігається поруч: наступний запис не знищить значення, які можна врятувати.
            File.Copy(filePath, filePath + ".bad", overwrite: true);
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(filePath))!);

        // Запис через тимчасовий файл: збій посередині не лишає обрізаного JSON.
        string temp = filePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(settings, Options));
        File.Move(temp, filePath, overwrite: true);
    }

    private sealed class HexColorConverter : JsonConverter<Color>
    {
        public override Color Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            string? text = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
            return text is { Length: 7 } && text[0] == '#'
                && int.TryParse(text.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int rgb)
                ? Color.FromArgb(255, Color.FromArgb(rgb))
                : throw new JsonException($"Очікувався колір #RRGGBB, отримано '{text}'.");
        }

        public override void Write(Utf8JsonWriter writer, Color value, JsonSerializerOptions options) =>
            writer.WriteStringValue($"#{value.R:X2}{value.G:X2}{value.B:X2}");
    }
}
