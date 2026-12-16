#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using UnityEngine;

namespace Decennium.Foundation.Laboratory
{
    internal sealed partial class CampfireFigure
    {
        // The stripes are woven into the surface. Split vertices on each change
        // of dye so a gold border never samples the intervening rows of the atlas.
        // Every patch shares the same drape and spine weights, including the lining.
        private void Drape(bool rear,float width,float bottom,Dye center,Dye binding)
        {
            const int across=12,down=9;
            float top=rear?.757f:.507f;
            float[] levels={0,.135f,.24f,.305f,.4f,.490f,.615f,.826f,.938f,1};
            var lining=Paladin?Dye.Indigo:Cleric?Dye.Sea:Soldier?Dye.Wine:Dye.Plum;
            var accent=Cleric?Dye.Gold:Paladin?Dye.Bone:Thief?Dye.Violet:Dye.Walnut;
            Dye[] yarn={center,binding,lining,accent};
            var points=new Vector3[down+1,across+1];
            var tones=new float[down+1,across+1];
            for(int row=0;row<=down;row++){
                for(int j=0;j<=across;j++){
                    float r=(j-6)/6f;
                    float side=Mathf.Abs(r);
                    // Narrow selvage. The offset in the upper rows forms a deep
                    // heraldic V on the knight and broken diagonal on the scout.
                    if(j==1||j==11){r*=1.092f;side=Mathf.Abs(r);}
                    float slope=Thief?.119f*(1-r):Soldier?.10f*(1+r):.18f*(1-side);
                    float t=levels[row]+slope*Mathf.Min(1f,Mathf.Min(row*.50f,(down-row)*.195f));
                    float sweep=Soldier?-.058f-t*.041f:Thief?-.043f*t*t:.013f*t*t;
                    float fold=Mathf.Cos(r*11.4f+.5f*index+.44f*t);
                    float x=sweep+width*r*Mathf.Lerp(rear?.84f:.66f,1,t);
                    float hem=Thief?.083f*(r+.38f)*(r+.38f):Soldier?.07f*r:Cleric?.046f*side:.093f*side;
                    if(rear)hem+=Thief?.035f*Mathf.Abs(Mathf.Cos(r*7f)):Cleric?.027f*(1-side):.012f*fold;
                    float y=Mathf.Lerp(top,bottom+hem+.008f*fold,t);
                    float depth=rear?Mathf.Lerp(Dwarf?.157f:.139f,Soldier?.198f:.24f,t):Mathf.Lerp(.139f,.19f,Mathf.Sqrt(t));
                    float z=(rear?-1:1)*(depth+(rear?.015f:.012f*t)*fold-(rear?.038f:.017f)*r*r);
                    points[row,j]=P(x,y,z);
                    tones[row,j]=(.91f+.22f*fold+.12f*t)*(row==0?.74f:1);
                }
            }
            int Yarn(int row,int j)
            {
                if(j==0||j==across-1||row==down-1)return 1;
                if(!rear)return Cleric&&(j==2||j==9)?1:row==down-2?2:0;
                if(Cleric){
                    // Ivory stole, jade inner panels and a narrow gold crossband.
                    if(row==7)return 3;
                    if(j==2||j==9)return 1;
                    if(j==3||j==8)return 2;
                    return row==2&&j>=4&&j<8?1:0;
                }
                if(Thief)return row==2||row==7?3:row==3?1:row<2?2:0;
                if(Soldier)return row==2||row==5?2:row==3||row==6?1:0;
                if(row<2)return 2;
                if(row==2)return 1;
                if(row==3&&j>=5&&j<=6)return 3;
                if(row==7)return 2;
                return 0;
            }
            var indices=new int[down+1,across+1,5];
            int Stitch(int row,int j,int color)
            {
                int existing=indices[row,j,color];
                if(existing>0)return existing-1;
                var p=points[row,j];
                bool inner=color==4;
                int v=Vertex(p,inner?lining:yarn[color],tones[row,j]*(inner?.65f:1f),Back(p.y));
                indices[row,j,color]=v+1;
                return v;
            }
            for(int row=0;row<down;row++)for(int j=0;j<across;j++){
                for(int face=0;face<2;face++){
                    int c=face==0?Yarn(row,j):4;
                    int a=Stitch(row,j,c),b=Stitch(row,j+1,c);
                    int d=Stitch(row+1,j,c),e=Stitch(row+1,j+1,c);
                    if(rear==(face==0))Quad(a,b,e,d);
                    else Quad(a,d,e,b);
                }
            }
            // Sew broad motifs directly onto the folds. Each patch follows the
            // two original triangles, so a crest never bridges a valley in the cloth.
            if(!rear||Soldier)return;
            int row0=Thief?4:3;
            for(int row=row0;row<7;row++)for(int j=3;j<=8;j++){
                float u=Mathf.Abs(j-5.5f);
                bool vertical=u<1;
                bool wing=row==4&&u>1;
                if(!vertical&&!wing)continue;
                if(Thief&&(row==6||wing))continue;
                if(Cleric&&u>2)continue;
                var thread=Thief?Dye.Teal:Cleric?Dye.Jade:Dye.Gold;
                var a=points[row,j];
                var b=points[row,j+1];
                var c=points[row+1,j+1];
                var d=points[row+1,j];
                float inset=vertical?(row==4?.08f:row==5?.41f:.74f):.04f;
                float height=wing?.29f:0f;
                int StitchOn(float x,float y)
                {
                    var p=x>=y?a+(b-a)*x+(c-b)*y:a+(d-a)*y+(c-d)*x;
                    p.z-=.004f;
                    return Vertex(p,thread,.82f+.27f*(1-y),Back(p.y));
                }
                bool left=j<6;
                int first=StitchOn(left?inset:0,height);
                int second=StitchOn(left?1:1-inset,height);
                int third=StitchOn(left?1:1-inset,1-height);
                int fourth=StitchOn(left?inset:0,1-height);
                Quad(first,second,third,fourth);
            }
        }

        // Woven breast panel, seamed to the yoke and tucked beneath the belt.
        // Embroidery follows the same curved surface and the same spine weights.
        private void BreastPanel(float depth)
        {
            float width=Cleric?.063f:.079f;
            float center=depth+.043f;
            Vector3 Front(float x,float y,float relief=0)
            {
                float u=x/width;
                float v=(y-.63f)/.11f;
                return P(x,y,center-.034f*u*u-.012f*v*v+relief);
            }
            for(int j=-5;j<5;j++){
                var dye=j==-5||j==4?edge:j==-4||j==3?Cleric?Dye.Flax:Dye.Indigo:cloth;
                for(int i=0;i<6;i++){
                    float y=.526f+i*.036f;
                    for(int k=j;k<=j+1;k++){
                        float x=width*k/5f;
                        int a=Vertex(Front(x,y),dye,.85f+.20f*Mathf.Cos(k*2f)+.04f*i,Back(y));
                        if(i>0&&k!=j)Quad(a-3,a-2,a,a-1);
                    }
                }
            }
            // Long diamond rays on the Paladin. The Cleric wears a double
            // lozenge with a bright centre, matching the trim on the stole.
            void Inlay(float w,float h,float middle,float relief,Dye dye,int tips)
            {
                int hub=Vertex(Front(0,middle,relief+.005f),dye,1.27f,Back(middle));
                for(int i=0;i<tips*2;i++){
                    float angle=Mathf.PI*i/tips;
                    float reach=tips==4?(i%2==1?.707f:1f):(i%2==1?.32f:i%4==0?1:.76f);
                    float x=w*Mathf.Sin(angle)*reach;
                    float y=middle+h*Mathf.Cos(angle)*reach;
                    int a=Vertex(Front(x,y,relief),dye,i%2==0?1.1f:.82f,Back(y));
                    if(i>0)Triangle(hub,a,a-1);
                }
                Triangle(hub,hub+1,hub+tips*2);
            }
            if(Cleric||Paladin){
                float middle=Paladin?.601f:.623f;
                Inlay(width*.60f,.054f,middle,.007f,Dye.Gold,Paladin?8:4);
                Inlay(width*.39f,.040f,middle,.015f,Cleric?Dye.Jade:Dye.Indigo,4);
                Inlay(width*.135f,.027f,middle,.023f,Cleric?Dye.Gold:Dye.Bone,4);
            }
        }

        private void Baldric(int sign,float depth)
        {
            // A continuous leather facing follows the sternum. Use the torso's
            // weights through the join so the two halves cannot pull apart.
            Vector3 At(float t,float band)
            {
                float offset=Soldier?.064f:.019f;
                float x=.122f-.232f*t;
                return P(sign*(x+band),.744f-.205f*t-band,
                    depth+offset-(.049f+offset*.58f)*Mathf.Pow((x+band)/.15f,2));
            }
            for(int j=-1;j<=1;j++){
                for(int row=0;row<8;row++){
                    for(int k=0;k<2;k++){
                        float width=j==0?(k==0?-.013f:.013f):j<0?(k==0?-.018f:-.013f):(k==0?.013f:.018f);
                        var p=At(row/7f,width);
                        int a=Vertex(p,j==0?Dye.Leather:Dye.Tan,j==0?1.08f:.86f,Back(p.y));
                        if(row>0&&k!=0){
                            if(sign<0)Quad(a-3,a-2,a,a-1);
                            else Quad(a-3,a-1,a,a-2);
                        }
                    }
                }
            }
            for(int i=1;i<=4;i++){
                var p=At(i/5f,0);
                Oval(null,Deep?edge:Dye.Brass,p+Forward*.003f,.007f,.007f,.005f,1.12f,6);
            }
        }

        // A low, ridged face with a turned rim. The same cut is used on the
        // clasps and knee pieces. Keep each surface on a single atlas row.
        private void Facet(string joint,Vector3 center,Vector3 right,Vector3 up,float height,Dye body,Dye rim)
        {
            var outwards=Vector3.Cross(right,up).normalized;
            var link=Weight(joint);
            int origin=Vertex(center+outwards*height,body,1.17f,link);
            Vector3 Corner(int i)
            {
                // A pointed foot, clipped corners and a shallow peak.
                switch(i){
                    case 0:return up;
                    case 1:return up*.63f+right;
                    case 2:return right*.85f-up*.46f;
                    case 3:return -up;
                    case 4:return -right*.85f-up*.46f;
                    default:return -right+up*.63f;
                }
            }
            for(int i=0;i<6;i++){
                var a=Corner(i);
                var b=Corner((i+1)%6);
                float light=i==5?1.18f:i==0?.96f:i==1||i==4?.76f:.53f;
                Vector3 Point(Vector3 p,float r)=>center+p*r+outwards*(height*.44f);
                int x=Vertex(Point(a,.84f),body,light,link);
                int y=Vertex(Point(b,.84f),body,light,link);
                Triangle(origin,y,x);
                int f=Vertex(Point(a,.84f),rim,light,link);
                Vertex(Point(b,.84f),rim,light,link);
                Vertex(Point(b,1),rim,light*1.21f,link);
                Vertex(Point(a,1),rim,light*1.21f,link);
                Quad(f,f+1,f+2,f+3);
                int edgeStart=Vertex(Point(a,1),rim,.81f,link);
                Vertex(Point(b,1),rim,.81f,link);
                Vertex(center+b*.88f-outwards*height,rim,.36f,link);
                Vertex(center+a*.88f-outwards*height,rim,.36f,link);
                Quad(edgeStart,edgeStart+1,edgeStart+2,edgeStart+3);
            }
        }

        // Curved overlapping sections run out from the breast panel. Form each
        // edge in the surface itself to avoid floating pieces on a twisted spine.
        private void ChestBands(float width,float depth)
        {
            int count=Cleric?5:Paladin?4:3;
            float step=.158f/count;
            for(int sign=-1;sign<=1;sign+=2)for(int row=0;row<count;row++){
                float bottom=.548f+row*step;
                var metal=Cleric?(row%2==0?Dye.Steel:Dye.Slate):Soldier?Dye.Coal:Dye.Slate;
                var lip=Paladin&&row==0?Dye.Brass:Cleric?Dye.Silver:Dye.Steel;
                // Rail angles follow the ribs, rising under the arm. Only the
                // bright lower bevel should catch the light all the way across.
                Vector3 Rail(int j,float v,float relief)
                {
                    float t=j/8f;
                    float r=Mathf.Lerp(.32f,.90f,t);
                    float x=r*width*(.90f+.10f*row/count);
                    float y=bottom+step*v+.023f*t-.012f*(1-Mathf.Abs(2*t-1));
                    float bow=.013f+.009f*(1-Mathf.Abs(2*t-1));
                    float z=depth*Mathf.Sqrt(1-r*r)+bow+relief-(j==0?.009f:0);
                    return P(sign*x,y,z);
                }
                void Strip(Dye dye,float lo,float hi,float outLo,float outHi,float shadeLo,float shadeHi)
                {
                    for(int j=0;j<=8;j++){
                        Vector3 low=Rail(j,lo,outLo),high=Rail(j,hi,outHi);
                        float light=1-.28f*j/8f;
                        Vertex(low,dye,shadeLo*light,Back(low.y));
                        int a=Vertex(high,dye,shadeHi*light,Back(high.y));
                        if(j==0)continue;
                        if(sign>0)Quad(a-3,a-1,a,a-2);
                        else Quad(a-3,a-2,a,a-1);
                    }
                }
                Strip(Dye.Coal,0,.095f,-.004f,.008f,.48f,.73f);
                Strip(lip,.095f,.22f,.008f,.011f,.83f,1.21f);
                Strip(metal,.22f,1.28f,.011f,-.005f,1.05f,.52f);
            }
        }

        private void Shoulder(string joint,int sign,float scale)
        {
            bool guard=Paladin||Soldier&&sign<0||Deep&&(index%2==0)==(sign>0);
            float size=guard?.109f:Cleric?.091f:Thief?.074f:.086f;
            float length=guard?.242f:Thief?.224f:.232f;
            var baseDye=Deep?(guard?Dye.Walnut:cloth):Thief?Dye.Leather:Soldier?Dye.Coal:Cleric?Dye.Sea:Dye.Slate;
            var trim=Deep?Dye.Tan:Cleric?Dye.Brass:Paladin?Dye.Gold:Soldier?Dye.Brass:Dye.Walnut;
            var link=Weight(joint);
            // Each ring describes a cut edge around the arm. The high outer
            // ridge overhangs the next layer. Undersides hug the sleeve.
            Vector3 Rim(float distance,float radius,float point,int j)
            {
                float angle=j*Mathf.PI/6;
                float lift=Mathf.Cos(angle);
                float nose=Mathf.Max(0f,1f-.42f*Mathf.Abs(j));
                float r=radius*scale;
                float y=lift<0?lift*.66f:lift*(.96f+.14f*nose);
                float z=Mathf.Sin(angle)*(lift<0?.84f:1f);
                return P(sign*(distance+point*nose),.74f+r*y,r*z);
            }
            void Band(Dye dye,float from,float to,float r0,float r1,float p0,float p1,float l0,float l1)
            {
                for(int j=-6;j<=6;j++){
                    float tone=Mathf.Abs(j)<=2?1f:Mathf.Abs(j)==3?.81f:.57f;
                    Vertex(Rim(from,r0,p0,j),dye,tone*l0,link);
                    int a=Vertex(Rim(to,r1,p1,j),dye,tone*l1,link);
                    if(j==-6)continue;
                    if(sign>0)Quad(a-3,a-1,a,a-2);
                    else Quad(a-3,a-2,a,a-1);
                }
            }
            // Stepped remnant of the lining below the final overlapping fold.
            Band(cloth,.202f,.316f,.057f,.06f,0,0,.54f,.93f);
            Band(Deep?Dye.Leather:edge,.308f,.317f,.065f,.064f,0,0,1.03f,.73f);
            Band(cloth,.317f,.327f,.064f,.048f,0,0,.7f,.45f);
            int tiers=Thief?2:Deep?1+(index+1)%3:2;
            for(int i=0;i<tiers;i++){
                float start=length-.042f+i*.033f;
                float r=(.068f+.017f*(size/.109f))-.0065f*i;
                var face=Cleric?Dye.Bone:Thief||Deep?Dye.Walnut:i==0?baseDye:cloth;
                Band(face,start,start+.059f,r*.8f,r,.004f,.014f,.53f,.95f);
                Band(i==0?trim:edge,start+.059f,start+.065f,r,r*.98f,.014f,.014f,1.17f,.93f);
                Band(Dye.Shadow,start+.065f,start+.066f,r*.98f,r*.75f,.014f,.011f,.72f,.42f);
            }
            float crest=guard?.026f:.016f;
            Band(baseDye,.13f,.169f,.05f,size*.94f,0,-.012f,.57f,.94f);
            Band(guard?trim:edge,.169f,.176f,size*.94f,size,-.012f,-.012f,1.06f,1.26f);
            Band(baseDye,.176f,length-.014f,size,size*.967f,-.012f,crest,1.13f,.76f);
            Band(Cleric?cloth:guard?Dye.Steel:cloth,length-.014f,length-.008f,size*.967f,size,crest,crest,.83f,1.11f);
            Band(trim,length-.008f,length,size,size*.96f,crest,crest,1.09f,.93f);
            Band(Dye.Shadow,length,length+.002f,size*.96f,size*.69f,crest,crest-.003f,.68f,.43f);
            if(guard||Cleric||Thief){
                var fastener=P(sign*.205f,.74f+size*scale*1.018f,0);
                Facet(joint,fastener,P(.034f,0,0),P(0,0,-.041f),.016f,Deep?cloth:Cleric?Dye.Jade:Thief?Dye.Plum:cloth,trim);
            }
        }

        private void Torso()
        {
            float w=Dwarf?.213f:Thief?.154f:.167f;
            float d=Dwarf?.134f:.11f;
            var surface=Deep?cloth:Thief?Dye.Walnut:Cleric?Dye.Silver:Dye.Slate;
            var skirt=Paladin?Dye.Indigo:Cleric?Dye.Sea:Thief?Dye.Plum:Soldier?Dye.Coal:cloth;
            Loft(null,skirt,20,Row(.387f,w*1.02f,d,.002f,.59f),Row(.399f,w*1.035f,d*1.04f),
                Row(.49f,w*.88f,d),Row(.553f,w*.74f,d*.88f,0,.7f));
            Trim("Hips",Deep?Dye.Walnut:edge,.40f,w*1.04f,d*1.06f,.013f);
            Loft(null,surface,20,Row(.49f,w*.83f,d*.87f),Row(.56f,w*.76f,d*.87f,.002f,.58f),
                Row(.612f,w*.86f,d*.98f,.003f,.96f),Row(.68f,w,d,.004f,1.07f),
                Row(.729f,w*1.025f,d*.9f),Row(.764f,w*.81f,d*.69f),Row(.777f,w*.43f,d*.62f));
            Loft("Neck",skin,12,Row(.745f,.064f,.057f),Row(.835f,.054f,.056f));
            if(Paladin||Cleric||Thief)Drape(true,Thief?.175f:Cleric?.182f:.225f,Thief?.305f:Cleric?.175f:.209f,cloth,edge);
            if(Soldier)Drape(true,.14f,.445f,cloth,edge);
            if(Paladin||Cleric)Drape(false,Cleric?.134f:.103f,Cleric?.18f:.27f,cloth,edge);

            if(!Deep&&!Thief){
                ChestBands(w,d);
                BreastPanel(d);
            }
            if(Soldier||Thief||Deep){
                int sign=index%2==0?1:-1;
                var a=P(.145f*sign,.746f,.068f);var b=P(.013f*sign,.632f,d+.017f);
                var c=P(-.11f*sign,.532f,.092f);
                Baldric(sign,d);
                Strand("Chest",Dye.Leather,P(a.x,a.y,-a.z),P(b.x,b.y,-b.z),.023f,.02f);
                Strand("Spine",Dye.Leather,P(b.x,b.y,-b.z),P(c.x,c.y,-c.z),.02f,.022f);
            }
            // Padded shoulder yoke with a turned edge and raised cloth collar.
            var yoke=Soldier?Dye.Walnut:Deep?cloth:Paladin?Dye.Indigo:Cleric?Dye.Bone:Dye.Violet;
            Loft("Chest",yoke,20,Row(.691f,w*.955f,d+.030f,0,.73f),Row(.714f,w*1.015f,d+.038f),
                Row(.743f,w*.97f,d+.029f),Row(.767f,.111f,.095f,0,1.14f));
            Trim("Chest",edge,.703f,w*1.015f,d+.038f,.014f);
            // The raised neck folds have a heavier cut on alternate sentries.
            var collar=Deep?(index%2==0?Dye.Walnut:edge):Cleric?Dye.Jade:Thief?Dye.Plum:cloth;
            float rise=Deep?.778f+(index%3)*.008f:.79f;
            float collarWidth=w*(Deep?.69f+.047f*(index%3):Thief?.7f:.78f);
            Loft("Chest",collar,18,Row(.74f,w*.87f,.12f,0,.78f),
                Row(rise-.013f,collarWidth+.009f,.134f,-.007f,1.16f),
                Row(rise,collarWidth,.128f,-.005f),Row(.805f,.103f,.097f));
            Trim("Chest",Deep?cloth:Cleric?Dye.Gold:edge,rise-.004f,collarWidth+.006f,.132f,.013f,-.006f);
            if(Deep){
                // Tunic cut and binding differ by figure. These are sewn cloth
                // details on the existing costume, independent of the hand meshes.
                float cut=.417f+.016f*(index%3);
                var sash=index%2==0?Dye.Walnut:Dye.Shadow;
                Loft("Hips",sash,18,Row(cut,w*1.045f,d*1.082f,0,.75f),
                    Row(cut+.019f,w*1.035f,d*1.08f,0,.93f),Row(.493f,w*.96f,d*1.024f,0,.75f));
                Trim("Hips",edge,cut+.005f,w*1.052f,d*1.095f,.009f);
                float side=index%2==0?-1:1;
                Strand("Chest",Dye.Walnut,P(.155f*side,.75f,-.108f),P(.014f*side,.65f,-.167f),.027f,.019f);
                Facet("Chest",P(.086f*side,.704f,-.154f),P(-.031f,0,0),P(0,.041f,0),.012f,cloth,edge);
            }
            if(!Deep){
                Facet("Chest",P(-w*.56f,.724f,d+.023f),P(.031f,.004f,.009f),P(0,.037f,0),
                    .014f,Cleric||Thief?Dye.Jade:cloth,Paladin||Cleric?Dye.Gold:Dye.Brass);
            }
            float waist=w*.94f;
            // Offset the belt forward to cover the tucked front fabric without
            // enlarging it into the back of the cape.
            float shift=Paladin||Cleric||Soldier?.023f:.011f;
            float belt=.151f;
            Loft("Hips",Dye.Walnut,20,Row(.488f,waist,belt,shift,.72f),Row(.519f,waist*1.01f,belt+.002f,shift),
                Row(.548f,waist,belt,shift));
            Trim("Hips",Dye.Tan,.537f,waist+.002f,belt+.003f,.009f,shift);
            Trim("Hips",Dye.Leather,.493f,waist+.002f,belt+.003f,.008f,shift);
            Facet("Hips",P(0,.516f,belt+shift+.008f),P(.04f,0,0),P(0,.029f,0),.014f,
                Thief||Deep?Dye.Walnut:cloth,Deep?edge:Dye.Brass);
            for(int side=-1;side<=1;side+=2){
                float offset=waist*.42f;
                Strand("Hips",Dye.Leather,P(side*offset,.488f,belt*.895f+shift),P(side*offset,.546f,belt*.895f+shift),.01f,.009f,1,6);
            }
            if(!Deep){
                Oval("Hips",Dye.Leather,P(-waist,.478f,.039f),.047f,.055f,.05f);
                Oval("Hips",Dye.Tan,P(-waist,.502f,.057f),.048f,.022f,.04f);
                Oval("Hips",Dye.Brass,P(-waist,.50f,.096f),.01f,.012f,.005f);
            }
        }

        private void Limbs(int sign)
        {
            string suffix=sign<0?".L":".R";
            string arm="UpperArm"+suffix,fore="LowerArm"+suffix,hand="Hand"+suffix;
            string thigh="UpperLeg"+suffix,shin="LowerLeg"+suffix,boot="Foot"+suffix;
            float x=sign*.12f;
            float girth=Dwarf?1.13f:Thief?.88f:.92f;
            var sleeve=Deep?cloth:Thief?Dye.Walnut:Cleric?Dye.Silver:Dye.Steel;
            var binding=Deep?Dye.Leather:edge;
            Vector3 Arm(float v)=>P(v*sign,.74f,0);
            Vector3 Leg(float v)=>P(x,v,0);
            Strand(arm,sleeve,Arm(.167f),Arm(.387f),.054f*girth,.049f*girth,1,12);
            Shoulder(arm,sign,girth);
            Oval(fore,Deep?skin:Dye.Leather,Arm(.38f),.058f*girth,.061f*girth,.057f*girth);
            Strand(fore,Deep?skin:Dye.Leather,Arm(.375f),Arm(.553f),.058f*girth,.035f*girth,1,10);
            Strand(fore,Deep||Thief?Dye.Walnut:Dye.Slate,Arm(.428f),Arm(.514f),.058f*girth,.041f*girth,1,10);
            for(int i=0;i<2;i++){
                float r=(i==0?.061f:.047f)*girth;
                float at=.428f+i*.079f;
                Strand(fore,binding,Arm(at),Arm(at+.014f),r,r*.96f,1,10);
            }
            for(int j=0;j<3;j++){
                float at=.44f+j*.022f;
                float radius=(.058f-.005f*j)*girth;
                Strand(fore,Thief||Deep?Dye.Leather:Soldier?Dye.Coal:Dye.Slate,
                    Arm(at),Arm(at+.023f),radius,radius*.96f,.94f,8);
            }
            var glove=Deep?skin:Dye.Walnut;
            var stitch=Deep?skin:Paladin||Cleric?Dye.Steel:Dye.Tan;
            // Narrow leather palm behind four curled knuckles and the thumb.
            Oval(hand,glove,Arm(.557f),.042f,.030f,.034f);
            for(int i=0;i<4;i++){
                float u=.53f+.019f*i;
                float curl=i==3?.005f:0;
                var knuckle=P(u*sign,.725f+curl,.027f);
                Strand(hand,glove,P(u*sign,.754f,.017f),knuckle,.012f,.013f,1,6);
                Strand(hand,Deep?skin:Dye.Leather,knuckle,P(u*sign,.708f+curl,-.018f),.012f,.009f,1,6);
                Oval(hand,stitch,knuckle+Forward*.008f,.0085f,.010f,.006f,1.04f,5);
            }
            if(!Deep)Facet(hand,Arm(.56f)+Up*.028f,P(.032f,0,0),P(0,0,-.024f),.009f,
                Thief?Dye.Leather:Dye.Slate,Thief?Dye.Walnut:Dye.Steel);
            Strand(hand,glove,Arm(.536f)+P(0,.018f,.019f),Arm(.569f)+P(0,.005f,.036f),.016f,.011f);
            Strand(fore,Deep?Dye.Walnut:Dye.Leather,Arm(.517f),Arm(.542f),.043f*girth,.046f*girth,1,10);
            Strand(fore,binding,Arm(.533f),Arm(.541f),.048f*girth,.047f*girth,1,10);
            var trousers=Deep?Dye.Walnut:Thief?Dye.Shadow:Dye.Coal;
            Strand(thigh,trousers,Leg(.522f),Leg(.292f),.086f*girth,.063f*girth,1,12);
            Oval(shin,trousers,Leg(.292f),.064f*girth,.074f,.071f*girth);
            var leather=Deep?Dye.Walnut:Dye.Leather;
            Strand(shin,leather,Leg(.065f),Leg(.282f),.046f*girth,.063f*girth,1,11);
            Strand(shin,Dye.Walnut,Leg(.207f),Leg(.259f),.063f*girth,.069f*girth,1,12);
            Strand(shin,Deep?Dye.Leather:binding,Leg(.24f),Leg(.252f),.068f*girth,.071f*girth);
            // Link a tapered shin panel to the original lower-leg joint.
            // The outer leather seam wraps behind the leg at the ankle.
            var facing=Paladin?Dye.Slate:Cleric?Dye.Sea:Soldier?Dye.Coal:Dye.Walnut;
            var piping=Paladin?Dye.Brass:Cleric?Dye.Flax:Soldier?Dye.Russet:Dye.Leather;
            for(int j=-4;j<4;j++){
                for(int i=0;i<=3;i++)for(int k=j;k<=j+1;k++){
                    float u=k/4f,t=i/3f;
                    float y=.124f+t*.119f+.012f*Mathf.Abs(u)*(1-t);
                    float r=girth*Mathf.Lerp(.059f,.076f,t);
                    var p=P(x+r*u*.86f,y,r*(1.102f-.57f*u*u));
                    int a=Vertex(p,j==-4||j==3?piping:facing,
                        .98f-.24f*Mathf.Abs(u)+.1f*t,Weight(shin));
                    if(k!=j&&i!=0)Quad(a-3,a-2,a,a-1);
                }
            }
            Facet(shin,P(x,.283f,.069f*girth),P(.056f*girth,0,0),P(0,.06f,0),
                .018f,Deep||Thief?Dye.Leather:Dye.Slate,Deep||Thief?Dye.Walnut:Dye.Steel);
            float width=.057f*girth;
            var welt=Deep?Dye.Walnut:Dye.Tan;
            var toe=Paladin||Soldier?Dye.Slate:Dye.Walnut;
            // A raised toe and stitched welt replace the continuous soft oval.
            Section Sole(float y,float z,float breadth,float depth,float light)
                =>new Section(P(x,y,z),width*breadth,depth,light);
            Loft(boot,Dye.Shadow,14,Sole(.003f,.056f,1.03f,.106f,.64f),Sole(.019f,.056f,1.10f,.114f,.84f));
            Loft(boot,welt,14,Sole(.017f,.056f,1.11f,.115f,.75f),Sole(.026f,.056f,1.11f,.115f,1.1f));
            Loft(boot,leather,14,Sole(.025f,.054f,1.06f,.109f,.77f),
                Sole(.05f,.044f,1.015f,.095f,1.04f),Sole(.076f,.016f,.95f,.068f,1.1f),
                Sole(.111f,0,.90f,.051f,.88f));
            Loft(boot,toe,12,Sole(.026f,.113f,.972f,.056f,.64f),Sole(.045f,.112f,.94f,.055f,1.05f),
                Sole(.059f,.106f,.715f,.036f,1.19f),Sole(.063f,.099f,.49f,.019f,.98f));
            Strand(shin,Dye.Walnut,Leg(.091f),Leg(.123f),width*1.06f,width*1.03f,1,12);
            Strand(shin,welt,Leg(.11f),Leg(.118f),width*1.085f,width*1.07f,1,12);
            Oval(shin,Deep?Dye.Tan:Dye.Brass,P(x+sign*width*.58f,.109f,width*.83f),.014f,.013f,.008f,1.16f,6);
        }
    }
}
#endif
