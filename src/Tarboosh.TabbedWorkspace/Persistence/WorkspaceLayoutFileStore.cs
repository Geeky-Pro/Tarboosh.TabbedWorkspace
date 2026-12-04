using System.Text;
using System.Text.Json;
using Tarboosh.TabbedWorkspace.Models;

namespace Tarboosh.TabbedWorkspace.Persistence;

/// <summary>Stores layout-only JSON snapshots using same-directory temporary files and a backup copy.</summary>
public sealed class WorkspaceLayoutFileStore
{
    public Task SaveAsync(
        string filePath,
        WorkspaceManager workspace,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        var json = WorkspaceLayoutSerializer.Serialize(workspace);
        return SaveJsonAsync(filePath, json, cancellationToken);
    }

    internal async Task SaveJsonAsync(
        string filePath,
        string json,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(json);
        cancellationToken.ThrowIfCancellationRequested();

        var fullPath = Path.GetFullPath(filePath);
        var directory = Path.GetDirectoryName(fullPath)
            ?? throw new ArgumentException("The workspace layout path must include a directory.", nameof(filePath));
        Directory.CreateDirectory(directory);

        var temporaryPath = $"{fullPath}.{Guid.NewGuid():N}.tmp";
        var backupPath = fullPath + ".bak";

        try
        {
            await File.WriteAllTextAsync(
                temporaryPath,
                json,
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();
            if (File.Exists(fullPath))
            {
                var currentJson = await File.ReadAllTextAsync(fullPath, cancellationToken);
                try
                {
                    WorkspaceLayoutSerializer.Deserialize(currentJson);
                    File.Copy(fullPath, backupPath, overwrite: true);
                }
                catch (Exception exception) when (IsRecoverableLayoutError(exception))
                {
                    // Never replace a known-good backup with a corrupt or unsupported primary file.
                }
            }

            File.Move(temporaryPath, fullPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    public async Task<WorkspaceLayoutLoadResult> LoadAsync(
        string filePath,
        Func<WorkspaceTabLayout, WorkspaceTab>? tabFactory = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        cancellationToken.ThrowIfCancellationRequested();

        var fullPath = Path.GetFullPath(filePath);
        var backupPath = fullPath + ".bak";
        Exception? primaryError = null;
        WorkspaceLayoutDocument? primaryDocument = null;

        if (File.Exists(fullPath))
        {
            try
            {
                var json = await File.ReadAllTextAsync(fullPath, cancellationToken);
                primaryDocument = WorkspaceLayoutSerializer.Deserialize(json);
            }
            catch (Exception exception) when (IsRecoverableLayoutError(exception))
            {
                primaryError = exception;
            }
        }
        else
        {
            primaryError = new FileNotFoundException("The workspace layout file does not exist.", fullPath);
        }

        if (primaryDocument is not null)
        {
            return new WorkspaceLayoutLoadResult(
                WorkspaceLayoutLoadStatus.Loaded,
                WorkspaceLayoutSerializer.Restore(primaryDocument, tabFactory));
        }

        if (File.Exists(backupPath))
        {
            try
            {
                var backupJson = await File.ReadAllTextAsync(backupPath, cancellationToken);
                var backupDocument = WorkspaceLayoutSerializer.Deserialize(backupJson);
                return new WorkspaceLayoutLoadResult(
                    WorkspaceLayoutLoadStatus.RecoveredFromBackup,
                    WorkspaceLayoutSerializer.Restore(backupDocument, tabFactory),
                    primaryError: primaryError);
            }
            catch (Exception exception) when (IsRecoverableLayoutError(exception))
            {
                return new WorkspaceLayoutLoadResult(
                    WorkspaceLayoutLoadStatus.Failed,
                    error: exception,
                    primaryError: primaryError);
            }
        }

        return primaryError is FileNotFoundException
            ? new WorkspaceLayoutLoadResult(WorkspaceLayoutLoadStatus.NotFound, primaryError: primaryError)
            : new WorkspaceLayoutLoadResult(WorkspaceLayoutLoadStatus.Failed, error: primaryError);
    }

    private static bool IsRecoverableLayoutError(Exception exception) =>
        exception is JsonException or InvalidDataException or NotSupportedException or ArgumentException;
}
