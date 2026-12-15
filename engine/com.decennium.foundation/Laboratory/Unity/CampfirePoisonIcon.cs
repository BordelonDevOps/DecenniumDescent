#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using UnityEngine;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    internal sealed class CampfirePoisonIcon : VisualElement
    {
        private readonly string recipeId;

        public CampfirePoisonIcon(string recipeId)
        {
            this.recipeId=recipeId;
            pickingMode=PickingMode.Ignore;
            generateVisualContent+=Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            var bounds=contentRect;
            if(bounds.width<1||bounds.height<1)return;
            float scale=Mathf.Min(bounds.width/48f,bounds.height/52f);
            var origin=bounds.center-new Vector2(24,26)*scale;
            var p=context.painter2D;
            p.lineCap=LineCap.Round;
            p.lineJoin=LineJoin.Round;
            Vector2 Point(float x,float y)=>origin+new Vector2(x,y)*scale;
            void Start(float x,float y){p.BeginPath();p.MoveTo(Point(x,y));}
            void Line(float x,float y)=>p.LineTo(Point(x,y));
            void Bend(float x,float y,float endX,float endY)=>p.QuadraticCurveTo(Point(x,y),Point(endX,endY));
            void Stroke(Color color,float width=1.6f)
            {
                p.strokeColor=color;p.lineWidth=Mathf.Max(1,width*scale);p.Stroke();
            }
            void Solid(Color color){p.ClosePath();p.fillColor=color;p.Fill();}
            void Shade(Color light,Color dark,float top,float bottom)
            {
                p.ClosePath();
                p.fillGradient=FillGradient.MakeLinearGradient(light,dark,Point(21,top),Point(27,bottom),AddressMode.Clamp);
                p.Fill();
            }

            Color rim=new Color32(168,201,202,255);
            Color glint=new Color32(241,255,247,255);
            Color brass=new Color32(239,191,106,255);
            Color gold=new Color32(255,232,174,255);
            Color bronze=new Color32(120,69,34,255);
            Color ink=new Color32(9,23,29,255);
            void Glass()
            {
                Shade(new Color32(86,121,129,229),ink,12,28);
                Stroke(rim);
            }

            switch(recipeId){
                case "poison.bloodleech":
                    Start(18,10);Line(18,16);Bend(6,21,6,32);Bend(6,49,24,49);
                    Bend(42,49,42,32);Bend(42,21,30,16);Line(30,10);Glass();
                    Start(10,26);Bend(17,23,24,26);Bend(31,29,38,25);
                    Bend(44,46,24,46);Bend(4,46,10,26);
                    Shade(new Color32(254,50,85,255),new Color32(112,4,40,255),25,46);
                    Start(24,24);Bend(26,29,30,34);Bend(33,42,24,43);
                    Bend(15,42,18,34);Bend(22,29,24,24);Solid(new Color32(255,222,204,255));
                    Start(21,36);Bend(20,39,24,40);Stroke(new Color32(202,25,63,255),2);
                    Start(15,22);Bend(10,26,10,32);Stroke(glint,2.5f);
                    Start(37,36);Bend(36,42,30,44);Stroke(new Color32(255,120,137,255));
                    break;
                case "poison.crippler":
                    Start(18,10);Line(18,17);Line(5,27);Line(8,43);Line(14,48);
                    Line(34,48);Line(40,43);Line(43,27);Line(30,17);Line(30,10);Glass();
                    Start(9,28);Line(21,25);Line(31,27);Line(39,25.8f);Line(37,41);
                    Line(32,45);Line(16,45);Line(11,41);
                    Shade(new Color32(255,190,46,255),new Color32(174,57,8,255),26,45);
                    Start(10,30);Line(16,34);Line(19,45);Line(13,41);Solid(new Color32(255,221,99,191));
                    Start(38,30);Line(32,35);Line(29,45);Line(36,40);Solid(new Color32(121,42,8,165));
                    Start(24,23);Line(32,23);Line(25,32);Line(32,32);Line(18,46);
                    Line(23,36);Line(16,36);Solid(new Color32(75,28,13,255));
                    Start(19,34);Line(25,26);Line(23,31);Solid(gold);
                    Start(10,27);Line(17,21);Stroke(glint,2.5f);
                    Start(6,36);Line(8,43);Line(15,48);Line(19,48);Stroke(brass,2);
                    Start(42,36);Line(40,43);Line(33,48);Line(29,48);Stroke(brass,2);
                    break;
                case "poison.venombite":
                    Start(18,10);Line(18,15);Line(6,21);Bend(7,39,24,50);
                    Bend(41,39,42,21);Line(30,15);Line(30,10);Glass();
                    Start(10,24);Bend(17,27,24,24);Bend(32,21,38,24);
                    Bend(36,37,24,46);Bend(12,37,10,24);
                    Shade(new Color32(159,255,81,255),new Color32(0,144,99,255),24,46);
                    Start(13,26);Line(24,29);Line(35,26);Bend(33,36,24,43);
                    Bend(15,36,13,26);Solid(new Color32(5,63,55,255));
                    for(int side=-1;side<=1;side+=2){
                        Start(24+side*8,26);Line(24+side*2,28);
                        Bend(24+side*5,31,24+side*2,38);Bend(24+side*8,33,24+side*8,26);Solid(glint);
                    }
                    Start(10,22);Line(17,18);Stroke(glint,2.5f);
                    Start(16,43);Line(24,50);Line(32,43);Stroke(brass,2);
                    break;
                default:return;
            }

            Start(17,3);Line(21,1);Line(30,2);Line(29,9);Line(19,9);
            Shade(brass,bronze,2,8);
            Start(17,3);Line(21,1);Line(29,2);Stroke(gold);
            Start(16,8);Line(32,8);Line(32,12);Line(24,17);Line(16,12);Shade(brass,bronze,8,14);
            Start(16,8);Line(32,8);Stroke(gold,2);
            Start(16,12);Line(24,17);Line(32,12);Stroke(brass);
            Start(24,8);Line(27,11);Line(24,14);Line(21,11);Solid(ink);
            Start(20,16);Line(20,18);Stroke(glint,2);
        }
    }
}
#endif
