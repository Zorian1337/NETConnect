using NETConnect.Shared.Packet.Headers;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace NETConnect.Shared.IO;

// POTENTIAL CLASS FOR SAVING AND REUSING FIXED OFFSETS
// HARD CODED DYNAMICALLY PULLED

//public record FixedOffset(string Name, object Type, int Length, bool Optional = false); //int Offset, 


public class FixedOffset
{
    public string Name { get; set; }
    public object Type { get; set; }
    public int Length { get; set; }
    public bool Optional { get; set; } = false;

    public FixedOffset(string Name, object Type, int Length, bool Optional = false)
    {
        this.Name = Name;
        this.Type = Type;
        this.Length = Length;
        this.Optional = Optional;
    }
}

public class FixedOffsets
{
    private static readonly Dictionary<(Type, string), PropertyInfo> _propCache = new();
    public static Dictionary<string, FixedOffsets> FixedArrayOffsets { get; set; } = new Dictionary<string, FixedOffsets>();

    public string Name { get; set; }
    public List<FixedOffset> Items { get; set; }

    public int SelectedItemIndex { get; set; } = 0;
    //public FixedOffset SelectedOffset { get; set; } 

    public int GetMaxItemIndex => Items.Count()-1;
    public (long Min, long Max) GetOffsetRange()
    {
        if (Items is null || Items.Count() == 0) return (0, 0);

        int Length = Items.Select(x => x.Length).Sum();
        return (0, Length);
    }

    public FixedOffsets(string Name, params List<FixedOffset> Items)
    {
        this.Name = Name;
        this.Items = Items;

        FixedArrayOffsets.TryAdd(Name, this);
    }


    public FixedOffset? GetItem(string Name)
    {
        if (Items.Any(x => x.Name.ToLower() == Name.ToLower()))
        {
            FixedOffset? Item = Items.Find(x => x.Name.ToLower() == Name.ToLower());
            return Item;
        }
        else return default;
    }

    public void UpdateItem(string Name, object Type)
    {
        FixedOffset? Item = GetItem(Name);
        if (Item is not null) Item.Type = Type;
    }


    public byte[] ToBinary()
    {
        (long Min, long Max)? Range = GetOffsetRange();
        Console.WriteLine($"Range -> {Range.Value.Min}:{Range.Value.Max}");

        long Size = Range.Value.Max;
        Span<byte> data = new byte[Size];

        int offset = 0;
        foreach(var item in Items)
        {
            //Type currentType = item.Type.GetType();
            //string lower = currentType.Name.ToLower();

            //Console.WriteLine($"{item.Name} - {lower} - Length: {item.Length} - Offset: {offset}");

            switch (item.Type)
            {
                //
                case byte b: data[offset] = b; break;
                case UInt16 us: BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], us); break;
                case int i: BinaryPrimitives.WriteInt32LittleEndian(data[offset..], i); break;
                case long l: BinaryPrimitives.WriteInt64LittleEndian(data[offset..], l); break;
                case ulong ul: BinaryPrimitives.WriteUInt64LittleEndian(data[offset..], ul); break;

                //
                case Guid g: g.TryWriteBytes(data[offset..]); break;

                //default: Console.WriteLine($"Missing binary implementation for \n -> {item.Name} - {lower} - Length: {item.Length} - Offset: {offset}"); break;
                default:throw new NotSupportedException($"No binary writer for {item.Name} ({item.Type?.GetType().Name}) at offset {offset}");
            }

            offset += item.Length;
        }

        return data.ToArray();
    }

    public T FromBinary<T>(Span<byte> buffer) where T : new()
    {
        var result = new T();

        int offset = 0;
        foreach (var item in Items)
        {
            Type currentType = item.Type.GetType();
            string lower = currentType.Name.ToLower();

            object value = item.Type switch
            {
                byte => buffer[offset],
                ushort => BinaryPrimitives.ReadUInt16LittleEndian(buffer[offset..]),
                int => BinaryPrimitives.ReadInt32LittleEndian(buffer[offset..]),
                long => BinaryPrimitives.ReadInt64LittleEndian(buffer[offset..]),
                ulong => BinaryPrimitives.ReadUInt64LittleEndian(buffer[offset..]),
                Guid => new Guid(buffer.Slice(offset, 16)),
                _ => throw new NotSupportedException($"No reader for {item.Name} ({item.Type?.GetType().Name}) at offset {offset}")
            };

            var prop = GetProp(typeof(T), item.Name);
            if (prop is null || !prop.CanWrite) throw new InvalidOperationException($"{typeof(T).Name} has no writable property '{item.Name}'");
            prop.SetValue(result, value);

            offset += item.Length;
        }

        return result;
    }


    static PropertyInfo GetProp(Type t, string name)
    {
        var key = (t, name);
        if (!_propCache.TryGetValue(key, out var p))
        {
            p = t.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase)
                ?? throw new InvalidOperationException($"{t.Name}.{name} not found");
            _propCache[key] = p;
        }
        return p;
    }
}


