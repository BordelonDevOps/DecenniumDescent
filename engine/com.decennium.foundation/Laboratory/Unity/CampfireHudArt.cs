#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Original presentation textures; grants no equipment or ability access.</summary>
    public static class CampfireHudArt
    {
        private static readonly Dictionary<string,Texture2D> portraits=new Dictionary<string,Texture2D>();
        private static Texture2D atlas;
        public static Texture2D Portrait(string actor)
        {
            string key=actor==CampfireSourceRosterContent.Paladin?"paladin":
                actor==CampfireSourceRosterContent.Cleric?"cleric":
                actor==CampfireSourceRosterContent.Soldier?"soldier":
                actor==CampfireSourceRosterContent.Thief?"thief":null;
            if(key==null)return null;
            if(!portraits.TryGetValue(key,out var texture)){
                texture=Resources.Load<Texture2D>("CampfireHud/Portraits/"+key);
                if(texture!=null)portraits.Add(key,texture);
            }
            return texture;
        }
        private static Texture2D sentries;
        internal static Image EnemyFace(string actor)
        {
            // Roster identity is stable when initiative rotates or contacts leave sight.
            var roster=CampfireSourceRosterContent.Enemies;
            int index=0;
            while(index<roster.Count&&roster[index]!=actor)index++;
            if(index>=roster.Count||index>=6)return null;
            if(sentries==null)sentries=Resources.Load<Texture2D>("CampfireHud/Portraits/DeepDwarves");
            if(sentries==null)return null;
            return new Image{image=sentries,name="face-"+actor,pickingMode=PickingMode.Ignore,
                scaleMode=ScaleMode.StretchToFill,uv=new Rect((index%3+.07f)/3,(1-index/3+.035f)/2,.86f/3,.93f/2)};
        }

        public static Image Ability(CommandKind kind,string actor)
        {
            int cell=Cell(kind,actor);
            if(cell<0)return null;
            if(atlas==null)atlas=Resources.Load<Texture2D>("CampfireHud/AbilityAtlas");
            if(atlas==null)return null;
            float px=1f/atlas.width,py=1f/atlas.height;
            var image=new Image {image=atlas,scaleMode=ScaleMode.StretchToFill,
                uv=new Rect(cell%8/8f+px,1f-(cell/8+1)/4f+py,1f/8-2*px,1f/4-2*py),
                pickingMode=PickingMode.Ignore,name="illustrated-ability"};
            image.AddToClassList("ability-art");
            image.style.position=Position.Absolute;image.style.left=0;image.style.top=0;
            image.style.right=0;image.style.bottom=0;
            return image;
        }
        // All engraving is panel-local. Its geometry is redrawn by UI Toolkit
        // with the element, without adding picking targets or per-frame jobs.
        // Translucent UI Toolkit vertices keep the image beneath these margins visible.
        private static void Fade(MeshGenerationContext context,float w,float h,bool vertical,bool reverse,byte alpha)
        {
            var quad=context.Allocate(4,6);
            void Point(float x,float y)
            {
                float t=vertical?y:x;
                if(reverse)t=1-t;
                quad.SetNextVertex(new Vertex{
                    position=new Vector3(x*w,y*h,Vertex.nearZ),
                    tint=new Color32(8,10,15,(byte)(alpha*(1-t)))
                });
            }
            Point(0,0);Point(1,0);Point(1,1);Point(0,1);
            quad.SetNextIndex(0);quad.SetNextIndex(1);quad.SetNextIndex(2);
            quad.SetNextIndex(2);quad.SetNextIndex(3);quad.SetNextIndex(0);
        }
        internal sealed class Veil : VisualElement
        {
            public Veil(bool above)
            {
                pickingMode=PickingMode.Ignore;
                AddToClassList(above?"dusk-top":"dusk-bottom");
                generateVisualContent+=ctx=>{
                    float w=contentRect.width,h=contentRect.height;
                    if(w>1&&h>1)Fade(ctx,w,h,true,!above,above?(byte)215:(byte)246);
                };
            }
        }

        internal enum Finish { Panel, Ledger, Tray, Command, Portrait, Focus, Banner, Verdict, Journal }

        internal sealed class Engraving : VisualElement
        {
            private static readonly Color Ink = new Color32(10, 13, 18, 247);
            private static readonly Color Slate = new Color32(37, 36, 38, 248);
            private static readonly Color Bright = new Color32(246, 211, 139, 255);
            private static readonly Color Brass = new Color32(170, 122, 67, 255);
            private static readonly Color Shadow = new Color32(76, 55, 36, 255);
            private static readonly Color Jade = new Color32(110, 212, 185, 255);

            private readonly Finish finish;
            private readonly bool highlighted;
            internal bool Highlighted=>highlighted;
            internal bool Acting { get; set; }

            internal Engraving(Finish finish, bool highlighted = false)
            {
                this.finish = finish;
                this.highlighted = highlighted;
                pickingMode = PickingMode.Ignore;
                AddToClassList("engraving");
                generateVisualContent += Draw;
            }

            private static void Line(Painter2D p, Color color, float weight, Vector2 a, Vector2 b)
            {
                p.BeginPath();
                p.strokeColor = color;
                p.lineWidth = weight;
                p.MoveTo(a);
                p.LineTo(b);
                p.Stroke();
            }

            private static void Inlay(Painter2D p, Vector2 c, float x, float y, Color color)
            {
                p.BeginPath();
                p.MoveTo(c + Vector2.left * x);
                p.LineTo(c + Vector2.up * y);
                p.LineTo(c + Vector2.right * x);
                p.LineTo(c + Vector2.down * y);
                p.ClosePath();
                p.fillColor = color;
                p.Fill();
            }

            private static void Ring(Painter2D p, Vector2 c, float radius, float weight, Color color)
            {
                p.BeginPath();
                p.Arc(c, radius, Angle.Degrees(0f), Angle.Degrees(360f));
                p.strokeColor = color;
                p.lineWidth = weight;
                p.Stroke();
            }

            private void Seal(Painter2D p, Vector2 c, float r)
            {
                p.BeginPath();
                p.Arc(c, r, Angle.Degrees(0f), Angle.Degrees(360f));
                p.fillGradient = FillGradient.MakeRadialGradient(
                    highlighted ? new Color32(107, 70, 35, 255) : Slate,
                    Ink, c, r, c + new Vector2(0f, -r * .46f), AddressMode.Clamp);
                p.Fill();
                Ring(p, c, r, 2f, Shadow);
                Ring(p, c, r - 1.5f, 1f, Brass);
                Ring(p, c, r - 7.5f, 1f, highlighted ? Bright : Brass);
                Ring(p, c, r - 10f, 1f, Shadow);
                for (int i = 0; i < 48; i++)
                {
                    float a = i * Mathf.PI / 24;
                    var v = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    Line(p, i % 3 == 0 ? Bright : Brass, 1, c + v * (r - 6), c + v * (r - (i % 3 == 0 ? 2 : 4)));
                }
                for (int i = 0; i < 4; i++)
                {
                    bool side = i % 2 == 0;
                    var c2 = c + (side ? Vector2.right : Vector2.up) * ((i < 2 ? 1 : -1) * (r - 4));
                    Inlay(p, c2, side ? 7 : 5, side ? 5 : 7, Bright);
                    Inlay(p, c2, 3, 3, Ink);
                    Inlay(p, c2, 2, 2, highlighted ? Jade : Brass);
                }
            }

            // Draw inside the real ProgressBar. Its title and accessible value
            // still update from the same visible HP projection.
            internal static void DrawVitality(MeshGenerationContext context)
            {
                var bar=(ProgressBar)context.visualElement;
                float w=bar.contentRect.width,h=bar.contentRect.height;
                if(w<60||h<8)return;
                float cx=w*.5f,cy=h*.5f,b=15;
                var p=context.painter2D;
                var a=new Vector2(b,cy);var z=new Vector2(w-b,cy);
                Line(p,Shadow,h,a,z);
                Line(p,Brass,h-2,a,z);
                Line(p,new Color32(27,10,16,255),h-4,a,z);
                float fraction=Mathf.Clamp01(bar.value/100);
                if(fraction>0){
                    var end=Vector2.Lerp(a,z,fraction);
                    Line(p,new Color32(100,14,28,255),h-6,a,end);
                    var lift=new Vector2(0,-(h-6)*.18f);
                    Line(p,new Color32(169,29,41,255),(h-6)*.62f,a+lift,end+lift);
                    Line(p,new Color32(220,62,49,255),1.1f,a+lift*2,end+lift*2);
                }
                for(int sign=-1;sign<=1;sign+=2){
                    var cap=new Vector2(cx+sign*(cx-b),cy);
                    var tip=cap+Vector2.right*(sign*14);
                    Line(p,Brass,1.8f,cap+Vector2.up*(cy-1),tip);
                    Line(p,Brass,1.8f,cap+Vector2.down*(cy-1),tip);
                    Inlay(p,cap,9,cy,Bright);
                    Inlay(p,cap,7,cy-2,Shadow);
                    Inlay(p,cap,3,cy-4,Brass);
                    Inlay(p,cap,2,2,Bright);
                }
            }

            // Fade on both axes. A radial fill on this wide, shallow strip leaves
            // an abrupt dark edge immediately above the resource readout.
            private static void Wash(MeshGenerationContext context,float w,float h,Finish surface)
            {
                bool header=surface==Finish.Ledger;
                bool result=surface==Finish.Verdict;
                var mesh=context.Allocate(16,54);
                for(int row=0;row<4;row++){
                    float y=row==0?0:row==1 ? .12f:row==2 ? .75f:1;
                    float strength=header?(row==3?0:190):result?(row==0||row==3?0:225):
                        row==0?0:row==1?180:row==2?160:85;
                    for(int col=0;col<4;col++){
                        float x=col==0?0:col==1 ? .21f:col==2 ? .79f:1;
                        float a=header?strength*(1-x):(col==0||col==3?0:strength);
                        mesh.SetNextVertex(new Vertex{
                            position=new Vector3(w*x,h*y,Vertex.nearZ),tint=new Color32(8,13,18,(byte)a)
                        });
                        if(row==3||col==3)continue;
                        ushort i=(ushort)(row*4+col);
                        mesh.SetNextIndex(i); mesh.SetNextIndex((ushort)(i+1)); mesh.SetNextIndex((ushort)(i+5));
                        mesh.SetNextIndex((ushort)(i+5)); mesh.SetNextIndex((ushort)(i+4)); mesh.SetNextIndex(i);
                    }
                }
            }

            private static void Rail(Painter2D p,float w,bool verdict)
            {
                float mid=w*.5f;
                float y=verdict?9:31;
                float end=verdict?mid-45:mid-16;
                var center=new Vector2(mid,y);
                for(int sign=-1;sign<=1;sign+=2){
                    Vector2 At(float x,float dy=0)=>new Vector2(mid+sign*x,y+dy);
                    Line(p,Shadow,1.6f,At(9,1),At(end-14,1));
                    Line(p,Brass,.9f,At(9),At(end-14));
                    Line(p,Bright,1,At(9),At(Mathf.Min(end-14,56)));
                    p.BeginPath();p.MoveTo(At(end-54,4));
                    p.BezierCurveTo(At(end-21,4),At(end-12,-1),At(end+7,-9));
                    p.lineWidth=1;p.strokeColor=Brass;p.Stroke();
                    Inlay(p,At(end-14),4,2,Bright);
                    Inlay(p,At(17),3,2,Ink);
                    Inlay(p,At(17),2,1,Bright);
                }
                Inlay(p,center,10,5,Brass);Inlay(p,center,8,4,Ink);Inlay(p,center,5,3,Jade);
            }

            private static void Ribbon(Painter2D p,float w,float h)
            {
                float mid=w*.5f;
                float shoulder=22, rise=10, tip=1;
                void V(float x,float y)=>p.LineTo(new Vector2(x,y));
                void Curve(float a,float b,float c,float d,float x,float y)=>
                    p.BezierCurveTo(new Vector2(a,b),new Vector2(c,d),new Vector2(x,y));
                p.BeginPath();
                p.MoveTo(new Vector2(mid,1));
                V(w-shoulder,1);
                Curve(w-shoulder*.5f,1,w-shoulder*.67f,rise,w-tip,rise);
                Curve(w-10,rise+8,w-10,h-8,w-tip,h-3);
                V(mid,h-1);V(tip,h-3);
                Curve(10,h-8,10,rise+8,tip,rise);
                Curve(shoulder*.67f,rise,shoulder*.5f,1,shoulder,1);
                p.ClosePath();
                p.fillGradient=FillGradient.MakeLinearGradient(
                    new Color32(22,34,39,250),
                    new Color32(9,11,18,245),
                    Vector2.zero,new Vector2(0,h),AddressMode.Clamp);
                p.Fill();
                for(int sign=-1;sign<=1;sign+=2){
                    Vector2 Side(float x,float y)=>new Vector2(sign<0?x:w-x,y);
                    p.BeginPath();p.MoveTo(Side(1,rise-1));
                    p.BezierCurveTo(Side(shoulder*.58f,rise-4),Side(shoulder*.48f,4),Side(shoulder+16,4));
                    p.strokeColor=Brass;p.lineWidth=1;p.Stroke();
                    Line(p,Brass,.8f,Side(8,h-5),Side(42,h-5));
                }
            }

            private void Draw(MeshGenerationContext context)
            {
                float w = contentRect.width, h = contentRect.height;
                if (w < 30 || h < 30) return;
                var p = context.painter2D;
                var c = new Vector2(w * .5f, h * .5f);
                if(finish==Finish.Journal){Fade(context,w,h,false,true,214);return;}
                if(finish==Finish.Tray||finish==Finish.Verdict){
                    Wash(context,w,h,finish);
                    Rail(p,w,finish==Finish.Verdict);
                    return;
                }
                if(finish==Finish.Banner){
                    // Taper away from the target name instead of boxing it in.
                    p.BeginPath();p.MoveTo(new Vector2(28,2));
                    p.LineTo(new Vector2(w-28,2));p.LineTo(new Vector2(w-2,h*.62f));
                    p.LineTo(new Vector2(w-28,h-2));p.LineTo(new Vector2(28,h-2));
                    p.LineTo(new Vector2(2,h*.62f));p.ClosePath();
                    p.fillGradient=FillGradient.MakeRadialGradient(new Color32(15,11,16,246),
                        new Color32(15,11,16,2),c,w*.51f,c,AddressMode.Clamp);
                    p.Fill();
                    for(int sign=-1;sign<=1;sign+=2){
                        var gem=new Vector2(c.x+sign*(c.x-39),16);
                        Line(p,Brass,1,gem,gem+Vector2.right*(-sign*33));
                        Inlay(p,gem,7,3,Brass);Inlay(p,gem,2,2,Bright);
                    }
                    return;
                }
                if(finish==Finish.Ledger){
                    // Open edge and a small sun-and-mountain device for the encounter name.
                    Wash(context,w,h,finish);
                    var sun=new Vector2(27,26);
                    Ring(p,sun,14,1,Shadow);Ring(p,sun,12,1,Brass);
                    Inlay(p,sun,19,4,Brass);Inlay(p,sun,6,20,Bright);
                    Inlay(p,sun,5,12,Ink);Inlay(p,sun,3,7,Jade);
                    Line(p,Brass,1,new Vector2(53,35),new Vector2(Mathf.Min(w-18,225),35));
                    Inlay(p,new Vector2(53,35),4,2,Bright);
                    Inlay(p,new Vector2(Mathf.Min(w-18,225),35),3,2,Brass);
                    return;
                }
                if (finish == Finish.Command)
                {
                    Seal(p, c, Mathf.Min(c.x, c.y) - 4f);
                    return;
                }
                if (finish == Finish.Portrait || finish == Finish.Focus)
                {
                    var edge = highlighted ? Bright : Brass;
                    if (finish == Finish.Focus)
                    {
                        float radius = Mathf.Min(w, h - 38) * .5f - 2;
                        var center = new Vector2(w * .5f, radius + 2);
                        Ring(p, center, radius - 3f, 1f, Shadow);
                        Ring(p, center, radius, 1.5f, edge);
                        Inlay(p, new Vector2(c.x, 4), 8, 4, Bright);
                        Inlay(p, new Vector2(c.x, 4), 4, 2, Ink);
                        return;
                    }
                    // A swept nameplate joins the face to its health readout. Keep
                    // the narrow fallback layout and its native progress bar intact.
                    if(w>=68&&h>=108){
                        float y=h-39;
                        p.BeginPath();
                        p.MoveTo(new Vector2(1,y-18));
                        p.BezierCurveTo(new Vector2(1,y),new Vector2(w-1,y),new Vector2(w-1,y-18));
                        p.LineTo(new Vector2(w-1,h-11));
                        p.LineTo(new Vector2(w-9,h-2));
                        p.LineTo(new Vector2(9,h-2));
                        p.LineTo(new Vector2(1,h-11));
                        p.ClosePath();
                        p.fillGradient=FillGradient.MakeLinearGradient(
                            Acting?new Color32(22,69,64,248):highlighted?new Color32(74,53,29,249):new Color32(27,34,41,245),
                            Ink,new Vector2(c.x,y),new Vector2(c.x,h),AddressMode.Clamp);
                        p.Fill();
                        for(int side=-1;side<=1;side+=2){
                            Vector2 Point(float inset,float dy)=>new Vector2(c.x+side*(c.x-inset),y+dy);
                            Line(p,Shadow,1,Point(2,1),Point(2,26));
                            Line(p,Acting?Jade:edge,1,Point(2,26),Point(10,34));
                            Inlay(p,Point(2,22),1.6f,4,Acting?Jade:edge);
                        }
                    }
                    float r=w*.5f-1;
                    var face=new Vector2(c.x,r+1);
                    Ring(p,face,r-1,2,Ink);
                    Ring(p,face,r,highlighted||Acting?2.2f:1,Acting?Jade:edge);
                    if(highlighted||Acting)Ring(p,face,r-3,1,Brass);
                    for(int sign=-1;sign<=1;sign+=2){
                        var pin=face+Vector2.right*(sign*r);
                        Inlay(p,pin,3,6,edge);Inlay(p,pin,1,3,Ink);
                    }
                    if (highlighted || Acting)
                    {
                        var accent=Acting?Jade:Bright;
                        var anchor=new Vector2(c.x,3);
                        for(int sign=-1;sign<=1;sign+=2){
                            var origin=anchor+new Vector2(sign*4,0);
                            Line(p,accent,1.4f,origin,anchor+new Vector2(sign*18,0));
                            Line(p,Brass,1,origin,anchor+new Vector2(sign*12,4));
                        }
                        Inlay(p,anchor,9,6,Ink);
                        Inlay(p,anchor,7,5,accent);
                        Inlay(p,anchor,3,3,Ink);
                        Inlay(p,anchor,1.5f,2,accent);
                    }
                    return;
                }

                Ribbon(p,w,h);
            }
        }

        private static int Cell(CommandKind kind,string actor)
        {
            switch(kind){
                case CommandKind.AttackMeleeWeapon:return actor==CampfireSourceRosterContent.Thief?1:0;
                case CommandKind.AttackRepeatingCrossbow:return 2;
                case CommandKind.SniperShot:return 3;
                case CommandKind.CoveringFire:return 4;
                case CommandKind.WarningShot:return 5;
                case CommandKind.ReloadRepeatingCrossbow:return 6;
                case CommandKind.PrepareOverwatch:
                case CommandKind.DesignateOverwatch:return 7;
                case CommandKind.UseLayOnHands:return 8;
                case CommandKind.UseHealingRite:return 9;
                case CommandKind.UseDivineInvocation:return 10;
                case CommandKind.UseDivineSmite:return 11;
                case CommandKind.ResolveMercifulSmite:return 12;
                case CommandKind.AllocateMercifulSmiteHealing:return 13;
                case CommandKind.CastKnownSpell:return 14;
                case CommandKind.UseConsecrate:return 15;
                case CommandKind.SelectMercyBeneficiaries:return 16;
                case CommandKind.ActivateTacticalReposition:return 17;
                case CommandKind.TacticalStep:
                case CommandKind.TacticalRepositionStep:return 18;
                case CommandKind.StandFromProne:return 19;
                case CommandKind.Disengage:return 20;
                case CommandKind.DropProne:return 21;
                case CommandKind.SelectCombatStance:return 22;
                case CommandKind.ApplyPreparedPoison:return 23;
                case CommandKind.HandleMeleeWeapon:return 24;
                case CommandKind.HandlePortableEquipment:return 25;
                case CommandKind.EquipPortableItem:return 26;
                case CommandKind.DoffPortableShield:return 27;
                case CommandKind.OfferCommandStep:
                case CommandKind.RespondCommandStep:return 28;
                case CommandKind.ReleaseMeleeGrip:return 29;
                case CommandKind.EndRegularTurn:return 31;
                default:return -1;
            }
        }
    }
}
#endif
