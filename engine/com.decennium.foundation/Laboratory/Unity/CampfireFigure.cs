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
                    if(figureMaterial.HasProperty("_Smoothness"))figureMaterial.SetFloat("_Smoothness",.22f);
                    // Give the existing swatches different highlights without
                    // additional renderers, skin partitions, or lights.
                    if(figureMaterial.HasProperty("_MetallicGlossMap")){
                        var finish=CampfireFigure.FinishMap();
                        textures.Add(finish);
                        figureMaterial.SetTexture("_MetallicGlossMap",finish);
                        figureMaterial.EnableKeyword("_METALLICSPECGLOSSMAP");
                        if(figureMaterial.HasProperty("_Smoothness"))figureMaterial.SetFloat("_Smoothness",.66f);
                    }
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
            0x161622,0x211f27,0x321f20,0x573029,0x97603c,0xc3925d,0xa4753c,0xe6ba6b,0xc1a77d,0xe1d4bb,
            0x647586,0xb1c0c6,0x334456,0x1f2b39,0x152647,0x224480,0x5795b7,0x153344,0x116560,0x489e93,
            0x382337,0x704576,0x5e1d2b,0x972833,0x803927,0x769477,0x354537,0x889967,0x87747a,0x615b6c,
            0xb97b64,0xcf976d,0x93583e,0xa15142,0x4a2824,0x783120,0xb65b35,0xb2a797,0x2b2833,0x543e44
        };
        // One shared atlas. U is the local value painted on the surface, V
        // follows bind-space grain. The finish map still selects one row per dye.
        private const int ToneCount=96,GrainCount=96;
        public static Texture2D Palette()
        {
            int height=swatches.Length*GrainCount;
            var tex=new Texture2D(ToneCount,height,TextureFormat.RGBA32,false,false){
                name="Campfire brushed dye atlas",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
            };
            var pixels=new Color32[ToneCount*height];
            // Keep surface wear deterministic and entirely outside the session RNG.
            uint state=0xe28743ab;
            float Grain(){
                state=unchecked(state*1664525u+1013904223u);
                return (state>>16)/65535f-.5f;
            }
            for(int i=0;i<swatches.Length;i++){
                int c=swatches[i];
                var baseColor=(Color)new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
                var dye=(Dye)i;
                bool metal=dye>=Dye.Brass&&dye<=Dye.Gold||dye>=Dye.Steel&&dye<=Dye.Coal;
                bool leather=dye>=Dye.Walnut&&dye<=Dye.Honey;
                bool flesh=dye>=Dye.Olive&&dye<=Dye.Rose;
                for(int y=0;y<GrainCount;y++){
                    float yarn=Grain();
                    float brush=0;
                    for(int x=0;x<ToneCount;x++){
                        if((x&7)==0)brush=Grain();
                        float tooth=Grain();
                        float wear=metal?.10f*yarn+.085f*brush+.10f*tooth
                            :leather?.12f*brush+.16f*tooth
                            :flesh?.038f*tooth+.017f*brush
                            :.11f*tooth+.08f*brush+.065f*yarn;
                        float t=x*1.55f/(ToneCount-1);
                        // A cool shadow and a warmer edge preserve the local
                        // colour even on a small actor in the blue campsite light.
                        float shade=Mathf.Max(0,1-t);
                        float edge=Mathf.Max(0,t-1);
                        Color color=baseColor*(t*(1+wear)-.055f*shade)
                            +new Color(.051f,.061f,.104f)*shade
                            +new Color(.105f,.075f,.044f)*edge;
                        color.a=1;
                        pixels[(i*GrainCount+y)*ToneCount+x]=color;
                    }
                }
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);return tex;
        }

        public static Texture2D FinishMap()
        {
            var map=new Texture2D(1,swatches.Length,TextureFormat.RGBA32,false,true){
                name="Campfire metals and roughness",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            for(int i=0;i<swatches.Length;i++){
                var dye=(Dye)i;
                bool plate=dye==Dye.Silver||dye==Dye.Steel||dye==Dye.Gold||dye==Dye.Brass;
                bool hide=dye==Dye.Leather||dye==Dye.Walnut||dye==Dye.Tan;
                map.SetPixel(0,i,new Color(plate?.49f:.015f,0,0,plate?.76f:hide?.41f:.14f));
            }
            map.Apply(false,true);
            return map;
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
        // Bake soft contact shadows into bind-space dye values. Each garment
        // keeps its local gradient as the existing bones turn or bend.
        private float Contact(Vector3 p,Dye dye)
        {
            if(p.y>.825f)return 1;
            float width=Mathf.Abs(p.x);
            float underCollar=Mathf.Clamp01(1-Mathf.Abs(p.y-.736f)*19)
                *Mathf.Clamp01(1.3f-width*3.9f);
            float belt=Mathf.Clamp01(1-Mathf.Abs(p.y-.458f)*25);
            float hip=Mathf.Clamp01(1-Mathf.Abs(p.y-.366f)*8)*Mathf.Clamp01(1.8f-width*9);
            float floor=Mathf.Clamp01(1-p.y*3f);
            bool trim=dye==Dye.Gold||dye==Dye.Silver||dye==Dye.Brass;
            return 1-(trim?.5f:1)*(.23f*underCollar+.19f*belt+.16f*hip+.23f*floor);
        }

        private int Vertex(Vector3 v,Dye dye,float light,BoneWeight link)
        {
            vertices.Add(toSkin.MultiplyPoint3x4(v));weights.Add(link);
            // Use a mirrored grain coordinate so adjacent sections cannot
            // bleed across dye rows. The outer texels are reserved as padding.
            float grain=Mathf.PingPong(4.6f*v.y+2.65f*v.x+1.1f*v.z+index*.507f,1f);
            float value=light*(joints.Count==0?1:Contact(v,dye));
            float u=(.5f+Mathf.Clamp01(value/1.55f)*(ToneCount-1))/ToneCount;
            float row=(1.5f+grain*(GrainCount-3))/GrainCount;
            shades.Add(new Vector2(u,((int)dye+row)/swatches.Length));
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
