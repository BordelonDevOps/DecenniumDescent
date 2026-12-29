#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using UnityEngine;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Original presentation pictograms; never a source of ability access.</summary>
    public sealed class CampfireAbilityIcon : VisualElement
    {
        private readonly CommandKind kind;
        private readonly bool thief;
        public CampfireAbilityIcon(CommandKind kind,string actor)
        {
            this.kind=kind;thief=actor==CampfireSourceRosterContent.Thief;
            pickingMode=PickingMode.Ignore;AddToClassList("ability-glyph");
            var art=CampfireHudArt.Ability(kind,actor);
            if(art!=null)Add(art);else generateVisualContent+=Draw;
        }
        private void Draw(MeshGenerationContext context)
        {
            float scale=Mathf.Min(contentRect.width,contentRect.height)/40f;
            if(scale<=0)return;
            var p=context.painter2D;
            p.strokeColor=Tint(kind);p.fillColor=Tint(kind);p.lineWidth=2.2f*scale;
            p.lineCap=LineCap.Round;p.lineJoin=LineJoin.Round;
            Vector2 V(float x,float y)=>new Vector2(x*scale,y*scale);
            void Path(bool fill,params float[] xy){
                p.BeginPath();p.MoveTo(V(xy[0],xy[1]));
                for(int i=2;i<xy.Length;i+=2)p.LineTo(V(xy[i],xy[i+1]));
                if(fill){p.ClosePath();p.Fill();}else p.Stroke();
            }
            void Circle(float x,float y,float radius){
                p.BeginPath();p.Arc(V(x,y),radius*scale,Angle.Degrees(0),Angle.Degrees(360));p.Stroke();
            }
            void Blade(){
                Path(false,10,31,30,11);Path(false,12,23,20,31);
                Path(true,18,22,29,7,33,7,33,11,22,26);Path(false,7,30,11,34);
            }
            void Rays(){
                for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Path(false,20+Mathf.Cos(a)*12,20+Mathf.Sin(a)*12,20+Mathf.Cos(a)*17,20+Mathf.Sin(a)*17);}
            }
            // Caught light on dark enamel. The etched skills keep distinct
            // silhouettes even at the smallest two-row icon size.
            void Enamel(Color tint){
                p.fillColor=new Color32(11,12,18,255);
                Path(true,0,0,40,0,40,40,0,40);
                for(int i=0;i<6;i++){
                    float r=20-i*2.4f;
                    p.fillColor=new Color(tint.r,tint.g,tint.b,.08f);
                    p.BeginPath();p.Arc(V(20,20),r*scale,Angle.Degrees(0),Angle.Degrees(360));p.Fill();
                }
                p.strokeColor=new Color(tint.r,tint.g,tint.b,.38f);p.lineWidth=scale*.75f;
                Path(false,2,12,2,3,12,3);Path(false,28,37,37,37,37,28);
                Path(false,26,3,37,3,37,12);Path(false,2,28,2,37,14,37);
            }
            void Flare(float x,float y,float r){
                p.fillColor=new Color32(255,238,179,255);
                Path(true,x-r,y,x-r*.22f,y-r*.22f,x,y-r*1.5f,x+r*.22f,y-r*.22f,
                    x+r,y,x+r*.22f,y+r*.22f,x,y+r*1.5f,x-r*.22f,y+r*.22f);
            }
            switch(kind){
                case CommandKind.TacticalAssessment:
                    Enamel(new Color32(63,144,151,255));
                    p.strokeColor=new Color32(188,127,61,255);p.lineWidth=scale;
                    Circle(20,20,14);
                    p.fillColor=new Color32(11,24,34,255);
                    Path(true,2,20,12,12,20,10,28,12,38,20,27,28,20,30,13,28);
                    p.strokeColor=new Color32(255,210,134,255);p.lineWidth=scale*1.5f;
                    Path(false,2,20,12,13,20,11,28,13,38,20,28,27,20,29,12,27,2,20);
                    Path(false,4,15,13,9,20,8,27,9,36,15);
                    p.strokeColor=new Color32(71,151,168,255);p.lineWidth=scale*3;
                    Circle(20,20,6);
                    p.strokeColor=new Color32(151,250,243,255);p.lineWidth=scale;
                    Circle(20,20,5);
                    Flare(20,20,3.7f);Flare(25,15,2.4f);
                    Path(false,20,2,20,8);Path(false,20,32,20,38);
                    break;
                case CommandKind.SuppressionFire:
                    Enamel(new Color32(195,68,16,255));
                    for(int i=-1;i<=1;i++){
                        float x=18+i*11,y=i==0?34:27;
                        p.strokeColor=new Color32(250,94,25,78);p.lineWidth=scale*5;
                        Path(false,x+7,6,x,y);
                        p.fillColor=new Color32(235,120,44,255);
                        Path(true,x+1,y-7,x+7,3,x+4,y-7);
                        Path(true,x-3,y-9,x,y,x+7,y-7,x+2,y-8);
                        p.strokeColor=new Color32(255,236,182,255);p.lineWidth=scale*1.2f;
                        Path(false,x+7,5,x+1,y-5,x-3,y-9,x,y,x+6,y-7);
                        Flare(x,y,i==0?4:2);
                    }
                    p.strokeColor=new Color32(251,154,62,255);p.lineWidth=scale;
                    Path(false,3,32,13,36,7,31);Path(false,25,36,37,30);Path(false,26,33,29,30);
                    break;
                case CommandKind.AttackMeleeWeapon:
                    if(thief){Path(true,21,5,27,23,20,26,15,21);Path(false,12,24,27,29);Path(false,19,27,16,35);}
                    else Blade();break;
                case CommandKind.ResolveMercifulSmite:
                    Blade();Path(false,8,5,8,14);Path(false,4,9,12,9);Path(false,32,25,32,34);Path(false,28,29,36,29);break;
                case CommandKind.AttackRepeatingCrossbow:
                case CommandKind.SniperShot:
                case CommandKind.CoveringFire:
                case CommandKind.WarningShot:
                case CommandKind.ReloadRepeatingCrossbow:
                case CommandKind.CancelPreparedOverwatch:
                    Circle(20,20,15);Path(false,13,13,27,27);Path(false,13,27,27,13);break;
                case CommandKind.PrepareOverwatch:
                case CommandKind.DesignateOverwatch:
                    Path(false,20,5,20,34);Path(false,6,14,10,10,20,8,30,10,34,14);Path(false,6,14,20,21,34,14);Path(false,16,32,24,32);
                    if(kind==CommandKind.SniperShot||kind==CommandKind.DesignateOverwatch||kind==CommandKind.PrepareOverwatch)Circle(20,14,7);
                    if(kind==CommandKind.WarningShot){Path(false,33,25,33,31);Circle(33,35,1);}
                    if(kind==CommandKind.CoveringFire){Path(false,6,25,6,34);Path(false,10,27,10,36);}
                    if(kind==CommandKind.ReloadRepeatingCrossbow)Path(false,31,26,35,30,31,34);
                    break;
                case CommandKind.CastArcaneWard:
                    // Indigo sigil with an inset four-point star.
                    Enamel(new Color32(82,77,182,255));
                    p.strokeColor=new Color32(156,197,255,255);p.lineWidth=scale*1.6f;
                    Path(false,20,4,33,11,33,27,20,36,7,27,7,11,20,4);
                    Path(false,20,7,29,19,20,32,11,19,20,7);
                    Flare(20,19,5);Flare(7,11,2);Flare(33,27,2);
                    break;
                case CommandKind.CastSanctuary:
                    Enamel(new Color32(166,102,42,255));
                    p.strokeColor=new Color32(251,207,123,255);p.lineWidth=scale*2;
                    Path(false,6,30,6,20,9,13,14,8,20,5,26,8,31,13,34,20,34,30);
                    Path(false,4,31,36,31);Path(false,9,35,31,35);
                    p.fillColor=new Color32(250,220,165,255);
                    Path(true,12,28,15,23,20,21,25,23,28,28);
                    Circle(20,16,3);Flare(30,8,3);
                    break;
                case CommandKind.UseTraumaResponse:
                    Enamel(new Color32(42,115,105,255));
                    p.strokeColor=new Color32(255,211,139,255);p.lineWidth=scale*1.8f;
                    Path(false,14,13,14,9,16,7,24,7,26,9,26,13);
                    Path(false,6,15,8,13,32,13,34,15,34,30,32,32,8,32,6,30,6,15);
                    p.fillColor=new Color32(212,255,224,255);
                    Path(true,18,16,22,16,22,20,26,20,26,24,22,24,22,28,18,28,18,24,14,24,14,20,18,20);
                    break;
                case CommandKind.CastSpareTheDying:
                    Enamel(new Color32(19,136,105,255));
                    p.strokeColor=new Color32(153,255,212,255);p.lineWidth=scale*2.2f;
                    Path(false,5,22,12,22,16,11,21,30,25,17,28,22,35,22);
                    p.strokeColor=new Color32(244,197,132,255);p.lineWidth=scale*1.5f;
                    Path(false,8,27,13,33,20,35,27,33,32,27);
                    Flare(25,9,3);Flare(9,16,2);
                    break;
                case CommandKind.CastShield:
                    Enamel(new Color32(67,137,193,255));
                    p.strokeColor=new Color32(164,229,255,255);p.lineWidth=scale*2;
                    Path(false,20,4,34,9,32,22,28,29,20,36,12,29,8,22,6,9,20,4);
                    Path(false,20,9,29,12,27,22,20,30,13,22,11,12,20,9);
                    Flare(20,18,5);Flare(32,8,3);
                    break;
                case CommandKind.EndSanctuary:
                case CommandKind.EndSacredChant:
                    Enamel(new Color32(78,58,55,255));
                    p.strokeColor=new Color32(255,209,141,255);p.lineWidth=scale*2;
                    Circle(20,20,13);Flare(20,20,5);
                    p.strokeColor=new Color32(225,119,82,255);p.lineWidth=scale*3;
                    Path(false,7,7,33,33);
                    break;
                case CommandKind.StartSacredChant:
                case CommandKind.MaintainSacredChant:
                    // Open hymnal with a rising aureole. Lit leaves mark the sustained prayer.
                    Enamel(new Color32(26,143,127,255));
                    p.strokeColor=new Color32(251,196,104,255);p.lineWidth=1.5f*scale;
                    Circle(20,14,8);
                    Flare(20,14,4);
                    p.fillColor=new Color32(13,42,50,255);
                    Path(true,5,17,13,18,20,22,27,18,35,17,35,30,26,31,20,35,14,31,5,30);
                    p.strokeColor=new Color32(242,218,162,255);p.lineWidth=2*scale;
                    Path(false,5,17,13,18,20,22,27,18,35,17,35,30,26,31,20,35,14,31,5,30,5,17);
                    Path(false,20,22,20,34);
                    p.strokeColor=new Color32(132,236,206,255);p.lineWidth=1.5f*scale;
                    Path(false,9,22,13,23,16,25);Path(false,24,25,27,23,31,22);
                    if(kind==CommandKind.MaintainSacredChant){
                        Path(false,9,26,13,27,16,29);Path(false,24,29,27,27,31,26);
                        Flare(8,10,2.5f);Flare(32,10,2.5f);
                    }
                    break;
                case CommandKind.UseHealingRite:
                case CommandKind.UseLayOnHands:
                case CommandKind.AllocateMercifulSmiteHealing:
                    Path(true,16,5,24,5,24,14,33,14,33,22,24,22,24,31,16,31,16,22,7,22,7,14,16,14);
                    Path(false,7,30,12,35,28,35,33,30);break;
                case CommandKind.UseDivineInvocation:
                    Rays();Path(true,20,10,28,20,20,30,12,20);break;
                case CommandKind.UseDivineSmite:
                    Path(true,8,6,18,18,12,19,26,34,22,23,29,24,17,9,18,16);
                    Circle(29,10,5);Path(false,29,2,29,4);Path(false,35,10,38,10);Path(false,34,4,36,2);break;
                case CommandKind.SelectMercyBeneficiaries:
                case CommandKind.CastKnownSpell:
                case CommandKind.UseConsecrate:
                    Circle(20,20,11);Path(false,20,7,20,32);Path(false,12,17,28,17);
                    if(kind==CommandKind.UseConsecrate)Path(false,5,35,35,35);else Rays();
                    break;
                case CommandKind.ActivateTacticalReposition:
                case CommandKind.RespondCommandStep:
                    Path(false,10,5,10,35);Path(true,12,7,33,7,27,14,33,21,12,21);Path(false,18,30,31,30,27,26);break;
                case CommandKind.TacticalStep:
                case CommandKind.TacticalRepositionStep:
                    Path(true,7,30,12,19,18,22,16,34,9,35);Path(true,23,18,26,6,32,8,33,21,26,23);Path(false,7,13,16,6,18,12);break;
                case CommandKind.StandFromProne:
                    Circle(20,8,4);Path(false,20,12,20,24,12,35);Path(false,20,24,28,35);Path(false,10,20,20,15,30,20);Path(false,33,18,33,5,28,10);break;
                case CommandKind.Disengage:
                    Path(false,8,20,30,20,23,12);Path(false,30,20,23,28);Path(false,6,7,6,33);break;
                case CommandKind.DropProne:
                    Path(false,6,32,34,32);Circle(9,24,4);Path(false,13,25,30,25);Path(false,25,5,25,19,20,14);break;
                case CommandKind.EquipPortableItem:
                case CommandKind.DoffPortableShield:
                case CommandKind.SelectCombatStance:
                    Path(false,20,5,33,10,31,24,26,31,20,35,14,31,9,24,7,10,20,5);Path(false,20,10,20,29);
                    if(kind==CommandKind.SelectCombatStance)Path(false,12,18,28,18);
                    else {Path(false,24,30,38,30);if(kind==CommandKind.EquipPortableItem)Path(false,29,25,24,30,29,35);else Path(false,33,25,38,30,33,35);}
                    break;
                case CommandKind.TakeGuard:
                    // A braced emerald kite with inward chevrons. Keep the angled blade for Protect.
                    Enamel(new Color32(33,126,109,255));
                    p.fillColor=new Color32(246,196,100,255);
                    Path(true,20,4,33,9,32,21,28,29,20,36,12,29,8,21,7,9);
                    p.fillColor=new Color32(13,43,56,255);
                    Path(true,20,7,30,11,29,21,26,27,20,33,14,27,11,21,10,11);
                    p.fillColor=new Color32(46,143,129,255);
                    Path(true,20,8,20,31,15,26,12,20,11,12);
                    p.strokeColor=new Color32(175,246,218,255);p.lineWidth=scale*1.6f;
                    Path(false,3,16,7,20,3,24);Path(false,37,16,33,20,37,24);
                    Path(false,14,24,20,28,26,24);
                    Flare(20,17,5);
                    break;
                case CommandKind.UseProtectiveStance:
                    // A steel heater shield caught beneath a falling blade.
                    p.fillColor=new Color32(12,21,31,255);
                    Path(true,0,0,40,0,40,40,0,40);
                    p.fillColor=new Color32(62,79,101,255);
                    Path(true,4,10,14,4,24,5,35,14,35,25,21,38,7,30);
                    p.fillColor=new Color32(238,125,61,255);
                    Path(true,35,2,39,6,24,19,20,20,21,16);
                    p.fillColor=new Color32(255,222,153,255);
                    Path(true,35,2,37,3,20,20,21,16);
                    p.strokeColor=new Color32(255,212,110,255);p.lineWidth=scale*1.4f;
                    Path(false,21,4,20,11);Path(false,28,14,36,12);Path(false,30,18,36,19);
                    p.fillColor=new Color32(6,23,39,255);
                    Path(true,3,12,11,5,30,24,28,30,18,37,6,33,3,23);
                    p.fillColor=new Color32(242,181,96,255);
                    Path(true,5,13,11,7,28,24,26,30,17,35,7,32,5,23);
                    p.fillColor=new Color32(32,83,111,255);
                    Path(true,7,14,11,10,26,25,24,29,17,33,9,30,7,23);
                    p.fillColor=new Color32(72,170,191,255);
                    Path(true,7,14,11,10,18,17,9,30,7,23);
                    p.strokeColor=new Color32(186,233,237,255);p.lineWidth=scale*1.4f;
                    Path(false,7,14,11,10,26,25);Path(false,9,30,17,18);
                    p.fillColor=new Color32(255,243,185,255);
                    Path(true,22,8,23,14,29,16,23,17,22,23,20,17,15,16,20,14);
                    break;
                case CommandKind.UseRighteousChallenge:
                    // A bright, upright blade eclipsing a red sun.
                    p.fillColor=new Color32(37,12,21,255);
                    Path(true,0,0,40,0,40,40,0,40);
                    p.fillColor=new Color32(125,36,33,255);
                    Path(true,20,3,26,8,37,6,32,17,38,26,28,24,20,32,12,24,2,26,8,17,3,6,14,8);
                    p.fillColor=new Color32(235,90,37,255);
                    Path(true,9,15,13,9,20,6,27,9,31,15,30,22,24,26,16,26,10,22);
                    p.strokeColor=new Color32(255,184,77,255);p.lineWidth=scale*1.4f;
                    Circle(20,17,11);
                    Path(false,4,12,9,14);Path(false,36,12,31,14);
                    Path(false,2,20,6,19);Path(false,38,20,34,19);
                    p.fillColor=new Color32(81,30,21,255);
                    Path(true,20,1,25,11,24,23,31,21,32,27,23,29,23,37,17,37,17,29,8,27,9,21,16,23,15,11);
                    p.fillColor=new Color32(239,247,235,255);
                    Path(true,20,3,23,11,22,25,18,25,17,11);
                    p.fillColor=new Color32(115,148,176,255);
                    Path(true,20,6,23,11,22,25,20,25);
                    p.strokeColor=new Color32(247,157,53,255);p.lineWidth=scale*2.6f;
                    Path(false,20,27,20,35);Path(false,10,23,12,26,28,26,30,23);
                    p.strokeColor=new Color32(255,234,158,255);p.lineWidth=scale*1.5f;
                    Path(false,10,23,20,25,30,23);Circle(20,35,1.65f);
                    p.fillColor=new Color32(255,249,196,255);
                    Path(true,20,21,23,25,20,29,17,25);
                    break;
                case CommandKind.UseBolsteringPresence:
                    // A radiant three-shield formation in blue enamel and gilt.
                    p.fillColor=new Color32(9,22,35,255);
                    Path(true,0,0,40,0,40,40,0,40);
                    p.fillColor=new Color32(32,77,86,255);
                    Path(true,3,22,6,11,20,4,34,11,37,22,20,38);
                    p.strokeColor=new Color32(255,191,88,255);p.lineWidth=scale*1.5f;
                    Path(false,20,2,20,6);Path(false,12,4,14,7);Path(false,28,4,26,7);
                    Path(false,6,8,10,10);Path(false,34,8,30,10);Circle(20,14,5);
                    p.fillColor=new Color32(251,245,185,255);
                    Path(true,20,7,22,12,27,14,22,16,20,21,18,16,13,14,18,12);
                    p.fillColor=new Color32(95,187,221,255);
                    Path(true,2,17,9,14,16,17,14,27,10,31,5,27);
                    Path(true,38,17,31,14,24,17,26,27,30,31,35,27);
                    p.fillColor=new Color32(28,88,132,255);
                    Path(true,4,18,9,16,14,18,10,29,6,26);
                    Path(true,36,18,31,16,26,18,30,29,34,26);
                    p.fillColor=new Color32(6,23,40,255);
                    Path(true,8,20,20,15,32,20,30,31,20,39,10,31);
                    p.fillColor=new Color32(249,181,84,255);
                    Path(true,10,21,20,17,30,21,28,30,20,37,12,30);
                    p.fillColor=new Color32(44,121,161,255);
                    Path(true,12,22,20,19,28,22,26,29,20,35,14,29);
                    p.fillColor=new Color32(69,200,202,255);
                    Path(true,12,22,20,19,20,35,14,29);
                    p.fillColor=new Color32(255,244,198,255);
                    Path(true,20,20,22,24,26,25,22,26,20,32,18,26,14,25,18,24);
                    break;
                case CommandKind.UseFeint:
                    // A single gold hilt, a cold steel edge and its violet afterimage.
                    p.fillColor=new Color32(22,15,36,255);
                    Path(true,0,0,40,0,40,40,0,40);
                    p.fillColor=new Color32(59,33,78,255);
                    Path(true,2,16,5,8,17,4,34,6,27,20,14,33,7,29);
                    p.fillColor=new Color32(138,81,176,255);
                    Path(true,12,27,6,15,7,3,15,11,18,23);
                    p.fillColor=new Color32(227,177,247,255);
                    Path(true,7,3,15,11,18,23,13,13);
                    p.strokeColor=new Color32(192,135,225,255);p.lineWidth=scale*1.2f;
                    Path(false,4,24,3,20,5,24,14,21);
                    Path(false,12,5,17,7,20,11);Path(false,16,3,21,5,24,8);
                    p.fillColor=new Color32(9,18,30,255);
                    Path(true,9,23,22,9,37,4,31,19,18,30);
                    p.fillColor=new Color32(90,194,188,255);
                    Path(true,11,23,23,10,36,5,30,18,17,28);
                    p.fillColor=new Color32(205,255,235,255);
                    Path(true,11,23,23,10,36,5,24,14,14,25);
                    p.fillColor=new Color32(37,101,114,255);
                    Path(true,15,25,30,12,24,20,17,27);
                    p.strokeColor=new Color32(153,91,50,255);p.lineWidth=4*scale;
                    Path(false,6,35,15,25);
                    p.strokeColor=new Color32(255,218,145,255);p.lineWidth=1.8f*scale;
                    Path(false,8,19,8,22,18,31,22,31);Path(false,7,32,11,34);Circle(6,35,2);
                    p.fillColor=new Color32(252,235,193,255);
                    Path(true,30,20,31,25,36,27,31,28,29,34,28,28,23,27,28,25);
                    break;
                case CommandKind.PrepareBackstab:
                    Enamel(new Color32(101,35,87,255));
                    p.strokeColor=new Color32(238,105,112,255);
                    Circle(26,14,10);Path(false,26,1,26,6);Path(false,34,14,39,14);
                    p.fillColor=new Color32(251,230,200,255);
                    Path(true,13,23,32,8,24,21,17,27);
                    p.strokeColor=new Color32(254,198,121,255);
                    Path(false,10,19,21,30);Path(false,16,25,7,34);Circle(6,35,2);
                    break;
                case CommandKind.CancelPreparedBackstab:
                    Enamel(new Color32(110,47,52,255));
                    p.strokeColor=new Color32(255,190,135,255);
                    Circle(20,20,15);Path(false,8,8,32,32);Path(false,14,26,26,14);
                    break;
                case CommandKind.UseCunningMovement:
                    Enamel(new Color32(31,118,119,255));
                    p.strokeColor=new Color32(87,201,197,255);p.lineWidth=1.8f*scale;
                    Path(false,5,12,13,20,5,28);Path(false,12,10,22,20,12,30);
                    p.fillColor=new Color32(213,255,234,255);Path(true,15,4,36,20,15,36,26,20);
                    Flare(32,9,3);Flare(7,34,2);
                    break;
                case CommandKind.UseVanish:
                    Enamel(new Color32(67,58,163,255));
                    p.fillColor=new Color32(200,202,255,255);
                    Path(true,24,5,14,12,10,23,17,30,29,31,34,25,31,34,19,38,7,31,4,20,10,8);
                    p.fillColor=new Color32(224,244,255,255);
                    Path(true,26,5,28,14,36,17,28,19,26,28,23,19,15,17,23,14);
                    Flare(11,6,2);Flare(35,8,2);
                    break;
                case CommandKind.Hide:
                    Enamel(new Color32(143,82,147,255));
                    p.fillColor=new Color32(99,66,117,255);
                    Path(true,2,34,7,26,10,11,18,4,24,4,31,14,33,26,39,34,20,39);
                    p.fillColor=new Color32(36,26,53,255);
                    Path(true,18,5,12,17,14,27,21,35,26,28,23,38,6,34,11,27,10,13);
                    p.fillColor=new Color32(7,11,22,255);
                    Path(true,11,23,14,15,20,12,27,16,30,24,21,33,15,29);
                    p.strokeColor=new Color32(225,166,111,255);p.lineWidth=scale;
                    Path(false,3,34,8,26,10,13,15,7,21,4,26,6,31,14,33,26,37,32);
                    p.strokeColor=new Color32(216,179,232,255);
                    Path(false,11,25,13,16,20,11,27,15,30,23);
                    Path(false,12,28,21,34,31,26);Path(false,16,10,21,7,24,9);
                    p.fillColor=new Color32(124,253,220,255);
                    Path(true,14,19,19,21,17,23);Path(true,27,19,22,21,24,23);
                    p.strokeColor=new Color32(194,140,187,255);p.lineWidth=.85f*scale;
                    Path(false,6,33,12,28,16,32,9,35);Path(false,23,35,31,26,34,31,27,35);
                    Path(false,11,18,15,10,20,7);Path(false,26,10,30,17,30,21);
                    Flare(28,9,2.5f);
                    break;
                case CommandKind.Search:
                    Enamel(new Color32(41,87,101,255));
                    p.fillColor=new Color32(156,88,44,255);
                    Path(true,20,25,25,20,37,32,33,37);
                    p.strokeColor=new Color32(255,207,126,255);p.lineWidth=scale*1.3f;
                    Path(false,22,25,33,36,36,33,25,22);Circle(16,16,12);
                    p.fillColor=new Color32(50,103,125,255);
                    Path(true,5,16,8,9,15,5,22,7,27,13,27,18,20,13,8,21);
                    p.strokeColor=new Color32(186,239,234,255);
                    Path(false,6,16,10,12,16,10,22,12,26,16,21,20,16,21,11,20,6,16);
                    Circle(16,16,3);Path(false,11,9,15,7);Path(false,27,28,29,26);
                    p.fillColor=new Color32(255,236,181,255);
                    Path(true,29,2,30,7,35,9,30,10,29,15,27,10,23,9,27,7);
                    break;
                case CommandKind.ApplyPreparedPoison:
                    Path(false,15,5,25,5,25,13,32,25,30,33,10,33,8,25,15,13,15,5);Path(false,11,24,29,24);Circle(21,28,2);break;
                case CommandKind.HandleMeleeWeapon:
                    Blade();Circle(9,30,5);break;
                case CommandKind.HandlePortableEquipment:
                case CommandKind.ReleaseMeleeGrip:
                    Path(false,9,14,31,14,34,34,6,34,9,14);Path(false,14,14,14,8,26,8,26,14);Path(false,7,22,33,22);Path(false,18,20,22,20,22,26,18,26,18,20);break;
                default:
                    Path(false,8,20,30,20,23,12);Path(false,30,20,23,28);Circle(20,20,16);break;
            }
        }
        private static Color Tint(CommandKind kind)
        {
            if(kind==CommandKind.UseHealingRite||kind==CommandKind.UseLayOnHands||kind==CommandKind.AllocateMercifulSmiteHealing)return new Color(.49f,.88f,.70f);
            if(kind==CommandKind.ApplyPreparedPoison)return new Color(.68f,.86f,.36f);
            if(kind==CommandKind.UseDivineSmite)return new Color(1f,.93f,.40f);
            if(kind==CommandKind.TacticalStep||kind==CommandKind.TacticalRepositionStep||kind==CommandKind.ActivateTacticalReposition)return new Color(.49f,.78f,.91f);
            if(kind==CommandKind.ResolveMercifulSmite||kind==CommandKind.UseDivineInvocation||kind==CommandKind.CastKnownSpell||kind==CommandKind.UseConsecrate||kind==CommandKind.SelectMercyBeneficiaries)return new Color(1f,.80f,.42f);
            return new Color(.88f,.85f,.74f);
        }
    }
}
#endif
