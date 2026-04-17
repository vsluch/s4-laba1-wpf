using System.Runtime.InteropServices;

namespace SpecApp.Models
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct SpecRecord
    {
        public byte Deleted;
        public int PointerToItemRecord;
        public ushort Quantity;
        public int PointerToNextRecord;
    }
}