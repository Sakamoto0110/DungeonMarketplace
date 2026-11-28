using System.Net;
using System.Net.Http;
using System.IO;
using System.Security.Cryptography;
using System.Windows.Media.Imaging;
using DungeonMarketplace.Core;

namespace DungeonMarketplace.Integrations;

public sealed class CatalogMediaCache : ICatalogAssetVerifier,IDisposable
{
    private readonly string _root;
    private readonly HttpClient _client;
    private readonly SemaphoreSlim _gate=new(1,1);
    private readonly TimeSpan _requestBudget;
    public const int MaximumBytes=5*1024*1024;
    public CatalogMediaCache(string root,HttpMessageHandler? handler=null,TimeSpan? requestBudget=null)
    {
        _root=Path.GetFullPath(root);Directory.CreateDirectory(_root);
        if((File.GetAttributes(_root)&FileAttributes.ReparsePoint)!=0)throw new IOException("Media cache root cannot be a reparse point.");
        _requestBudget=requestBudget??TimeSpan.FromSeconds(8);if(_requestBudget<=TimeSpan.Zero||_requestBudget>TimeSpan.FromSeconds(30))throw new ArgumentOutOfRangeException(nameof(requestBudget));
        _client=new HttpClient(handler??new SocketsHttpHandler{AllowAutoRedirect=false},true){Timeout=Timeout.InfiniteTimeSpan};
    }
    private static CatalogImageSnapshot Placeholder(string url,CatalogImageStatus status)=>new(url,"","","",0,0,status);
    internal static bool Allowed(Uri uri)=>uri.Scheme=="https"&&uri.Host=="www.dnd5eapi.co"&&uri.IsDefaultPort&&uri.UserInfo.Length==0&&uri.Fragment.Length==0;
    public async Task<CatalogImageSnapshot> FetchAsync(string sourceUrl,CancellationToken token=default)
    {
        if(string.IsNullOrWhiteSpace(sourceUrl))return Placeholder("",CatalogImageStatus.NotProvided);
        if(!Uri.TryCreate(new Uri("https://www.dnd5eapi.co/"),sourceUrl,out var uri)||!Allowed(uri))return Placeholder(sourceUrl,CatalogImageStatus.RejectedOrigin);
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(token);deadline.CancelAfter(_requestBudget);var operationToken=deadline.Token;var acquired=false;
        try
        {
            await _gate.WaitAsync(operationToken);acquired=true;
            using var response=await _client.GetAsync(uri,HttpCompletionOption.ResponseHeadersRead,operationToken);
            if(!response.IsSuccessStatusCode)return Placeholder(uri.AbsoluteUri,CatalogImageStatus.Unavailable);
            var mime=response.Content.Headers.ContentType?.MediaType;
            if(mime is not ("image/png" or "image/jpeg")||response.Content.Headers.ContentLength>MaximumBytes)return Placeholder(uri.AbsoluteUri,CatalogImageStatus.Invalid);
            await using var body=await response.Content.ReadAsStreamAsync(operationToken);using var buffer=new MemoryStream();var bytes=new byte[8192];
            while(true){var count=await body.ReadAsync(bytes,operationToken);if(count==0)break;if(buffer.Length+count>MaximumBytes)return Placeholder(uri.AbsoluteUri,CatalogImageStatus.Invalid);await buffer.WriteAsync(bytes.AsMemory(0,count),operationToken);}
            var content=buffer.ToArray();var dimensions=Validate(content,mime);var hash=Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();var key=hash+(mime=="image/png"?".png":".jpg");
            var destination=ResolveKey(key,hash,mime);var temporary=Path.Combine(_root,"."+Guid.NewGuid().ToString("N")+".partial");
            try
            {
                await using(var file=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None,8192,FileOptions.WriteThrough|FileOptions.Asynchronous))
                {await file.WriteAsync(content,operationToken);await file.FlushAsync(operationToken);file.Flush(true);}
                File.Move(temporary,destination,true);
            }
            finally{if(File.Exists(temporary))File.Delete(temporary);}
            return new(uri.AbsoluteUri,hash,key,mime,dimensions.Width,dimensions.Height,CatalogImageStatus.Verified);
        }
        catch(Exception exception)when(exception is HttpRequestException or IOException or NotSupportedException or ArgumentException or FileFormatException){return Placeholder(uri.AbsoluteUri,CatalogImageStatus.Invalid);}
        catch(OperationCanceledException)when(!token.IsCancellationRequested){return Placeholder(uri.AbsoluteUri,CatalogImageStatus.Unavailable);}
        finally{if(acquired)_gate.Release();}
    }
    public async Task<CatalogImageSnapshot> EnsureLocalAsync(CatalogImageSnapshot image,CancellationToken token=default)
    {
        if(image.Status!=CatalogImageStatus.Verified)return image;
        if(await IsVerifiedAsync(image,token))return image;
        // Never trust an arbitrary local path from SQL. Only this origin and exact expected content may repair it.
        try{ResolveKey(image.CacheKey,image.Sha256,image.MediaType);}catch(ArgumentException){return Placeholder(image.SourceUrl,CatalogImageStatus.Invalid);}
        var repaired=await FetchAsync(image.SourceUrl,token);
        return repaired.Status==CatalogImageStatus.Verified&&repaired.Sha256==image.Sha256&&repaired.Width==image.Width&&repaired.Height==image.Height?repaired:Placeholder(image.SourceUrl,CatalogImageStatus.Unavailable);
    }
    public async Task<bool> IsVerifiedAsync(CatalogImageSnapshot image,CancellationToken token=default)
    {
        try
        {
            var path=ResolveKey(image.CacheKey,image.Sha256,image.MediaType);
            if(!File.Exists(path)||(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0||new FileInfo(path).Length>MaximumBytes)return false;
            var bytes=await File.ReadAllBytesAsync(path,token);
            if(Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()!=image.Sha256)return false;
            var size=Validate(bytes,image.MediaType);return size.Width==image.Width&&size.Height==image.Height;
        }
        catch(Exception exception)when(exception is IOException or ArgumentException or NotSupportedException or FileFormatException){return false;}
    }
    public async Task<string?> ResolveVerifiedPathAsync(CatalogImageSnapshot image,CancellationToken token=default)=>await IsVerifiedAsync(image,token)?ResolveKey(image.CacheKey,image.Sha256,image.MediaType):null;
    private string ResolveKey(string key,string hash,string mime)
    {
        if(hash.Length!=64||hash.Any(character=>character is not (>= '0' and <= '9' or >= 'a' and <= 'f'))||mime is not ("image/png" or "image/jpeg")||key!=hash+(mime=="image/png"?".png":".jpg"))throw new ArgumentException("Invalid content-addressed image reference.");
        var path=Path.GetFullPath(Path.Combine(_root,key));if(!path.StartsWith(_root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Image cache escape rejected.");return path;
    }
    private static (int Width,int Height) Validate(byte[] bytes,string mime)
    {
        if(bytes.Length is <24 or >MaximumBytes)throw new ArgumentException("Invalid image size.");
        if(mime=="image/png")
        {
            if(!bytes.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10})||!bytes.AsSpan(12,4).SequenceEqual("IHDR"u8))throw new ArgumentException("PNG signature rejected.");
            var width=System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16,4));var height=System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20,4));CheckDimensions(width,height);
        }
        else if(mime=="image/jpeg")
        {
            if(bytes[0]!=255||bytes[1]!=216)throw new ArgumentException("JPEG signature rejected.");
            var found=false;
            for(var offset=2;offset+8<bytes.Length;)
            {
                if(bytes[offset++]!=255)continue;var marker=bytes[offset++];if(marker is 0 or 255)continue;
                if(marker is 216 or 217 or >=208 and <=215)continue;
                var length=System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(offset,2));if(length<2||offset+length>bytes.Length)throw new ArgumentException("JPEG segment rejected.");
                if(marker is 192 or 193 or 194){CheckDimensions(System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(offset+5,2)),System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(offset+3,2)));found=true;break;}offset+=length;
            }
            if(!found)throw new ArgumentException("JPEG dimensions missing.");
        }
        else throw new ArgumentException("Unsupported image type.");
        using var stream=new MemoryStream(bytes,false);var decoder=BitmapDecoder.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
        var frame=decoder.Frames.Single();CheckDimensions(frame.PixelWidth,frame.PixelHeight);frame.Freeze();return(frame.PixelWidth,frame.PixelHeight);
    }
    private static void CheckDimensions(int width,int height){if(width is <1 or >4096||height is <1 or >4096||(long)width*height>16000000)throw new ArgumentException("Image dimensions exceed budget.");}
    public void Dispose(){_client.Dispose();_gate.Dispose();}
}
