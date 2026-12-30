using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace BetterBlox.Services;

internal static class AvatarMesh
{
    internal static Material Paint(BitmapSource source)
    {
        var brush = new ImageBrush(source) { ViewportUnits=BrushMappingMode.Absolute, Viewport=new Rect(0,0,1,1), TileMode=TileMode.Tile };
        return new DiffuseMaterial(brush);
    }

    // Public thumbnails only show one side. Build a closed sculpture with a rounded
    // profile derived from the distance to the outline. Estimate unseen colours by row.
    internal static Model3D Sculpt(BitmapSource image)
    {
        int h=Math.Clamp((int)(160.0*image.PixelHeight/Math.Max(image.PixelHeight,image.PixelWidth)),2,160);
        int w=Math.Clamp((int)(160.0*image.PixelWidth/Math.Max(image.PixelHeight,image.PixelWidth)),2,160);
        var rgba=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);
        int width=rgba.PixelWidth,height=rgba.PixelHeight;
        byte[] raw=new byte[width*height*4],back=new byte[w*h*4];
        rgba.CopyPixels(raw,width*4,0);
        int stride=w+2;
        double[] depth=new double[(h+2)*stride];
        for(int y=0;y<h;y++)
        {
            int sumB=0,sumG=0,sumR=0,n=0;
            for(int x=0;x<w;x++)
            {
                int i=((int)((y+.5)*height/h)*width+(int)((x+.5)*width/w))*4;
                if(raw[i+3]<80)continue;
                depth[(y+1)*stride+x+1]=1000;
                sumB+=raw[i];sumG+=raw[i+1];sumR+=raw[i+2];n++;
            }
            if(n==0)continue;
            for(int x=0;x<w;x++)
            {
                int p=4*(y*w+x);
                back[p]=(byte)(sumB/n);back[p+1]=(byte)(sumG/n);back[p+2]=(byte)(sumR/n);back[p+3]=255;
            }
        }
        for(int pass=0;pass<2;pass++){
            int d=pass==0?1:-1;
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int k=pass==0?(y+1)*stride+x+1:(h-y)*stride+w-x;
                depth[k]=Math.Min(depth[k],Math.Min(1+Math.Min(depth[k-d],depth[k-d*stride]),
                    1.414+Math.Min(depth[k-d*stride-d],depth[k-d*stride+d])));
            }
        }

        // Extend the edge colour underneath the contour so a side view has no transparent seam.
        var extended=(byte[])raw.Clone();
        int maxStep=Math.Max(width/w,height/h)*3+2;
        for(int y=0;y<height;y++)for(int x=0;x<width;x++)
        {
            int p=(y*width+x)*4;
            if(raw[p+3]<80){
                bool filled=false;
                for(int d=1;d<=maxStep&&!filled;d++)
                for(int dy=-1;dy<=1&&!filled;dy++)
                for(int dx=-1;dx<=1;dx++){
                    int xx=x+d*dx,yy=y+d*dy;
                    if(xx<0||xx>=width||yy<0||yy>=height)continue;
                    int q=(yy*width+xx)*4;
                    if(raw[q+3]<80)continue;
                    Buffer.BlockCopy(raw,q,extended,p,3);
                    filled=true;break;
                }
            }
            extended[p+3]=255;
        }
        var frontMap=BitmapSource.Create(width,height,96,96,PixelFormats.Bgra32,null,extended,width*4);
        var baseColor=(byte[])back.Clone();
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            int p=(y*w+x)*4;
            double radius=depth[(y+1)*stride+x+1];
            double mix=Math.Clamp(radius/7,0,1);
            int i=((int)((y+.5)*height/h)*width+(int)((x+.5)*width/w))*4;
            for(int c=0;c<3;c++){
                double sum=0,weight=0;
                for(int dy=-4;dy<=4;dy++)
                for(int dx=-4;dx<=4;dx++){
                    int u=Math.Clamp(x+dx,0,w-1),v=Math.Clamp(y+dy,0,h-1);
                    int src=((int)((v+.5)*height/h)*width+(int)((u+.5)*width/w))*4;
                    if(raw[src+3]<80)continue;
                    sum+=raw[src+c]*.7+baseColor[(v*w+u)*4+c]*.3;
                    weight++;
                }
                back[p+c]=(byte)(extended[i+c]*(1-mix)+sum/Math.Max(1,weight)*mix);
            }
            back[p+3]=255;
        }
        var front=new MeshGeometry3D();
        var rear=new MeshGeometry3D();
        int[] index=new int[depth.Length];
        Array.Fill(index,-1);
        for(int y=0;y<=h;y++)for(int x=0;x<=w;x++){
            int k=y*stride+x;
            double radius=(depth[k]+depth[k+1]+depth[k+stride]+depth[k+stride+1])/4;
            if(radius==0)continue;
            double r=h*.135;
            double dz=(depth[k]*depth[k+1]*depth[k+stride]*depth[k+stride+1]==0)?0:
                Math.Sqrt(Math.Max(0,r*r-Math.Pow(Math.Max(0,r-radius),2)))/h;
            index[k]=front.Positions.Count;
            front.Positions.Add(new Point3D((x-w*.5)/h,.5-y/(double)h,dz));
            rear.Positions.Add(new Point3D((x-w*.5)/h,.5-y/(double)h,-dz));
            front.TextureCoordinates.Add(new Point(x/(double)w,y/(double)h));
            rear.TextureCoordinates.Add(new Point(x/(double)w,y/(double)h));
        }
        void Tri(int a,int b,int c)
        {
            front.TriangleIndices.Add(a);front.TriangleIndices.Add(b);front.TriangleIndices.Add(c);
            rear.TriangleIndices.Add(c);rear.TriangleIndices.Add(b);rear.TriangleIndices.Add(a);
        }
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            int k=y*stride+x;
            if(depth[k+stride+1]==0) continue;
            Tri(index[k],index[k+stride],index[k+1]);
            Tri(index[k+1],index[k+stride],index[k+stride+1]);
        }

        // Smooth both halves together, sharing the rim.
        for(int pass=0;pass<3;pass++)
        {
            var old=new Point3D[front.Positions.Count];front.Positions.CopyTo(old,0);
            for(int y=0;y<=h;y++)for(int x=0;x<=w;x++){
                int k=y*stride+x,id=index[k];
                if(id<0)continue;
                var center=old[id];
                Vector3D diff=new();int n=0;
                void Add(int t){
                    if(index[t]<0)return;
                    diff+=old[index[t]]-center;n++;
                }
                if(x>0)Add(k-1);if(x<w)Add(k+1);
                if(y>0)Add(k-stride);if(y<h)Add(k+stride);
                if(n==0)continue;
                if(center.Z==0)diff.Z=0;
                var point=center+diff*(.58/n);
                front.Positions[id]=point;
                rear.Positions[id]=new Point3D(point.X,point.Y,-point.Z);
            }
        }
        var model=new Model3DGroup();
        model.Children.Add(new GeometryModel3D(front,Paint(frontMap)));
        model.Children.Add(new GeometryModel3D(rear,Paint(BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,back,w*4))));
        model.Freeze();
        return model;
    }
}
