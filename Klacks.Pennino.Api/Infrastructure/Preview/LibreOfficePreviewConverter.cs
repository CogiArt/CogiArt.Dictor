// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel;
using System.Diagnostics;
using Klacks.Pennino.Api.Application.Constants;
using Klacks.Pennino.Api.Application.Interfaces;
using Klacks.Pennino.Api.Domain.Exceptions;
using Microsoft.Extensions.Options;

namespace Klacks.Pennino.Api.Infrastructure.Preview;

/// <summary>
/// Converts a Word document, an Excel workbook or a PowerPoint deck (one page per slide) to PDF with LibreOffice headless, the only place in Pennino that starts a process. One conversion at a
/// time; LibreOffice runs with Pennino's own profile, in a fresh temporary folder that is deleted afterwards; after
/// <see cref="TimeoutSeconds"/> seconds or on cancellation only the started process tree is killed.
/// </summary>
/// <param name="settings">The soffice path and the optional profile folder</param>
/// <param name="logger">Records failed conversions</param>
public sealed class LibreOfficePreviewConverter(IOptions<PreviewSettings> settings, ILogger<LibreOfficePreviewConverter> logger)
    : IPreviewConverter, IDisposable
{
    public const int TimeoutSeconds = 60;

    private const int KillWaitMilliseconds = 5000;

    private const string ApplicationFolderName = "Klacks.Pennino";
    private const string ProfileFolderName = "lo-profile";
    private const string WorkFolderPrefix = "pennino-preview-";
    private const string OutputFolderName = "out";
    private const string InputFileStem = "document";
    private const string OutputFileName = "document.pdf";
    private const string ProfileArgumentPrefix = "-env:UserInstallation=";
    private const string PdfFilter = "pdf";
    private static readonly string[] FixedArguments = ["--headless", "--norestore", "--nologo", "--convert-to", PdfFilter, "--outdir"];

    private static readonly string[] ConvertibleExtensions = [FileExtensions.Docx, FileExtensions.Xlsx, FileExtensions.Pptx];

    private readonly SemaphoreSlim _oneAtATime = new(1, 1);

    /// <param name="document">The bytes of a .docx, .xlsx or .pptx file</param>
    /// <param name="extension">The extension of the document with its dot (<c>.docx</c>, <c>.xlsx</c> or <c>.pptx</c>); LibreOffice picks its import
    /// filter by it</param>
    /// <returns>The bytes of the PDF</returns>
    public async Task<byte[]> ConvertToPdfAsync(byte[] document, string extension, CancellationToken cancellationToken)
    {
        if (!ConvertibleExtensions.Contains(extension, StringComparer.Ordinal))
        {
            throw new ArgumentException($"The extension '{extension}' cannot be converted.", nameof(extension));
        }

        var soffice = settings.Value.SofficePath;
        if (!File.Exists(soffice))
        {
            throw new PreviewConversionException($"LibreOffice was not found at '{soffice}'.");
        }

        await _oneAtATime.WaitAsync(cancellationToken);
        var workFolder = Path.Combine(Path.GetTempPath(), WorkFolderPrefix + Guid.NewGuid().ToString("N"));
        try
        {
            var outputFolder = Path.Combine(workFolder, OutputFolderName);
            Directory.CreateDirectory(outputFolder);
            var input = Path.Combine(workFolder, InputFileStem + extension);
            await File.WriteAllBytesAsync(input, document, cancellationToken);

            await RunAsync(soffice, input, outputFolder, cancellationToken);

            var output = new FileInfo(Path.Combine(outputFolder, OutputFileName));
            if (!output.Exists || output.Length == 0)
            {
                throw new PreviewConversionException("LibreOffice finished without writing a PDF.");
            }

            return await File.ReadAllBytesAsync(output.FullName, cancellationToken);
        }
        finally
        {
            DeleteWorkFolder(workFolder);
            _oneAtATime.Release();
        }
    }

    public void Dispose() => _oneAtATime.Dispose();

    internal static string ProfileUrl(string? configuredPath)
    {
        var path = string.IsNullOrWhiteSpace(configuredPath)
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                ApplicationFolderName,
                ProfileFolderName)
            : configuredPath;
        return new Uri(Path.GetFullPath(path)).AbsoluteUri;
    }

    private async Task RunAsync(string soffice, string input, string outputFolder, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo(soffice) { UseShellExecute = false, CreateNoWindow = true };
        startInfo.ArgumentList.Add(ProfileArgumentPrefix + ProfileUrl(settings.Value.ProfilePath));
        foreach (var argument in FixedArguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        startInfo.ArgumentList.Add(outputFolder);
        startInfo.ArgumentList.Add(input);

        using var process = Process.Start(startInfo)
            ?? throw new PreviewConversionException("LibreOffice could not be started.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            KillTree(process);
            cancellationToken.ThrowIfCancellationRequested();
            throw new PreviewConversionException($"LibreOffice did not finish within {TimeoutSeconds} seconds.");
        }

        if (process.ExitCode != 0)
        {
            logger.LogWarning("LibreOffice exited with code {ExitCode} while converting a preview.", process.ExitCode);
        }
    }

    private void KillTree(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit(KillWaitMilliseconds);
            }
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception or AggregateException)
        {
            logger.LogWarning(exception, "The LibreOffice process could not be stopped cleanly.");
        }
    }

    private void DeleteWorkFolder(string workFolder)
    {
        try
        {
            if (Directory.Exists(workFolder))
            {
                Directory.Delete(workFolder, recursive: true);
            }
        }
        catch (IOException exception)
        {
            logger.LogWarning(exception, "The preview work folder {Folder} could not be deleted.", workFolder);
        }
        catch (UnauthorizedAccessException exception)
        {
            logger.LogWarning(exception, "The preview work folder {Folder} could not be deleted.", workFolder);
        }
    }
}
