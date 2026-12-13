using System;
using System.IO;
using System.Reflection;

namespace Workshop.Data.Connections
{
    public sealed class PackagePinException : Exception
    {
        public PackagePinException(string message)
            : base(message)
        {
        }
    }

    public static partial class PackagePins
    {
        /// <summary>Returns the version of the assembly that loads for the name, or null when none loads.</summary>
        public static Version LoadedVersion(string package)
        {
            try
            {
                return Assembly.Load(package).GetName().Version;
            }
            catch (IOException)
            {
                return null;
            }
            catch (BadImageFormatException)
            {
                return null;
            }
        }

        /// <summary>
        /// Checks every pinned package against the assembly version that <paramref name="loaded"/> returns for its
        /// name (null when it is not loaded), and throws <see cref="PackagePinException"/> at the first difference.
        /// </summary>
        public static void Verify(Func<string, Version> loaded)
        {
            if (loaded == null)
            {
                throw new ArgumentNullException(nameof(loaded));
            }

            foreach (var pin in Expected)
            {
                var expected = new Version(ExpectedAssemblyVersions[pin.Key]);
                var actual = loaded(pin.Key);
                if (!expected.Equals(actual))
                {
                    throw new PackagePinException(
                        "Package \"" + pin.Key + "\" is pinned to " + pin.Value + " (assembly version " + expected + "), but "
                        + (actual == null ? "it is not loaded." : "assembly version " + actual + " is loaded.")
                        + " Rebuild with the pins in build/versions.props.");
                }
            }
        }
    }
}
