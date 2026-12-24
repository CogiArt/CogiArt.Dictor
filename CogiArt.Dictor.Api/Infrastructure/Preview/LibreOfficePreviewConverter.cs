// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel;
using System.Diagnostics;
using CogiArt.Dictor.Api.Application.Constants;
using CogiArt.Dictor.Api.Application.Interfaces;
using CogiArt.Dictor.Api.Domain.Exceptions;
using CogiArt.Dictor.Api.Infrastructure.Files;
using Microsoft.Extensions.Options;

namespace CogiArt.Dictor.Api.Infrastructure.Preview;

/// <summary>
/// Converts a Word document, an Excel workbook or a PowerPoint deck (one page per slide) to PDF with LibreOffice headless, the only place in Dictor that starts a process. One conversion at a
/// time; LibreOffice runs with Dictor's own profile, in a fresh work folder below the data root (<see cref="PreviewWorkFolders"/>) that is
/// deleted afterwards; after <see cref="TimeoutSeconds"/> seconds or on cancellation only the started process tree is killed, before the
/// folder is deleted. LibreOffice gets none of Dictor's environment (settings, secrets), only what the system needs.
/// </summary>
/// <param name="settings">The soffice path and the optional profile folder</param>
/// <param name="workFolders">Creates and deletes the work folder of each conversion</param>
/// <param name="logger">Records failed conversions</param>
public sealed class LibreOfficePreviewConverter(
    IOptions<PreviewSettings> settings, PreviewWorkFolders workFolders, ILogger<LibreOfficePreviewConverter> logger)
    : IPreviewConverter, IDisposable
{
    public const int TimeoutSeconds = 60;

    private const int KillWaitMilliseconds = 5000;

    private const string OutputFolderName = "out";
    private const string InputFileStem = "document";
    private const string OutputFileName = "document.pdf";
    private const string ProfileArgumentPrefix = "-env:UserInstallation=";
    private const string PdfFilter = "pdf";
    private static readonly string[] FixedArguments = ["--headless", "--norestore", "--nologo", "--convert-to", PdfFilter, "--outdir"];

    private static readonly string[] ConvertibleExtensions = [FileExtensions.Docx, FileExtensions.Xlsx, FileExtensions.Pptx];

    private const string LocalePrefix = "LC_";
    private static readonly string[] LinuxVariables = ["HOME", "PATH", "LANG", "LANGUAGE"];

    // Windows cannot start a program without its system folders and the profile folders of the account.
    private static readonly string[] WindowsVariables =
    [
        "ALLUSERSPROFILE", "APPDATA", "CommonProgramFiles", "CommonProgramFiles(x86)", "CommonProgramW6432", "COMPUTERNAME", "ComSpec",
        "DriverData", "HOMEDRIVE", "HOMEPATH", "LANG", "LOCALAPPDATA", "NUMBER_OF_PROCESSORS", "OS", "PATH", "PATHEXT",
        "PROCESSOR_ARCHITECTURE", "PROCESSOR_IDENTIFIER", "ProgramData", "ProgramFiles", "ProgramFiles(x86)", "ProgramW6432", "PUBLIC",
        "SESSIONNAME", "SystemDrive", "SystemRoot", "TEMP", "TMP", "USERDOMAIN", "USERNAME", "USERPROFILE", "windir",
    ];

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
        string? workFolder = null;
        try
        {
            workFolder = workFolders.Create();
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
            try
            {
                if (workFolder is not null)
                {
                    await workFolders.DeleteAsync(workFolder);
                }
            }
            finally
            {
                _oneAtATime.Release();
            }
        }
    }

    public void Dispose() => _oneAtATime.Dispose();

    internal static string ProfileUrl(string? configuredPath)
    {
        var path = DictorDataRoot.PathOf(configuredPath, dataRoot: null, DictorDataRoot.LibreOfficeProfileFolder);
        return new Uri(path).AbsoluteUri;
    }

    internal static void LimitEnvironment(IDictionary<string, string?> environment, bool isWindows)
    {
        foreach (var name in environment.Keys.ToList())
        {
            var keep = isWindows
                ? WindowsVariables.Contains(name, StringComparer.OrdinalIgnoreCase)
                : LinuxVariables.Contains(name, StringComparer.Ordinal) || name.StartsWith(LocalePrefix, StringComparison.Ordinal);
            if (!keep)
            {
                environment.Remove(name);
            }
        }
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
        LimitEnvironment(startInfo.Environment, OperatingSystem.IsWindows());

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
}
