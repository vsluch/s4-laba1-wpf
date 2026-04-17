using System.Runtime.InteropServices;

namespace SpecApp.Models
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct ItemsHeader
    {
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
        public byte[] Signature;
        public ushort DataLength;
        public int PointerToFirstRecord;
        public int PointerToFreeMemory;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public byte[] SpecFileName;

        public ItemsHeader(bool init)
        {
            Signature = new byte[2];
            DataLength = 0;
            PointerToFirstRecord = -1;
            PointerToFreeMemory = 0;
            SpecFileName = new byte[16];
        }
    }
}