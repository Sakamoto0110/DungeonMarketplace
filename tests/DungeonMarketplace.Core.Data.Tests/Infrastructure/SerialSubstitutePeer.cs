using System.Text;
using DungeonMarketplace.Integrations;
using NekoLib.Devices.Core.Transport;

namespace DungeonMarketplace.Core.Data.Tests;

internal sealed class SyntheticSerialAnchor:IExternalSerialAnchor
{
    public string EvidenceId{get;}="explicit-substitute-peer:"+Guid.NewGuid().ToString("N");
    public DateTimeOffset EstablishedUtc{get;}=DateTimeOffset.UtcNow;
    public bool IsValid()=>true;
}
internal sealed class SerialSubstitutePeer:IAsyncDisposable
{
    private readonly SerialCommTransport _transport;private readonly bool _binary;private readonly CancellationTokenSource _stop=new();private Task _loop=Task.CompletedTask;
    internal readonly Queue<string> Modes=[];internal int ActuationCommands,Accepted,Probes;internal bool ProbeNoise;
    internal readonly Queue<string> StateModes=[];internal int StateProbes;
    private SerialSubstitutePeer(string port,bool binary){_binary=binary;_transport=new SerialCommTransport(port);_transport.Configure(SerialPairProbe.Configuration(port));}
    internal static async Task<SerialSubstitutePeer> OpenAsync(string port,bool binary)
    {var peer=new SerialSubstitutePeer(port,binary);await peer._transport.Open();peer._loop=Task.Run(peer.RunAsync);return peer;}
    private async Task RunAsync()
    {
        var binary=new PcbBReplyDecoder();var ascii=new StringBuilder();
        try
        {
            while(!_stop.IsCancellationRequested)
            {
                var bytes=await _transport.ReadAll(100,5,_stop.Token);if(bytes is null)continue;
                if(_binary){foreach(var frame in binary.Feed(bytes))await RespondAsync(frame.Opcode,frame.Sequence);}
                else foreach(var value in bytes){if(value==';'){var text=ascii.ToString().Trim();ascii.Clear();await RespondAsync(text=="SYS ID"?(byte)0x12:(byte)1,0);}else{if(ascii.Length>4096)throw new AssertionFailure("Substitute peer input bounded");ascii.Append((char)value);}}
            }
        }
        catch(OperationCanceledException)when(_stop.IsCancellationRequested){}
    }
    private async Task RespondAsync(byte opcode,byte sequence)
    {
        byte[] reply;
        if(opcode==0x12)
        {
            Probes++;reply=_binary?PcbBProtocol.Frame(sequence,0x92,[1,5,5,80,67,66,45,66]):"OK PCB-A ASCII/1.1 LIGHTS=16 LCD=20x4x5 PANEL=360x120;\r\n"u8.ToArray();
            if(ProbeNoise)reply=_binary?new byte[]{0}.Concat(reply).ToArray():reply.Concat("PARTIAL"u8.ToArray()).ToArray();
        }
        else if(_binary&&opcode==0x11)
        {
            StateProbes++;var mode=StateModes.Count==0?"valid":StateModes.Dequeue();var data=new byte[175];data[0]=1;data[1]=0;data[2]=255;data[3]=0;data[4]=255;data[5]=4;data[6]=176;
            if(mode=="length")data=data[..174];
            if(mode=="invalid-on")data[0]=2;
            reply=PcbBProtocol.Frame(mode=="sequence"?unchecked((byte)(sequence+1)):sequence,mode=="opcode"?(byte)0x90:(byte)0x91,data);
            if(mode=="crc")reply[^1]^=1;
            if(mode=="noise")reply=new byte[]{0}.Concat(reply).ToArray();
            if(mode=="extra")reply=reply.Concat(reply).ToArray();
            if(mode=="partial-tail")reply=reply.Concat(new byte[]{0xa5}).ToArray();
        }
        else
        {
            ActuationCommands++;var mode=Modes.Count==0?"accepted":Modes.Dequeue();if(mode=="silent")return;if(mode=="silent-consumed"){Accepted++;return;}
            if(mode=="late")await Task.Delay(250,_stop.Token);
            reply=_binary?PcbBProtocol.Frame(sequence,0x80,[1]):"OK;\r\n"u8.ToArray();
            if(mode=="rejected")reply=_binary?PcbBProtocol.Frame(sequence,0x81,[1,3]):"ERR RANGE fixture;\r\n"u8.ToArray();
            else Accepted++;
            if(mode=="wrong-sequence"&&_binary)reply=PcbBProtocol.Frame(unchecked((byte)(sequence+1)),0x80,[1]);
            if(mode=="wrong-opcode"&&_binary)reply=PcbBProtocol.Frame(sequence,0x80,[2]);
            if(mode=="crc"&&_binary)reply[^1]^=1;
            if(mode=="extra")reply=reply.Concat(reply).ToArray();
        }
        await _transport.Write(reply,0,reply.Length,_stop.Token);
    }
    public async ValueTask DisposeAsync()
    {_stop.Cancel();await _loop.WaitAsync(TimeSpan.FromSeconds(3));await _transport.DisposeAsync();_stop.Dispose();}
}
