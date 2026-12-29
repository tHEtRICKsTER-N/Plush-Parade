using System.Linq;
using NUnit.Framework;

namespace PlushParade.Core.Tests
{
    /// <summary>
    /// Verifies that the core simulation assembly remains completely independent of Unity Engine and Editor APIs.
    /// </summary>
    public class AssemblyTests
    {
        /// <summary>Ensures PlushParade.Core does not reference any UnityEngine or UnityEditor assembly.</summary>
        [Test]
        public void CoreHasNoEngineReferences()
        {
            var references = typeof(Species).Assembly.GetReferencedAssemblies();
            Assert.IsFalse(references.Any(r => r.Name.StartsWith("UnityEngine") || r.Name.StartsWith("UnityEditor")));
        }
    }
}
