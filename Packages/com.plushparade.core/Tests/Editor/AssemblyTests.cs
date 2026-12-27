using System.Linq;
using NUnit.Framework;

namespace PlushParade.Core.Tests
{
    public class AssemblyTests
    {
        [Test]
        public void CoreHasNoEngineReferences()
        {
            var references = typeof(Species).Assembly.GetReferencedAssemblies();
            Assert.IsFalse(references.Any(r => r.Name.StartsWith("UnityEngine") || r.Name.StartsWith("UnityEditor")));
        }
    }
}
