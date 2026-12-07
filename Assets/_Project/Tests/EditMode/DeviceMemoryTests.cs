using Buzzfield.Core;
using NUnit.Framework;

namespace Buzzfield.Tests.EditMode
{
    public class DeviceMemoryTests
    {
        [TestCase(0, 0)]
        [TestCase(-1, 0)]
        [TestCase(1, 1)]
        [TestCase(2764, 3)]
        [TestCase(3072, 3)]
        [TestCase(3700, 4)]
        [TestCase(7500, 8)]
        [TestCase(int.MaxValue, 2097152)]
        public void TierGb_RoundsUpToTheSoldSize(int reportedMb, int gb)
        {
            Assert.That(DeviceMemory.TierGb(reportedMb), Is.EqualTo(gb));
        }
    }
}
