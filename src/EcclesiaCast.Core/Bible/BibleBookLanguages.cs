namespace EcclesiaCast.Core.Bible;

/// <summary>
/// The names of the books in the languages of the program besides Spanish
/// (Portuguese of Brazil, English and Italian), as evangelical Bibles write
/// them. Only the interface in those languages uses them: with "es" (or any
/// other code) everything stays as it was, and nothing here is ever saved.
/// </summary>
public static class BibleBookLanguages
{
    private sealed record Entry(string Name, string[] Short);

    private static readonly Dictionary<string, Entry[]> Languages = new()
    {
        ["pt-BR"] = Read(Portuguese),
        ["en"] = Read(English),
        ["it"] = Read(Italian),
    };

    public static bool Has(string? language) => language is not null && Languages.ContainsKey(language);

    /// <summary>What goes between chapter and verse when a reference is written: Italian uses a comma.</summary>
    public static string Separator(string? language) => language == "it" ? "," : ":";

    /// <summary>
    /// The books as the interface of a language shows them. Each still answers
    /// to the names it had (its Bible's and the Spanish ones).
    /// </summary>
    public static IReadOnlyList<BibleBookInfo> Localize(IReadOnlyList<BibleBookInfo> books, string? language)
    {
        if (language is null || !Languages.TryGetValue(language, out var entries))
            return books;

        return books.Select(book =>
        {
            var entry = entries[book.Number - 1];
            var catalog = BibleBookCatalog.FindByNumber(book.Number)!;
            return book with
            {
                Name = entry.Name,
                Aliases = [.. entry.Short, .. book.Aliases, book.Name, .. catalog.Aliases, catalog.Name],
            };
        }).ToList();
    }

    /// <summary>
    /// The book a text names in a language; null when the language has no
    /// names of its own or none fits. Accents decide first («jó» is Job and
    /// «jo» is João), then they are not looked at.
    /// </summary>
    public static BibleBookInfo? Find(string text, string? language)
    {
        if (language is null || !Languages.TryGetValue(language, out var entries))
            return null;

        var index = IndexOf(entries, text, Exact);
        if (index < 0)
            index = IndexOf(entries, text, BibleBookCatalog.Normalize);

        return index < 0 ? null : BibleBookCatalog.FindByNumber(index + 1);
    }

    private static string Exact(string text) =>
        text.Trim().ToLowerInvariant().Replace(" ", string.Empty).Replace(".", string.Empty);

    private static int IndexOf(Entry[] entries, string text, Func<string, string> key)
    {
        var wanted = key(text);
        return wanted.Length == 0
            ? -1
            : Array.FindIndex(entries, e => key(e.Name) == wanted || e.Short.Any(s => key(s) == wanted));
    }

    /// <summary>One book per line: «Name:Short,other short».</summary>
    private static Entry[] Read(string table) =>
        [.. table.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line => line.Split(':'))
            .Select(parts => new Entry(parts[0], parts[1].Split(',')))];

    private const string Portuguese = """
        Gênesis:Gn
        Êxodo:Êx
        Levítico:Lv
        Números:Nm
        Deuteronômio:Dt
        Josué:Js
        Juízes:Jz
        Rute:Rt
        1 Samuel:1Sm
        2 Samuel:2Sm
        1 Reis:1Rs
        2 Reis:2Rs
        1 Crônicas:1Cr
        2 Crônicas:2Cr
        Esdras:Ed
        Neemias:Ne
        Ester:Et
        Jó:Jó
        Salmos:Sl,salmo
        Provérbios:Pv
        Eclesiastes:Ec
        Cânticos:Ct,cantares
        Isaías:Is
        Jeremias:Jr
        Lamentações:Lm
        Ezequiel:Ez
        Daniel:Dn
        Oseias:Os
        Joel:Jl
        Amós:Am
        Obadias:Ob
        Jonas:Jn
        Miqueias:Mq
        Naum:Na
        Habacuque:Hc
        Sofonias:Sf
        Ageu:Ag
        Zacarias:Zc
        Malaquias:Ml
        Mateus:Mt
        Marcos:Mc
        Lucas:Lc
        João:Jo
        Atos:At
        Romanos:Rm
        1 Coríntios:1Co
        2 Coríntios:2Co
        Gálatas:Gl
        Efésios:Ef
        Filipenses:Fp
        Colossenses:Cl
        1 Tessalonicenses:1Ts
        2 Tessalonicenses:2Ts
        1 Timóteo:1Tm
        2 Timóteo:2Tm
        Tito:Tt
        Filemom:Fm
        Hebreus:Hb
        Tiago:Tg
        1 Pedro:1Pe
        2 Pedro:2Pe
        1 João:1Jo
        2 João:2Jo
        3 João:3Jo
        Judas:Jd
        Apocalipse:Ap
        """;

    private const string English = """
        Genesis:Gen
        Exodus:Exod,ex
        Leviticus:Lev
        Numbers:Num
        Deuteronomy:Deut,dt
        Joshua:Josh
        Judges:Judg
        Ruth:Ruth
        1 Samuel:1Sam
        2 Samuel:2Sam
        1 Kings:1Kgs,1ki
        2 Kings:2Kgs,2ki
        1 Chronicles:1Chr,1ch
        2 Chronicles:2Chr,2ch
        Ezra:Ezra,ezr
        Nehemiah:Neh
        Esther:Esth,est
        Job:Job
        Psalms:Ps,psalm,psa
        Proverbs:Prov,pr
        Ecclesiastes:Eccl,ecc
        Song of Songs:Song,song of solomon,sos
        Isaiah:Isa
        Jeremiah:Jer
        Lamentations:Lam
        Ezekiel:Ezek
        Daniel:Dan
        Hosea:Hos
        Joel:Joel
        Amos:Amos
        Obadiah:Obad
        Jonah:Jonah,jon
        Micah:Mic
        Nahum:Nah
        Habakkuk:Hab
        Zephaniah:Zeph
        Haggai:Hag
        Zechariah:Zech
        Malachi:Mal
        Matthew:Matt,mt
        Mark:Mark,mk
        Luke:Luke,lk
        John:John,jn,jhn
        Acts:Acts
        Romans:Rom
        1 Corinthians:1Cor
        2 Corinthians:2Cor
        Galatians:Gal
        Ephesians:Eph
        Philippians:Phil,php
        Colossians:Col
        1 Thessalonians:1Thess
        2 Thessalonians:2Thess
        1 Timothy:1Tim
        2 Timothy:2Tim
        Titus:Titus,tit
        Philemon:Phlm,philem
        Hebrews:Heb
        James:Jas
        1 Peter:1Pet
        2 Peter:2Pet
        1 John:1John,1jn
        2 John:2John,2jn
        3 John:3John,3jn
        Jude:Jude
        Revelation:Rev,revelations
        """;

    private const string Italian = """
        Genesi:Gen
        Esodo:Es
        Levitico:Lv
        Numeri:Nm
        Deuteronomio:Dt
        Giosuè:Gs
        Giudici:Gdc
        Rut:Rt
        1 Samuele:1Sam
        2 Samuele:2Sam
        1 Re:1Re
        2 Re:2Re
        1 Cronache:1Cr
        2 Cronache:2Cr
        Esdra:Esd
        Neemia:Ne
        Ester:Est
        Giobbe:Gb
        Salmi:Sal,salmo
        Proverbi:Pr
        Ecclesiaste:Ec
        Cantico dei Cantici:Ct,cantico
        Isaia:Is
        Geremia:Ger
        Lamentazioni:Lam
        Ezechiele:Ez
        Daniele:Dn
        Osea:Os
        Gioele:Gl
        Amos:Am
        Abdia:Abd
        Giona:Gio
        Michea:Mi
        Naum:Na
        Abacuc:Ab
        Sofonia:Sof
        Aggeo:Ag
        Zaccaria:Zc
        Malachia:Ml
        Matteo:Mt
        Marco:Mc
        Luca:Lc
        Giovanni:Gv,giov
        Atti:At
        Romani:Rm
        1 Corinzi:1Cor
        2 Corinzi:2Cor
        Galati:Gal
        Efesini:Ef
        Filippesi:Fil
        Colossesi:Col
        1 Tessalonicesi:1Ts
        2 Tessalonicesi:2Ts
        1 Timoteo:1Tm
        2 Timoteo:2Tm
        Tito:Tt
        Filemone:Fm
        Ebrei:Eb
        Giacomo:Gc
        1 Pietro:1Pt
        2 Pietro:2Pt
        1 Giovanni:1Gv
        2 Giovanni:2Gv
        3 Giovanni:3Gv
        Giuda:Gd
        Apocalisse:Ap
        """;
}
