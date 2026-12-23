using System.Text;

namespace EcclesiaCast.Core.Spelling;

/// <summary>
/// The church's own word list, <c>diccionario.lex</c> next to the library: the
/// same file, in the same place and with the same words to begin with as the
/// WPF program's (<c>SpellChecking</c>), so a word added in one is known in the
/// other. One word per line, in UTF-8 with its mark at the start.
/// </summary>
public sealed class ChurchDictionary(string dataFolder)
{
    public const string FileName = "diccionario.lex";

    public string Path { get; } = System.IO.Path.Combine(dataFolder, FileName);

    /// <summary>Every word of the file, which is made with <see cref="SeedWords"/> the first time.</summary>
    public IReadOnlyList<string> Read() => Words(ReadText(out _));

    /// <summary>Writes a word at the end of the file, on a line of its own.</summary>
    public void Add(string word)
    {
        word = word.Trim();
        if (word.Length == 0)
            return;

        var text = ReadText(out var encoding);
        if (Words(text).Contains(word, StringComparer.Ordinal))
            return;

        // Whoever edited it by hand may have left the last line without its end,
        // or saved it as «Unicode», which WPF reads too: in UTF-8 over that, the
        // word would be lost. The mark is only written when the file is empty.
        var before = text.Length == 0 || text[^1] == '\n' ? string.Empty : Environment.NewLine;
        File.AppendAllText(Path, before + word + Environment.NewLine, encoding);
    }

    // «#LID 11274» is how a .lex says its language: not a word.
    private static List<string> Words(string text) => text.Split('\n', '\r')
        .Select(line => line.Trim())
        .Where(line => line.Length > 0 && line[0] != '#')
        .ToList();

    /// <summary>The whole file, also while another program has it open to write in it.</summary>
    private string ReadText(out Encoding encoding)
    {
        EnsureCreated();
        using var file = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(file, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var text = reader.ReadToEnd();
        encoding = reader.CurrentEncoding;
        return text;
    }

    private void EnsureCreated()
    {
        if (File.Exists(Path))
            return;

        Directory.CreateDirectory(dataFolder);
        File.WriteAllLines(Path, SeedWords, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    /// <summary>
    /// Words a general dictionary marks and a church writes every week. The
    /// WPF program has this same list (a test compares them).
    /// </summary>
    public static readonly IReadOnlyList<string> SeedWords =
    [
        "Jehová", "Yahvé", "Jesucristo", "Emanuel", "Mesías", "Abba",
        "Getsemaní", "Gólgota", "Betel", "Belén", "Nazaret", "Galilea", "Judea",
        "Sion", "Jerusalén", "Efrata", "Edén", "Sinaí", "Horeb", "Canaán",
        "Génesis", "Éxodo", "Levítico", "Deuteronomio", "Josué", "Jueces",
        "Samuel", "Reyes", "Crónicas", "Esdras", "Nehemías", "Ester",
        "Salmos", "Proverbios", "Eclesiastés", "Cantares", "Isaías", "Jeremías",
        "Lamentaciones", "Ezequiel", "Daniel", "Oseas", "Joel", "Amós",
        "Abdías", "Jonás", "Miqueas", "Nahúm", "Habacuc", "Sofonías",
        "Hageo", "Zacarías", "Malaquías", "Mateo", "Marcos", "Lucas", "Juan",
        "Hechos", "Romanos", "Corintios", "Gálatas", "Efesios", "Filipenses",
        "Colosenses", "Tesalonicenses", "Timoteo", "Tito", "Filemón",
        "Hebreos", "Santiago", "Pedro", "Judas", "Apocalipsis",
        "Abraham", "Isaac", "Jacob", "Moisés", "Aarón", "David", "Salomón",
        "Elías", "Eliseo", "Ezequías", "Josías", "María", "José", "Pablo",
        "Bernabé", "Timoteo", "Esteban", "Felipe", "Matías", "Tomás",
        "aleluya", "amén", "hosanna", "aleluyas",
        "Espíritu", "Trinidad", "Pentecostés", "Cuaresma", "Adviento",
        "Eucaristía", "diácono", "presbítero", "pastoral", "misionero",
        "discipulado", "alabanza", "adoración", "santidad", "redención",
        "expiación", "resurrección", "encarnación", "consagración",
        "arrepentimiento", "intercesión", "unción", "avivamiento",
        "primicias", "diezmo", "ofrenda", "congregación", "hermandad",
    ];
}
