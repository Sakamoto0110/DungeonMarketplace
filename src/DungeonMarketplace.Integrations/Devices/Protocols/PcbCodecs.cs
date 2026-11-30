using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace DungeonMarketplace.Integrations;

public sealed record AsciiReply(string Text)
{
    public bool IsIdentity=>Text is "OK PCB-A ASCII/1.1 LIGHTS=16 LCD=20x4x5 PANEL=360x120" or "OK PCB-A ASCII/1.1 LIGHTS=16 LCD=27x8x0 PANEL=0x0";
    public bool IsAccepted=>Text=="OK";
    public string? ErrorCode=>Text.StartsWith("ERR ",StringComparison.Ordinal)?Text.Split(' ',StringSplitOptions.RemoveEmptyEntries).ElementAtOrDefault(1):null;
}
public static class PcbAProtocol
{
    public static byte[] IdentityRequest()=>"SYS ID;"u8.ToArray();
    public static byte[] Light(int address,uint rgba,int durationMs)
    {
        if(address is <0 or >15||durationMs is <0 or >65535)throw new ArgumentOutOfRangeException(nameof(address));
        return Encoding.Latin1.GetBytes(FormattableString.Invariant($"LIGHT[{address}] 0x{rgba:X8} true {durationMs};"));
    }
    // This can force a parser boundary but does not prove response correlation after an
    // inconclusive old fence. It is never sufficient by itself to rearm a dirty adapter.
    public static byte[] OverflowBoundary()=>Encoding.ASCII.GetBytes(new string('X',8194)+";");
}
public sealed class PcbAReplyDecoder
{
    private readonly List<byte> _bytes=[];
    public IReadOnlyList<AsciiReply> Feed(ReadOnlySpan<byte> bytes)
    {
        var replies=new List<AsciiReply>();
        foreach(var value in bytes)
        {
            if(value==';')
            {
                var text=Encoding.Latin1.GetString(_bytes.ToArray()).Trim();_bytes.Clear();
                if(text.Length==0)continue;
                if(text!="OK"&&!text.StartsWith("OK ",StringComparison.Ordinal)&&!text.StartsWith("ERR ",StringComparison.Ordinal))throw new FormatException("Unexpected ASCII response.");
                replies.Add(new(text));
            }
            else
            {
                if(value<32&&value is not (9 or 10 or 13))throw new FormatException("Nontext ASCII response.");
                if(_bytes.Count>=512)throw new FormatException("ASCII response bound exceeded.");_bytes.Add(value);
            }
        }
        return replies.AsReadOnly();
    }
    public bool HasPartial=>_bytes.Any(value=>value is not (9 or 10 or 13 or 32));
}
public sealed record BinaryReply
{
    private readonly byte[] _data;
    public byte Sequence{get;}
    public byte Opcode{get;}
    public byte[] Data=>_data.ToArray();
    public BinaryReply(byte sequence,byte opcode,ReadOnlySpan<byte> data){Sequence=sequence;Opcode=opcode;_data=data.ToArray();}
    public bool IsAck(byte sequence,byte command)=>Sequence==sequence&&Opcode==0x80&&_data.Length==1&&_data[0]==command;
    public bool IsNoEffectNak(byte sequence,byte command)=>Sequence==sequence&&Opcode==0x81&&_data.Length==2&&_data[0]==command&&_data[1] is >=1 and <=4;
    public bool IsIdentity(byte sequence)=>Sequence==sequence&&Opcode==0x92&&_data.AsSpan().SequenceEqual(new byte[]{1,5,5,80,67,66,45,66});
    public bool IsState(byte sequence)=>Sequence==sequence&&Opcode==0x91&&_data.Length==175;
}
public static class PcbBProtocol
{
    public static ushort Crc(ReadOnlySpan<byte> bytes)
    {
        ushort crc=0xffff;foreach(var value in bytes){crc^=(ushort)(value<<8);for(var bit=0;bit<8;bit++)crc=(ushort)((crc&0x8000)!=0?(crc<<1)^0x1021:crc<<1);}return crc;
    }
    public static byte[] Frame(byte sequence,byte opcode,ReadOnlySpan<byte> data)
    {
        if(data.Length>253)throw new ArgumentOutOfRangeException(nameof(data));var frame=new byte[data.Length+7];frame[0]=0xa5;frame[1]=0x5a;frame[2]=(byte)(data.Length+2);frame[3]=sequence;frame[4]=opcode;data.CopyTo(frame.AsSpan(5));BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(frame.Length-2),Crc(frame.AsSpan(2,frame.Length-4)));return frame;
    }
    public static byte[] Light(byte sequence,int address,uint rgba,int durationMs)
    {
        if(address is <0 or >24||durationMs is <0 or >65535)throw new ArgumentOutOfRangeException(nameof(address));
        var data=new byte[7];data[0]=(byte)address;BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(1),rgba);BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(5),(ushort)durationMs);return Frame(sequence,1,data);
    }
    public static byte[] IdentityRequest(byte sequence)=>Frame(sequence,0x12,[]);
    public static byte[] StateRequest(byte sequence)=>Frame(sequence,0x11,[]);
}
public sealed class PcbBReplyDecoder
{
    private readonly List<byte> _buffer=[];
    public long NoiseBytes{get;private set;}
    public long InvalidCrc{get;private set;}
    public long InvalidLength{get;private set;}
    public int BufferedBytes=>_buffer.Count;
    public IReadOnlyList<BinaryReply> Feed(ReadOnlySpan<byte> bytes)
    {
        var replies=new List<BinaryReply>();
        foreach(var value in bytes)
        {
            _buffer.Add(value);
            while(_buffer.Count>=2)
            {
                if(_buffer[0]!=0xa5||_buffer[1]!=0x5a){_buffer.RemoveAt(0);NoiseBytes++;continue;}
                if(_buffer.Count<3)break;var length=_buffer[2];if(length<2){InvalidLength++;_buffer.RemoveAt(0);continue;}
                var total=length+5;if(_buffer.Count<total)break;
                var frame=_buffer.Take(total).ToArray();
                if(PcbBProtocol.Crc(frame.AsSpan(2,total-4))!=BinaryPrimitives.ReadUInt16BigEndian(frame.AsSpan(total-2))){InvalidCrc++;_buffer.RemoveAt(0);continue;}
                replies.Add(new(frame[3],frame[4],frame.AsSpan(5,length-2)));_buffer.RemoveRange(0,total);
            }
            if(_buffer.Count>260)throw new FormatException("Binary decoder bound exceeded.");
        }
        return replies.AsReadOnly();
    }
}
