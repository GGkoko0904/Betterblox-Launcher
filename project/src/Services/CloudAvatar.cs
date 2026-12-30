using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace BetterBlox.Services;

internal static class CloudAvatar
{
    static readonly HttpClient client=new(new HttpClientHandler {
        UseCookies=false, AllowAutoRedirect=false, AutomaticDecompression=DecompressionMethods.All
    }){Timeout=TimeSpan.FromSeconds(15), MaxResponseContentBufferSize=16_000_000};

    // Credentials go only to thumbnails.roblox.com. Never forward them to asset hosts.
    internal static async Task<Model3D> Fetch(long id,string key,CancellationToken ct)
    {
        for(int i=0;i<4;i++)
        {
            using var request=new HttpRequestMessage(HttpMethod.Get,$"https://thumbnails.roblox.com/v1/users/avatar-3d?userId={id}");
            request.Headers.Add("x-api-key",key);
            using var response=await client.SendAsync(request,ct);
            if(response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized) throw new UnauthorizedAccessException();
            response.EnsureSuccessStatusCode();
            var meta=await response.Content.ReadFromJsonAsync<JsonElement>(ct);
            if(meta.GetProperty("targetId").GetInt64()!=id) throw new InvalidDataException();
            if(meta.GetProperty("state").GetString()=="Pending"){await Task.Delay(1500,ct);continue;}
            var url=meta.GetProperty("imageUrl").GetString()!;
            var data=JsonSerializer.Deserialize<JsonElement>(await Resource(url,ct));
            var obj=Encoding.UTF8.GetString(await Resource(data.GetProperty("obj").GetString()!,ct));
            var mtl=Encoding.UTF8.GetString(await Resource(data.GetProperty("mtl").GetString()!,ct));
            var maps=new Dictionary<string,BitmapSource>();
            long bytes=0;
            foreach(var ln in Lines(mtl).Where(a=>a[0]=="map_Kd"))
            {
                string name=ln[^1];
                if(maps.ContainsKey(name))continue;
                if(maps.Count>=24 || bytes>32_000_000) throw new InvalidDataException();
                var raw=await Resource(name,ct);
                bytes+=raw.Length;
                using var stream=new MemoryStream(raw);
                var b=new BitmapImage();
                b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.StreamSource=stream;
                b.DecodePixelWidth=maps.Count<4?1024:512;
                b.EndInit();b.Freeze();maps.Add(name,b);
            }
            return Parse(obj,mtl,maps,ct);
        }
        throw new TimeoutException();
    }

    // Read only explicitly selected files. OBJ and MTL references are names, never file paths to open.
    internal static Model3D Import(string[] files)
    {
        if(files.Length>28)throw new InvalidDataException();
        var items=files.Select(f=>new FileInfo(f)).ToArray();
        if(items.Sum(f=>f.Length)>48_000_000)throw new InvalidDataException();
        bool Is(FileInfo f,string ext)=>f.Extension.Equals(ext,StringComparison.OrdinalIgnoreCase);
        var obj=items.Single(f=>Is(f,".obj"));
        var mtl=items.SingleOrDefault(f=>Is(f,".mtl"));
        string materials=mtl==null?"":File.ReadAllText(mtl.FullName);
        var textures=new Dictionary<string,BitmapSource>(StringComparer.OrdinalIgnoreCase);
        foreach(var line in Lines(materials).Where(a=>a[0]=="map_Kd"))
        {
            string key=string.Join(" ",line.Skip(1)).Trim('"');
            if(textures.ContainsKey(key))continue;
            var img=items.FirstOrDefault(f=>(Is(f,".png")||Is(f,".jpg")||Is(f,".jpeg"))&&
                f.Name.Equals(Path.GetFileName(key),StringComparison.OrdinalIgnoreCase));
            if(img==null)continue;
            using var stream=img.OpenRead();
            var b=new BitmapImage();
            b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;
            b.StreamSource=stream;b.DecodePixelWidth=textures.Count<4?1024:512;
            b.EndInit();b.Freeze();
            textures[key]=b;
        }
        return Parse(File.ReadAllText(obj.FullName),materials,textures,default);
    }


    static async Task<byte[]> Resource(string name,CancellationToken ct)
    {
        if(!Uri.TryCreate(name,UriKind.Absolute,out var url)){
            if(!Regex.IsMatch(name,@"^[A-Za-z0-9_-]{32,160}$"))throw new InvalidDataException();
            int shard=31;
            foreach(var c in name.Take(32))shard^=c;
            url=new Uri($"https://t{shard%8}.rbxcdn.com/{name}");
        }
        if(url.Scheme!="https" || !url.IsDefaultPort || !url.Host.EndsWith(".rbxcdn.com",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException();
        using var result=await client.GetAsync(url,ct);
        result.EnsureSuccessStatusCode();
        return await result.Content.ReadAsByteArrayAsync(ct);
    }

    static IEnumerable<string[]> Lines(string text)
    {
        using var reader=new StringReader(text);
        while(reader.ReadLine() is string line)
        {
            var fields=line.Split('#')[0].Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
            if(fields.Length>1)yield return fields;
        }
    }

    internal static Model3D Parse(string obj,string mtl,Dictionary<string,BitmapSource> maps,CancellationToken ct)
    {
        double Num(string s){
            var n=double.Parse(s,CultureInfo.InvariantCulture);
            return double.IsFinite(n)&&Math.Abs(n)<1e6?n:throw new InvalidDataException();
        }
        byte Channel(string v)=>(byte)Math.Clamp(255*Num(v),0,255);
        var mats=new Dictionary<string,Material>();
        string name="";
        foreach(var p in Lines(mtl))
        {
            if(p[0]=="newmtl")name=p[1];
            if(p[0]=="Kd")mats[name]=new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(Channel(p[1]),Channel(p[2]),Channel(p[3]))));
            if(p[0]=="map_Kd"&&maps.TryGetValue(string.Join(" ",p.Skip(1)).Trim('"'),out var tex))mats[name]=AvatarMesh.Paint(tex);
        }
        var model=new Model3DGroup();
        var pos=new List<Point3D>();var uv=new List<Point>();var normal=new List<Vector3D>();
        var mesh=new MeshGeometry3D();
        var ids=new Dictionary<string,int>();
        name="";
        void Flush()
        {
            if(mesh.TriangleIndices.Count==0)return;
            Material mat=mats.GetValueOrDefault(name)??new DiffuseMaterial(Brushes.LightGray);
            if(mesh.Normals.Count!=mesh.Positions.Count)mesh.Normals.Clear();
            model.Children.Add(new GeometryModel3D(mesh,mat){BackMaterial=mat});
            mesh=new MeshGeometry3D();ids.Clear();
        }
        int Index(string s,int count){int v=int.Parse(s,CultureInfo.InvariantCulture);return v<0?count+v:v-1;}
        int Vertex(string token)
        {
            if(ids.TryGetValue(token,out int id))return id;
            var t=token.Split('/');
            id=mesh.Positions.Count;
            mesh.Positions.Add(pos[Index(t[0],pos.Count)]);
            mesh.TextureCoordinates.Add(t.Length>1 && t[1]!=""?uv[Index(t[1],uv.Count)]:new Point());
            if(t.Length>2&&t[2]!="")mesh.Normals.Add(normal[Index(t[2],normal.Count)]);
            ids.Add(token,id);
            return id;
        }
        int faces=0;
        foreach(var p in Lines(obj))
        {
            ct.ThrowIfCancellationRequested();
            switch(p[0]){
                case "v":pos.Add(new Point3D(Num(p[1]),Num(p[2]),Num(p[3])));break;
                case "vt":uv.Add(new Point(Num(p[1]),1-Num(p[2])));break;
                case "vn":normal.Add(new Vector3D(Num(p[1]),Num(p[2]),Num(p[3])));break;
                case "usemtl":Flush();name=p[1];break;
                case "f":
                    for(int i=3;i<p.Length;i++){
                        if(++faces>240000)throw new InvalidDataException();
                        mesh.TriangleIndices.Add(Vertex(p[1]));mesh.TriangleIndices.Add(Vertex(p[i-1]));mesh.TriangleIndices.Add(Vertex(p[i]));
                    }
                    break;
            }
        }
        Flush();
        var b=model.Bounds;
        if(b.IsEmpty || b.SizeY<.001)throw new InvalidDataException();
        double scale=1/Math.Max(b.SizeY,Math.Max(b.SizeX,b.SizeZ)*.82);
        var matrix=Matrix3D.Identity;
        matrix.Translate(new Vector3D(-b.X-b.SizeX/2,-b.Y-b.SizeY/2,-b.Z-b.SizeZ/2));
        matrix.Rotate(new Quaternion(new Vector3D(0,1,0),180));
        matrix.Scale(new Vector3D(scale,scale,scale));
        model.Transform=new MatrixTransform3D(matrix);
        model.Freeze();
        return model;
    }
}
