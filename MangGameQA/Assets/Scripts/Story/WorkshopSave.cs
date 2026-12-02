using System;
using System.IO;
using UnityEngine;

namespace MangGameQA.Story
{
    internal enum WorkshopCheckpoint { Arrival = 1, BeforeInspection, Finished }
    internal enum WorkshopAssignment { First, Second }
    internal enum WorkshopSaveStatus { Missing, Ready, Damaged, Unavailable }

    [Serializable]
    internal sealed class WorkshopProgress
    {
        internal const int CurrentSchema = 1;
        public int schemaVersion;
        public int day;
        public WorkshopCheckpoint checkpoint;
        // A v1 file without assignment data defaults to the first inspection.
        public WorkshopAssignment assignment;
        public string outcome;
        public string secondOutcome;

        public FirstCaseOutcome? FirstResult => ParseOutcome(outcome);
        public FirstCaseOutcome? SecondResult => ParseOutcome(secondOutcome);

        public static WorkshopProgress At(WorkshopCheckpoint checkpoint, FirstCaseOutcome? outcome = null,
            WorkshopAssignment assignment = WorkshopAssignment.First, FirstCaseOutcome? secondOutcome = null) =>
            new WorkshopProgress
            {
                schemaVersion = CurrentSchema,
                day = 1,
                checkpoint = checkpoint,
                assignment = assignment,
                outcome = outcome?.ToString(),
                secondOutcome = secondOutcome?.ToString()
            };

        public bool IsValid =>
            schemaVersion == CurrentSchema && day == 1 &&
            (assignment switch
            {
                WorkshopAssignment.First => string.IsNullOrEmpty(secondOutcome) &&
                    (checkpoint switch
                    {
                        WorkshopCheckpoint.Arrival or WorkshopCheckpoint.BeforeInspection => string.IsNullOrEmpty(outcome),
                        WorkshopCheckpoint.Finished => FirstResult.HasValue,
                        _ => false
                    }),
                WorkshopAssignment.Second => FirstResult.HasValue &&
                    (checkpoint == WorkshopCheckpoint.BeforeInspection && string.IsNullOrEmpty(secondOutcome) ||
                     checkpoint == WorkshopCheckpoint.Finished && SecondResult.HasValue),
                _ => false
            });

        private static FirstCaseOutcome? ParseOutcome(string value) => value switch
        {
            nameof(FirstCaseOutcome.Success) => FirstCaseOutcome.Success,
            nameof(FirstCaseOutcome.None) => FirstCaseOutcome.None,
            nameof(FirstCaseOutcome.Wrong) => FirstCaseOutcome.Wrong,
            _ => null
        };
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
