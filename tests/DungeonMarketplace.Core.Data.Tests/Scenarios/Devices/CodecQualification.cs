using System.Text;
using DungeonMarketplace.Integrations;

namespace DungeonMarketplace.Core.Data.Tests;

internal static class CodecQualification
{
    internal static object Run()
    {
        Check.Equal("LIGHT[3] 0x20FF60FF true 2000;",Encoding.Latin1.GetString(PcbAProtocol.Light(3,0x20ff60ff,2000)),"ASCII public vector");
        Check.Equal((ushort)0x29b1,PcbBProtocol.Crc("123456789"u8),"CRC-16 public check");
        Check.Equal("A55A0907010C2060FFFF07D09ADA",Convert.ToHexString(PcbBProtocol.Light(7,12,0x2060ffff,2000)),"Binary public LED_SET golden");
        Check.Equal("A55A02011083FC",Convert.ToHexString(PcbBProtocol.Frame(1,0x10,[])),"Binary public PING golden");
        Check.Equal("A55A020112A3BE",Convert.ToHexString(PcbBProtocol.IdentityRequest(1)),"Binary public INFO golden");
        Check.True(new PcbBReplyDecoder().Feed(PcbBProtocol.Frame(7,0x91,new byte[175])).Single().IsState(7),"Exact STATE opcode/sequence/length contract");
        Check.True(!new PcbBReplyDecoder().Feed(PcbBProtocol.Frame(8,0x91,new byte[175])).Single().IsState(7),"STATE cannot correlate another sequence");
        Check.Equal((byte)0x11,PcbBProtocol.StateRequest(7)[4],"Read-only GET_STATE opcode");
        var ack=Convert.FromHexString("A55A030780019135");var identity=Convert.FromHexString("A55A0A01920105055043422D4265AA");var ascii="OK PCB-A ASCII/1.1 LIGHTS=16 LCD=20x4x5 PANEL=360x120;\r\n"u8.ToArray();var splits=0;
        for(var cut=0;cut<=identity.Length;cut++)
        {
            var decoder=new PcbBReplyDecoder();var frames=decoder.Feed(identity.AsSpan(0,cut)).Concat(decoder.Feed(identity.AsSpan(cut))).ToArray();Check.True(frames.Length==1&&frames[0].IsIdentity(1),"Binary every split boundary");splits++;
        }
        for(var cut=0;cut<=ascii.Length;cut++)
        {
            var decoder=new PcbAReplyDecoder();var replies=decoder.Feed(ascii.AsSpan(0,cut)).Concat(decoder.Feed(ascii.AsSpan(cut))).ToArray();Check.True(replies.Length==1&&replies[0].IsIdentity&&!decoder.HasPartial,"ASCII every split boundary");splits++;
        }
        var simplified="OK PCB-A ASCII/1.1 LIGHTS=16 LCD=27x8x0 PANEL=0x0;\r\n"u8.ToArray();
        for(var cut=0;cut<=simplified.Length;cut++)
        {
            var decoder=new PcbAReplyDecoder();var replies=decoder.Feed(simplified.AsSpan(0,cut)).Concat(decoder.Feed(simplified.AsSpan(cut))).ToArray();
            Check.True(replies.Length==1&&replies[0].IsIdentity&&!decoder.HasPartial,"Simplified PCB-A identity at every split boundary");splits++;
        }
        foreach(var invalid in new[]{"OK PCB-A ASCII/1.1 LIGHTS=15 LCD=27x8x0 PANEL=0x0;","OK PCB-A ASCII/2 LIGHTS=16 LCD=27x8x0 PANEL=0x0;","OK PCB-A ASCII/1.1 LIGHTS=16 LCD=27x9x0 PANEL=0x0;"})
            Check.True(!new PcbAReplyDecoder().Feed(Encoding.ASCII.GetBytes(invalid)).Single().IsIdentity,"Unsupported identity remains rejected");
        var batch=new PcbBReplyDecoder();var coalesced=batch.Feed(ack.Concat(identity).ToArray());Check.True(coalesced.Count==2&&coalesced[0].IsAck(7,1)&&coalesced[1].IsIdentity(1),"Coalesced complete frames");
        Check.True(!coalesced[0].IsAck(8,1)&&!coalesced[0].IsAck(7,2),"Wrong sequence/opcode never accepts");
        var corrupt=ack.ToArray();corrupt[^1]^=1;var noisy=new PcbBReplyDecoder();var survived=noisy.Feed(new byte[]{0,1,0xa5,1}.Concat(corrupt).Concat(identity).ToArray());Check.True(noisy.InvalidCrc>0&&noisy.NoiseBytes>0&&survived.Any(frame=>frame.IsIdentity(1)),"Noise/CRC scanning preserves inner valid frame but exposes error");
        var length=new PcbBReplyDecoder();length.Feed([0xa5,0x5a,1,0,0]);Check.True(length.InvalidLength>0&&length.BufferedBytes<=260,"Length bounded");
        var waiting=new PcbBReplyDecoder();waiting.Feed([0xa5,0x5a,255]);for(var index=0;index<10000;index++)waiting.Feed([0]);Check.True(waiting.BufferedBytes<=260,"Adversarial stream remains bounded");
        var framing=new BinaryReply(9,0x81,[0,5]);Check.True(!framing.IsNoEffectNak(9,1),"Framing NAK cannot prove business no effect");
        Check.True(new BinaryReply(9,0x81,[1,3]).IsNoEffectNak(9,1),"Correlated documented rejected index");
        foreach(var sequence in new byte[]{254,255,0,1}){var decoder=new PcbBReplyDecoder();Check.True(decoder.Feed(PcbBProtocol.Frame(sequence,0x80,[1])).Single().IsAck(sequence,1),"Sequence wrap codec");}
        var asciiBatch=new PcbAReplyDecoder().Feed("OK;\r\nERR RANGE invalid;\r\n"u8);Check.True(asciiBatch.Count==2&&asciiBatch[0].IsAccepted&&asciiBatch[1].ErrorCode=="RANGE","ASCII ordered/coalesced responses");
        var rejected=false;try{new PcbAReplyDecoder().Feed(Encoding.ASCII.GetBytes(new string('x',514)));}catch(FormatException){rejected=true;}Check.True(rejected,"ASCII bounded invalid response");
        var partials=new[]{"LIGHT[0] 0xFFFFFFFF true 2500","LIGHT[0] 0xFFFFFFFF true 2500\\",new string(' ',12)+"LIGHT[0] 0xFFFFFFFF true 2500\\"};
        foreach(var partial in partials)Check.Equal(0,ModelActuations(Encoding.ASCII.GetBytes(partial).Concat(PcbAProtocol.OverflowBoundary()).ToArray()),"Overflow boundary never completes old partial LIGHT in explicit protocol model");
        return new{GoldenVectors=5,SplitBoundaries=splits,Coalesced=true,NoiseCrcLengthBounds=true,WrongSequenceOpcodeRejected=true,SequenceWrap=true,FramingNakNotNoEffect=true,AsciiOverflowCases=partials.Length,Hardware="None",Provider="None",Classification="Consumer codec logic; ASCII parser safety model is a substitute, not emulator execution"};
    }
    private static int ModelActuations(byte[] bytes)
    {
        var pending=new StringBuilder();var escaped=false;var overflow=false;var commands=0;
        foreach(var value in bytes)
        {
            if(escaped){if(!overflow)pending.Append((char)value);escaped=false;}
            else if(value=='\\'){escaped=true;if(!overflow)pending.Append('\\');}
            else if(value==';'){if(!overflow&&pending.ToString().TrimStart().StartsWith("LIGHT[",StringComparison.Ordinal))commands++;pending.Clear();overflow=false;}
            else if(!overflow)pending.Append((char)value);
            if(pending.Length>4096){overflow=true;pending.Clear();}
        }
        return commands;
    }
}
