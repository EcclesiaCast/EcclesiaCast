using System.IO.Compression;
using System.Text;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.Core.Tests.Songs;

public class PowerPointSongImporterTests
{
    private const string Namespaces =
        "xmlns:p=\"http://schemas.openxmlformats.org/presentationml/2006/main\" "
        + "xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" "
        + "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" "
        + "xmlns:mc=\"http://schemas.openxmlformats.org/markup-compatibility/2006\"";

    /// <summary>A shape with one paragraph per string; «|» inside one is a line break (Shift+Enter).</summary>
    private static string Shape(string[] paragraphs, string? placeholder = null, long? y = null)
    {
        var xml = new StringBuilder("<p:sp>");
        if (placeholder is not null)
            xml.Append($"<p:nvSpPr><p:nvPr><p:ph type=\"{placeholder}\"/></p:nvPr></p:nvSpPr>");
        if (y is not null)
            xml.Append($"<p:spPr><a:xfrm><a:off x=\"0\" y=\"{y}\"/></a:xfrm></p:spPr>");
        xml.Append("<p:txBody>");
        foreach (var paragraph in paragraphs)
        {
            xml.Append("<a:p>")
                .Append(string.Join("<a:br/>", paragraph.Split('|').Select(t => $"<a:r><a:t>{t}</a:t></a:r>")))
                .Append("</a:p>");
        }

        return xml.Append("</p:txBody></p:sp>").ToString();
    }

    private static string Slide(string shapes, bool hidden = false) =>
        $"<p:sld {Namespaces}{(hidden ? " show=\"0\"" : "")}><p:cSld><p:spTree>{shapes}</p:spTree></p:cSld></p:sld>";

    /// <summary>
    /// A presentation with these slides, in showing order. Their files are
    /// numbered backwards, so reading them by name would get the order wrong.
    /// </summary>
    private static MemoryStream Deck(params string[] slides)
    {
        var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var ids = new StringBuilder();
            var rels = new StringBuilder();
            for (var i = 0; i < slides.Length; i++)
            {
                var file = slides.Length - i;
                ids.Append($"<p:sldId id=\"{256 + i}\" r:id=\"rId{i}\"/>");
                rels.Append($"<Relationship Id=\"rId{i}\" Target=\"slides/slide{file}.xml\"/>");
                Add(zip, $"ppt/slides/slide{file}.xml", slides[i]);
            }

            Add(zip, "ppt/presentation.xml", $"<p:presentation {Namespaces}><p:sldIdLst>{ids}</p:sldIdLst></p:presentation>");
            Add(zip, "ppt/_rels/presentation.xml.rels",
                $"<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">{rels}</Relationships>");
        }

        stream.Position = 0;
        return stream;
    }

    private static void Add(ZipArchive zip, string path, string content)
    {
        using var writer = new StreamWriter(zip.CreateEntry(path).Open());
        writer.Write(content);
    }

    private static Song Read(params string[] slides) =>
        PowerPointSongImporter.FromStream("Canción.pptx", Deck(slides));

    [Fact]
    public void Each_slide_is_one_paragraph_in_showing_order()
    {
        var song = Read(
            Slide(Shape(["Sublime gracia", "del Señor|que a un infeliz salvó"])),
            Slide(Shape(["Su gracia me enseñó"])));

        Assert.Equal(["Sublime gracia\ndel Señor\nque a un infeliz salvó", "Su gracia me enseñó"],
            song.Sections.Select(s => s.Text));
        Assert.Equal(["1", "2"], song.Sections.Select(s => s.Label));
        Assert.Equal([0, 1], song.Sections.Select(s => s.Order));
    }

    [Fact]
    public void Blank_lines_do_not_cut_a_slide_in_two()
    {
        var song = Read(Slide(Shape(["Uno", "", "   ", "Dos"]) + Shape(["Tres"])));

        var section = Assert.Single(song.Sections);
        Assert.Equal("Uno\nDos\nTres", section.Text);
        Assert.Single(LyricsParser.Parse(LyricsParser.ToTaggedText(song.Sections)));
    }

    [Fact]
    public void Slides_without_words_and_hidden_slides_are_left_out()
    {
        var song = Read(
            Slide(""),
            Slide(Shape(["No se muestra"]), hidden: true),
            Slide(Shape(["La única"])));

        Assert.Equal("La única", Assert.Single(song.Sections).Text);
    }

    [Fact]
    public void A_presentation_with_no_words_has_no_paragraphs() =>
        Assert.Empty(Read(Slide(""), Slide("")).Sections);

    [Fact]
    public void Footer_date_and_slide_number_are_not_lyrics()
    {
        var number = "<p:sp><p:txBody><a:p><a:fld type=\"slidenum\"><a:t>7</a:t></a:fld></a:p></p:txBody></p:sp>";
        var song = Read(Slide(
            Shape(["La letra"]) + Shape(["Iglesia"], "ftr") + Shape(["30/11"], "dt") + Shape(["1"], "sldNum") + number));

        Assert.Equal("La letra", Assert.Single(song.Sections).Text);
    }

    [Fact]
    public void Text_boxes_are_read_from_the_top_down_when_they_all_say_where_they_are()
    {
        var song = Read(Slide(Shape(["abajo"], y: 500) + Shape(["arriba"], y: 100)));

        Assert.Equal("arriba\nabajo", Assert.Single(song.Sections).Text);
    }

    [Fact]
    public void Without_positions_the_order_of_the_file_is_kept()
    {
        var song = Read(Slide(Shape(["primero"], "title") + Shape(["segundo"], y: 0)));

        Assert.Equal("primero\nsegundo", Assert.Single(song.Sections).Text);
    }

    [Fact]
    public void Reads_grouped_shapes_and_tables_and_only_one_of_two_alternative_versions()
    {
        var group = $"<p:grpSp>{Shape(["agrupado"])}</p:grpSp>";
        var table = "<p:graphicFrame><a:graphic><a:graphicData><a:tbl><a:tr><a:tc><a:txBody>"
            + "<a:p><a:r><a:t>en tabla</a:t></a:r></a:p></a:txBody></a:tc></a:tr></a:tbl></a:graphicData></a:graphic></p:graphicFrame>";
        var alternative = $"<mc:AlternateContent><mc:Choice>{Shape(["una vez"])}</mc:Choice>"
            + $"<mc:Fallback>{Shape(["una vez"])}</mc:Fallback></mc:AlternateContent>";

        var song = Read(Slide(group + table + alternative));

        Assert.Equal("agrupado\nen tabla\nuna vez", Assert.Single(song.Sections).Text);
    }

    [Fact]
    public void A_tag_line_names_the_slides_from_there_on()
    {
        var song = Read(
            Slide(Shape(["Estrofa"])),
            Slide(Shape(["[Coro]", "Aleluya"])),
            Slide(Shape(["Amén"])),
            Slide(Shape(["[Final]"])),
            Slide(Shape(["Gloria"])));

        Assert.Equal(["1", "Coro", "Coro", "Final"], song.Sections.Select(s => s.Label));
        Assert.Equal(["Estrofa", "Aleluya", "Amén", "Gloria"], song.Sections.Select(s => s.Text));
    }

    [Theory]
    [InlineData("Sublime gracia.pptx", "Sublime gracia", "")]
    [InlineData("Hay libertad - Art Aguilera.ppsx", "Hay libertad", "Art Aguilera")]
    [InlineData("125 - Santo, santo, santo.pptx", "125 - Santo, santo, santo", "")]
    public void The_file_name_is_the_title(string file, string title, string artist)
    {
        var song = PowerPointSongImporter.FromStream(file, Deck(Slide(Shape(["x"]))));

        Assert.Equal(title, song.Title);
        Assert.Equal(artist, song.Artist);
    }

    [Fact]
    public void A_file_that_is_not_a_zip_is_turned_down()
    {
        // A deck with a password, or an old .ppt renamed, is not a ZIP at all.
        var bytes = new MemoryStream([0xD0, 0xCF, 0x11, 0xE0, 1, 2, 3, 4]);

        Assert.Throws<InvalidDataException>(() => PowerPointSongImporter.FromStream("x.pptx", bytes));
    }

    [Fact]
    public void A_zip_that_is_not_a_presentation_is_turned_down()
    {
        var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
            Add(zip, "word/document.xml", "<x/>");
        stream.Position = 0;

        Assert.Throws<InvalidDataException>(() => PowerPointSongImporter.FromStream("x.pptx", stream));
    }

    [Fact]
    public void Broken_xml_is_turned_down() =>
        Assert.Throws<InvalidDataException>(() => Read("<p:sld>"));
}
