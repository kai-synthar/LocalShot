// src/LocalShot.Core/Storage/ScreenshotFileName.cs
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using LocalShot.Core.Settings;

namespace LocalShot.Core.Storage;

/// <summary>Назви файлів знімків за шаблоном користувача, наприклад «LocalShot_{дата}_{час}».</summary>
public static partial class ScreenshotFileName
{
    public const string DefaultTemplate = "LocalShot_{дата}_{час}";

    // Повний шлях у Windows зазвичай обмежений 260 символами, тож для теки й суфікса лишається запас.
    private const int MaxLength = 120;

    // Перелік явний, а не Path.GetInvalidFileNameChars: той на Linux дозволяє майже все.
    private const string InvalidCharacters = "<>:\"/\\|?*";

    /// <summary>Поля шаблону та їхні пояснення для вікна налаштувань.</summary>
    public static readonly IReadOnlyList<(string Token, string Description)> Tokens =
    [
        ("{дата}", "дата: 2026-12-22"),
        ("{час}", "час: 21-01-35"),
        ("{рік}", "рік: 2026"),
        ("{місяць}", "місяць: 12"),
        ("{день}", "день: 22"),
        ("{ширина}", "ширина знімка в пікселях"),
        ("{висота}", "висота знімка в пікселях"),
    ];

    public static string Extension(ImageFileFormat format) => format == ImageFileFormat.Jpg ? ".jpg" : ".png";

    /// <summary>Назва без розширення. Невідоме поле лишається текстом: так помилку видно в прикладі.</summary>
    public static string CreateStem(string? template, DateTime time, Size size)
    {
        string name = Expand(string.IsNullOrWhiteSpace(template) ? DefaultTemplate : template, time, size);
        return name.Length > 0 ? name : Expand(DefaultTemplate, time, size);
    }

    /// <summary>
    /// Вільний шлях у теці. Наявний файл ніколи не затирається: до назви додається _2, _3 і так далі.
    /// Тому шаблон без дати й часу теж безпечний.
    /// </summary>
    public static string CreateUniquePath(
        string folder, string? template, DateTime time, Size size, ImageFileFormat format)
    {
        string stem = CreateStem(template, time, size);
        string path = Path.Combine(folder, stem + Extension(format));
        for (int i = 2; File.Exists(path); i++)
        {
            path = Path.Combine(folder, $"{stem}_{i}{Extension(format)}");
        }

        return path;
    }

    private static string Expand(string template, DateTime time, Size size)
    {
        var name = new StringBuilder(template);
        foreach (var (token, value) in new[]
        {
            ("{дата}", Format(time, "yyyy-MM-dd")),
            ("{час}", Format(time, "HH-mm-ss")),
            ("{рік}", Format(time, "yyyy")),
            ("{місяць}", Format(time, "MM")),
            ("{день}", Format(time, "dd")),
            ("{ширина}", size.Width.ToString(CultureInfo.InvariantCulture)),
            ("{висота}", size.Height.ToString(CultureInfo.InvariantCulture)),
        })
        {
            name.Replace(token, value);
        }

        for (int i = 0; i < name.Length; i++)
        {
            if (char.IsControl(name[i]) || InvalidCharacters.Contains(name[i]))
            {
                name[i] = '_';
            }
        }

        string result = name.ToString();
        if (result.Length > MaxLength)
        {
            result = result[..MaxLength];
        }

        // Крапки й пробіли в кінці Windows мовчки відкидає, тож перевірка збігу назв помилялася б.
        result = result.Trim().TrimEnd('.', ' ');
        return ReservedName().IsMatch(result) ? "_" + result : result;
    }

    private static string Format(DateTime time, string format) => time.ToString(format, CultureInfo.InvariantCulture);

    // Назви пристроїв Windows (CON, NUL, COM1…) не можуть бути іменами файлів навіть із розширенням.
    [GeneratedRegex(@"^(CON|PRN|AUX|NUL|COM\d|LPT\d)(\..*)?$", RegexOptions.IgnoreCase)]
    private static partial Regex ReservedName();
}
