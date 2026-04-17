using System.Runtime.InteropServices;

namespace SpecApp.Models
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct SpecHeader
    {
        public int PointerToFirstRecord;
        public int PointerToFreeMemory;
    }
}