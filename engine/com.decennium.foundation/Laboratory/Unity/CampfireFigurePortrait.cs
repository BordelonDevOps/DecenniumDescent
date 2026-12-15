#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using UnityEngine;

namespace Decennium.Foundation.Laboratory
{
    internal sealed partial class CampfireFigure
    {
        private const string Head="Head";
        private void Portrait()
        {
            float w=Dwarf?.102f:Thief?.106f:.077f;
            Loft(Head,skin,16,Row(.789f,w*.45f,.048f,.031f,.62f),Row(.816f,w*.77f,.071f,.018f),
                Row(.858f,w,.086f,.009f,1.04f),Row(.896f,w,.083f,.002f,.94f),
                Row(.932f,w*.967f,.089f),Row(.975f,w*.81f,.079f),Row(.993f,w*.43f,.046f));
            // Model the brow, sockets, cheek planes, nose, lips and the jaw
            // separately to keep the face legible under a high camera.
            Oval(Head,skin,P(0,.871f,.094f),Dwarf?.021f:.014f,.038f,.018f,1.04f);
            Oval(Head,skin,P(0,.858f,Thief?.117f:.109f),Thief?.017f:Dwarf?.027f:.013f,.015f,.017f,1.15f);
            Oval(Head,Dye.Walnut,P(0,.831f,.094f),.031f,.005f,.005f);
            if(!Dwarf)Oval(Head,Cleric?Dye.Rose:skin,P(0,.824f,.092f),.022f,.005f,.005f);
            for(int sign=-1;sign<=1;sign+=2){
                float eye=w*.415f*sign;
                Oval(Head,skin,P(.58f*w*sign,.861f,.068f),w*.316f,.022f,.019f,1.01f);
                Oval(Head,Dye.Shadow,P(eye,.892f,.079f),.023f,.011f,.009f);
                Oval(Head,Thief?Dye.Honey:Dye.Flax,P(eye,.891f,.086f),.014f,.006f,.004f,1.2f);
                Oval(Head,Dye.Ink,P(eye,.892f,.089f),.006f,.007f,.004f,1,6);
                Strand(Head,hair,P(sign*.012f,.902f,.093f),P(w*.78f*sign,.918f,.061f),Dwarf?.014f:.009f,.005f);
                if(Thief){
                    Strand(Head,skin,P(.088f*sign,.872f,.019f),P(.19f*sign,.958f,-.025f),.04f,.002f);
                    Strand(Head,Dye.Moss,P(.111f*sign,.879f,.047f),P(.176f*sign,.945f,-.008f),.018f,.001f);
                    Oval(Head,Dye.Gold,P(sign*.141f,.895f,.019f),.01f,.016f,.008f);
                }else Oval(Head,skin,P(sign*w,.873f,.001f),.017f,.031f,.017f);
            }
            if(index!=7){
                Oval(Head,hair,P(0,.946f,-.018f),w*1.104f,.07f,.099f);
                Oval(Head,hair,P(0,.883f,-.054f),w*1.046f,.095f,.058f);
                // Swept locks read from the back as well as the front.
                for(int j=-4;j<=4;j++){
                    float x=j*w*.206f;
                    float h=.995f-.037f*Mathf.Abs(j/4f);
                    float lean=index%2==0?.018f:-.018f;
                    var c=P(x,h+.005f,0);
                    Strand(Head,hair,c,P(x+lean,.947f+.011f*Mathf.Sin(j*1.6f),.074f-.0017f*j*j),.024f,.007f,1.1f+.165f*(j%2));
                    Strand(Head,hair,c,P(x-lean,.846f+.012f*Mathf.Sin(j),-.103f+.0014f*j*j),.026f,.007f,1.11f-.135f*(j%2));
                }
            }
            if(Dwarf)Beard(w);
            if(Thief)Hood();
            if(Cleric){
                Oval(Head,hair,P(0,.970f,-.101f),.063f,.063f,.062f);
                Strand(Head,Dye.Brass,P(0,.945f,-.095f),P(0,.95f,-.121f),.054f,.049f);
                for(int i=0;i<7;i++){
                    float r=.027f-.0015f*i;
                    Oval(Head,hair,P(.009f*(i%2),.933f-.027f*i,-.128f),r,.023f,r,1.13f+i%2*.22f);
                }
                Oval(Head,Dye.Gold,P(0,.767f,-.13f),.017f,.011f,.017f);
                Trim(Head,Dye.Gold,.939f,.092f,.103f,.012f,-.005f);
                Oval(Head,Dye.Jade,P(0,.931f,.096f),.017f,.022f,.008f);
            }
            if(index==4||index==9||Soldier){
                // A wrap of dyed fabric, no unowned helmets or armor.
                var color=Soldier?Dye.Wine:edge;
                Trim(Head,color,.941f,.118f,.113f,.038f,-.012f);
                Trim(Head,Soldier?Dye.Copper:cloth,.926f,.118f,.11f,.008f,-.01f);
                var knot=P(.072f,.932f,-.095f);
                Strand(Head,color,knot,P(.088f,.779f,-.153f),.023f,.01f);
                Strand(Head,color,knot,P(.115f,.833f,-.119f),.016f,.009f);
            }
            if(index==6||Paladin){
                var p=P(0,1.007f,-.043f);
                Oval(Head,hair,p,.054f,.048f,.051f);
                Trim(Head,Paladin?Dye.Gold:Dye.Leather,.997f,.05f,.051f,.013f,-.042f);
            }
        }

        private void Beard(float width)
        {
            float bottom=Paladin?.65f:Soldier?.697f:.64f+.026f*((index+2)%4);
            Loft(Head,hair,12,Row(bottom,.029f,.025f,.162f,.64f),Row(.742f,.091f,.046f,.119f,.92f),
                Row(.807f,.099f,.069f,.064f),Row(.835f,.084f,.052f,.053f));
            for(int j=-4;j<=4;j++){
                float side=j/4f;
                var a=P(side*.081f,.837f,.123f-side*side*.06f);
                var b=P(side*.087f,.763f,.161f-.026f*side*side);
                var c=P(side*(Soldier?.077f:.054f),bottom+.051f*side*side+.008f*(j%2),.185f-.025f*side*side);
                float tone=1.01f+.145f*Mathf.Sin(j*1.87f+index);
                Strand(Head,hair,a,b,.026f,.021f,tone);
                Strand(Head,hair,b,c,.022f,.004f,tone*1.12f);
                if((Paladin||index==5||index==8)&&Mathf.Abs(j)==2)
                    Strand(Head,Paladin?Dye.Gold:Dye.Tan,Vector3.Lerp(b,c,.52f),Vector3.Lerp(b,c,.71f),.019f,.017f);
            }
            for(int sign=-1;sign<=1;sign+=2){
                Strand(Head,hair,P(.011f*sign,.847f,.118f),P(.088f*sign,.811f,.115f),.02f,.008f,1.39f);
                Strand(Head,hair,P(.092f*sign,.908f,.038f),P(.077f*sign,.793f,.095f),.02f,.028f);
            }
        }

        private void Hood()
        {
            // Open front with a separate turned lip. A closed sphere would
            // obscure the face when the camera approaches from below the brow.
            int first=vertices.Count;
            const int count=17;
            for(int k=0;k<5;k++)for(int j=0;j<count;j++){
                float u=(j-8)/8f;
                float a=u*(2.24f+.21f*k);
                float r=k==0?.134f:k==1?.129f:k==2?.135f:k==3?.107f:.008f;
                var p=P(Mathf.Sin(a)*r,.778f+.071f*k+.017f*u*u,-.004f-r*Mathf.Cos(a));
                int v=Vertex(p,j==0||j==count-1?Dye.Teal:Dye.Plum,1+.15f*Mathf.Cos(a*7),Weight(Head));
                if(k>0&&j>0)Quad(v-count-1,v-1,v,v-count);
            }
            for(int end=0;end<2;end++)for(int k=0;k<4;k++){
                int i=first+k*count+end*(count-1);
                Vector3 a=toSkin.inverse.MultiplyPoint3x4(vertices[i]),b=toSkin.inverse.MultiplyPoint3x4(vertices[i+count]);
                Strand(Head,Dye.Violet,a,b,.013f,.013f);
            }
        }
    }
}
#endif
