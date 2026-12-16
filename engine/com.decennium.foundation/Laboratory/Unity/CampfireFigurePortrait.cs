#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using UnityEngine;

namespace Decennium.Foundation.Laboratory
{
    internal sealed partial class CampfireFigure
    {
        private const string Head="Head";
        private static float Falloff(float x,float scale)
        {
            float t=x/scale;
            return Mathf.Exp(-t*t);
        }

        private void Portrait()
        {
            float w=Deep?.096f+.003f*((index+1)%5):Dwarf?.102f:Thief?.097f:.079f;
            SculptHead(w);
            Lips();
            for(int side=-1;side<=1;side+=2){
                Eye(w,side);
                if(Thief)PointedEar(side);
                else{
                    Oval(Head,skin,P(side*w,.873f,.001f),.016f,.031f,.015f,1,10);
                    Oval(Head,skin,P(side*(w+.004f),.877f,.013f),.01f,.019f,.004f,.58f,8);
                    SweepLock(skin,P(side*(w+.008f),.857f,.012f),P(side*(w+.02f),.884f,.02f),
                        P(side*(w+.011f),.912f,.014f),P(side*(w-.004f),.894f,.012f),.0044f,1.08f);
                }
            }
            if(index!=7)Hair(w);
            if(Dwarf)Beard();
            else Hood();
        }

        // Densely sample the front arc, coarsely sample the back of the skull.
        // The sockets, bridge, alae, upper lip and cheekbones share vertices
        // and normals with the face. All proportions are local to the head bone.
        private void SculptHead(float w)
        {
            const int n=72;
            var shape=new[]{
                Row(.79f,.33f,.047f,.037f),Row(.798f,.53f,.057f,.037f),
                Row(.809f,Dwarf?.83f:.68f,.068f,.031f),Row(.821f,Dwarf?.91f:.77f,.076f,.022f),
                Row(.836f,Dwarf?.96f:.85f,.082f,.015f),Row(.86f,.961f,.087f,.007f),
                Row(.877f,1,.09f,.003f),Row(.894f,.997f,.088f,.001f),
                Row(.911f,1,.091f),Row(.933f,.985f,.089f),Row(.951f,.937f,.086f),
                Row(.971f,.80f,.076f),Row(.987f,.54f,.053f),Row(.996f,.23f,.023f)};
            var bone=Weight(Head);
            int start=vertices.Count;
            float breadth=Dwarf?(Deep?.012f+.001f*(index%4):.014f):.009f;
            for(int j=0;j<shape.Length;j++){
                var a=shape[j];
                var b=shape[Mathf.Min(j+1,shape.Length-1)];
                int count=Mathf.Max(1,Mathf.CeilToInt((b.Center.y-a.Center.y)/(j<3||j>8?.01f:.0034f)));
                for(int k=0;k<count;k++){
                    float t=(float)k/count;
                    float y=Mathf.Lerp(a.Center.y,b.Center.y,t);
                    int ring=vertices.Count;
                    for(int i=0;i<n;i++){
                        float theta=i<52?(i-26)*.045f:Mathf.Lerp(1.17f,2*Mathf.PI-1.17f,(i-52)*.05f);
                        float f=Mathf.Cos(theta);
                        float x=w*Mathf.Lerp(a.Width,b.Width,t)*Mathf.Sin(theta);
                        float z=Mathf.Lerp(a.Center.z,b.Center.z,t)+Mathf.Lerp(a.Depth,b.Depth,t)*f;
                        float light=.93f+.061f*f;
                        if(f>0&&y<.965f){
                            float u=Mathf.Abs(x)/w;
                            float dx=Mathf.Abs(x)-w*.414f;
                            float hollow=Falloff(dx,.025f)*Falloff(y-.893f,.013f);
                            float brow=Falloff(dx,.032f)*Falloff(y-.911f-.008f*(u-.42f),.009f);
                            float cheek=Falloff(u-.54f,.28f)*Falloff(y-.872f,.013f);
                            float arch=Falloff(x,breadth)*Falloff(y-.883f,.03f);
                            float tip=Falloff(x,breadth*1.26f)*Falloff(y-.865f,.01f);
                            float wing=Falloff(Mathf.Abs(x)-breadth*1.31f,breadth*.61f)*Falloff(y-.86f,.006f);
                            float nostril=Falloff(Mathf.Abs(x)-breadth*1.11f,breadth*.39f)*Falloff(y-.856f,.003f);
                            float crease=Falloff(Mathf.Abs(x)-breadth*1.6f-(.861f-y)*.49f,.0048f)*Falloff(y-.848f,.014f);
                            float lip=Falloff(x,.026f)*Falloff(y-.836f,.01f);
                            float philtrum=Falloff(x,.003f)*Falloff(y-.847f,.006f);
                            float bag=Falloff(dx,.022f)*Falloff(y-.881f,.0033f);
                            float fold=Falloff(dx,.028f)*Falloff(y-.902f-.007f*u,.004f);
                            z+=cheek*.008f+brow*.008f-hollow*.009f+arch*.018f+tip*(Dwarf?.025f:.016f)
                                +wing*.013f-nostril*.004f-crease*.0023f+lip*.004f-philtrum*.002f
                                +bag*(Dwarf?.003f:.0013f)-fold*.0016f;
                            light+=.098f*cheek+.055f*brow-.33f*hollow-.17f*fold-.45f*nostril
                                -.12f*crease-.105f*bag-.068f*philtrum+.075f*tip+.033f*lip;
                        }
                        Vertex(P(x,y,z),skin,light,bone);
                        if(ring==start)continue;
                        int v=ring+i,next=ring+(i+1)%n;
                        Quad(v-n,next-n,next,v);
                    }
                }
            }
            int end=vertices.Count-n;
            for(int i=2;i<n;i++){
                Triangle(start,start+i,start+i-1);
                Triangle(end,end+i-1,end+i);
            }
        }

        private void Lips()
        {
            // The cupid's bow and two rolled edges meet in a fine dark seam.
            float width=Dwarf?.031f:Thief?.028f:.026f;
            const int n=19;
            for(int row=0;row<7;row++)for(int j=0;j<n;j++){
                float u=(j-9)/9f;
                float fullness=1-.97f*u*u;
                float y=.835f+(Thief?.003f*(1+u):Cleric?.0015f:-.001f)*u*u;
                float upper=.0047f+.0015f*Falloff(Mathf.Abs(u)-.27f,.19f)-.001f*Falloff(u,.13f);
                float h=row==0?-.008f:row==1?-.004f:row==2?-.0011f:row==3?0:row==4?.0011f:row==5?upper*.74f:upper;
                float lip=row==0||row==6?-.004f:row==1?.0037f:row==3?.0009f:.0024f;
                int v=Vertex(P(width*u,y+h*fullness,.101f-.009f*u*u+lip*fullness),
                    Thief?Dye.Leather:Dye.Rose,row==1?.97f:row==3?.41f:.70f,Weight(Head));
                if(j>0&&row>0)Quad(v-n-1,v-n,v,v-1);
            }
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

        // Cut the iris, pupil and whites to a single almond-shaped opening.
        // Adjacent colour bands share boundary positions without sampling
        // unrelated palette entries. The lids roll into the orbital recess.
        private void Eye(float w,int side)
        {
            float center=w*.414f*side;
            float tilt=Soldier?.0021f:Thief?.0024f:Cleric?.0012f:.0007f;
            float span=Dwarf?.017f:.0158f;
            float open=Thief?.0054f:Cleric?.00495f:Soldier?.00395f:.0043f;
            const int n=32;
            var bone=Weight(Head);
            for(int row=0;row<=12;row++){
                int ring=vertices.Count;
                for(int i=0;i<n;i++){
                    float a=i*2*Mathf.PI/n;
                    float u=Mathf.Cos(a),v=Mathf.Sin(a);
                    float x=span*u;
                    float y=open*v*(1-.73f*u*u)*(v<0?1.05f:.83f);
                    float radial=Mathf.Sqrt(x*x+y*y);
                    float radius=row==0?.0003f:row<=2?.0042f:row<=4?.0074f:row<=6?.0081f:radial;
                    float limit=row<=2?.74f:row<=4?.962f:row<=6?.995f:1;
                    float q=Mathf.Min(radius/radial,limit);
                    float dx=x*q;
                    float dy=y*q;
                    float z=.0818f-.42f*dx*side-13f*(dx*dx+dy*dy);
                    float h=.892f+tilt*dx*side/span+.0005f*side;
                    float value=v>0?.71f:1.05f;
                    Dye color=Dye.Ink;
                    if(row==2||row==3){
                        color=Thief?Dye.Honey:Cleric?Dye.Tan:Dye.Leather;
                        value=(v<0?1.29f:.83f)+.12f*Mathf.Cos(9*a);
                    }else if(row==6||row==7){
                        color=Dye.Bone;
                        value=v>0?.46f:.71f;
                    }else if(row>=8){
                        color=skin;
                        float d=row==8?0:row==9?.0012f:row==10?.0032f:row==11?.0057f:.010f;
                        dx+=u*d*.55f;
                        dy+=v*d;
                        z+=(row==8?0:row==9?.0005f:row==10?.0012f:row==11?.0008f:-.003f)
                            *Mathf.Clamp01(v*2)-side*u*d*.27f;
                        if(row==12)z-=.007f*u*u;
                        value=v>0?(row==8?.26f:row==9?.47f:row==10?.89f:.79f)
                            :(row==8?.7f:row==9?.92f:.87f);
                    }
                    int p=Vertex(P(center+dx,h+dy,z),color,value,bone);
                    if(row==0||row==2||row==4||row==6||row==8)continue;
                    int next=ring+(i+1)%n;
                    Quad(p-n,p,next,next-n);
                }
                if(row==0)for(int i=2;i<n;i++)Triangle(ring,ring+i-1,ring+i);
            }
            Oval(Head,Dye.Bone,P(center-.002f,.894f,.0824f+.0009f*side),.0013f,.00135f,.0008f,1.5f,6);
            float start=Soldier?.907f:Thief?.908f:.91f;
            float height=(Dwarf?.917f:.914f)+.0016f*side;
            SweepLock(hair,P(.012f*side,start,.094f),
                P(w*.32f*side,start+.0007f,.095f),P(w*.51f*side,height+.007f,.088f),
                P(w*.79f*side,.909f,.052f),Dwarf?.0069f:.00385f,.86f,.42f,.038f,10);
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

        // Sculpt the part, hairline and flowing ridges into one scalp.
        // Shape the fringe on that same surface to avoid intersecting hair caps.
        private void Crown(float w)
        {
            bool cropped=Soldier||index==5;
            bool high=index==6;
            bool swept=Paladin||index==8;
            float height=cropped?.062f:high?.09f:.077f;
            float lean=index==8?-.74f:swept?.94f:Soldier?-.43f:.28f;
            const int n=72;
            int start=vertices.Count;
            for(int row=0;row<=14;row++){
                float t=row/14f;
                float arch=Mathf.Sin(t*Mathf.PI*.5f);
                float r=Mathf.Max(.045f,Mathf.Cos(t*Mathf.PI*.5f));
                int ring=vertices.Count;
                for(int i=0;i<n;i++){
                    float angle=2*Mathf.PI*i/n;
                    float a=angle+lean*arch;
                    float u=Mathf.Sin(a),v=Mathf.Cos(a);
                    float ridge=angle*17+1.21f*Mathf.Sin(5*angle)+1.32f*Mathf.Sin(8*t+angle);
                    float wave=Mathf.Sin(ridge);
                    float cut=1-Mathf.Pow(Mathf.Abs(Mathf.Cos(ridge*.5f)),6);
                    float hairline=.862f+.085f*Mathf.Max(0,v)-.024f*Mathf.Max(0,-v)
                        -.013f*Falloff(u-(swept?.21f:0),.22f)+.003f*wave;
                    if(Soldier)hairline+=.017f*Falloff(Mathf.Abs(u)-.69f,.31f)*Mathf.Max(0,v);
                    if(swept)hairline+=.01f*u*Mathf.Max(0,v);
                    float baseY=Mathf.Lerp(hairline,.944f,Mathf.Min(1,t*2));
                    float y=baseY+height*arch;
                    // Keep the sides over the temples until the forehead curves inward.
                    float scalp=Mathf.Max(.045f,Mathf.Cos(Mathf.Pow(t,1.39f)*Mathf.PI*.5f));
                    float ridgeHeight=(cropped?.004f:.006f)*wave*r;
                    y+=ridgeHeight*arch+(swept?.014f:0)*Mathf.Sin(4*a+1.9f)*v*r*arch;
                    float width=w*(cropped?1.085f:1.125f);
                    float depth=cropped?.109f:.114f;
                    float outline=row==0?.832f:1;
                    float x=(scalp*width*outline+ridgeHeight)*u;
                    float z=(scalp*depth*outline+ridgeHeight)*v-.005f;
                    float shade=(.9f+.21f*cut+.09f*Mathf.Sin(24*angle+5*t))*(row==0?.67f:1);
                    Vertex(P(x,y,z),hair,shade,Weight(Head));
                    if(row==0)continue;
                    int p=ring+i,q=ring+(i+1)%n;
                    Quad(p-n,q-n,q,p);
                }
            }
            int end=vertices.Count-n;
            for(int i=2;i<n;i++){
                Triangle(start,start+i,start+i-1);Triangle(end,end+i-1,end+i);
            }
        }

        private void Hair(float w)
        {
            bool wrapped=index==4||index==9;
            if(Dwarf)Crown(w);
            else {
                Oval(Head,hair,P(0,.948f,-.012f),w*1.08f,.078f,.107f,1,18);
                Oval(Head,hair,P(0,.89f,-.045f),w*1.04f,.081f,.066f,.86f,16);
                for(int side=-1;side<=1;side+=2){
                    for(int i=0;i<5;i++){
                        float offset=.005f*i;
                        float key=Mathf.Sin(2.3f*i+side);
                        var temple=P((w*.87f+offset*.46f)*side,.914f-offset,.06f+.006f*key);
                        SweepLock(hair,P(.003f*side,.982f-offset,.066f),P(.034f*side,.965f,.107f+offset*.45f),
                            P(.055f*side,.948f-offset,.084f),temple,.008f,1.18f+.26f*key,.64f,.72f);
                        SweepLock(hair,temple,P(w*.86f*side,.889f,.077f+offset*.55f),
                            P((w+.012f*key)*side,.862f,.062f),P(side*w*.84f,.806f+offset,.084f),
                            .007f,1.22f+.19f*key,.82f);
                    }
                }
                if(Cleric)Plait(P(-.078f,.894f,.048f),P(-.093f,.744f,.148f),.021f,Dye.Brass);
            }
            if(wrapped){
                Trim(Head,edge,.941f,.124f,.125f,.038f,-.005f);
                Trim(Head,cloth,.926f,.125f,.126f,.008f,-.005f);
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
            bool split=index==7||index==9;
            float bottom=braided?.730f:Paladin?.69f:.635f+.021f*((index+2)%4);
            float spread=braided?.038f:Paladin?.065f:.048f+.011f*(index%3);
            const int n=76;
            int first=vertices.Count;
            for(int row=0;row<=13;row++){
                float t=row/13f;
                float arch=Mathf.Sin(t*Mathf.PI);
                float bend=Mathf.Sin(t*Mathf.PI*.5f);
                int ring=vertices.Count;
                for(int i=0;i<n;i++){
                    float a=i*2*Mathf.PI/n;
                    float u=Mathf.Sin(a),v=Mathf.Cos(a);
                    float channel=19*a+1.4f*Mathf.Sin(4.7f*t+index+5*a)+.54f*Mathf.Sin(9*t-4*a);
                    float ripple=Mathf.Cos(channel);
                    float taper=row==0?.8f:row==13?.51f:1;
                    float ridge=.0046f*ripple+.002f*Mathf.Sin(7*a+9*t);
                    float tip=bottom+.036f*u*u+.005f*Mathf.Sin(a*12)+.006f*ripple;
                    if(split)tip+=.059f*Falloff(u,.34f);
                    float y=Mathf.Lerp(.824f+.017f*u*u,tip,t);
                    float x=u*(Mathf.Lerp(.099f,spread,t*t)+.008f*arch+ridge)*taper;
                    float depth=Mathf.Lerp(.061f,.027f,t)+.009f*arch+ridge;
                    float z=Mathf.Lerp(.049f,.158f,bend)+v*depth*taper;
                    float light=.91f+.22f*ripple+.17f*Mathf.Cos(1.1f+7*a)+.12f*arch;
                    Vertex(P(x,y,z),hair,light*(row==0?.64f:1),Weight(Head));
                    if(row==0)continue;
                    int p=ring+i,q=ring+(i+1)%n;
                    Quad(p-n,p,q,q-n);
                }
            }
            int end=vertices.Count-n;
            for(int i=2;i<n;i++){
                Triangle(first,first+i-1,first+i);Triangle(end,end+i,end+i-1);
            }

            // Fine undulating strands break the leading silhouette. Their
            // roots and tips turn into the sculpted bulk of the beard.
            for(int j=-12;j<=12;j++){
                float u=j/12f;
                float sway=.013f*Mathf.Sin(j*1.83f+index);
                float light=1+.27f*Mathf.Sin(j*1.59f+index);
                float tip=bottom+(braided?.014f:.038f)*u*u+sway+(split?.055f*Falloff(u,.34f):0);
                float x=spread*u;
                float z=.179f-.028f*u*u;
                SweepLock(hair,P(u*.081f,.824f,.093f-u*u*.036f),
                    P(u*.106f+sway,.791f,.201f-.074f*u*u),
                    P(x-sway*1.64f,.752f,z+.061f),P(x+sway,tip+.012f,z-.022f),.006f,light,.33f,.08f,8);
                if(index==8&&Mathf.Abs(j)==5){
                    var ring=P(x,tip+.025f,z+.004f);
                    Strand(Head,Dye.Tan,ring,ring+Up*.013f,.022f,.018f);
                }
            }
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<6;j++){
                    float f=j/5f;
                    float rise=Mathf.Sin(j*2.37f+index)*.007f;
                    float curl=index==6?.05f:Paladin?.012f:0;
                    SweepLock(hair,P(.001f*side,.851f-.011f*f,.098f),
                        P(.023f*side,.86f-.023f*f,.111f+f*.004f),
                        P(.047f*side,.818f-.015f*f+rise,.132f),
                        P((.087f-.027f*f)*side,.787f+rise+curl,.112f+.024f*f),
                        .0102f-.0024f*f,1.01f-.27f*f,.75f,.09f,9);
                    float offset=.009f*j;
                    SweepLock(hair,P(.092f*side,.94f,.017f+offset),
                        P((.099f+rise)*side,.877f,.031f+offset),P(.079f*side,.802f,.103f+offset),
                        P((.089f-j*.005f)*side,.756f+rise,.125f+offset*.63f),
                        .009f,1.04f+rise*34,.52f,.071f,8);
                }
            }
            if(braided)Plait(P(0,.789f,.183f),P(0,.661f,.199f),.026f,Soldier?Dye.Silver:Dye.Leather);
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
            // Embroider the turned cloth behind the binding. Follow each
            // fold along the surface, keeping the dye change on its own strip.
            for(int k=0;k<2;k++)for(int col=-16;col<=16;col++){
                var a=HoodPoint(0,col,false);
                var b=HoodPoint(1,col,false);
                var tangent=HoodPoint(0,col+1,false)-HoodPoint(0,col-1,false);
                var lift=Vector3.Cross(tangent,b-a).normalized;
                var p=Vector3.Lerp(a,b,k==0?.29f:.4f)+lift*.0015f;
                int v=Vertex(p,Cleric?Dye.Jade:Dye.Tan,col%2==0?.81f:1.22f,Weight(Head));
                if(k==1&&col>-16)Quad(v-n-1,v-n,v,v-1);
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
