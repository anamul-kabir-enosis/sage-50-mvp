using System.IO;
using NUnit.Framework;

namespace Workshop.Data.Tests.Migrations.Support
{
    /// <summary>Files of the repository under test, found from the test assembly folder.</summary>
    internal static class RepositoryFiles
    {
        public static string Path(string relativePath)
        {
            var directory = new DirectoryInfo(System.IO.Path.GetDirectoryName(typeof(RepositoryFiles).Assembly.Location));
            while (directory != null && !File.Exists(System.IO.Path.Combine(directory.FullName, "Workshop.sln")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "Workshop.sln was not found above the test assembly");
            return System.IO.Path.Combine(directory.FullName, relativePath.Replace('/', System.IO.Path.DirectorySeparatorChar));
        }

        public static string ReadText(string relativePath)
        {
            var path = Path(relativePath);
            Assert.That(File.Exists(path), Is.True, "RED: " + relativePath + " is missing");
            return File.ReadAllText(path);
        }
    }
}
