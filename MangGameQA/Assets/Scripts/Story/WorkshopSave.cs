using System;
using System.IO;
using UnityEngine;

namespace MangGameQA.Story
{
    internal enum WorkshopCheckpoint { Arrival = 1, BeforeInspection, Finished }
    internal enum WorkshopSaveStatus { Missing, Ready, Damaged, Unavailable }

    [Serializable]
    internal sealed class WorkshopProgress
    {
        internal const int CurrentSchema = 1;
        public int schemaVersion;
        public int day;
        public WorkshopCheckpoint checkpoint;
        public string outcome;

        public static WorkshopProgress At(WorkshopCheckpoint checkpoint, FirstCaseOutcome? outcome = null) =>
            new WorkshopProgress
            {
                schemaVersion = CurrentSchema,
                day = 1,
                checkpoint = checkpoint,
                outcome = outcome?.ToString()
            };

        public bool IsValid =>
            schemaVersion == CurrentSchema && day == 1 &&
            (checkpoint switch
            {
                WorkshopCheckpoint.Arrival or WorkshopCheckpoint.BeforeInspection => string.IsNullOrEmpty(outcome),
                WorkshopCheckpoint.Finished => outcome is nameof(FirstCaseOutcome.Success) or
                    nameof(FirstCaseOutcome.None) or nameof(FirstCaseOutcome.Wrong),
                _ => false
            });
    }

    internal sealed class WorkshopSave
    {
        private readonly string path;

        public WorkshopSave(string directory) => path = Path.Combine(directory, "workshop-progress.json");

        public WorkshopSaveStatus Read(out WorkshopProgress progress)
        {
            progress = null;
            try
            {
                var candidate = JsonUtility.FromJson<WorkshopProgress>(File.ReadAllText(path));
                if (candidate == null || !candidate.IsValid)
                    return WorkshopSaveStatus.Damaged;
                progress = candidate;
                return WorkshopSaveStatus.Ready;
            }
            catch (FileNotFoundException) { return WorkshopSaveStatus.Missing; }
            catch (DirectoryNotFoundException) { return WorkshopSaveStatus.Missing; }
            catch (ArgumentException) { return WorkshopSaveStatus.Damaged; }
            catch (IOException) { return WorkshopSaveStatus.Unavailable; }
            catch (UnauthorizedAccessException) { return WorkshopSaveStatus.Unavailable; }
        }

        public bool Write(WorkshopProgress progress)
        {
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(temporary, JsonUtility.ToJson(progress, true));
                // Replace only after the new JSON is closed, so a failed write keeps the previous save.
                if (File.Exists(path))
                    File.Replace(temporary, path, null);
                else
                    File.Move(temporary, path);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            finally
            {
                try { File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }
}
