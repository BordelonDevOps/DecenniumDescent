#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Observed presentation facts only; amounts are actual HP/TEMP changes, never rolled damage.</summary>
    public sealed class CampfireCombatPopup
    {
        public string TargetId { get; }
        public long Revision { get; }
        public long Amount { get; }
        public string Metric { get; }
        public string Label { get; }
        public Color Color { get; }
        public bool Critical { get; }
        public CampfireCombatPopup(string target,long revision,long amount,string metric,string label,Color color,bool critical)
        {TargetId=target;Revision=revision;Amount=amount;Metric=metric;Label=label;Color=color;Critical=critical;}
    }

    /// <summary>Consumes genuine committed snapshots. No simulation mutation, RNG, loading or animation inference.</summary>
    public sealed class CampfireCombatFeedback : MonoBehaviour
    {
        private sealed class Bubble
        {
            public Transform Root; public TextMesh Face; public TextMesh[] Outline;
            public Vector3 Origin; public float Born, Age; public float ArcDirection; public Color Color;
            public bool Critical; public string Number; public string Label;
        }
        private readonly List<Bubble> pool=new List<Bubble>();
        private readonly List<CampfireCombatPopup> history=new List<CampfireCombatPopup>();
        private Camera feedbackCamera;
        public long Count { get; private set; }
        public IReadOnlyList<CampfireCombatPopup> History=>history.AsReadOnly();
        public int ActiveCount=>pool.Count(x=>x.Root.gameObject.activeSelf);
        public CampfireCombatPopup Last=>history.Count==0?null:history[history.Count-1];
        public void Configure(Camera value){feedbackCamera=value;}
        /// <summary>Discard only active cosmetics when the owning snapshot is replaced.</summary>
        public void ClearVisible(){foreach(var bubble in pool)bubble.Root.gameObject.SetActive(false);}

        private static Color Tint(string type)
        {
            switch(type) {
                case "slashing":return new Color(1,.48f,.39f);
                case "piercing":return new Color(1,.78f,.43f);
                case "bludgeoning":return new Color(.96f,.62f,.37f);
                case "radiant":return new Color(1,.93f,.40f);
                case "necrotic":return new Color(.77f,.55f,1);
                case "poison":return new Color(.66f,.91f,.30f);
                case "acid":return new Color(.40f,.92f,.65f);
                case "fire":return Color.red;
                // Presentation vocabulary only: these palette entries do not admit new
                // native damage types, spells or effects in the selected simulation profile.
                case "cold":return new Color(.45f,.85f,1);
                case "lightning":return new Color(1,.96f,.20f);
                case "thunder":return new Color(.65f,.40f,.95f);
                case "psychic":return new Color(1,.40f,.75f);
                case "force":return new Color(.84f,.76f,1);
                case "corruption":return new Color(.92f,.40f,.85f);
                default:return new Color(.93f,.88f,.82f);
            }
        }
        private static bool Covers(ActorLifeRecord old,ActorLifeRecord now,long damage)
            =>old.Hp-now.Hp==Math.Min(old.Hp,Math.Max(0,damage-old.TemporaryHp))
                &&old.TemporaryHp-now.TemporaryHp==Math.Min(old.TemporaryHp,damage);
        private static string TypeLabel(string type)=>string.IsNullOrEmpty(type)?"HP LOSS":type.ToUpperInvariant();

        public void Record(Snapshot before,Snapshot after)
        {
            if(before==null||after==null||after.Revision<=before.Revision)return;
            var melee=after.MeleeAttacks.Where(x=>!x.Pending&&x.ResolvedRevision==after.Revision
                &&!before.MeleeAttacks.Any(y=>y.Id==x.Id&&!y.Pending)).ToArray();
            var ranged=after.RangedAttacks.Where(x=>x.Revision==after.Revision&&!before.RangedAttacks.Any(y=>y.Id==x.Id)).ToArray();
            var typed=after.TypedDamage.Where(x=>x.Revision==after.Revision
                &&!before.TypedDamage.Any(y=>y.EventId==x.EventId&&y.TargetId==x.TargetId)).ToArray();
            var divine=after.SourceDivineSmite?.Uses.Where(x=>x.Revision==after.Revision
                &&!(before.SourceDivineSmite?.Uses.Any(y=>y.CommandId==x.CommandId)??false)).ToArray()??Array.Empty<SourceDivineSmiteUse>();
            foreach(var now in after.Lives) {
                var old=before.Lives.SingleOrDefault(x=>x.ActorId==now.ActorId);if(old==null)continue;
                long hp=now.Hp-old.Hp,temp=now.TemporaryHp-old.TemporaryHp;
                var fires=after.SourceHazard?.Occurrences.Where(x=>x.Revision==after.Revision&&x.ActorId==now.ActorId
                    &&!(before.SourceHazard?.Occurrences.Any(y=>y.Id==x.Id)??false)).ToArray()??Array.Empty<SourceCampfireHazardOccurrence>();
                // Attribute the actual retained fire life deltas separately when another
                // native Start effect shares this commit. No cosmetic damage calculation.
                foreach(var exposure in fires){
                    long fireHp=exposure.After.Hp-exposure.Before.Hp,fireTemp=exposure.After.TemporaryHp-exposure.Before.TemporaryHp;
                    if(fireHp!=0)Emit(after,now.ActorId,fireHp,"HP","FIRE",Color.red,false,0);
                    if(fireTemp!=0)Emit(after,now.ActorId,fireTemp,"TEMP","FIRE ABSORBED",Color.red,false,fireHp==0?0:.62f);
                    hp-=fireHp;temp-=fireTemp;
                }
                // A dedicated nonweapon attack owns its exact retained life deltas,
                // including TEMP absorption and subsequent native life consequences.
                foreach(var smite in divine.Where(x=>x.TargetId==now.ActorId&&x.Attack.Hit)) {
                    long divineHp=smite.After.Hp-smite.Before.Hp,divineTemp=smite.After.TemporaryHp-smite.Before.TemporaryHp;
                    if(divineHp!=0)Emit(after,now.ActorId,divineHp,"HP","RADIANT",Tint("radiant"),smite.Attack.Critical,0);
                    if(divineTemp!=0)Emit(after,now.ActorId,divineTemp,"TEMP","RADIANT ABSORBED",Tint("radiant"),smite.Attack.Critical,divineHp==0?0:.62f);
                    hp-=divineHp;temp-=divineTemp;
                }
                var m=melee.Where(x=>x.TargetId==now.ActorId&&x.Attack.Hit).ToArray();
                var r=ranged.Where(x=>x.TargetId==now.ActorId&&x.Attack.Hit).ToArray();
                var t=typed.Where(x=>x.TargetId==now.ActorId).ToArray();
                bool critical=m.Length+r.Length==1&&(m.Length==1?m[0].Attack.Critical:r[0].Attack.Critical);
                string type="",label="HP LOSS",tempLabel="TEMP HP LOSS";
                if(m.Length==1&&r.Length==0&&t.All(x=>x.EventId==m[0].Id)) {
                    var damage=m[0].Damage;
                    if(damage.Smite!=null&&damage.Smite.Settled&&damage.Smite.NormalHpLost==-hp
                        &&damage.Smite.TemporaryAbsorbed==-temp) {
                        var smite=damage.Smite;
                        string weapon=smite.WeaponDefense.DamageType;
                        if(smite.WeaponHpLost>0&&smite.RadiantHpLost>0)
                            label=TypeLabel(weapon)+" "+smite.WeaponHpLost+" + RADIANT "+smite.RadiantHpLost;
                        else {type=smite.RadiantHpLost>0?"radiant":weapon;label=TypeLabel(type);}
                        if(smite.WeaponTemporaryHpAbsorbed>0&&smite.RadiantTemporaryHpAbsorbed>0)
                            tempLabel=TypeLabel(weapon)+" "+smite.WeaponTemporaryHpAbsorbed+" + RADIANT "+smite.RadiantTemporaryHpAbsorbed;
                        else tempLabel=TypeLabel(smite.RadiantTemporaryHpAbsorbed>0?"radiant":weapon)+" ABSORBED";
                    } else if(damage.Smite==null&&damage.Provenance!=null&&Covers(old,now,damage.Total)) {
                        type=damage.Provenance.Source.DamageType;
                        bool sneak=damage.Provenance.AppliedFeatureIds.Contains("thief.engine.sneak-attack");
                        label=(sneak?"SNEAK ATTACK · ":"")+TypeLabel(type);tempLabel=label+" ABSORBED";
                    }
                } else if(m.Length==0&&r.Length==1&&t.Length==1&&t[0].EventId==r[0].Id&&Covers(old,now,r[0].Damage.AfterDefense)) {
                    type=t[0].DamageType;label=TypeLabel(type);tempLabel=label+" ABSORBED";
                } else if(m.Length==0&&r.Length==1&&t.Length==0&&Covers(old,now,r[0].Damage.AfterDefense)
                    &&after.RepeatingCrossbows.Any(x=>x.Id==r[0].WeaponId&&x.ProfileId=="new.repeating-heavy-crossbow")) {
                    // Exact source weapon binding: SharedWorldRangedCombat and SharedOverwatchExecution
                    // both resolve this physical profile as piercing. No class/animation inference.
                    type="piercing";label="PIERCING";tempLabel="PIERCING ABSORBED";
                } else if(m.Length+r.Length==0&&t.Length==1&&Covers(old,now,t[0].Effective)) {
                    type=t[0].DamageType;label=TypeLabel(type);tempLabel=label+" ABSORBED";
                }
                if(hp!=0) {
                    bool gain=hp>0;
                    Emit(after,now.ActorId,hp,"HP",gain?"RECOVERED":label,gain?new Color(.35f,1,.58f):Tint(type),!gain&&critical,0);
                }
                if(temp!=0)Emit(after,now.ActorId,temp,"TEMP",temp>0?"TEMP HP GAIN":tempLabel,
                    temp>0?new Color(.40f,.88f,1):new Color(.56f,.76f,1),hp==0&&temp<0&&critical,hp==0?0:.62f);
            }
            foreach(var attack in melee.Where(x=>!x.Attack.Hit))
                Emit(after,attack.TargetId,0,"MISS","MISS",new Color(.72f,.76f,.81f),false,0);
            foreach(var attack in ranged.Where(x=>!x.Attack.Hit))
                Emit(after,attack.TargetId,0,"MISS","MISS",new Color(.72f,.76f,.81f),false,0);
            foreach(var attack in divine.Where(x=>!x.Attack.Hit))
                Emit(after,attack.TargetId,0,"MISS","MISS",new Color(.72f,.76f,.81f),false,0);
        }
        private void Emit(Snapshot snapshot,string target,long amount,string metric,string label,Color color,bool critical,float offset)
        {
            var actor=snapshot.Actors.SingleOrDefault(x=>x.Id==target);if(actor==null||!CampfireTacticalWorld.CanDisplayActor(snapshot,target))return;
            var observed=new CampfireCombatPopup(target,snapshot.Revision,amount,metric,label,color,critical);
            Count++;history.Add(observed);if(history.Count>96)history.RemoveAt(0);
            var bubble=pool.FirstOrDefault(x=>!x.Root.gameObject.activeSelf);
            if(bubble==null&&pool.Count<24){bubble=CreateBubble();pool.Add(bubble);}
            if(bubble==null)bubble=pool.OrderByDescending(x=>x.Age).First();
            bubble.Origin=CampfireTacticalWorld.Position(snapshot,target)+Vector3.up*(2.35f+offset);
            bubble.Born=-1;bubble.Age=0;bubble.Color=color;
            // Alternate only presentation direction; never read or advance simulation RNG.
            bubble.ArcDirection=(Count&1)==0?1f:-1f;bubble.Root.gameObject.SetActive(true);
            string number=metric=="MISS"?"MISS":(amount>0?"+":"−")+Math.Abs(amount)+" "+metric;
            bubble.Critical=critical;bubble.Number=number;bubble.Label=label;
            string main=critical?"<size=84>"+number+"</size>":number;
            string display=(critical?"<size=42>CRITICAL</size>\n":"")+main+(metric=="MISS"?"":"\n<size=30>"+label+"</size>");
            bubble.Face.text=display;bubble.Face.color=color;
            foreach(var shadow in bubble.Outline){shadow.text=display;shadow.color=new Color(.02f,.025f,.03f,.95f);}
            ApplyFaceColor(bubble,1);Pose(bubble,0);
        }
        private Bubble CreateBubble()
        {
            var go=new GameObject("Native combat feedback");go.transform.SetParent(transform,false);
            var face=Text(go.transform,"Number",Vector3.zero);
            var offsets=new[]{new Vector3(-.018f,0,.01f),new Vector3(.018f,0,.01f),new Vector3(0,-.018f,.01f),new Vector3(0,.018f,.01f)};
            return new Bubble{Root=go.transform,Face=face,Outline=offsets.Select(x=>Text(go.transform,"Outline",x)).ToArray()};
        }
        private static TextMesh Text(Transform parent,string name,Vector3 position)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;
            var text=go.AddComponent<TextMesh>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            go.GetComponent<MeshRenderer>().sharedMaterial=text.font.material;
            text.fontSize=64;text.fontStyle=FontStyle.Bold;text.characterSize=.095f;text.anchor=TextAnchor.MiddleCenter;
            text.alignment=TextAlignment.Center;text.richText=true;text.lineSpacing=.85f;return text;
        }
        private static void ApplyFaceColor(Bubble bubble,float alpha)
        {
            if(!bubble.Critical) {var ordinary=bubble.Color;ordinary.a=alpha;bubble.Face.color=ordinary;return;}
            // Actual native criticals enlarge the number/header and use owner-requested
            // orange #FF9A32; the unchanged damage-type caption retains its element color.
            var orange=new Color(1,154f/255f,50f/255f,alpha);var element=bubble.Color;element.a=alpha;
            bubble.Face.color=Color.white;
            bubble.Face.text="<color=#"+ColorUtility.ToHtmlStringRGBA(orange)+"><size=42>CRITICAL</size>\n<size=84>"
                +bubble.Number+"</size></color>\n<color=#"+ColorUtility.ToHtmlStringRGBA(element)+"><size=30>"
                +bubble.Label+"</size></color>";
        }
        private void Pose(Bubble bubble,float age)
        {
            // A 1.6-second screen-facing arc: 0.85m lateral sweep, a ~0.87m
            // apex near 70% lifetime, then a small descent while the existing fade finishes.
            float t=Mathf.Clamp01(age/1.6f);
            Vector3 screenRight=feedbackCamera!=null?feedbackCamera.transform.right:Vector3.right;
            Vector3 screenUp=feedbackCamera!=null?feedbackCamera.transform.up:Vector3.up;
            float lateral=bubble.ArcDirection*.85f*t;
            float rise=t*(2.5f-1.8f*t);
            // Lift the number clear of the unit's flag, including on a wide shot.
            float unit=feedbackCamera!=null?Mathf.Clamp(feedbackCamera.orthographicSize/5.7f,.8f,2.6f):1;
            bubble.Root.position=bubble.Origin+screenRight*((bubble.ArcDirection*.32f+lateral)*unit)+screenUp*((.32f+rise)*unit);
            if(feedbackCamera!=null){
                bubble.Root.rotation=feedbackCamera.transform.rotation;
                float punch=1f+.25f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/.19f));
                bubble.Root.localScale=Vector3.one*(unit*.88f*punch);
                var v=feedbackCamera.WorldToViewportPoint(bubble.Root.position);
                if(v.z>0&&v.y>.83f&&v.y<1.02f){
                    v.y=.83f;bubble.Root.position=feedbackCamera.ViewportToWorldPoint(v);
                }
            }
        }
        private void Update()
        {
            foreach(var bubble in pool) {
                if(!bubble.Root.gameObject.activeSelf)continue;
                // Cosmetic age advances only by bounded presentation updates; synchronous
                // native work cannot consume the rest of a popup between rendered frames.
                float now=Time.realtimeSinceStartup;
                if(bubble.Born>=0)bubble.Age+=Mathf.Clamp(now-bubble.Born,0,.05f);
                bubble.Born=now;float age=bubble.Age;
                if(age>=1.6f){bubble.Root.gameObject.SetActive(false);continue;}
                Pose(bubble,age);float alpha=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((age-.85f)/.75f));
                ApplyFaceColor(bubble,alpha);
                foreach(var shadow in bubble.Outline)shadow.color=new Color(.02f,.025f,.03f,.95f*alpha);
            }
        }
    }
}
#endif
