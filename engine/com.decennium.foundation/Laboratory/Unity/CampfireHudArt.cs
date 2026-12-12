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
        private static int Cell(CommandKind kind,string actor)
        {
            switch(kind){
                case CommandKind.AttackMeleeWeapon:return actor==CampfireSourceRosterContent.Thief?1:0;
                case CommandKind.AttackRepeatingCrossbow:return 2;
                case CommandKind.SniperShot:return 3;
                case CommandKind.CoveringFire:return 4;
                case CommandKind.WarningShot:return 5;
                case CommandKind.ReloadRepeatingCrossbow:return 6;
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
