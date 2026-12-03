namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// «Buscar fondos en Pixabay»: one window, beside the program (not modal), that
/// keeps its results while the operator works. Asking for it again brings the
/// open one to the front.
/// </summary>
public interface IPixabayWindow
{
    void Show();
}
