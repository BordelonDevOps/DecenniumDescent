#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using UnityEngine;

namespace Decennium.Foundation.Laboratory
{
    internal sealed partial class CampfireFigure
    {
        // A pleated, bound panel. Its lining is separately wound, so the folds
        // stay visible during long strides without using a two-sided shader.
        private void Drape(bool rear,float width,float bottom,Dye center,Dye binding)
        {
            const int columns=15;
            int side=rear?-1:1;
            for(int face=0;face<2;face++){
                int start=vertices.Count;
                for(int row=0;row<7;row++){
                    float t=row/6f;
                    for(int j=0;j<columns;j++){
                        float r=(j-7)/7f;
                        float fold=Mathf.Cos(r*13f+index);
                        float x=width*r*Mathf.Lerp(.71f,1,t);
                        float depth=rear?Mathf.Lerp(.122f,.234f,t):Mathf.Lerp(.142f,.175f,t);
                        float z=side*(depth+.013f*fold-.018f*r*r-.002f*face);
                        float y=Mathf.Lerp(rear?.751f:.535f,bottom+.072f*Mathf.Abs(r)+fold*.009f,t);
                        var dye=j==0||j==14||row==6?binding:center;
                        float light=(.86f+.24f*fold+.14f*t)*(face==0?1:.56f);
                        int a=Vertex(P(x,y,z),dye,light,Back(y));
                        if(j==0||row==0)continue;
                        if(rear==(face==0))Quad(a-columns-1,a-columns,a,a-1);
                        else Quad(a-columns-1,a-1,a,a-columns);
                    }
                }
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
            if(Paladin||Cleric||Thief)Drape(true,Thief?.204f:.21f,Thief?.30f:Cleric?.19f:.23f,cloth,edge);
            if(Paladin||Cleric)Drape(false,Cleric?.134f:.103f,Cleric?.18f:.27f,cloth,edge);

            if(!Deep&&!Thief){
                // Staggered mail links on the two dwarves, longer overlapping
                // scales on the Cleric. Leave the central woven panel clear.
                for(int row=0;row<5;row++){
                    float y=.585f+row*.0325f;
                    for(int sign=-1;sign<=1;sign+=2)for(int j=0;j<3;j++){
                        float x=(.40f+j*.19f+.067f*(row%2))*w;
                        float z=d*Mathf.Sqrt(1-x*x/(w*w))+.004f;
                        var color=(row+j)%2==0?Dye.Steel:Dye.Silver;
                        Oval(row<2?"Spine":"Chest",color,P(x*sign,y,z),.019f,Cleric?.029f:.016f,.012f,.98f,6);
                    }
                }
                Loft(null,cloth,10,Row(.505f,.068f,.014f,d*.9f),Row(.653f,.078f,.018f,d),
                    Row(.731f,.061f,.016f,d*.9f));
                for(int i=-1;i<=1;i+=2)Strand("Chest",edge,P(i*.059f,.568f,d),P(i*.072f,.716f,d),.007f,.006f);
            }
            if(Soldier||Thief||Deep){
                int sign=index%2==0?1:-1;
                var a=P(.145f*sign,.746f,.068f);var b=P(.013f*sign,.632f,d+.017f);
                var c=P(-.11f*sign,.532f,.092f);
                Strand("Chest",Dye.Leather,a,b,.023f,.021f);
                Strand("Spine",Dye.Leather,b,c,.021f,.022f);
                for(int j=1;j<5;j++)Oval("Chest",Deep?edge:Dye.Brass,Vector3.Lerp(a,b,j/5f)+Forward*.021f,.008f,.008f,.004f,1,6);
                Strand("Chest",Dye.Leather,P(a.x,a.y,-a.z),P(b.x,b.y,-b.z),.023f,.02f);
                Strand("Spine",Dye.Leather,P(b.x,b.y,-b.z),P(c.x,c.y,-c.z),.02f,.022f);
            }
            // Padded shoulder yoke with a turned edge and raised cloth collar.
            var yoke=Soldier?Dye.Walnut:Deep?cloth:Paladin?Dye.Indigo:Cleric?Dye.Bone:Dye.Violet;
            Loft("Chest",yoke,20,Row(.693f,w*1.01f,d*1.03f,0,.7f),Row(.732f,w*1.14f,d*1.09f),
                Row(.773f,w*.99f,d*.94f),Row(.794f,.094f,.083f,0,1.22f));
            Trim("Chest",edge,.712f,w*1.09f,d*1.085f,.015f);
            var collar=Deep?Dye.Walnut:Cleric?Dye.Jade:Thief?Dye.Plum:cloth;
            Loft("Chest",collar,18,Row(.747f,w*.88f,.122f),Row(.79f,w*.74f,.12f),Row(.825f,.102f,.094f));
            Trim("Chest",Deep?cloth:edge,.79f,w*.754f,.122f,.012f);
            if(!Deep){
                Oval("Chest",Dye.Gold,P(-w*.62f,.742f,.132f),.03f,.033f,.012f);
                Oval("Chest",Thief?Dye.Jade:cloth,P(-w*.62f,.742f,.143f),.018f,.022f,.007f);
            }
            float waist=w*.91f;
            Loft("Hips",Dye.Walnut,20,Row(.49f,waist,.131f,0,.68f),Row(.514f,waist*1.01f,.133f),
                Row(.546f,waist,.128f));
            Trim("Hips",Dye.Tan,.535f,waist+.001f,.132f,.009f);
            Oval("Hips",Deep?Dye.Brass:Dye.Gold,P(0,.515f,.135f),.032f,.029f,.011f);
            Oval("Hips",Dye.Walnut,P(0,.515f,.144f),.016f,.015f,.005f);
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
            Strand(arm,sleeve,Arm(.167f),Arm(.387f),.076f*girth,.049f*girth,1,12);
            Oval(arm,sleeve,Arm(.206f),.081f*girth,.079f*girth,.084f*girth);
            Strand(arm,Thief?Dye.Plum:cloth,Arm(.185f),Arm(.284f),.085f*girth,.069f*girth,1,12);
            Strand(arm,binding,Arm(.27f),Arm(.288f),.077f*girth,.071f*girth,1,12);
            Strand(arm,sleeve,Arm(.305f),Arm(.34f),.068f*girth,.065f*girth,1,12);
            if(!Deep){
                for(int j=-1;j<2;j++)
                    Oval(arm,Dye.Brass,Arm(.249f)+P(0,.074f*girth-Mathf.Abs(j)*.009f,j*.035f),.009f,.01f,.009f,1,6);
            }
            Oval(fore,Deep?skin:Dye.Leather,Arm(.38f),.058f*girth,.061f*girth,.057f*girth);
            Strand(fore,Deep?skin:Dye.Leather,Arm(.375f),Arm(.553f),.058f*girth,.035f*girth,1,10);
            Strand(fore,Deep||Thief?Dye.Walnut:Dye.Slate,Arm(.428f),Arm(.514f),.058f*girth,.041f*girth,1,10);
            for(int i=0;i<2;i++){
                float r=(i==0?.061f:.047f)*girth;
                float at=.428f+i*.079f;
                Strand(fore,binding,Arm(at),Arm(at+.014f),r,r*.96f,1,10);
            }
            Oval(hand,Deep?skin:Dye.Leather,Arm(.56f),.048f,.034f,.039f);
            for(int i=0;i<4;i++){
                float u=.54f+.014f*i;
                Strand(hand,Deep?skin:Dye.Tan,P(u*sign,.731f,.024f),P(u*sign,.715f,-.019f),.009f,.008f,1,5);
            }
            Oval(hand,Deep?skin:Dye.Leather,Arm(.555f)+P(0,.013f,.031f),.028f,.018f,.012f);
            var trousers=Deep?Dye.Walnut:Thief?Dye.Shadow:Dye.Coal;
            Strand(thigh,trousers,Leg(.522f),Leg(.292f),.086f*girth,.063f*girth,1,12);
            Oval(shin,trousers,Leg(.292f),.064f*girth,.074f,.071f*girth);
            var leather=Deep?Dye.Walnut:Dye.Leather;
            Strand(shin,leather,Leg(.065f),Leg(.282f),.046f*girth,.063f*girth,1,11);
            Strand(shin,Dye.Walnut,Leg(.207f),Leg(.259f),.063f*girth,.069f*girth,1,12);
            Strand(shin,Deep?Dye.Leather:binding,Leg(.24f),Leg(.252f),.068f*girth,.071f*girth);
            Oval(shin,Deep?leather:sleeve,P(x,.285f,.055f*girth),.05f*girth,.052f,.025f);
            float width=.057f*girth;
            Loft(boot,Dye.Shadow,12,new Section(P(x,.004f,.058f),width,.103f,.7f),
                new Section(P(x,.021f,.058f),width*1.07f,.11f,1.2f));
            Loft(boot,leather,12,new Section(P(x,.02f,.058f),width*1.06f,.108f,.77f),
                new Section(P(x,.054f,.062f),width,.104f,1),new Section(P(x,.074f,.04f),width,.082f,1.2f),
                new Section(P(x,.098f,0),width*.91f,.049f,.94f));
            Strand(boot,Dye.Tan,Leg(.092f),Leg(.105f),width*1.02f,width*.96f);
        }
    }
}
#endif
