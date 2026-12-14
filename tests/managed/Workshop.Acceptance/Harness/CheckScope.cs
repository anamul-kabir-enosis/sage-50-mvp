using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using FlaUI.Core.Capturing;

namespace Workshop.Acceptance.Harness
{
    /// <summary>Owns the application instances of one check and ends them with the check.</summary>
    public sealed class CheckScope
    {
        private readonly string _checkName;
        private AppSession _session;
        private CheckReport _report;

        /// <summary>Creates the scope of the named check.</summary>
        public CheckScope(string checkName)
        {
            _checkName = checkName;
        }

        internal bool Ended => _report != null;

        /// <summary>Starts an instance of the application that belongs to this check.</summary>
        public AppSession Launch(IEnumerable<string> args = null, IDictionary<string, string> environment = null)
        {
            if (Ended)
            {
                throw new HarnessException("The check " + _checkName + " has already ended.");
            }

            if (_session != null)
            {
                throw new HarnessException("The check " + _checkName + " already has an instance.");
            }

            _session = AppSession.Start(args, environment);
            return _session;
        }

        /// <summary>Ends the instances of this check and keeps evidence when it failed; a second call changes nothing.</summary>
        public CheckReport End(bool checkFailed)
        {
            if (Ended)
            {
                return _report;
            }

            var reasons = new List<string>();
            if (checkFailed)
            {
                reasons.Add("The check failed.");
            }

            string evidence = null;
            try
            {
                if (!checkFailed)
                {
                    Close(reasons);
                }

                if (reasons.Count > 0)
                {
                    evidence = SaveEvidence(reasons);
                }
            }
            finally
            {
                _session?.End();
            }

            _report = new CheckReport(reasons, evidence);
            return _report;
        }

        private void Close(ICollection<string> reasons)
        {
            if (_session == null)
            {
                return;
            }

            string notSent = null;
            try
            {
                _session.RequestClose();
            }
            catch (HarnessException e)
            {
                // an instance that is already closing has no main window any more; only the exit decides
                notSent = e.Message;
            }

            try
            {
                _session.WaitForExit();
            }
            catch (HarnessException e)
            {
                if (notSent != null)
                {
                    reasons.Add(notSent);
                }

                reasons.Add(e.Message);
            }
        }

        private string SaveEvidence(ICollection<string> reasons)
        {
            string name = new string(_checkName.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray());
            string folder = Path.Combine(FindRepositoryRoot(), "TestResults", "acceptance",
                name + "-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture));
            Directory.CreateDirectory(folder);

            // The screenshot comes first, while the instance still shows what failed.
            try
            {
                using (var image = Capture.Screen())
                {
                    image.ToFile(Path.Combine(folder, "screenshot.png"));
                }
            }
            catch (Exception e)
            {
                reasons.Add("No screenshot was saved: " + e.Message);
            }

            if (_session != null)
            {
                try
                {
                    File.WriteAllText(Path.Combine(folder, "instance-" + _session.ProcessId + ".log"), _session.ReadLog());
                }
                catch (IOException e)
                {
                    reasons.Add("No instance log was saved: " + e.Message);
                }
            }

            return folder;
        }

        private static string FindRepositoryRoot()
        {
            var directory = new DirectoryInfo(AppSession.OutputFolder);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Workshop.sln")))
            {
                directory = directory.Parent;
            }

            if (directory == null)
            {
                throw new HarnessException("Workshop.sln was not found above " + AppSession.OutputFolder + ".");
            }

            return directory.FullName;
        }
    }

    /// <summary>The outcome of ending a check.</summary>
    public sealed class CheckReport
    {
        internal CheckReport(IReadOnlyList<string> reasons, string evidenceFolder)
        {
            Reasons = reasons.ToArray();
            EvidenceFolder = evidenceFolder;
        }

        /// <summary>Whether the check failed.</summary>
        public bool Failed => Reasons.Count > 0;

        /// <summary>Why the check failed.</summary>
        public IReadOnlyList<string> Reasons { get; }

        /// <summary>The folder under TestResults that holds the evidence, or null when nothing was saved.</summary>
        public string EvidenceFolder { get; }
    }
}
