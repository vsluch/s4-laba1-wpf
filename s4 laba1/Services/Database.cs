using SpecApp.Helpers;
using SpecApp.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;

namespace SpecApp.Services
{
    public class Database : IDisposable
    {
        public FileStream ItemsFile { get; private set; }
        public FileStream SpecsFile { get; private set; }
        public ItemsHeader ItemsHeader { get; private set; }
        public SpecHeader SpecHeader { get; private set; }
        public string ItemsFileName { get; private set; }
        public string SpecFileName { get; private set; }

        private int ItemRecordSize => 1 + 4 + 4 + ItemsHeader.DataLength;

        public void Create(string itemsPath, ushort maxNameLen, string specPath = null)
        {
            Close();

            string itemsFullPath = itemsPath;
            if (!itemsFullPath.EndsWith(".prd"))
                itemsFullPath += ".prd";

            string specFullPath = specPath;
            if (string.IsNullOrEmpty(specFullPath))
                specFullPath = Path.ChangeExtension(itemsFullPath, ".prs");
            else if (!specFullPath.EndsWith(".prs"))
                specFullPath += ".prs";

            // Проверка существования файла .prd
            if (File.Exists(itemsFullPath))
            {
                using (var test = File.OpenRead(itemsFullPath))
                {
                    byte[] sig = new byte[2];
                    test.Read(sig, 0, 2);
                    if (sig[0] == 'P' && sig[1] == 'S')
                    {
                        if (!OverwritingConfirmed())
                            return;
                    }
                    else
                        throw new InvalidDataException("Существующий файл имеет неверную сигнатуру");
                }
            }

            // Создание файла изделий
            ItemsFile = new FileStream(itemsFullPath, FileMode.Create, FileAccess.ReadWrite);
            var writer = new BinaryWriter(ItemsFile);

            var header = new ItemsHeader(true);
            header.Signature[0] = (byte)'P';
            header.Signature[1] = (byte)'S';
            header.DataLength = maxNameLen;
            header.PointerToFirstRecord = -1;
            header.PointerToFreeMemory = ItemsHeaderSize;
            byte[] specNameBytes = EncodingHelper.ToWin1251(specFullPath);
            Array.Copy(specNameBytes, header.SpecFileName, Math.Min(specNameBytes.Length, 16));
            for (int i = specNameBytes.Length; i < 16; i++) header.SpecFileName[i] = (byte)' ';

            WriteStruct(writer, header);
            writer.Flush();
            ItemsHeader = header;
            ItemsFileName = itemsFullPath;

            // Создание файла спецификаций
            SpecsFile = new FileStream(specFullPath, FileMode.Create, FileAccess.ReadWrite);
            writer = new BinaryWriter(SpecsFile);
            var specHeader = new SpecHeader { PointerToFirstRecord = -1, PointerToFreeMemory = SpecHeaderSize };
            WriteStruct(writer, specHeader);
            writer.Flush();
            SpecHeader = specHeader;
            SpecFileName = specFullPath;
        }


        public void Open(string itemsPath)
        {
            Close();

            string itemsFullPath = itemsPath;
            if (!itemsFullPath.EndsWith(".prd"))
                itemsFullPath += ".prd";

            if (!File.Exists(itemsFullPath))
                throw new FileNotFoundException("Файл не найден");

            ItemsFile = new FileStream(itemsFullPath, FileMode.Open, FileAccess.ReadWrite);
            var reader = new BinaryReader(ItemsFile);
            var header = ReadStruct<ItemsHeader>(reader);
            if (header.Signature[0] != 'P' || header.Signature[1] != 'S')
                throw new InvalidDataException("Неверная сигнатура");
            ItemsHeader = header;
            ItemsFileName = itemsFullPath;

            string specFullPath = Path.ChangeExtension(itemsFullPath, ".prs");
            if (!File.Exists(specFullPath))
                throw new FileNotFoundException("Файл спецификаций не найден");

            SpecsFile = new FileStream(specFullPath, FileMode.Open, FileAccess.ReadWrite);
            reader = new BinaryReader(SpecsFile);
            var specHeader = ReadStruct<SpecHeader>(reader);
            SpecHeader = specHeader;
            SpecFileName = specFullPath;
        }

        public void Close()
        {
            ItemsFile?.Close();
            SpecsFile?.Close();
            ItemsFile = null;
            SpecsFile = null;
        }

        public void Dispose() => Close();

        // Чтение/запись записей
        public ItemRecord ReadItemRecord(int offset)
        {
            if (ItemsFile == null) throw new InvalidOperationException("Файл не открыт");
            ItemsFile.Seek(offset, SeekOrigin.Begin);
            var reader = new BinaryReader(ItemsFile);
            var rec = new ItemRecord
            {
                Deleted = reader.ReadByte(),
                PointerToSpecRecord = reader.ReadInt32(),
                PointerToNextRecord = reader.ReadInt32()
            };
            byte[] dataBytes = reader.ReadBytes(ItemsHeader.DataLength);
            rec.Data = EncodingHelper.FromWin1251(dataBytes).TrimEnd(' ');
            return rec;
        }

        public void WriteItemRecord(int offset, ItemRecord rec)
        {
            if (ItemsFile == null) throw new InvalidOperationException("Файл не открыт");
            ItemsFile.Seek(offset, SeekOrigin.Begin);
            var writer = new BinaryWriter(ItemsFile);
            writer.Write(rec.Deleted);
            writer.Write(rec.PointerToSpecRecord);
            writer.Write(rec.PointerToNextRecord);
            byte[] dataBytes = EncodingHelper.ToWin1251(rec.Data);
            if (dataBytes.Length > ItemsHeader.DataLength)
                Array.Resize(ref dataBytes, ItemsHeader.DataLength);
            else if (dataBytes.Length < ItemsHeader.DataLength)
                Array.Resize(ref dataBytes, ItemsHeader.DataLength);
            writer.Write(dataBytes);
            writer.Flush();
        }

        public int AddItemRecord(ItemRecord rec)
        {
            int newOffset = ItemsHeader.PointerToFreeMemory;
            WriteItemRecord(newOffset, rec);
            var header = ItemsHeader;
            header.PointerToFreeMemory += ItemRecordSize;
            ItemsHeader = header;
            UpdateItemsHeader();

            if (ItemsHeader.PointerToFirstRecord == -1)
            {
                header = ItemsHeader;
                header.PointerToFirstRecord = newOffset;
                ItemsHeader = header;
                UpdateItemsHeader();
            }
            else
            {
                int cur = ItemsHeader.PointerToFirstRecord;
                while (true)
                {
                    var curRec = ReadItemRecord(cur);
                    if (curRec.PointerToNextRecord == -1)
                    {
                        curRec.PointerToNextRecord = newOffset;
                        WriteItemRecord(cur, curRec);
                        break;
                    }
                    cur = curRec.PointerToNextRecord;
                }
            }
            return newOffset;
        }

        public SpecRecord ReadSpecRecord(int offset)
        {
            if (SpecsFile == null) throw new InvalidOperationException("Файл спецификаций не открыт");
            SpecsFile.Seek(offset, SeekOrigin.Begin);
            var reader = new BinaryReader(SpecsFile);
            return new SpecRecord
            {
                Deleted = reader.ReadByte(),
                PointerToItemRecord = reader.ReadInt32(),
                Quantity = reader.ReadUInt16(),
                PointerToNextRecord = reader.ReadInt32()
            };
        }

        public void WriteSpecRecord(int offset, SpecRecord rec)
        {
            if (SpecsFile == null) throw new InvalidOperationException("Файл спецификаций не открыт");
            SpecsFile.Seek(offset, SeekOrigin.Begin);
            var writer = new BinaryWriter(SpecsFile);
            writer.Write(rec.Deleted);
            writer.Write(rec.PointerToItemRecord);
            writer.Write(rec.Quantity);
            writer.Write(rec.PointerToNextRecord);
            writer.Flush();
        }

        public int AddSpecRecord(SpecRecord rec)
        {
            int newOffset = SpecHeader.PointerToFreeMemory;
            WriteSpecRecord(newOffset, rec);
            var header = SpecHeader;
            header.PointerToFreeMemory += 11;
            if (header.PointerToFirstRecord == -1)
                header.PointerToFirstRecord = newOffset;
            SpecHeader = header;
            UpdateSpecHeader();
            return newOffset;
        }

        public int FindItemByName(string name)
        {
            int cur = ItemsHeader.PointerToFirstRecord;
            while (cur != -1)
            {
                var rec = ReadItemRecord(cur);
                if (rec.Deleted == 0 && rec.Data == name)
                    return cur;
                cur = rec.PointerToNextRecord;
            }
            return -1;
        }

        // Команды
        public void InputComponent(string name, string type)
        {
            if (ItemsFile == null) throw new InvalidOperationException("Файл не открыт");
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Имя не может быть пустым");
            if (FindItemByName(name) != -1) throw new InvalidOperationException("Компонент уже существует");

            var rec = new ItemRecord
            {
                Deleted = 0,
                PointerToSpecRecord = -1,
                PointerToNextRecord = -1,
                Data = name
            };
            AddItemRecord(rec);
        }

        public void InputSpec(string parentName, string childName, ushort quantity)
        {
            if (ItemsFile == null || SpecsFile == null) throw new InvalidOperationException("Файлы не открыты");
            int parentOff = FindItemByName(parentName);
            if (parentOff == -1) throw new InvalidOperationException("Родитель не найден");
            int childOff = FindItemByName(childName);
            if (childOff == -1) throw new InvalidOperationException("Ребёнок не найден");

            var parent = ReadItemRecord(parentOff);
            var spec = new SpecRecord
            {
                Deleted = 0,
                PointerToItemRecord = childOff,
                Quantity = quantity,
                PointerToNextRecord = -1
            };
            int newSpecOff = AddSpecRecord(spec);

            if (parent.PointerToSpecRecord == -1)
            {
                parent.PointerToSpecRecord = newSpecOff;
                WriteItemRecord(parentOff, parent);
            }
            else
            {
                int cur = parent.PointerToSpecRecord;
                while (true)
                {
                    var curSpec = ReadSpecRecord(cur);
                    if (curSpec.PointerToNextRecord == -1)
                    {
                        curSpec.PointerToNextRecord = newSpecOff;
                        WriteSpecRecord(cur, curSpec);
                        break;
                    }
                    cur = curSpec.PointerToNextRecord;
                }
            }
        }

        public void DeleteComponent(string name)
        {
            if (ItemsFile == null) throw new InvalidOperationException("Файл не открыт");
            int off = FindItemByName(name);
            if (off == -1) throw new InvalidOperationException("Компонент не найден");
            if (HasReferences(off)) throw new InvalidOperationException("На компонент есть ссылки");

            var rec = ReadItemRecord(off);
            if (rec.Deleted != 0) throw new InvalidOperationException("Компонент уже удалён");
            rec.Deleted = 0xFF;
            WriteItemRecord(off, rec);
            if (rec.PointerToSpecRecord != -1)
                MarkSpecChainDeleted(rec.PointerToSpecRecord);
        }

        public void DeleteSpec(string parentName, string childName)
        {
            if (ItemsFile == null || SpecsFile == null) throw new InvalidOperationException("Файлы не открыты");
            int parentOff = FindItemByName(parentName);
            if (parentOff == -1) throw new InvalidOperationException("Родитель не найден");
            int childOff = FindItemByName(childName);
            if (childOff == -1) throw new InvalidOperationException("Ребёнок не найден");

            var parent = ReadItemRecord(parentOff);
            if (parent.PointerToSpecRecord == -1) throw new InvalidOperationException("У родителя нет спецификации");

            int cur = parent.PointerToSpecRecord;
            bool found = false;
            while (cur != -1)
            {
                var spec = ReadSpecRecord(cur);
                if (spec.Deleted == 0 && spec.PointerToItemRecord == childOff)
                {
                    spec.Deleted = 0xFF;
                    WriteSpecRecord(cur, spec);
                    found = true;
                    break;
                }
                cur = spec.PointerToNextRecord;
            }
            if (!found) throw new InvalidOperationException("Запись не найдена");
        }

        public void Restore(string name)
        {
            if (ItemsFile == null) throw new InvalidOperationException("Файл не открыт");
            if (name == "*")
            {
                int cur = ItemsHeader.PointerToFirstRecord;
                while (cur != -1)
                {
                    var rec = ReadItemRecord(cur);
                    if (rec.Deleted != 0)
                    {
                        rec.Deleted = 0;
                        WriteItemRecord(cur, rec);
                    }
                    cur = rec.PointerToNextRecord;
                }
                cur = SpecHeader.PointerToFirstRecord;
                while (cur != -1)
                {
                    var spec = ReadSpecRecord(cur);
                    if (spec.Deleted != 0)
                    {
                        spec.Deleted = 0;
                        WriteSpecRecord(cur, spec);
                    }
                    cur = spec.PointerToNextRecord;
                }
                RebuildItemsOrder();
            }
            else
            {
                int off = FindItemByName(name);
                if (off == -1) throw new InvalidOperationException("Компонент не найден");
                var rec = ReadItemRecord(off);
                if (rec.Deleted == 0) throw new InvalidOperationException("Компонент не удалён");
                rec.Deleted = 0;
                WriteItemRecord(off, rec);
                if (rec.PointerToSpecRecord != -1)
                {
                    int cur = rec.PointerToSpecRecord;
                    while (cur != -1)
                    {
                        var spec = ReadSpecRecord(cur);
                        if (spec.Deleted != 0)
                        {
                            spec.Deleted = 0;
                            WriteSpecRecord(cur, spec);
                        }
                        cur = spec.PointerToNextRecord;
                    }
                }
                RebuildItemsOrder();
            }
        }


        // Вспомогательные методы
        private bool HasReferences(int itemOffset)
        {
            int cur = SpecHeader.PointerToFirstRecord;
            while (cur != -1)
            {
                var spec = ReadSpecRecord(cur);
                if (spec.Deleted == 0 && spec.PointerToItemRecord == itemOffset)
                    return true;
                cur = spec.PointerToNextRecord;
            }
            return false;
        }

        private void MarkSpecChainDeleted(int firstSpecOffset)
        {
            int cur = firstSpecOffset;
            while (cur != -1)
            {
                var spec = ReadSpecRecord(cur);
                if (spec.Deleted == 0)
                {
                    spec.Deleted = 0xFF;
                    WriteSpecRecord(cur, spec);
                }
                cur = spec.PointerToNextRecord;
            }
        }

        private void RebuildItemsOrder()
        {
            var entries = new List<(string name, int offset)>();
            int cur = ItemsHeader.PointerToFirstRecord;
            while (cur != -1)
            {
                var rec = ReadItemRecord(cur);
                if (rec.Deleted == 0)
                    entries.Add((rec.Data, cur));
                cur = rec.PointerToNextRecord;
            }
            if (entries.Count == 0)
            {
                var header = ItemsHeader;
                header.PointerToFirstRecord = -1;
                ItemsHeader = header;
                UpdateItemsHeader();
                return;
            }
            entries.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.Ordinal));
            for (int i = 0; i < entries.Count; i++)
            {
                var rec = ReadItemRecord(entries[i].offset);
                int next = (i + 1 < entries.Count) ? entries[i + 1].offset : -1;
                if (rec.PointerToNextRecord != next)
                {
                    rec.PointerToNextRecord = next;
                    WriteItemRecord(entries[i].offset, rec);
                }
                if (i == 0)
                {
                    var header = ItemsHeader;
                    header.PointerToFirstRecord = entries[i].offset;
                    ItemsHeader = header;
                }
            }
            UpdateItemsHeader();
        }

        private void UpdateItemsHeader()
        {
            ItemsFile.Seek(0, SeekOrigin.Begin);
            var writer = new BinaryWriter(ItemsFile);
            WriteStruct(writer, ItemsHeader);
            writer.Flush();
        }

        private void UpdateSpecHeader()
        {
            SpecsFile.Seek(0, SeekOrigin.Begin);
            var writer = new BinaryWriter(SpecsFile);
            WriteStruct(writer, SpecHeader);
            writer.Flush();
        }

        private static int ItemsHeaderSize => System.Runtime.InteropServices.Marshal.SizeOf<ItemsHeader>();
        private static int SpecHeaderSize => System.Runtime.InteropServices.Marshal.SizeOf<SpecHeader>();

        private static T ReadStruct<T>(BinaryReader reader) where T : struct
        {
            byte[] bytes = reader.ReadBytes(System.Runtime.InteropServices.Marshal.SizeOf<T>());
            var handle = System.Runtime.InteropServices.GCHandle.Alloc(bytes, System.Runtime.InteropServices.GCHandleType.Pinned);
            T result = (T)System.Runtime.InteropServices.Marshal.PtrToStructure(handle.AddrOfPinnedObject(), typeof(T));
            handle.Free();
            return result;
        }

        private static void WriteStruct<T>(BinaryWriter writer, T structure) where T : struct
        {
            int size = System.Runtime.InteropServices.Marshal.SizeOf<T>();
            byte[] bytes = new byte[size];
            var handle = System.Runtime.InteropServices.GCHandle.Alloc(bytes, System.Runtime.InteropServices.GCHandleType.Pinned);
            System.Runtime.InteropServices.Marshal.StructureToPtr(structure, handle.AddrOfPinnedObject(), false);
            handle.Free();
            writer.Write(bytes);
        }

        private static bool OverwritingConfirmed()
        {
            var result = MessageBox.Show("Файл существует. Перезаписать?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            return result == MessageBoxResult.Yes;
        }
    }
}