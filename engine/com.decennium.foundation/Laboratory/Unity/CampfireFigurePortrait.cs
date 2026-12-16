#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using UnityEngine;

namespace Decennium.Foundation.Laboratory
{
    internal sealed partial class CampfireFigure
    {
        private const string Head="Head";
        private void Portrait()
        {
            float w=Dwarf?.102f:Thief?.098f:.079f;
            // Broad jaw, cheekbone, inset orbit and brow planes. The bridge
            // narrows into the forehead rather than sitting on top of it.
            Loft(Head,skin,28,Row(.793f,w*.38f,.041f,.041f,.60f),
                Row(.806f,w*(Dwarf?.82f:.59f),.063f,.034f,.86f),
                Row(.834f,w*(Dwarf?.95f:.82f),.081f,.017f),
                Row(.858f,w*.97f,.084f,.012f,1.03f),Row(.874f,w,.088f,.007f,1.07f),
                Row(.891f,w*.99f,.083f,.003f,.78f),Row(.909f,w,.091f,.003f,1.08f),
                Row(.93f,w*.985f,.09f),Row(.966f,w*.83f,.081f),
                Row(.989f,w*.55f,.054f),Row(.997f,w*.2f,.024f));
            float nose=Dwarf?.027f:Thief?.015f:.014f;
            Loft(Head,skin,12,Row(.851f,nose*.28f,.007f,.099f,.56f),
                Row(.856f,nose*.86f,.014f,.101f,.77f),Row(.863f,nose,.018f,.107f,.96f),
                Row(.87f,nose*.78f,.018f,.108f,1.13f),Row(.882f,nose*.56f,.014f,.097f),
                Row(.916f,.009f,.008f,.084f));
            for(int side=-1;side<=1;side+=2){
                var wing=P(nose*.79f*side,.859f,.103f);
                Oval(Head,skin,wing,nose*.43f,.008f,.011f,.95f,8);
                Oval(Head,skin,wing+P(-side*.002f,-.003f,.009f),nose*.27f,.0024f,.0024f,.37f,6);
            }
            var lip=Thief?Dye.Leather:Dye.Rose;
            float mouth=Dwarf?.032f:.026f;
            SweepLock(lip,P(-mouth,.837f,.095f),P(-.011f,.837f,.103f),
                P(.012f,.837f,.103f),P(mouth,Thief?.841f:.837f,.095f),.0038f,.72f,.16f);
            SweepLock(lip,P(-mouth,.836f,.095f),P(-.009f,.829f,.103f),
                P(.009f,.829f,.103f),P(mouth,Thief?.838f:.836f,.095f),.0044f,.92f,.12f);
            SweepLock(Dye.Walnut,P(-mouth,.836f,.095f),P(-.009f,.834f,.105f),
                P(.012f,.834f,.105f),P(mouth,Thief?.84f:.836f,.095f),.0014f,.64f);
            for(int side=-1;side<=1;side+=2){
                Eye(w,side);
                if(Thief)PointedEar(side);
                else{
                    Oval(Head,skin,P(side*w,.873f,.001f),.017f,.031f,.017f,1,8);
                    Oval(Head,skin,P(side*(w+.004f),.877f,.013f),.011f,.02f,.007f,.59f,6);
                }
            }
            if(index!=7)Hair(w);
            if(Dwarf)Beard();
            else Hood();
        }

        // Sweep one continuous tapered lock along a cubic. Transport the
        // section normal from point to point to avoid seams at a bend.
        private void SweepLock(Dye color,Vector3 a,Vector3 b,Vector3 c,Vector3 d,
            float radius,float tone=1,float root=.58f,float tip=.045f,int steps=6)
        {
            const int n=6;
            int start=vertices.Count;
            Vector3 normal=Mathf.Abs((b-a).normalized.y)>.85f?Forward:Up;
            for(int k=0;k<=steps;k++){
                float t=(float)k/steps,s=1-t;
                var p=a*(s*s*s)+b*(3*s*s*t)+c*(3*s*t*t)+d*(t*t*t);
                var tangent=((b-a)*(s*s)+(c-b)*(2*s*t)+(d-c)*(t*t)).normalized;
                var x=Vector3.Cross(tangent,normal).normalized;
                normal=Vector3.Cross(x,tangent);
                float bulge=Mathf.Sin(Mathf.PI*t);
                float w=radius*(Mathf.Lerp(root,tip,t)+(1-(root+tip)*.5f)*bulge);
                int ring=vertices.Count;
                for(int i=0;i<n;i++){
                    float angle=2*Mathf.PI*i/n;
                    var offset=x*Mathf.Sin(angle)+normal*Mathf.Cos(angle);
                    float light=(.73f+.33f*bulge+.21f*offset.y+.14f*offset.z)*tone;
                    Vertex(p+offset*w,color,light,Weight(Head));
                    if(k==0)continue;
                    int v=ring+i,next=ring+(i+1)%n;
                    Quad(v-n,next-n,next,v);
                }
            }
            int end=vertices.Count-n;
            for(int i=2;i<n;i++){
                Triangle(start,start+i,start+i-1);
                Triangle(end,end+i-1,end+i);
            }
        }

        private void Eye(float w,int side)
        {
            float eye=w*.414f*side;
            float tilt=Soldier?.0022f:Thief?.002f:.0006f;
            float span=Dwarf?.020f:.018f;
            for(int row=0;row<3;row++)for(int i=-4;i<=4;i++){
                float u=i/4f,arc=1-u*u;
                float y=.892f+tilt*side*u+(row-1)*(.0008f+.0067f*arc);
                float z=.084f-.007f*side*u+.004f*arc;
                int v=Vertex(P(eye+u*span,y,z),Dye.Bone,row==2?.46f:.85f,Weight(Head));
                if(row!=0&&i!=-4)Quad(v-10,v-9,v,v-1);
            }
            var center=P(eye,.8925f,.0885f);
            Oval(Head,Dye.Shadow,center,.0077f,.0072f,.0031f,.9f,8);
            Oval(Head,Thief?Dye.Honey:Dye.Tan,center+Forward*.0017f,.0067f,.0063f,.003f,1.15f,8);
            Oval(Head,Dye.Ink,center+Forward*.004f,.004f,.005f,.002f,.7f,8);
            Oval(Head,Dye.Bone,center+P(-.0021f,.0018f,.0062f),.00165f,.00165f,.0012f,1.55f,6);
            SweepLock(Dye.Shadow,P(eye-span*side,.892f-tilt,.091f),P(eye-.008f*side,.902f,.093f),
                P(eye+.008f*side,.901f,.089f),P(eye+(span+.004f)*side,.893f+tilt,.076f),.0024f);
            float arch=Soldier?.919f:Paladin?.916f:.915f;
            float start=Soldier?.903f:Thief?.906f:.91f;
            SweepLock(hair,P(.012f*side,start,.095f),P(w*.31f*side,start-.002f,.098f),
                P(w*.54f*side,arch+.009f,.087f),P(w*.8f*side,.909f,.054f),Dwarf?.009f:.0046f);
            if(Dwarf)SweepLock(hair,P(.017f*side,start+.002f,.091f),P(w*.27f*side,start+.004f,.095f),
                P(w*.47f*side,arch+.018f,.089f),P(w*.77f*side,arch+.004f,.06f),.005f,1.25f);
        }

        private void PointedEar(int side)
        {
            var root=P(.085f*side,.874f,.011f);
            var point=P(.2f*side,.951f,-.016f);
            Strand(Head,skin,root,point,.041f,.002f,1,9);
            Strand(Head,Dye.Moss,P(.115f*side,.886f,.04f),P(.183f*side,.944f,-.003f),.018f,.001f,.93f);
            SweepLock(skin,P(.11f*side,.901f,.029f),P(.14f*side,.927f,.019f),
                P(.168f*side,.936f,.001f),point,.008f,1.21f);
            Oval(Head,Dye.Gold,P(.132f*side,.881f,.021f),.007f,.012f,.008f,1.1f,7);
        }

        // Locks sweep back from the forehead. Use continuous sections so
        // the combed ridges survive the high camera without separate materials.
        private void Hair(float w)
        {
            bool wrapped=index==4||index==9;
            bool cropped=Soldier||index==5;
            float height=cropped?.064f:.078f;
            Oval(Head,hair,P(0,.948f,-.012f),w*1.08f,height,.107f,1,14);
            Oval(Head,hair,P(0,.89f,-.045f),w*1.04f,.081f,.066f,.86f,12);
            // Off-centre part with shorter side locks. Each layer sweeps
            // across its neighbours instead of falling in a straight fringe.
            if(Dwarf){
                for(int j=-4;j<=4;j++){
                    float u=j*.207f;
                    float x=w*u;
                    float arch=Mathf.Sqrt(1-u*u);
                    float wave=Mathf.Sin(j*2.73f+index*.56f);
                    float y=.951f+height*arch;
                    float drift=(Paladin?.032f:.016f)+.01f*wave;
                    float brow=(cropped?.949f:.941f)+.01f*wave-.009f*u*u;
                    float r=(cropped?.015f:.023f)+wave*.003f;
                    float light=1.01f+.22f*Mathf.Sin(j*1.8f+index);
                    SweepLock(hair,P(x*.72f,.871f,-.096f*arch),
                        P(x-drift*.54f,y+.042f,-.135f*arch),P(x+drift,y+.013f,.116f*arch),
                        P(x-drift*.44f,brow,.094f*arch),r,light,.42f,.045f,9);
                    if(!cropped)SweepLock(hair,P(x,.979f-.036f*u*u,.042f*arch),
                        P(x+drift*.4f,y+.039f,.115f*arch),P(x-drift,.959f,.084f*arch),
                        P(x-drift*.68f,brow-.012f,.092f*arch),r*.49f,light*1.17f,.36f);
                }
            }
            if(!Dwarf){
                for(int side=-1;side<=1;side+=2){
                    var lockTip=P(w*.85f*side,.819f,.066f);
                    var temple=P(w*.91f*side,.908f,.059f);
                    SweepLock(hair,P(.01f*side,.984f,.062f),P(.013f*side,.962f,.116f),
                        P(.066f*side,.943f,.079f),temple,.019f,1.35f,.65f,.62f);
                    SweepLock(hair,temple,P(side*w,.875f,.067f),P(side*w*.79f,.855f,.072f),lockTip,.013f,1.26f,.86f);
                    SweepLock(hair,P(side*.011f,.955f,.081f),P(side*.032f,.959f,.115f),
                        P(side*.054f,.919f,.091f),P(side*.075f,.918f,.064f),.007f,1.45f);
                }
                if(Cleric)Plait(P(-.078f,.894f,.048f),P(-.093f,.744f,.148f),.021f,Dye.Brass);
            }
            if(wrapped){
                Trim(Head,edge,.941f,.118f,.113f,.038f,-.012f);
                Trim(Head,cloth,.926f,.118f,.11f,.008f,-.01f);
                var knot=P(.072f,.932f,-.095f);
                Strand(Head,edge,knot,P(.088f,.779f,-.153f),.023f,.01f);
                Strand(Head,edge,knot,P(.115f,.833f,-.119f),.016f,.009f);
            }
            if(index==6){
                Oval(Head,hair,P(0,1.029f,-.048f),.057f,.049f,.052f);
                Trim(Head,Dye.Leather,1.025f,.061f,.057f,.014f,-.048f);
            }
        }

        // A gathered beard or a single side braid. Interleave the two locks
        // in depth as they cross so the plait reads from either side.
        private void Plait(Vector3 a,Vector3 b,float radius,Dye clasp)
        {
            for(int side=-1;side<=1;side+=2){
                var rows=new Section[13];
                for(int k=0;k<rows.Length;k++){
                    float t=k/12f;
                    float r=radius*(1-.36f*t);
                    float swing=2*Mathf.PI*t*2.5f;
                    var p=Vector3.Lerp(b,a,t)+P(r*.58f*side*Mathf.Cos(swing),0,
                        r*.42f*side*Mathf.Sin(swing)+radius*.63f*Mathf.Sin(t*Mathf.PI));
                    rows[k]=new Section(p,r*.86f,r*.86f,1.08f+.21f*side*Mathf.Sin(swing));
                }
                Loft(Head,hair,6,rows);
            }
            var boss=Vector3.Lerp(a,b,.74f)+Forward*(radius*.46f);
            var axis=(b-a).normalized;
            Strand(Head,clasp,boss-axis*.009f,boss+axis*.009f,radius*1.56f,radius*1.5f,1.15f,10);
            Strand(Head,hair,b,b+P(.006f,-.034f,.007f),radius*1.15f,radius*.57f);
        }

        private void Beard()
        {
            bool braided=Soldier||index==5;
            float bottom=braided?.731f:Paladin?.696f:.657f+.019f*((index+2)%4);
            float spread=braided?.034f:Paladin?.066f:.042f+.012f*(index%3);
            Loft(Head,hair,16,Row(bottom,spread*.66f,.026f,.16f,.77f),
                Row(.753f,.091f,.048f,.117f,.9f),Row(.806f,.099f,.066f,.062f),
                Row(.829f,.089f,.048f,.057f,.79f));
            for(int j=-5;j<=5;j++){
                float u=j*.2f;
                float sway=.011f*Mathf.Sin(j*2.17f+index);
                float light=1.08f+.27f*Mathf.Sin(j*1.87f+index);
                float end=bottom+(braided?.014f:.049f)*u*u+sway;
                float x=spread*u;
                float z=.182f-.038f*u*u;
                SweepLock(hair,P(u*.081f,.826f,.102f-u*u*.046f),
                    P(u*.099f+sway,.794f,.161f-.049f*u*u),
                    P(x-sway*1.48f,.766f,z+.023f),P(x+sway,end,z),.019f,light,.77f,.085f,8);
                SweepLock(hair,P(u*.082f,.801f,.137f-.038f*u*u),
                    P(u*.091f+sway,.773f,.183f-.05f*u*u),
                    P(x+sway*.92f,.74f,z+.027f),P(x-sway*.88f,end+.009f,z+.005f),
                    .0095f,light*1.24f,.48f);
                if(index==8&&Mathf.Abs(j)==2){
                    var ring=P(x,end+.025f,z+.004f);
                    Strand(Head,Dye.Tan,ring,ring+Up*.013f,.019f,.018f);
                }
            }
            for(int side=-1;side<=1;side+=2){
                SweepLock(hair,P(.003f*side,.848f,.111f),P(.029f*side,.852f,.129f),
                    P(.065f*side,.836f,.132f),P(.096f*side,.779f,.115f),.018f,1.09f,.59f);
                SweepLock(hair,P(.006f*side,.846f,.119f),P(.027f*side,.848f,.143f),
                    P(.059f*side,.817f,.134f),P(.074f*side,.786f,.158f),.009f,1.36f);
                for(int j=0;j<3;j++){
                    float offset=.017f*j;
                    SweepLock(hair,P(.095f*side,.943f,.024f+offset),
                        P(.101f*side,.882f,.026f+offset),P(.087f*side,.812f,.074f+offset),
                        P((.096f-j*.009f)*side,.757f,.11f+offset),.019f,1.02f+.15f*j,.32f,.071f,8);
                }
            }
            if(braided)Plait(P(0,.796f,.159f),P(0,.674f,.195f),.028f,Soldier?Dye.Silver:Dye.Leather);
        }

        // The open coif and hood are transverse arches from the face to
        // the nape. A separate dark lining leaves the eyes unobstructed.
        private Vector3 HoodPoint(int row,int column,bool lining)
        {
            float u=column/16f;
            float angle=u*Mathf.PI*.5f;
            float top=Mathf.Cos(angle);
            float across=Mathf.Sin(angle);
            float z=row==0?.111f:row==1?.081f:row==2?.026f:row==3?-.052f:
                row==4?-.112f:row==5?-.151f:-.155f;
            float crown=row==0?(Cleric?1.006f:.979f):row==1?1.039f:row==2?1.063f:
                row==3?1.058f:row==4?1.018f:row==5?.93f:.807f;
            float depth=row==0?.114f:row==1?.136f:row==2?.143f:row==3?.144f:
                row==4?.118f:row==5?.079f:.039f;
            float fold=row==0?.003f*Mathf.Cos(6*u):.005f*Mathf.Cos(19*u+.57f*row);
            float thickness=lining?.007f:0;
            float x=across*(depth*(Cleric?.89f:1)+fold-thickness);
            float y=.782f+top*(crown-.782f+fold-thickness);
            if(row<=1){
                z+=.018f*top-.04f*across*across;
                y-=.018f*Mathf.Abs(across)*top;
            }
            if(row>=4)z+=across*across*.066f+thickness;
            return P(x,y,z);
        }

        private void Hood()
        {
            const int n=33;
            var lining=Cleric?Dye.Tan:Dye.Ink;
            var border=Cleric?Dye.Honey:Dye.Violet;
            for(int face=0;face<2;face++){
                for(int row=0;row<7;row++)for(int col=-16;col<=16;col++){
                    float light=.99f+.155f*Mathf.Cos(1.1875f*col+.57f*row);
                    int v=Vertex(HoodPoint(row,col,face!=0),face==0?cloth:lining,
                        face==0?light:light*.47f,Weight(Head));
                    if(row==0||col==-16)continue;
                    if(face==0)Quad(v-n-1,v-n,v,v-1);
                    else Quad(v-n-1,v-1,v,v-n);
                }
            }
            // Roll a single continuous binding around the face opening.
            const int sides=6;
            for(int col=-16;col<=16;col++){
                var p=HoodPoint(0,col,false);
                var tangent=(HoodPoint(0,col+1,false)-HoodPoint(0,col-1,false)).normalized;
                var up=Vector3.Cross(Forward,tangent).normalized;
                var outwards=Vector3.Cross(tangent,up);
                int ring=vertices.Count;
                for(int i=0;i<sides;i++){
                    float a=2*Mathf.PI*i/sides;
                    var offset=up*Mathf.Cos(a)+outwards*Mathf.Sin(a);
                    Vertex(p+.0055f*offset,border,.97f+.21f*offset.y,Weight(Head));
                    if(col==-16)continue;
                    int v=ring+i,next=ring+(i+1)%sides;
                    Quad(v-sides,next-sides,next,v);
                }
            }
            for(int row=0;row<6;row++){
                var front=HoodPoint(row,0,false);
                var back=HoodPoint(row+1,0,false);
                Strand(Head,Cleric?Dye.Gold:Dye.Plum,front,back,.005f,.005f,1.23f,5);
                var stitch=Vector3.Lerp(front,back,.47f);
                Strand(Head,Cleric?Dye.Jade:Dye.Tan,stitch+P(-.009f,.002f,0),
                    stitch+P(.009f,.002f,-.005f),.0024f,.0024f,.92f,5);
            }
        }
    }
}
#endif
