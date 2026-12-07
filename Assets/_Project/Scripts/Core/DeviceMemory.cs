namespace Buzzfield.Core
{
    /// <summary>
    /// The memory size a phone is sold with, for the analytics user property that sorts memory
    /// trouble by device class. The system reports less than that (the kernel keeps a part), so the
    /// size is rounded up: a "3 GB" phone that reports 2.7 GB is 3.
    /// </summary>
    public static class DeviceMemory
    {
        private const int MbPerGb = 1024;

        /// <param name="systemMemoryMb">Total memory the system reports, in MB; 0 or less when unknown.</param>
        /// <returns>Whole GB, or 0 when unknown.</returns>
        public static int TierGb(int systemMemoryMb) =>
            systemMemoryMb <= 0 ? 0 : (systemMemoryMb - 1) / MbPerGb + 1;
    }
}
