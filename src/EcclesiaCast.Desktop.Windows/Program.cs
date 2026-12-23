using EcclesiaCast.Desktop.Windows.Web;

namespace EcclesiaCast.Desktop.Windows;

/// <summary>The Avalonia program on Windows: Desktop's, with the parts only Windows has.</summary>
internal static class Program
{
    [STAThread]
    public static int Main(string[] args) =>
        EcclesiaCast.Desktop.Program.Run(args, new SystemParts
        {
            Web = new WebView2Factory(DesktopPlatform.SystemPaths.DataFolder),
        });
}
