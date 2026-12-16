using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace LumenSante.Runtime
{
    internal static class MpClothesHairCatalog
    {
        private const uint Rpf7Version = 0x52504637;
        private const uint OpenEncryption = 0x4E45504F;
        private const uint DirectoryMarker = 0x7FFFFF00;
        private const uint Rsc7Magic = 0x37435352;
        private const uint PedVariationInfoHash = 0x16760659;
        private const int HairComponentIndex = 2;
        private static readonly Regex HairModelName = new Regex(
            @"^hair_(\d+)(?:_.*)?\.ydd$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        internal static bool TryRead(string directory, bool female, out int drawableCapacity,
            out HashSet<int> localDrawables, out string details)
        {
            drawableCapacity = 0;
            localDrawables = new HashSet<int>();
            details = null;
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory)) return false;

            string nestedName = female ? "mpclothes_female.rpf" : "mpclothes_male.rpf";
            bool foundArchive = false;
            bool parsedArchive = false;
            try
            {
                foreach (string archivePath in Directory.GetFiles(directory, "*.rpf", SearchOption.TopDirectoryOnly))
                {
                    using (var stream = new FileStream(archivePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        RpfArchive outer = ReadArchive(stream, 0, stream.Length);
                        foreach (RpfEntry entry in outer.Entries)
                        {
                            if (entry.IsDirectory || !string.Equals(entry.Name, nestedName, StringComparison.OrdinalIgnoreCase))
                                continue;

                            foundArchive = true;
                            if (entry.IsEncrypted || entry.FileSize != 0 || entry.FileUncompressedSize < 16)
                                throw new InvalidDataException("O arquivo interno do mpclothes está comprimido ou criptografado.");

                            long innerOffset = (long)entry.FileOffset * 512L;
                            RpfArchive inner = ReadArchive(stream, innerOffset, entry.FileUncompressedSize);
                            string ymtName = female
                                ? "mp_f_freemode_01_mp_f_clothes_01.ymt"
                                : "mp_m_freemode_01_mp_m_clothes_01.ymt";
                            RpfEntry ymt = inner.Entries.Find(candidate =>
                                !candidate.IsDirectory && string.Equals(candidate.Name, ymtName, StringComparison.OrdinalIgnoreCase));
                            if (ymt == null)
                                throw new InvalidDataException("mpclothes hair YMT not found: " + ymtName + ".");
                            drawableCapacity = ReadHairDrawableCapacity(stream, innerOffset, ymt);
                            AddHairModels(inner, localDrawables);
                            parsedArchive = true;
                        }
                    }
                }

                foreach (string looseModel in Directory.GetFiles(directory, "*.ydd", SearchOption.AllDirectories))
                    AddHairModel(Path.GetFileName(looseModel), localDrawables);

                if (!foundArchive || !parsedArchive)
                {
                    details = foundArchive
                        ? "O arquivo interno do mpclothes não pôde ser lido."
                        : "O arquivo interno " + nestedName + " não foi encontrado.";
                    return false;
                }

                if (drawableCapacity <= 0)
                    throw new InvalidDataException("mpclothes YMT did not declare a hair drawable capacity.");

                int capacity = drawableCapacity;
                localDrawables.RemoveWhere(drawable => drawable < 0 || drawable >= capacity);
                var orderedDrawables = new List<int>(localDrawables);
                orderedDrawables.Sort();
                details = nestedName + ": YMT capacity " + drawableCapacity + "; " + localDrawables.Count +
                    " hair .ydd model(s) [" + string.Join(",", orderedDrawables) + "]";
                return true;
            }
            catch (Exception ex)
            {
                localDrawables.Clear();
                details = ex.Message;
                return false;
            }
        }

        private static void AddHairModels(RpfArchive archive, HashSet<int> localDrawables)
        {
            foreach (RpfEntry entry in archive.Entries)
                if (!entry.IsDirectory) AddHairModel(entry.Name, localDrawables);
        }

        private static void AddHairModel(string name, HashSet<int> localDrawables)
        {
            Match match = HairModelName.Match(name ?? string.Empty);
            if (match.Success && int.TryParse(match.Groups[1].Value, out int drawable))
                localDrawables.Add(drawable);
        }

        private static int ReadHairDrawableCapacity(Stream stream, long archiveOffset, RpfEntry ymt)
        {
            if (!ymt.IsResource || ymt.FileSize < 17)
                throw new InvalidDataException("mpclothes hair YMT is not a readable RSC7 resource.");

            long resourceOffset = archiveOffset + (long)ymt.FileOffset * 512L;
            if (resourceOffset < 0 || resourceOffset > stream.Length - ymt.FileSize)
                throw new InvalidDataException("mpclothes hair YMT exceeds its RPF archive.");

            stream.Position = resourceOffset;
            byte[] resource = ReadExact(stream, (int)ymt.FileSize);
            if (ReadUInt32(resource, 0) != Rsc7Magic)
                throw new InvalidDataException("Invalid RSC7 header in mpclothes hair YMT.");

            byte[] meta;
            using (var compressed = new MemoryStream(resource, 16, resource.Length - 16))
            using (var inflater = new DeflateStream(compressed, CompressionMode.Decompress))
            using (var output = new MemoryStream())
            {
                inflater.CopyTo(output);
                meta = output.ToArray();
            }

            RequireRange(meta, 0, 112);
            ulong blockPointer = ReadUInt64(meta, 48);
            int blockCount = ReadUInt16(meta, 76);
            int blocksOffset = PointerOffset(blockPointer);
            if (blockCount <= 0) throw new InvalidDataException("mpclothes YMT has no metadata blocks.");
            RequireRange(meta, blocksOffset, checked(blockCount * 16));

            int rootOffset = -1;
            for (int i = 0; i < blockCount; i++)
            {
                int blockOffset = blocksOffset + i * 16;
                if (ReadUInt32(meta, blockOffset) != PedVariationInfoHash) continue;
                rootOffset = PointerOffset(ReadUInt64(meta, blockOffset + 8));
                break;
            }
            if (rootOffset < 0) throw new InvalidDataException("mpclothes YMT has no CPedVariationInfo block.");
            RequireRange(meta, rootOffset, 28);

            int hairComponentId = meta[rootOffset + 4 + HairComponentIndex];
            ulong componentPointer = ReadUInt64(meta, rootOffset + 16);
            int componentCount = ReadUInt16(meta, rootOffset + 24);
            if (hairComponentId >= componentCount)
                throw new InvalidDataException("Invalid hair component index in mpclothes YMT.");

            int componentsOffset = PointerTarget(meta, blocksOffset, blockCount, componentPointer);
            int hairOffset = checked(componentsOffset + hairComponentId * 24);
            RequireRange(meta, hairOffset, 18);
            ulong drawablesPointer = ReadUInt64(meta, hairOffset + 8);
            int drawableCount = ReadUInt16(meta, hairOffset + 16);
            int drawablesOffset = PointerTarget(meta, blocksOffset, blockCount, drawablesPointer);
            RequireRange(meta, drawablesOffset, checked(drawableCount * 48));
            if (drawableCount <= 0)
                throw new InvalidDataException("mpclothes YMT declares no hair drawables.");
            return drawableCount;
        }

        private static int PointerTarget(byte[] data, int blocksOffset, int blockCount, ulong pointer)
        {
            int blockId = (int)(pointer & 0xFFF);
            int offset = (int)((pointer >> 12) & 0xFFFFF);
            if (blockId <= 0 || blockId > blockCount)
                throw new InvalidDataException("Invalid block pointer in mpclothes YMT.");
            int blockOffset = blocksOffset + (blockId - 1) * 16;
            int dataOffset = PointerOffset(ReadUInt64(data, blockOffset + 8));
            int target = checked(dataOffset + offset);
            RequireRange(data, target, 0);
            return target;
        }

        private static int PointerOffset(ulong pointer)
        {
            ulong offset = pointer & 0x0FFFFFFF;
            if (offset > int.MaxValue) throw new InvalidDataException("YMT pointer exceeds supported bounds.");
            return (int)offset;
        }

        private static void RequireRange(byte[] data, int offset, int length)
        {
            if (offset < 0 || length < 0 || offset > data.Length - length)
                throw new InvalidDataException("mpclothes YMT structure exceeds decompressed bounds.");
        }

        private static RpfArchive ReadArchive(Stream stream, long offset, long length)
        {
            if (offset < 0 || length < 16 || offset > stream.Length - length)
                throw new InvalidDataException("Limites inválidos no arquivo RPF.");

            stream.Position = offset;
            byte[] header = ReadExact(stream, 16);
            uint version = ReadUInt32(header, 0);
            uint entryCount = ReadUInt32(header, 4);
            uint namesLength = ReadUInt32(header, 8);
            uint encryption = ReadUInt32(header, 12);
            if (version != Rpf7Version) throw new InvalidDataException("Arquivo interno não é RPF7.");
            if (encryption != 0 && encryption != OpenEncryption)
                throw new InvalidDataException("Tabela RPF criptografada não suportada.");
            if (entryCount == 0 || entryCount > 1000000)
                throw new InvalidDataException("Quantidade de entradas inválida na tabela RPF.");

            long tableLength = (long)entryCount * 16L;
            if (16L + tableLength + namesLength > length)
                throw new InvalidDataException("Tabela RPF excede o tamanho do arquivo.");

            byte[] entries = ReadExact(stream, (int)tableLength);
            byte[] names = ReadExact(stream, (int)namesLength);
            var result = new List<RpfEntry>((int)entryCount);
            for (int i = 0; i < (int)entryCount; i++)
            {
                int entryOffset = i * 16;
                uint marker = ReadUInt32(entries, entryOffset + 4);
                var entry = new RpfEntry
                {
                    Name = ReadName(names, ReadUInt16(entries, entryOffset)),
                    IsDirectory = marker == DirectoryMarker
                };

                if (entry.IsDirectory)
                {
                    entry.EntriesIndex = ReadUInt32(entries, entryOffset + 8);
                    entry.EntriesCount = ReadUInt32(entries, entryOffset + 12);
                }
                else if ((marker & 0x80000000) != 0)
                {
                    entry.FileSize = ReadUInt24(entries, entryOffset + 2);
                    entry.FileOffset = ReadUInt24(entries, entryOffset + 5) & 0x7FFFFF;
                    entry.IsResource = true;
                }
                else
                {
                    entry.FileSize = ReadUInt24(entries, entryOffset + 2);
                    entry.FileOffset = ReadUInt24(entries, entryOffset + 5);
                    entry.FileUncompressedSize = ReadUInt32(entries, entryOffset + 8);
                    entry.IsEncrypted = ReadUInt32(entries, entryOffset + 12) != 0;
                }

                result.Add(entry);
            }
            return new RpfArchive(result);
        }

        private static string ReadName(byte[] names, ushort offset)
        {
            if (offset >= names.Length) throw new InvalidDataException("Nome inválido na tabela RPF.");
            int end = offset;
            while (end < names.Length && names[end] != 0) end++;
            return Encoding.UTF8.GetString(names, offset, end - offset);
        }

        private static byte[] ReadExact(Stream stream, int count)
        {
            byte[] buffer = new byte[count];
            int read = 0;
            while (read < count)
            {
                int current = stream.Read(buffer, read, count - read);
                if (current == 0) throw new EndOfStreamException();
                read += current;
            }
            return buffer;
        }

        private static ushort ReadUInt16(byte[] data, int offset) => (ushort)(data[offset] | data[offset + 1] << 8);
        private static uint ReadUInt24(byte[] data, int offset) => (uint)(data[offset] | data[offset + 1] << 8 | data[offset + 2] << 16);
        private static uint ReadUInt32(byte[] data, int offset) =>
            (uint)(data[offset] | data[offset + 1] << 8 | data[offset + 2] << 16 | data[offset + 3] << 24);
        private static ulong ReadUInt64(byte[] data, int offset) =>
            ReadUInt32(data, offset) | ((ulong)ReadUInt32(data, offset + 4) << 32);

        private sealed class RpfArchive
        {
            internal readonly List<RpfEntry> Entries;
            internal RpfArchive(List<RpfEntry> entries) { Entries = entries; }
        }

        private sealed class RpfEntry
        {
            internal string Name;
            internal bool IsDirectory, IsEncrypted, IsResource;
            internal uint EntriesIndex, EntriesCount, FileSize, FileOffset, FileUncompressedSize;
        }
    }
}
