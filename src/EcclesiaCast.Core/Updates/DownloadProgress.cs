namespace EcclesiaCast.Core.Updates;

/// <summary>
/// The percentage of a download as a step of the update, passed on at once:
/// <see cref="Progress{T}"/> leaves it for later, and «Descargando» could
/// come back after «Verificando».
/// </summary>
internal sealed class DownloadProgress(IProgress<UpdateProgress> steps) : IProgress<double>
{
    public void Report(double value) => steps.Report(new UpdateProgress(UpdateStep.Downloading, value));
}
