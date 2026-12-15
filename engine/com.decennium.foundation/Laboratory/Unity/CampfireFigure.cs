#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireTacticalWorld
    {
        // The owner's ten models share one normalized T pose. Dress that actual rig,
        // keeping the independently controlled inventory renderers and pick volumes.
        private Material figureMaterial;
        private void FitFigure(Body body,int index)
        {
            foreach(var renderer in body.Renderers){
                if(!(renderer is SkinnedMeshRenderer skin)||!skin.name.EndsWith("_Body",StringComparison.Ordinal))continue;
                var figure=new CampfireFigure(index);
                var mesh=figure.Build(skin,body.Visual);
                if(mesh==null)return;
                meshes.Add(mesh);
                if(figureMaterial==null){
                    var atlas=CampfireFigure.Palette();
                    textures.Add(atlas);
                    figureMaterial=Material("Campfire dyed wool, skin and metalwork",Color.white);
                    figureMaterial.mainTexture=atlas;
                    if(figureMaterial.HasProperty("_BaseMap"))figureMaterial.SetTexture("_BaseMap",atlas);
                    if(figureMaterial.HasProperty("_Smoothness"))figureMaterial.SetFloat("_Smoothness",.32f);
                }
                skin.sharedMesh=mesh;
                skin.sharedMaterials=new[]{figureMaterial};
                skin.updateWhenOffscreen=true;
                return;
            }
        }
    }

    // Measurements in fractions of standing height, before the visual child scale.
    // Shape cross-sections carry their skin weights. A single albedo ramp atlas
    // keeps tailoring, face and hair to one draw per figure and pass.
    internal sealed partial class CampfireFigure
    {
        private enum Dye {
            Ink,Shadow,Walnut,Leather,Tan,Honey,Brass,Gold,Flax,Bone,Steel,Silver,Slate,Coal,
            Indigo,Blue,Sky,Sea,Jade,Teal,Plum,Violet,Wine,Madder,Russet,Sage,Moss,
            Olive,Ash,Smoke,Clay,Blush,Umber,Rose,Chestnut,Auburn,Copper,Salt,Charcoal,Beard
        }
        private static readonly int[] swatches={
            0x17131e,0x27212a,0x432521,0x78432c,0xab653d,0xe9ac62,0xc27a35,0xffcf66,0xecd9af,0xfff4d2,
            0x7188a0,0xcddde5,0x394960,0x202d3d,0x142e64,0x205eae,0x57a5e5,0x103746,0x098486,0x5ad9ba,
            0x302241,0x734a8d,0x721e36,0xbe3940,0x9b4227,0x789962,0x394e39,0x97a577,0x96848b,0x746472,
            0xbb8270,0xecaa80,0x955238,0xbe6354,0x512820,0x9a4228,0xe17d43,0xbfb1a7,0x322838,0x594450
        };
        public static Texture2D Palette()
        {
            const int width=32;
            var rows=swatches.Length;
            var tex=new Texture2D(width,rows,TextureFormat.RGBA32,false,false){
                name="Campfire dye ramps",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
            };
            var pixels=new Color32[width*rows];
            for(int i=0;i<rows;i++){
                int c=swatches[i];
                var baseColor=(Color)new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
                for(int x=0;x<width;x++){
                    float value=x*1.55f/(width-1);
                    var color=baseColor*value+new Color(.045f,.055f,.10f)*Mathf.Max(0,1-value);
                    color.a=1;pixels[i*width+x]=color;
                }
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);return tex;
        }

        private readonly int index;
        private bool Paladin=>index==0;
        private bool Cleric=>index==1;
        private bool Soldier=>index==2;
        private bool Thief=>index==3;
        private bool Deep=>index>=4;
        private bool Dwarf=>!Cleric&&!Thief;
        private readonly Dye cloth,edge,hair,skin;
        private static readonly Dye[] wool={Dye.Blue,Dye.Bone,Dye.Madder,Dye.Plum,Dye.Russet,Dye.Slate,Dye.Wine,Dye.Moss,Dye.Violet,Dye.Walnut};
        private static readonly Dye[] hems={Dye.Gold,Dye.Jade,Dye.Honey,Dye.Teal,Dye.Tan,Dye.Salt,Dye.Russet,Dye.Sage,Dye.Smoke,Dye.Clay};
        private static readonly Dye[] locks={Dye.Chestnut,Dye.Shadow,Dye.Auburn,Dye.Ink,Dye.Charcoal,Dye.Salt,Dye.Walnut,Dye.Salt,Dye.Beard,Dye.Shadow};
        public CampfireFigure(int i)
        {
            index=i;cloth=wool[i];edge=hems[i];hair=locks[i];
            skin=Deep?(i%2==0?Dye.Smoke:Dye.Ash):Thief?Dye.Olive:Cleric?Dye.Umber:Paladin?Dye.Clay:Dye.Blush;
        }
        private readonly List<Vector3> vertices=new List<Vector3>(6000);
        private readonly List<Vector2> shades=new List<Vector2>(6000);
        private readonly List<BoneWeight> weights=new List<BoneWeight>(6000);
        private readonly List<int> triangles=new List<int>(24000);
        private readonly Dictionary<string,int> joints=new Dictionary<string,int>();
        private Matrix4x4 toSkin;
        private static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
        private static readonly Vector3 Up=Vector3.up;
        private static readonly Vector3 Forward=Vector3.forward;
        public Mesh Build(SkinnedMeshRenderer renderer,Transform model)
        {
            if(renderer.sharedMesh==null)return null;
            var bind=renderer.sharedMesh.bindposes;
            var bones=renderer.bones;
            if(bones.Length!=bind.Length)return null;
            for(int i=0;i<bones.Length;i++)if(bones[i]!=null)joints[bones[i].name]=i;
            foreach(string name in new[]{"Hips","Spine","Chest","Neck","Head","UpperArm.L","UpperArm.R","LowerArm.L","LowerArm.R",
                "Hand.L","Hand.R","UpperLeg.L","UpperLeg.R","LowerLeg.L","LowerLeg.R","Foot.L","Foot.R"})
                if(!joints.ContainsKey(name))return null;
            var meshToModel=model.worldToLocalMatrix*renderer.transform.localToWorldMatrix;
            var head=(meshToModel*bind[joints["Head"]].inverse).MultiplyPoint3x4(Vector3.zero);
            float height=head.y/.82f;
            if(height<1||height>2||Mathf.Abs(head.x)>.01f)return null;
            toSkin=meshToModel.inverse*Matrix4x4.Scale(Vector3.one*height);
            Torso();Limbs(-1);Limbs(1);Portrait();
            var result=new Mesh{name="Campfire tailored figure "+index};
            result.SetVertices(vertices);result.SetUVs(0,shades);result.SetTriangles(triangles,0);
            result.bindposes=bind;result.boneWeights=weights.ToArray();
            result.RecalculateNormals();result.RecalculateBounds();
            return result;
        }

        private BoneWeight Weight(string joint)=>new BoneWeight{boneIndex0=joints[joint],weight0=1};
        private BoneWeight Back(float y)
        {
            float a=Mathf.InverseLerp(.49f,.6f,y),b=Mathf.InverseLerp(.6f,.705f,y);
            return new BoneWeight{boneIndex0=joints["Hips"],weight0=1-a,boneIndex1=joints["Spine"],weight1=a-b,
                boneIndex2=joints["Chest"],weight2=b};
        }
        private int Vertex(Vector3 v,Dye dye,float light,BoneWeight link)
        {
            vertices.Add(toSkin.MultiplyPoint3x4(v));weights.Add(link);
            shades.Add(new Vector2((.5f+Mathf.Clamp(light*20,0,31))/32,((int)dye+.5f)/swatches.Length));
            return vertices.Count-1;
        }
        private void Triangle(int a,int b,int c){triangles.Add(a);triangles.Add(b);triangles.Add(c);}
        private void Quad(int a,int b,int c,int d){Triangle(a,b,c);Triangle(a,c,d);}
        private readonly struct Section
        {
            public readonly Vector3 Center;
            public readonly float Width,Depth,Tone;
            public Section(Vector3 p,float width,float depth,float tone){Center=p;Width=width;Depth=depth;Tone=tone;}
        }
        private static Section Row(float y,float w,float d,float z=0,float tone=1)=>new Section(P(0,y,z),w,d,tone);
        private void Loft(string joint,Dye dye,int n,params Section[] shape)
            =>Loft(joint,dye,n,Up,shape);
        private void Loft(string joint,Dye dye,int n,Vector3 axis,params Section[] shape)
        {
            Vector3 x=Vector3.Cross(axis,Mathf.Abs(axis.z)>.93f?Vector3.left:Forward).normalized;
            Vector3 z=Vector3.Cross(x,axis).normalized;
            int start=vertices.Count;
            for(int k=0;k<shape.Length;k++){
                var s=shape[k];
                var link=joint==null?Back(s.Center.y):Weight(joint);
                int ring=vertices.Count;
                for(int j=0;j<n;j++){
                    float t=2*Mathf.PI*j/n;
                    float u=Mathf.Sin(t),v=Mathf.Cos(t);
                    Vertex(s.Center+x*(u*s.Width)+z*(v*s.Depth),dye,s.Tone*(.92f+.085f*v+.044f*u),link);
                    if(k==0)continue;
                    int a=ring+j,b=ring+(j+1)%n;
                    Quad(a-n,b-n,b,a);
                }
            }
            int end=vertices.Count-n;
            for(int i=2;i<n;i++){
                Triangle(start,start+i,start+i-1);Triangle(end,end+i-1,end+i);
            }
        }
        private void Strand(string joint,Dye dye,Vector3 a,Vector3 b,float r,float end,float tone=1,int n=7)
        {
            var axis=(b-a).normalized;
            Loft(joint,dye,n,axis,new Section(a,r,r,.76f*tone),
                new Section(Vector3.Lerp(a,b,.36f),r*.91f+end*.12f,r*.91f+end*.12f,1.12f*tone),
                new Section(b,end,end,tone));
        }
        private void Oval(string joint,Dye dye,Vector3 p,float w,float h,float d,float tone=1,int n=10)
        {
            Loft(joint,dye,n,new Section(p-Up*h,w*.26f,d*.26f,.63f*tone),
                new Section(p-Up*(h*.62f),w*.8f,d*.8f,.85f*tone),
                new Section(p,w,d,tone),new Section(p+Up*(h*.65f),w*.8f,d*.8f,1.08f*tone),
                new Section(p+Up*h,w*.3f,d*.3f,1.18f*tone));
        }
        private void Trim(string joint,Dye dye,float y,float w,float d,float thickness,float z=0)
            =>Loft(joint,dye,16,Row(y-thickness*.5f,w,d,z,.7f),Row(y,w+.002f,d+.002f,z,1.12f),Row(y+thickness*.5f,w,d,z,1.23f));
    }
}
#endif
