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
            float top=rear?.754f:.507f;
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
                    float hem=Thief?.091f*(r+.38f)*(r+.38f):Soldier?.076f*r:Cleric?.046f*side:.093f*side;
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
                if(Thief)return row==2||row==7?3:row==3?1:0;
                if(Soldier)return row==2||row==7?2:row==3?1:0;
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
            if(Soldier)Drape(true,.128f,.512f,cloth,edge);
            if(Paladin||Cleric)Drape(false,Cleric?.134f:.103f,Cleric?.18f:.27f,cloth,edge);

            if(!Deep&&!Thief){
                // Staggered mail links on the two dwarves, longer overlapping
                // scales on the Cleric. Leave the central woven panel clear.
                for(int row=0;row<4;row++){
                    float y=.577f+row*.041f;
                    for(int sign=-1;sign<=1;sign+=2)for(int j=0;j<3;j++){
                        float x=(.46f+j*.167f+.036f*(row%2))*w;
                        float z=d*Mathf.Sqrt(1-x*x/(w*w))+.004f;
                        var color=(row+j)%2==0?Dye.Steel:Dye.Silver;
                        Loft(row<2?"Spine":"Chest",color,6,
                            new Section(P(x*sign,y-.024f,z),.009f,.006f,.73f),
                            new Section(P(x*sign,y-.01f,z+.006f),.023f,.014f,1.15f),
                            new Section(P(x*sign,y+.022f,z),.022f,.008f,.76f));
                    }
                }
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
                // Asymmetric over-stitching reads across the back when the camp turns.
                float side=index%2==0?-1:1;
                Strand("Chest",Dye.Walnut,P(.155f*side,.75f,-.108f),P(.014f*side,.65f,-.167f),.027f,.019f);
                Oval("Chest",edge,P(.086f*side,.704f,-.143f),.028f,.029f,.014f,1.17f,7);
                Oval("Chest",Dye.Leather,P(.086f*side,.704f,-.155f),.013f,.015f,.006f,.91f,6);
            }
            if(!Deep){
                Oval("Chest",Dye.Gold,P(-w*.56f,.724f,d+.018f),.03f,.033f,.012f);
                Oval("Chest",Thief?Dye.Jade:cloth,P(-w*.56f,.724f,d+.029f),.018f,.022f,.007f);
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
            Oval("Hips",Deep?Dye.Brass:Dye.Gold,P(0,.516f,belt+shift+.01f),.032f,.029f,.011f);
            Oval("Hips",Dye.Walnut,P(0,.516f,belt+shift+.019f),.016f,.015f,.005f);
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
            // One fitted sleeve per arm. The rolled lip and lower seam stay in
            // this arm's bind space, clear of the independently animated forearm.
            var axis=Vector3.right*sign;
            bool high=Paladin||Soldier&&sign<0||Deep&&(index%2==0)==(sign>0);
            var panel=Paladin?Dye.Steel:Cleric?Dye.Bone:Soldier?Dye.Coal:Thief?Dye.Leather:cloth;
            // Independent dye strips meet at identical curves, hiding the caps
            // of the underlayer and preserving the silhouette as the arm bends.
            float cap=high?.104f:Cleric?.088f:Thief?.080f:.09f;
            float cuff=high?.278f:Thief?.254f:.266f;
            Section Seam(float at,float r,float light)
                =>new Section(Arm(at),r*girth,r*girth*(Thief?.97f:1.05f),light);
            Loft(arm,panel,14,axis,Seam(.135f,.061f,.63f),Seam(.178f,cap*.95f,1),
                Seam(.215f,cap,1.19f),Seam(cuff-.019f,cap*.917f,.95f),Seam(cuff-.015f,cap*.89f,.70f));
            Loft(arm,Deep?edge:binding,14,axis,Seam(cuff-.018f,cap*.927f,.84f),
                Seam(cuff-.012f,cap*.945f,1.21f),Seam(cuff-.005f,cap*.924f,1));
            Loft(arm,Thief?Dye.Plum:cloth,14,axis,Seam(cuff-.009f,.071f,.61f),
                Seam(cuff+.012f,.074f,1.08f),Seam(.31f,.064f,.81f));
            Strand(arm,binding,Arm(.302f),Arm(.316f),.069f*girth,.065f*girth,1,14);
            if(high||Cleric){
                for(int j=-1;j<=1;j++){
                    float radius=(j==0?.015f:.01f)*girth;
                    Oval(arm,Deep?Dye.Walnut:Cleric?Dye.Jade:Dye.Gold,
                        Arm(.211f)+P(0,cap*girth*(j==0?.972f:.876f),j*cap*girth*.42f),
                        radius,radius*.61f,radius,1.12f,5);
                }
            }
            Oval(fore,Deep?skin:Dye.Leather,Arm(.38f),.058f*girth,.061f*girth,.057f*girth);
            Strand(fore,Deep?skin:Dye.Leather,Arm(.375f),Arm(.553f),.058f*girth,.035f*girth,1,10);
            Strand(fore,Deep||Thief?Dye.Walnut:Dye.Slate,Arm(.428f),Arm(.514f),.058f*girth,.041f*girth,1,10);
            for(int i=0;i<2;i++){
                float r=(i==0?.061f:.047f)*girth;
                float at=.428f+i*.079f;
                Strand(fore,binding,Arm(at),Arm(at+.014f),r,r*.96f,1,10);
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
            Oval(shin,Deep?leather:sleeve,P(x,.285f,.055f*girth),.05f*girth,.052f,.025f);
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
