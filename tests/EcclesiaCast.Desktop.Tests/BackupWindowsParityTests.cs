using System.Text.RegularExpressions;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// Tanda 28o: what WPF's windows of the copies say and offer
/// (BackupExportWindow, BackupRestoreWindow, BackupConflictsWindow,
/// BackupProgressWindow and BackupDialogService) is what the Mac's say and
/// offer. WPF keeps it in its code-behind (rule 11: not moved), so this reads
/// its files, as <see cref="SongDesignerListParityTests"/> does: a change on
/// one side only fails here.
/// </summary>
public sealed partial class BackupWindowsParityTests
{
    private static readonly string Export = Wpf("Views", "BackupExportWindow.xaml.cs");
    private static readonly string ExportXaml = Wpf("Views", "BackupExportWindow.xaml");
    private static readonly string Restore = Wpf("Views", "BackupRestoreWindow.xaml.cs");
    private static readonly string RestoreXaml = Wpf("Views", "BackupRestoreWindow.xaml");
    private static readonly string Conflicts = Wpf("Views", "BackupConflictsWindow.xaml.cs");
    private static readonly string ConflictsXaml = Wpf("Views", "BackupConflictsWindow.xaml");
    private static readonly string Progress = Wpf("Views", "BackupProgressWindow.xaml.cs");
    private static readonly string ProgressXaml = Wpf("Views", "BackupProgressWindow.xaml");
    private static readonly string Service = Wpf("Services", "BackupDialogService.cs");

    /// <summary>A text of the Mac as WPF writes it in C#: «\n» escaped, «{0}» as WPF's own expression.</summary>
    private static string InCode(string text, params string[] holes)
    {
        var code = text.Replace("\r\n", "\n").Replace("\n", "\\n");
        for (var i = 0; i < holes.Length; i++)
            code = code.Replace("{" + i + "}", "{" + holes[i] + "}");
        return code;
    }

    private static void Said(string wpf, string text, params string[] holes) =>
        Assert.Contains(InCode(text, holes), wpf, StringComparison.Ordinal);

    /// <summary>A text written in WPF's XAML as an attribute.</summary>
    private static void Written(string xaml, string attribute, string text) =>
        Assert.Contains($"{attribute}=\"{text}\"", xaml, StringComparison.Ordinal);

    private static void InOrder(string code, params string[] pieces)
    {
        var at = -1;
        foreach (var piece in pieces)
        {
            var next = code.IndexOf(piece, at + 1, StringComparison.Ordinal);
            Assert.True(next > at, $"«{piece}» is not where it should be in WPF");
            at = next;
        }
    }

    [Fact]
    public void Saving_says_what_WPF_says()
    {
        Written(ExportXaml, "Title", Textos.Copias_Guardar_Titulo);
        Written(ExportXaml, "Text", Textos.Copias_Guardar_Siempre);
        Written(ExportXaml, "Text", Textos.Copias_Guardar_Elegi);
        Written(ExportXaml, "Text", Textos.Copias_Guardar_SinArchivos);
        Written(ExportXaml, "Content", Textos.Copias_Guardar_Cancelar);
        Written(ExportXaml, "Content", Textos.Copias_Guardar_Aceptar);
        Written(ExportXaml, "Content", Textos.Copias_Guardar_Todo);
        Written(ExportXaml, "Content", Textos.Copias_Guardar_Nada);

        Said(Export, $"(Files.Count == 1 ? \"{Textos.Copias_Guardar_UnArchivo}\" : $\"{InCode(Textos.Copias_Guardar_Archivos, "Files.Count")}\")");
        Said(Export, $"\"{Textos.Copias_Guardar_FaltaUno}\"");
        Said(Export, $"$\"{InCode(Textos.Copias_Guardar_FaltanVarios, "missing")}\"");
        Said(Export, $"\"{Textos.Copias_Guardar_TotalNada}\"");
        Said(Export, $"$\"{InCode(Textos.Copias_Guardar_Total, "FormatSize(size)")}\"");
        Assert.Equal("{0} · {1}", Textos.Copias_Guardar_Detalle);
        Said(Export, "Detail => $\"{(Files.Count == 1 ? ");
        Said(Export, "} · {FormatSize(Size)}\"");

        // The sizes, the same way.
        Said(Export, "return bytes >= gb ? $\"{bytes / gb:0.0} GB\"");
        Said(Export, ": bytes >= mb ? $\"{bytes / mb:0.0} MB\"");
        Said(Export, ": $\"{Math.Max(1, bytes / 1024):0} KB\";");
        Assert.Equal("850,0 MB", BackupExportViewModel.FormatSize(850L * 1024 * 1024).Replace('.', ','));
        Assert.Equal("1,4 GB", BackupExportViewModel.FormatSize(1503238553L).Replace('.', ','));
        Assert.Equal("1 KB", BackupExportViewModel.FormatSize(10));

        Said(Service, $"Title = \"{Textos.Copias_Guardar_Titulo}\"");
        Said(Service, $"Filter = \"{Textos.Copias_Guardar_Filtro}|*.ecbackup|{Textos.Copias_TodosLosArchivos}|*.*\"");
        Said(Service, $"\"{Textos.Copias_Guardar_Progreso}\",");
        Said(Service, $"chosen.Count == 0 ? \"{Textos.Copias_Guardar_ProgresoBiblioteca}\" : \"{Textos.Copias_Guardar_ProgresoConArchivos}\"");
        Said(Service, $"\"{Textos.Copias_Guardar_NoSePudoPreparar}\"");
        Said(Service, $"\"{Textos.Copias_Guardar_NoSePudo}\"");
        Said(Service, $"$\"\\n\\n{InCode(Textos.Copias_Guardar_NoSeLeyoUno, "Path.GetFileName(result.Skipped[0])")}\"");
        Said(Service, $"$\"La copia quedó en:\\n\\n{{destination}}\\n\\n({{BackupExportWindow.FormatSize(size)}})\"");
        Assert.Equal("La copia quedó en:\\n\\n{0}\\n\\n({1})", InCode(Textos.Copias_Guardar_QuedoEn));
        Said(Service, $"\"\\n\\n{Textos.Copias_Guardar_GuardalaAfuera}\"");
        Said(Service, $"\"{Textos.Copias_Guardar_Guardada}\");");
    }

    [Fact]
    public void Several_files_that_could_not_be_read_are_said_as_in_WPF()
    {
        // WPF says it in two literals: «… no van en la copia » + «(por ejemplo «…»).».
        Said(Service, "$\"\\n\\nNo se pudieron leer {n} archivos, así que no van en la copia (por ejemplo «{Path.GetFileName(result.Skipped[0])}»).\"");
        Assert.Equal("No se pudieron leer {0} archivos, así que no van en la copia (por ejemplo «{1}»).", Textos.Copias_Guardar_NoSeLeyeronVarios);
    }

    [Fact]
    public void Restoring_lists_WPFs_kinds_in_WPFs_order_with_its_words()
    {
        InOrder(Restore,
            $"new(\"{Textos.Copias_Restaurar_Canciones}\", contents.Songs, \"canción\", \"canciones\"",
            $"new(\"{Textos.Copias_Restaurar_Sermones}\", contents.Sermons, \"sermón\", \"sermones\"",
            $"new(\"{Textos.Copias_Restaurar_Biblias}\", contents.Bibles, \"versión\", \"versiones\"",
            $"new(\"{Textos.Copias_Restaurar_Temas}\", contents.Themes, \"tema\", \"temas\"",
            $"new(\"{Textos.Copias_Restaurar_Playlists}\", contents.Playlists, \"playlist\", \"playlists\"",
            "\"logo\", \"logos\"",
            "\"pista\", \"pistas\"",
            $"$\"{InCode(Textos.Copias_Restaurar_MediosDe, "name")}\", tab.Count, \"medio\", \"medios\"");

        // One and many: «1 canción», «44 canciones», as WPF's «1 {one}» and «{Count} {many}».
        Said(Restore, "Count == 1 ? $\"1 {one}\" : $\"{Count} {many}\"");
        foreach (var (one, many, word, words) in new[]
                 {
                     (Textos.Copias_Restaurar_UnaCancion, Textos.Copias_Restaurar_VariasCanciones, "canción", "canciones"),
                     (Textos.Copias_Restaurar_UnSermon, Textos.Copias_Restaurar_VariosSermones, "sermón", "sermones"),
                     (Textos.Copias_Restaurar_UnaVersion, Textos.Copias_Restaurar_VariasVersiones, "versión", "versiones"),
                     (Textos.Copias_Restaurar_UnTema, Textos.Copias_Restaurar_VariosTemas, "tema", "temas"),
                     (Textos.Copias_Restaurar_UnaPlaylist, Textos.Copias_Restaurar_VariasPlaylists, "playlist", "playlists"),
                     (Textos.Copias_Restaurar_UnLogo, Textos.Copias_Restaurar_VariosLogos, "logo", "logos"),
                     (Textos.Copias_Restaurar_UnaPista, Textos.Copias_Restaurar_VariasPistas, "pista", "pistas"),
                     (Textos.Copias_Restaurar_UnMedio, Textos.Copias_Restaurar_VariosMedios, "medio", "medios"),
                 })
        {
            Assert.Equal("1 " + word, one);
            Assert.Equal("{0} " + words, many);
        }

        Said(Restore, $"\"{Textos.Copias_Restaurar_NoTiene}\"");
        Written(RestoreXaml, "Title", Textos.Copias_Restaurar_Titulo);
        Written(RestoreXaml, "Text", Textos.Copias_Restaurar_Pregunta);
        Written(RestoreXaml, "Text", Textos.Copias_Restaurar_YLoQueTenes);
        Written(RestoreXaml, "Text", Textos.Copias_Restaurar_Sumar);
        Written(RestoreXaml, "Text", Textos.Copias_Restaurar_SumarDetalle);
        Written(RestoreXaml, "Text", Textos.Copias_Restaurar_ReemplazarOpcion);
        Written(RestoreXaml, "Text", Textos.Copias_Restaurar_Pie);
        Written(RestoreXaml, "Content", Textos.Copias_Restaurar_Todo);
        Written(RestoreXaml, "Content", Textos.Copias_Restaurar_Nada);
        Written(RestoreXaml, "Content", Textos.Copias_Restaurar_Cancelar);
        Written(RestoreXaml, "Content", Textos.Copias_Restaurar_Seguir);
        // «Sumar» comes chosen.
        Assert.Contains("x:Name=\"MergeOption\" GroupName=\"Mode\" IsChecked=\"True\"", RestoreXaml, StringComparison.Ordinal);
        InOrder(RestoreXaml, "x:Name=\"MergeOption\"", "x:Name=\"ReplaceOption\"");

        Said(Restore, $"\"{Textos.Copias_Restaurar_ReemplazarTodoDetalle}\"");
        Said(Restore, $"\"{Textos.Copias_Restaurar_ReemplazarParteDetalle}\"");
        Said(Restore, $"\"{Textos.Copias_Restaurar_SinArchivos}\"");
    }

    [Fact]
    public void What_a_copy_holds_is_said_as_in_WPF()
    {
        Said(Restore, "SummaryText.Text = \"La copia tiene \" + Summary(contents) + \".\";");
        Assert.Equal("La copia tiene {0}.", Textos.Copias_Restaurar_LaCopiaTiene);
        InOrder(Restore,
            "Count(contents.Songs, \"canción\", \"canciones\")",
            "Count(contents.Sermons, \"sermón\", \"sermones\")",
            "Count(contents.Bibles, \"versión de la Biblia\", \"versiones de la Biblia\")",
            "Count(contents.Themes, \"tema\", \"temas\")",
            "Count(contents.MediaItems, \"medio\", \"medios\")",
            "Count(contents.Playlists, \"playlist\", \"playlists\")",
            "parts.Add(Count(contents.Files, \"archivo\", \"archivos\") + \" de imágenes, videos y música\");",
            "string.Join(\", \", parts.Take(parts.Count - 1)) + \" y \" + parts[^1]");
        Assert.Equal("1 versión de la Biblia", Textos.Copias_Restaurar_UnaVersionDeLaBiblia);
        Assert.Equal("{0} versiones de la Biblia", Textos.Copias_Restaurar_VariasVersionesDeLaBiblia);
        Assert.Equal("1 archivo de imágenes, videos y música", Textos.Copias_Restaurar_UnArchivo);
        Assert.Equal("{0} archivos de imágenes, videos y música", Textos.Copias_Restaurar_VariosArchivos);
        Assert.Equal("{0} y {1}", Textos.Copias_Restaurar_Y);
    }

    [Fact]
    public void The_questions_and_notices_of_a_restore_are_WPFs()
    {
        Said(Service, $"Title = \"{Textos.Copias_Restaurar_Titulo}\"");
        Said(Service, $"Filter = \"{Textos.Copias_Restaurar_Filtro}|*.ecbackup;*.db|{Textos.Copias_TodosLosArchivos}|*.*\"");
        InOrder(Service, $"\"{Textos.Copias_Restaurar_NoEsCopia}\",", $"\"{Textos.Copias_Restaurar_NoEsCopiaTitulo}\"");
        Said(Service, $"\"{InCode(Textos.Copias_Restaurar_MasNueva)}\"");
        InOrder(Service,
            $"\"{InCode(Textos.Copias_Restaurar_ReemplazarTodoPregunta)}\",",
            $"\"{Textos.Copias_Restaurar_ReemplazarTodo}\", \"{Textos.Copias_Restaurar_AhoraNo}\", "
            + $"\"{Textos.Copias_Restaurar_TituloPregunta}\", destructive: true");

        var parte = InCode(Textos.Copias_Restaurar_ReemplazarPartePregunta).Split("{0}");
        InOrder(Service,
            $"\"{parte[0]}\"",
            "+ string.Join(\"\\n\", choose.ChosenTitles.Select(title => $\"    • {title}\"))",
            $"+ \"{parte[1]}\",",
            $"\"{Textos.Copias_Restaurar_Reemplazar}\", \"{Textos.Copias_Restaurar_AhoraNo}\", \"{Textos.Copias_Restaurar_TituloParte}\", destructive: true");

        Said(Service, $"mode == RestoreMode.Merge ? \"{Textos.Copias_Restaurar_Sumando}\" : \"{Textos.Copias_Restaurar_Preparando}\"");
        Said(Service, $"fileCount == 0 ? \"{Textos.Copias_Restaurar_Preparando}\" : \"{Textos.Copias_Restaurar_Copiando}\"");
        Said(Service, $"\"{Textos.Copias_Restaurar_TituloPregunta}\",");
        Said(Service, $"\"{Textos.Copias_Restaurar_NoSePudoLeer}\"");
        Said(Service, $"\"{Textos.Copias_Restaurar_NoSePudo}\"");
        InOrder(Service, $"\"{Textos.Copias_Restaurar_AbriloAMano}\",", $"\"{Textos.Copias_Restaurar_NoSeAbrioSolo}\"");
    }

    [Fact]
    public void The_missing_files_after_a_restore_are_asked_about_as_in_WPF()
    {
        Said(Service, $"\"{Textos.Copias_Faltan_Buscar}\", afterRestore ? \"{Textos.Copias_Faltan_AhoraNo}\" : \"{Textos.Copias_Faltan_Cancelar}\"");
        Said(Service, $"afterRestore ? \"{Textos.Copias_Faltan_TituloDespues}\" : \"{Textos.Copias_Faltan_Titulo}\"");
        Said(Service, $"Title = \"{Textos.Copias_Faltan_Donde}\"");
        InOrder(Service, $"\"{Textos.Copias_Faltan_Titulo}\",", $"$\"{InCode(Textos.Copias_Faltan_Buscando, "folder.FolderName")}\"");
    }

    [Fact]
    public void The_conflicts_say_and_offer_what_WPF_does()
    {
        Written(ConflictsXaml, "Title", Textos.Copias_Conflictos_Titulo);
        Written(ConflictsXaml, "Text", Textos.Copias_Conflictos_Explicacion);
        Written(ConflictsXaml, "ToolTip", Textos.Copias_Conflictos_FiltroTipo);
        Written(ConflictsXaml, "ToolTip", Textos.Copias_Conflictos_FiltroIgual);
        Written(ConflictsXaml, "Text", Textos.Copias_Conflictos_Buscar);
        Written(ConflictsXaml, "Text", Textos.Copias_Conflictos_LoQueTenes);
        Written(ConflictsXaml, "Text", Textos.Copias_Conflictos_LoDeLaCopia);
        Written(ConflictsXaml, "Text", Textos.Copias_Conflictos_Ninguna);
        Written(ConflictsXaml, "Content", Textos.Copias_Conflictos_Cancelar);
        Written(ConflictsXaml, "Content", Textos.Copias_Conflictos_Sumar);
        Written(ConflictsXaml, "ToolTip", Textos.Copias_Conflictos_LoSugeridoAyuda);

        // The buttons for all of them, and each row's choices, in WPF's order.
        InOrder(ConflictsXaml,
            $"Content=\"{Textos.Copias_Conflictos_TraerComoCopia}\"",
            $"Content=\"{Textos.Copias_Conflictos_Reemplazar}\"",
            $"Content=\"{Textos.Copias_Conflictos_NoTraer}\"",
            $"Content=\"{Textos.Copias_Conflictos_LoSugerido}\"");
        InOrder(ConflictsXaml,
            $"<ComboBoxItem Content=\"{BackupConflictsViewModel.Actions[0]}\"/>",
            $"<ComboBoxItem Content=\"{BackupConflictsViewModel.Actions[1]}\"/>",
            $"<ComboBoxItem Content=\"{BackupConflictsViewModel.Actions[2]}\"/>");
        InOrder(ConflictsXaml, "x:Name=\"SameDifferentItem\"", "x:Name=\"SameIdenticalItem\"", "x:Name=\"SameAllItem\"");

        Said(Conflicts, $"$\"{InCode(Textos.Copias_Conflictos_SoloDistintas, "conflicts.Count - same")}\"");
        Said(Conflicts, $"$\"{InCode(Textos.Copias_Conflictos_SoloIguales, "same")}\"");
        Said(Conflicts, $"$\"{InCode(Textos.Copias_Conflictos_Todas, "conflicts.Count")}\"");
        Said(Conflicts, "new KindOption(group.Key, $\"{group.Label} ({group.Count})\")");

        Said(Conflicts, $"? \"{Textos.Copias_Conflictos_UnaYaEsta}\"");
        Said(Conflicts, $": $\"{InCode(Textos.Copias_Conflictos_VariasYaEstan, "conflicts.Count")}\")");
        Said(Conflicts, $"(same == 1 ? \"{Textos.Copias_Conflictos_YEsIgual}\" : \"{Textos.Copias_Conflictos_YTodasIguales}\")");
        Said(Conflicts, ": $\" ({same} {(same == 1 ? \"es igual\" : \"son iguales\")}).\"");
        Assert.Equal(" ({0} es igual).", Textos.Copias_Conflictos_UnaIgual);
        Assert.Equal(" ({0} son iguales).", Textos.Copias_Conflictos_AlgunasIguales);

        Said(Conflicts, $"? $\"{InCode(Textos.Copias_Conflictos_ConTodas, "_rows.Count")}\"");
        Said(Conflicts, $"? \"{Textos.Copias_Conflictos_ConLaQueSeVe}\"");
        Said(Conflicts, $": $\"{InCode(Textos.Copias_Conflictos_ConLasQueSeVen, "_shown.Count")}\"");

        InOrder(Conflicts,
            $"Count(copies, \"{Textos.Copias_Conflictos_UnaComoCopia}\", \"vienen como copia\")",
            $"Count(replaced, \"{Textos.Copias_Conflictos_UnaReemplaza}\", \"reemplazan lo tuyo\")",
            $"Count(skipped, \"{Textos.Copias_Conflictos_UnaNoSeTrae}\", \"no se traen\")");
        Said(Conflicts, "Count(int n, string one, string many) => n == 1 ? one : $\"{n} {many}\"");
        Assert.Equal("{0} vienen como copia", Textos.Copias_Conflictos_VariasComoCopia);
        Assert.Equal("{0} reemplazan lo tuyo", Textos.Copias_Conflictos_VariasReemplazan);
        Assert.Equal("{0} no se traen", Textos.Copias_Conflictos_VariasNoSeTraen);
        Said(Conflicts, $"(_filter.IsNarrowed ? $\"{InCode(Textos.Copias_Conflictos_DeLas, "_rows.Count")}\" : \"\")");
        Said(Conflicts, $"+ string.Join(\", \", parts) + \"{Textos.Copias_Conflictos_ElResto.Replace("{0}", string.Empty)}\"");

        Said(Conflicts, $"Conflict.Identical ? \"{Textos.Copias_Conflictos_Igual}\" : \"{Textos.Copias_Conflictos_Distinto}\"");
        Said(Conflicts, $"\"{Textos.Copias_Conflictos_NoEstaAca}\"");
        Said(Conflicts, $"\"{Textos.Copias_Conflictos_NoLoTrae}\"");
        Said(Conflicts, $"\"{Textos.Copias_Conflictos_SinFecha}\"");
        Said(Conflicts, $"$\"{InCode(Textos.Copias_Conflictos_Creado).Replace("{0:", "{c:")}\"");
        Said(Conflicts, $"$\"{InCode(Textos.Copias_Conflictos_Modificado).Replace("{0:", "{m:")}\"");
        Said(Conflicts, "return string.Join(\" · \", parts);");
        Said(Conflicts, "Conflict.Kind == ConflictKind.Music ? \"♪\" : \"▶\"");
    }

    [Fact]
    public void The_progress_window_says_what_WPFs_does()
    {
        Written(ProgressXaml, "Text", Textos.Copias_Progreso_Empezando);
        Written(ProgressXaml, "Content", Textos.Copias_Progreso_Cancelar);
        Said(Progress, $"StatusText.Text = \"{Textos.Copias_Progreso_Cancelando}\";");
        Said(Progress, "StatusText.Text = $\"{Math.Round(fraction * 100):0} %\";");
        Assert.Contains("StatusText.Text = $\"{Math.Round(fraction * 100):0} %\";", Mac("BackupProgressWindow.axaml.cs"),
            StringComparison.Ordinal);
    }

    // ── Reading the files ────────────────────────────────────────────────

    /// <summary>WPF's file, with its joined literals made one («"a " + "b"» → «"a b"») and its lines ending in «\n».</summary>
    private static string Wpf(string folder, string file) =>
        Joined().Replace(File.ReadAllText(Path.Combine(Root, "src", "EcclesiaCast.App", folder, file)).Replace("\r\n", "\n"), string.Empty);

    private static string Mac(string file) =>
        File.ReadAllText(Path.Combine(Root, "src", "EcclesiaCast.Desktop", "Views", file));

    [GeneratedRegex("\"\\s*\\+\\s*\\$?\"")]
    private static partial Regex Joined();

    private static string Root
    {
        get
        {
            var folder = new DirectoryInfo(AppContext.BaseDirectory);
            while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "EcclesiaCast.slnx")))
                folder = folder.Parent;
            return folder?.FullName ?? throw new DirectoryNotFoundException("EcclesiaCast.slnx");
        }
    }
}
