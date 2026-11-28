using System.IO;
using System.IO.Ports;
using System.Text;
using NekoLib.Devices.Core.Abstractions;
using NekoLib.Devices.Core.Transport;

namespace DungeonMarketplace.Integrations;

public sealed record SerialPairResult(string Client,string Peer,bool Passed,string Classification,string? SafeError,int BytesEachDirection);
public static class SerialPairProbe
{
    public static SerialConfig Configuration(string port)=>new(){PortName=port,BaudRate=115200,DataBits=8,Parity=Parity.None,StopBits=StopBits.One,Handshake=Handshake.None,DtrEnable=false,RtsEnable=false,ReadTimeout=2000,WriteTimeout=2000,NewLine="\r\n"};
    public static async Task<SerialPairResult> RunAsync(string client,string peer,CancellationToken token=default)
    {
        await using var left=new SerialCommTransport(client);await using var right=new SerialCommTransport(peer);
        try
        {
            left.Configure(Configuration(client));right.Configure(Configuration(peer));await left.Open(token);await right.Open(token);
            var outbound=Encoding.ASCII.GetBytes("DMP-PAIR-"+Guid.NewGuid().ToString("N"));var inbound=Encoding.ASCII.GetBytes("DMP-REVERSE-"+Guid.NewGuid().ToString("N"));
            await left.Write(outbound,0,outbound.Length,token);var received=await right.ReadExact(outbound.Length,2000,token);
            await right.Write(inbound,0,inbound.Length,token);var returned=await left.ReadExact(inbound.Length,2000,token);
            var passed=received is not null&&returned is not null&&received.AsSpan().SequenceEqual(outbound)&&returned.AsSpan().SequenceEqual(inbound);
            return new(client,peer,passed,passed?"Real serial pair, bidirectional nonce bytes; no emulator/actuation":"Blocked: pair not proven by actual bidirectional bytes",passed?null:"PairBytesMismatch",Math.Min(outbound.Length,inbound.Length));
        }
        catch(Exception exception)when(exception is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException or TimeoutException)
        {return new(client,peer,false,"Blocked: real port unavailable or pair not established",exception.GetType().Name,0);}
    }
}
