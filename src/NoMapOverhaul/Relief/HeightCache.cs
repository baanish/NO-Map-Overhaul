using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace NoMapOverhaul.Relief;

internal sealed class HeightCache
{
    private readonly string _path;
    private readonly byte[] _header;
    private readonly int _length;

    public HeightCache(string folder, string map, string build, int width, int height)
    {
        using var hash = SHA256.Create();
        string id = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(map)), 0, 12).Replace("-", "");
        _path = Path.Combine(folder, id + ".height");
        _header = hash.ComputeHash(Encoding.UTF8.GetBytes($"R16dm:1:{map}:{build}:{width}:{height}"));
        _length = checked(width * height * 2);
    }

    public byte[]? Read()
    {
        if (!File.Exists(_path)) return null;
        using var reader = new BinaryReader(File.OpenRead(_path));
        if (reader.BaseStream.Length != _header.Length + sizeof(uint) + _length ||
            !_header.AsSpan().SequenceEqual(reader.ReadBytes(_header.Length))) return null;

        uint checksum = reader.ReadUInt32();
        byte[] pixels = reader.ReadBytes(_length);
        return checksum == Checksum(pixels) ? pixels : null;
    }

    public void Write(byte[] pixels)
    {
        if (pixels.Length != _length) throw new ArgumentException("Wrong terrain size.", nameof(pixels));
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        string temporary = _path + "." + Guid.NewGuid().ToString("N");
        try
        {
            using (var writer = new BinaryWriter(File.Create(temporary)))
            {
                writer.Write(_header);
                writer.Write(Checksum(pixels));
                writer.Write(pixels);
            }

            if (File.Exists(_path)) File.Replace(temporary, _path, null);
            else File.Move(temporary, _path);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static uint Checksum(byte[] pixels)
    {
        uint value = 2166136261;
        foreach (ushort sample in MemoryMarshal.Cast<byte, ushort>(pixels))
            value = unchecked((value ^ sample) * 16777619);
        return value;
    }
}
