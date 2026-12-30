using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

namespace CatchAndDecorate.StageTools
{
    // Bake the scenery once. The player build only loads regular static meshes.
    internal sealed class SugarForestBuilder
    {
        const string Folder = "Assets/SugarForest";
        const string Path = "Assets/Scenes/SugarForest.unity";
        const int End = 480;
        readonly List<Vector3> points = new();
        readonly List<Color32> colors = new();
        readonly List<int> triangles = new();
        readonly System.Random random = new(8723);
        Material material;
        Transform root;
        const int Cream = 0xfff1d8, Pear = 0xbbe37c, Pink = 0xff91ae, Berry = 0xef304b,
            Mint = 0x80d8c2, Cocoa = 0x844332, Gold = 0xffbd5f, Lavender = 0xc6a2ef;
        readonly int[] flavors = { Cream, Pink, Pear, Mint, Cream, Lavender };
        float R(float a, float b) => Mathf.Lerp(a,b,(float)random.NextDouble());
        int Flavor() => flavors[random.Next(flavors.Length)];
        static Vector3 Up(float y) => Vector3.up*y;
        static Vector3 Rad(float angle, float radius) => new(Sin(angle)*radius,0,Cos(angle)*radius);
        static Color Paint(int c) => new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        static float Ease(float a, float b, float z) => SmoothStep(0,1,InverseLerp(a,b,z));
        static float X(float z) => (18*Sin(z*.035f)-9*Sin(z*.064f))*Ease(5,48,z)*(1-Ease(383,445,z));
        static float Y(float z) => 5*Ease(30,92,z)-3*Ease(110,160,z)+
            10*Ease(185,250,z)+6*Ease(300,360,z)+7*Ease(375,433,z);
        static float Plaza(float z, float center, float radius) =>
            radius*(1-Ease(.32f,1,Abs(z-center)/(radius*2.2f)));
        static float Width(float z) => 5+Plaza(z,0,8)+Plaza(z,76,13)+Plaza(z,175,14)+
            Plaza(z,269,13)+Plaza(z,360,11)+Plaza(z,458,22);
        // A side path loops around an island, sharing the same elevation as the main road.
        static float Fork(float z) => 23*Ease(82,117,z)*(1-Ease(132,166,z))+
            19*Ease(273,301,z)*(1-Ease(318,350,z));
        static float Left(float z) => X(z)-Width(z)-Fork(z);
        static float Right(float z) => X(z)+Width(z);
        static Vector3 At(float x,float z) => new(x,Y(z),z);

        void Point(Vector3 p, int color, float shade=1)
        {
            points.Add(p);
            Color c=Paint(color).linear*shade;
            c.a=1;
            colors.Add(c);
        }
        void Quad(int a,int b,int c,int d)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
            triangles.Add(c); triangles.Add(b); triangles.Add(d);
        }
        void Ring(Vector3 p, float r, int color, int n, bool join, float twist=0,
            float ripple=0, float shade=1, float drip=0)
        {
            int start=points.Count;
            for(int i=0;i<n;i++)
            {
                float a=2*PI*i/n;
                float flute=Cos(6*(a-twist));
                Point(p+Rad(a,r*(1+ripple*flute))-Up(drip*(1+Cos(24*a))),color,shade*(1+flute*ripple));
                if(!join) continue;
                int j=start+i, k=start+(i+1)%n;
                Quad(j-n,k-n,j,k);
            }
        }
        void Ball(Vector3 p,float radius,float h,int c,int n=10)
        {
            for(int j=0;j<=6;j++)
            {
                float a=PI*(j/6f-.5f);
                Ring(p+Up(h*Sin(a)),radius*Max(.001f,Cos(a)),c,n,j>0,shade:.83f+.17f*Sin(a));
            }
        }
        void Drum(Vector3 p,float r,float h,int c,int n=32)
        {
            Ring(p,r*.96f,c,n,false,shade:.7f);
            Ring(p+Up(h*.1f),r,c,n,true);
            Ring(p+Up(h*.9f),r,c,n,true);
            Ring(p+Up(h),r*.96f,c,n,true);
            Ring(p+Up(h),.001f,c,n,true);
        }
        void Whip(Vector3 p,float r,int c)
        {
            for(int i=0;i<=10;i++)
            {
                float t=i*.1f;
                float w=i==0?.04f:Pow(1-t,.72f)*(1+.23f*Sin(t*PI*2));
                Ring(p+Up(t*r*1.56f)+Vector3.right*(t*t*t*r*.32f),
                    r*Max(.002f,w),c,24,i>0,t*1.64f,.16f,.68f+.4f*t);
            }
        }
        void Strawberry(Vector3 p,float r)
        {
            Ring(p,r*.64f,Berry,16,false);
            Ring(p+Up(.42f*r),r,Berry,16,true);
            Ring(p+Up(1.2f*r),r*.84f,Berry,16,true);
            Ring(p+Up(1.95f*r),r*.42f,Berry,16,true);
            Ring(p+Up(2.08f*r),.001f,Berry,16,true);
            for(int k=0;k<16;k+=r<1?2:1)
                Ball(p+Rad(k*2.4f,r*(.97f-.021f*k))+Up((.45f+k*.078f)*r),r*.057f,r*.097f,0xffdda1,5);
        }
        void Tree(Vector3 p,float r,bool near)
        {
            Drum(p-Up(.6f),r*.25f,1.96f*r+.6f,Cocoa,12);
            int c=Flavor();
            if(near)
            {
                for(int j=0;j<5;j++)
                {
                    var band=p+Up(r*(.15f+.32f*j));
                    Ring(band,r*.26f,0xb96942,12,false);
                    Ring(band+Up(r*.07f),r*.26f,0xc5794a,12,true);
                }
                Whip(p+Up(r*1.46f),r,c);
                if(c==Cream || random.Next(5)==0)
                    Strawberry(p+Up(r*2.6f),r*.28f);
            }
            else Ball(p+Up(r*2.1f),r,r*.93f,c);
        }
        void Macaron(Vector3 p,float r)
        {
            int c=Flavor();
            Ball(p+Up(.25f*r),r,.39f*r,c,16);
            Drum(p+Up(.45f*r),.98f*r,.25f*r,Cream,16);
            Ball(p+Up(.78f*r),r,.38f*r,c,16);
        }
        void Mold(Vector3 p,float r)
        {
            for(int i=0;i<9;i++)
            {
                float size=r*R(.23f,.67f);
                Ball(p+Rad(i*2.4f,r*R(.1f,.88f)),size,size*R(.7f,1.45f),
                    i%3==0 ? 0x563969 : i%2==0 ? 0x326876 : 0x528d88,8);
            }
            for(int i=0;i<5;i++) Ball(p+Rad(i*2.4f,r*.56f)+Up(r*.52f),r*.12f,r*.18f,0xc979df,6);
        }

        GameObject Bake(string name,bool solid=false,bool invisible=false)
        {
            var mesh=new Mesh { name=name, indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            AssetDatabase.AddObjectToAsset(mesh,material);
            var obj=new GameObject(name);
            obj.transform.SetParent(root,false);
            if(!invisible)
            {
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                obj.AddComponent<MeshRenderer>().sharedMaterial=material;
            }
            if(solid) obj.AddComponent<MeshCollider>().sharedMesh=mesh;
            points.Clear(); colors.Clear(); triangles.Clear();
            return obj;
        }

        void Fence(Vector3 a,Vector3 b)
        {
            int i=points.Count;
            Point(a-Up(.4f),Cream);Point(b-Up(.4f),Cream);
            Point(a+Up(8),Cream);Point(b+Up(8),Cream);
            Quad(i,i+1,i+2,i+3);
            Quad(i+1,i,i+3,i+2);
        }

        void Road()
        {
            for(int z=-16;z<=End;z++)
            {
                float l=Left(z), r=Right(z);
                int col=z>=205 && z<337 ? 0xc07c5c : z>=337 && z<420 ? 0xffb397 : 0xffcc78;
                for(int j=0;j<=40;j++)
                {
                    int index=points.Count;
                    Point(At(Lerp(l,r,j/40f),z),j==0||j==40 ? Cream : col,
                        j==1||j==39 ? .78f : R(.95f,1.04f));
                    if(z>-16 && j>0) Quad(index-42,index-1,index-41,index);
                }
            }
            Bake("Sponge and chocolate trail",true);
            for(int z=-16;z<End;z++)
            {
                Fence(At(Left(z),z),At(Left(z+1),z+1));
                Fence(At(Right(z),z),At(Right(z+1),z+1));
                if(Fork(z)>11 && Fork(z+1)>11)
                {
                    Vector3 a=At(Left(z)+8,z), b=At(Left(z+1)+8,z+1);
                    Vector3 c=At(Left(z)+Fork(z)-1,z), d=At(Left(z+1)+Fork(z+1)-1,z+1);
                    Fence(a,b);Fence(c,d);
                    if(Fork(z-1)<=11) Fence(a,c);
                    if(Fork(z+2)<=11) Fence(b,d);
                }
            }
            foreach(int z in new[]{-16,End}) Fence(At(Left(z),z),At(Right(z),z));
            Bake("Forest boundaries",true,true);
        }

        void Forest(int start,int end)
        {
            for(int side=-1;side<=1;side+=2)
            {
                for(int z=start;z<=end;z++)
                {
                    float edge=side<0 ? Left(z) : Right(z);
                    for(int i=0;i<=12;i++)
                    {
                        float t=i/12f;
                        int k=points.Count;
                        Point(At(edge+side*t*76,z)+Up(t*(4+3*Sin(z*.13f)+5*t)-.1f),
                            z>215 && z<330 ? 0xa36350 : 0xc7e694);
                        if(z>start && i>0)
                        {
                            if(side>0) Quad(k-14,k-1,k-13,k);
                            else Quad(k-13,k,k-14,k-1);
                        }
                    }
                }
                for(int z=start;z<end;z++)
                {
                    float edge=side<0 ? Left(z) : Right(z);
                    Vector3 p=At(edge,z);
                    Ball(p,.91f,.49f,Cream);
                    if(z%5==0) Strawberry(p+Up(.25f),.39f);
                    if(z%4==0) Tree(p+Vector3.right*side*R(3,5),R(1.65f,3.55f),true);
                    if(z%7==0)
                    {
                        Macaron(p+Vector3.right*side*1.7f,R(.6f,1.26f));
                        for(int j=0;j<4;j++)
                            Tree(p+Vector3.right*side*(10+7*j)+Vector3.forward*R(-3,3),R(3,6),false);
                    }
                    if(z%4==1)
                    {
                        var flower=p+new Vector3(side*1.3f,.28f,0);
                        for(int petal=0;petal<5;petal++)
                            Ball(flower+Rad(petal*PI*.4f,.26f),.18f,.14f,Cream,6);
                        Ball(flower+Up(.08f),.17f,.16f,Gold,6);
                    }
                    if(z%3==0) Whip(p+Vector3.right*side*1.4f,R(.4f,1.1f),Flavor());
                    if(R(0,1)<.62f*Ease(130,455,z)) Mold(p-Vector3.right*side*.16f,R(.55f,1.42f));
                    if(side<0 && Fork(z)>11)
                    {
                        float w=Fork(z)-9;
                        Vector3 island=p+Vector3.right*(8+w*.5f);
                        Ball(island,w*.55f,.88f,Pear);
                        if(z%4==0) Tree(island,R(1.8f,2.8f),true);
                        if(z%3==0) Macaron(island+Vector3.right*(w*.45f),.95f);
                    }
                }
            }
            Bake("Candy grove "+start);
        }

        void Landmark()
        {
            Vector3 p=At(0,End)+Vector3.forward*34;
            for(int i=0;i<4;i++)
            {
                float r=38-8*i;
                Vector3 level=p+Up(i*14);
                Drum(level,r,14,0xffbc76,144);
                Drum(level+Up(4),r+.35f,1.6f,Pink,144);
                Drum(level+Up(6),r+.35f,1.9f,Cream,144);
                Ring(level+Up(12),r+.54f,Cream,240,false,drip:1.1f);
                Ring(level+Up(13.6f),r+.8f,Cream,240,true);
                Ring(level+Up(14.25f),r,Cream,240,true);
                Ring(level+Up(14.25f),.01f,Cream,240,true);
                int count=48-i*10;
                for(int j=0;j<count;j++)
                {
                    float a=j*2*PI/count;
                    Vector3 pos=level+Up(14)+Rad(a,r-2);
                    Whip(pos,2.55f,Cream);
                    if(j%2==0) Strawberry(pos+Up(2.4f),1.72f);
                }
                for(int j=0;j<24;j++)
                    Mold(level+Up(R(0,15))+Rad(R(2.02f,2.86f),r),R(2,4));
            }
            Strawberry(p+Up(55),6);
            for(int j=0;j<19;j++)
            {
                float a=PI*j/18;
                Ball(p+new Vector3(8*Cos(a),9*Sin(a),-38),1.8f,1.8f,Cream);
            }
            // Flat arched biscuit door facing the approach.
            Vector3 door=p-Vector3.forward*38.6f;
            int hub=points.Count;
            Point(door,Cocoa);
            for(int i=0;i<=32;i++)
            {
                float a=PI*i/32;
                Point(door+new Vector3(7.45f*Cos(a),8.55f*Sin(a),0),0x9e583d);
                if(i>0) { triangles.Add(hub); triangles.Add(hub+i+1); triangles.Add(hub+i); }
            }
            for(int j=-5;j<=5;j++)
            {
                float height=8.5f*Sqrt(1-j*j/38f);
                Drum(door+new Vector3(j*1.2f,0,-.04f),.055f,height,0x6f3228,6);
            }
            for(int j=-1;j<=1;j+=2)
                Ball(door+new Vector3(.68f*j,3,-.3f),.32f,.32f,Gold);
            Drum(p-Up(4.1f),98,4,0xc5de91,64);
            Drum(new Vector3(0,-4.1f,-25),85,4,0xc5de91,64);
            for(int j=-15;j<=15;j++)
            {
                Tree(new Vector3(j*3,0,-19-Abs(j)*.56f),R(2,4),true);
                Tree(new Vector3(j*5,0,-30),R(4,7),false);
                Ball(new Vector3(j*1.16f,0,-16),.91f,.52f,Cream);
                for(int side=-1;side<=1;side+=2)
                    Tree(p+new Vector3(side*R(41,52),0,j*4),R(4,8),false);
            }
            for(int i=0;i<42;i++)
            {
                Vector3 cloud=new Vector3((i%2==0?1:-1)*R(48,175),R(38,85),R(-95,650));
                for(int j=-2;j<=2;j++)
                    Ball(cloud+Vector3.right*j*8,11,11-Abs(j)*3,Cream,14);
            }
            Strawberry(p+new Vector3(0,8,-40),2.5f);
            Bake("Crown strawberry gateau");
            var gate=new GameObject("Gateau boundary");
            gate.transform.SetParent(root,false);
            gate.transform.position=p;
            gate.AddComponent<SphereCollider>().radius=38.9f;
        }

        [MenuItem("Sweets Kingdom/Create Sugar Forest")]
        internal static void Create()
        {
            if(System.IO.File.Exists(Path) || AssetDatabase.IsValidFolder(Folder))
                throw new System.InvalidOperationException("SugarForest already exists.");
            var previous=SceneManager.GetActiveScene();
            if(!AssetDatabase.CopyAsset("Assets/Scenes/SweetsKingdom.unity",Path))
                throw new System.IO.IOException(Path);
            var scene=EditorSceneManager.OpenScene(Path,OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                foreach(var obj in scene.GetRootGameObjects())
                {
                    if(obj.name=="Castle") Object.DestroyImmediate(obj);
                    else if(obj.name=="Player")
                    {
                        obj.transform.SetPositionAndRotation(Up(.07f),Quaternion.identity);
                        var cam=obj.GetComponentInChildren<Camera>(true);
                        cam.transform.SetPositionAndRotation(new Vector3(1,2.34f,-3),Quaternion.Euler(12,0,0));
                        cam.clearFlags=CameraClearFlags.SolidColor;
                        cam.backgroundColor=Paint(0x95deef);
                    }
                }
                AssetDatabase.CreateFolder("Assets","SugarForest");
                var build=new SugarForestBuilder();
                build.material=new Material(Shader.Find("SweetsKingdom/Patisserie"));
                AssetDatabase.CreateAsset(build.material,Folder+"/Confectionery.asset");
                build.root=new GameObject("Sugar Forest").transform;
                build.Road();
                for(int i=-16;i<End;i+=32) build.Forest(i,Min(End,i+32));
                build.Landmark();
                EditorUtility.SetDirty(build.material);
                AssetDatabase.SaveAssetIfDirty(build.material);
                if(!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException(Path);
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
