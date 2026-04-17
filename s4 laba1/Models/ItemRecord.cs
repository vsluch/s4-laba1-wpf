namespace SpecApp.Models
{
    public class ItemRecord
    {
        public byte Deleted;          // 0 – активна, 0xFF – удалена
        public int PointerToSpecRecord;
        public int PointerToNextRecord;
        public string Data;           // имя компонента
    }
}