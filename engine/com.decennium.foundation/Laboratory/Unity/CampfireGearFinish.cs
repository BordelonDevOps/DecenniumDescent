#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using UnityEngine;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireTacticalWorld
    {
        // This is the presentation copy of a verified single-bone skin. Retain its
        // renderer, inventory visibility and binding, including on save replacement.
        private void FinishPartyGear(Body body,SkinnedMeshRenderer skin,Mesh mesh,Matrix4x4 bind,int index,bool weapon)
        {
            if(!figureMaterial||!UsesCharacterMotion(body))return;
            int role=body.Id==CampfireSourceRosterContent.Paladin?0:
                body.Id==CampfireSourceRosterContent.Cleric?1:
                body.Id==CampfireSourceRosterContent.Thief?3:
                body.Id==CampfireSourceRosterContent.Soldier&&!weapon?2:-1;
            if(role<0||(weapon&&role==1)||(!weapon&&role==3))return;
            if(skin.bones[index].name!=(weapon?"Hand.R":"LowerArm.L"))return;
            if(new CampfireFigure(role).Finish(mesh,bind,index,weapon))
                skin.sharedMaterials=new[]{figureMaterial};
        }
    }

    internal sealed partial class CampfireFigure
    {
        // Work in the actual grip/forearm bind space. Scale from the supplied
        // silhouette so a taller rig and the adjusted shield size both fit.
        public bool Finish(Mesh mesh,Matrix4x4 bind,int bone,bool blade)
        {
            var original=mesh.vertices;
            var bounds=new Bounds(bind.MultiplyPoint3x4(original[0]),Vector3.zero);
            foreach(var v in original)bounds.Encapsulate(bind.MultiplyPoint3x4(v));
            float scale=blade?bounds.size.z/.12f:bounds.size.y/.34f;
            if(scale<.001f||scale>.1f)return false;
            var origin=blade?P(bounds.center.x,0,bounds.center.z)
                :P(bounds.max.x,bounds.center.y-.02f*scale,bounds.center.z);
            toSkin=bind.inverse*Matrix4x4.TRS(origin,Quaternion.identity,Vector3.one*scale);
            var link=new BoneWeight{boneIndex0=bone,weight0=1};
            foreach(var v in original){
                Vector3 p=(bind.MultiplyPoint3x4(v)-origin)/scale;
                Dye tint=blade?(p.y>.108f?Dye.Silver:p.y>.08f||p.y<.004f?Dye.Gold:Dye.Leather)
                    :p.x<-.028f?Dye.Gold:Dye.Brass;
                Vertex(p,tint,1.1f+p.z,link);
            }
            triangles.AddRange(mesh.triangles);
            if(blade)SilverEdge(bounds.max.y/scale,link);
            else Escutcheon(link);
            var poses=mesh.bindposes;
            mesh.Clear(false);
            mesh.SetVertices(vertices);mesh.SetUVs(0,shades);mesh.SetTriangles(triangles,0);
            mesh.bindposes=poses;mesh.boneWeights=weights.ToArray();
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            return true;
        }

        // A broad reflective bevel with a narrow bright rim on each side.
        private void SilverEdge(float tip,BoneWeight link)
        {
            float w=Paladin?.029f:.024f;
            for(int side=-1;side<=1;side+=2){
                int last=-1;
                void Band(float y,float span,float light)
                {
                    int start=vertices.Count;
                    for(int i=-2;i<=2;i++){
                        float d=Mathf.Abs(i);
                        float ridge=d==0?.009f:d==1?.0035f:.0002f;
                        float u=d==0?0:d==1?.79f:1;
                        Vertex(P(side*ridge*span,y,side*Mathf.Sign(i)*u*w*span),d==2?Dye.Bone:Dye.Silver,
                            d==2?1.52f:light*(i<0?.76f:1.15f),link);
                    }
                    if(last>=0)for(int i=0;i<4;i++)Quad(last+i,start+i,start+i+1,last+i+1);
                    last=start;
                }
                Band(.108f,1,.88f);
                Band(.142f,1,1.29f);
                Band(Mathf.Lerp(.142f,tip,.68f),.62f,1.02f);
                Band(tip,.003f,1.48f);
            }
        }

        private void Escutcheon(BoneWeight link)
        {
            // The long axis is local Y. The boss points along -X. The two sides
            // share a chased rim with a recessed class-colour field on the front.
            var shape=new[]{P(0,-.15f,-.095f),P(0,-.15f,.095f),P(0,.08f,.13f),P(0,.19f,0),P(0,.08f,-.13f)};
            Dye field=Soldier?Dye.Wine:Paladin?Dye.Indigo:Dye.Sea;
            int last=-1;
            void Rim(float radius,float depth,Dye dye,float light,bool back=false)
            {
                int start=vertices.Count;
                foreach(var p in shape)Vertex(p*radius-Vector3.right*depth,dye,light+p.z,link);
                if(last>=0)for(int i=0;i<5;i++){
                    int j=(i+1)%5;
                    if(back)Quad(last+j,last+i,start+i,start+j);
                    else Quad(last+i,last+j,start+j,start+i);
                }
                last=start;
            }
            Rim(1,.024f,Dye.Brass,.78f);
            Rim(.96f,.033f,Dye.Gold,1.52f);
            Rim(.89f,.034f,Dye.Gold,1.17f);
            Rim(.84f,.030f,Dye.Walnut,.68f);
            Rim(.81f,.030f,Dye.Gold,1.46f);
            // Split the paint and gilt at the same seam. Interpolating the
            // swatch index across that border would introduce unrelated dyes.
            Rim(.78f,.030f,Dye.Gold,.78f);
            last=-1;
            Rim(.78f,.030f,field,1.06f);
            Rim(0,.034f,field,1.43f);
            last=-1;
            Rim(1,0,Dye.Brass,.88f);
            Rim(.9f,-.004f,Dye.Gold,1.27f,true);
            Rim(.84f,-.004f,Dye.Walnut,.77f,true);
            last=-1;
            Rim(.84f,-.004f,field,.77f,true);
            Rim(0,-.005f,field,1.03f,true);
            if(Soldier){
                // Two offset chevrons on the red field.
                for(int i=0;i<2;i++){
                    float y=.02f+i*.045f;
                    for(int sign=-1;sign<=1;sign+=2){
                        int a=Vertex(P(-.038f,y,0),Dye.Gold,1.32f,link);
                        int b=Vertex(P(-.038f,y-.037f,sign*.076f),Dye.Gold,1.14f,link);
                        int c=Vertex(P(-.038f,y-.061f,sign*.076f),Dye.Gold,.87f,link);
                        int d=Vertex(P(-.038f,y-.024f,0),Dye.Gold,1.15f,link);
                        if(sign<0)Quad(a,b,c,d);else Quad(d,c,b,a);
                    }
                }
                return;
            }

            // Eight faceted rays for the Paladin, six ivory petals for the Cleric.
            int count=Paladin?8:6;
            for(int i=0;i<count;i++){
                float theta=2*Mathf.PI*i/count;
                Vector3 ray=P(0,Mathf.Cos(theta),Mathf.Sin(theta));
                Vector3 across=P(0,-ray.z,ray.y)*(Paladin?.014f:.022f);
                float length=Paladin?(i==0?.133f:i==4?.104f:.079f):.078f;
                int a=Vertex(ray*.026f-P(.042f,0,0),Dye.Brass,.85f,link);
                int b=Vertex(ray*.053f+across-P(.038f,0,0),Paladin?Dye.Gold:Dye.Bone,1.25f,link);
                int c=Vertex(ray*length-P(.036f,0,0),Dye.Bone,1.49f,link);
                int d=Vertex(ray*.053f-across-P(.038f,0,0),Paladin?Dye.Brass:Dye.Flax,1.06f,link);
                Quad(a,b,c,d);
            }
        }
    }
}
#endif
