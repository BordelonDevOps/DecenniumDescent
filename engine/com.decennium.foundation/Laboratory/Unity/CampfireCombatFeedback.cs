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
            public Transform Root, Actor;
            public TextMesh Face, Caption;
            public TextMesh[] Outline, CaptionOutline;
            public Vector3 Origin;
            public float Born, Age, Direction, Stack, GroupTop, Lifetime, HalfWidth;
            public CampfireCombatPopup Fact;
            public bool Linked;
            public bool Miss=>Fact.Metric=="MISS";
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
            var response=after.SourceProtective?.Last;
            bool interposed=response?.Accepted==true&&melee.Any(hit=>hit.Id==response.Offer.AttackId);
            bool guardian=CampfireGuardianProfile.IsSelected(after);
            var rite=guardian?after.HealingRites.FirstOrDefault(x=>x.Revision==after.Revision):null;
            var invocation=guardian?after.SourceInvocation?.Uses.FirstOrDefault(x=>x.Revision==after.Revision):null;
            var presence=guardian&&after.SourceBolstering?.Revision==after.Revision?after.SourceBolstering:null;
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
                    } else if(damage.Smite==null&&damage.Provenance!=null&&(Covers(old,now,damage.Total)
                        ||interposed&&response.Offer.AttackId==m[0].Id&&Covers(old,now,response.Offer.Damage-response.Transferred))) {
                        type=damage.Provenance.Source.DamageType;
                        bool sneak=damage.Provenance.AppliedFeatureIds.Contains("thief.engine.sneak-attack");
                        label=(sneak?SourceMeleeClassRules.ResolvedBackstab(before,after)?"BACKSTAB · ":"SNEAK ATTACK · ":"")+TypeLabel(type);tempLabel=label+" ABSORBED";
                    }
                } else if(m.Length==0&&r.Length==1&&t.Length==1&&t[0].EventId==r[0].Id&&Covers(old,now,r[0].Damage.AfterDefense)) {
                    type=t[0].DamageType;label=TypeLabel(type);tempLabel=label+" ABSORBED";
                } else if(m.Length==0&&r.Length==1&&t.Length==0&&Covers(old,now,r[0].Damage.AfterDefense)
                    &&after.RepeatingCrossbows.Any(x=>x.Id==r[0].WeaponId&&(x.ProfileId=="new.repeating-heavy-crossbow"
                        ||CampfireTenShotProfile.IsSelected(after)&&x.ProfileId==CampfireTenShotProfile.WeaponProfileId))) {
                    // Exact source weapon binding: SharedWorldRangedCombat and SharedOverwatchExecution
                    // both resolve this physical profile as piercing. No class/animation inference.
                    type="piercing";label="PIERCING";tempLabel="PIERCING ABSORBED";
                } else if(m.Length+r.Length==0&&t.Length==1&&Covers(old,now,t[0].Effective)) {
                    type=t[0].DamageType;label=TypeLabel(type);tempLabel=label+" ABSORBED";
                }
                // The transferred amount is not a second weapon hit or a critical.
                // Only the actual post-settlement HP / temporary HP deltas become numbers.
                if(interposed&&now.ActorId==CampfireSourceRosterContent.Paladin){
                    critical=false;label="INTERPOSED";tempLabel="INTERPOSED";type="";
                }else if(interposed&&now.ActorId==response.Offer.TargetId){
                    if(hp==0&&temp==0&&response.Transferred==response.Offer.Damage)
                        Emit(after,now.ActorId,0,"PROTECTED","INTERPOSE",new Color(.56f,.91f,1),false,0);
                    else if(label=="HP LOSS")label="AFTER INTERPOSE";
                }
                if(hp!=0) {
                    bool gain=hp>0;
                    bool riteHeal=gain&&rite?.TargetId==now.ActorId;
                    bool invoked=gain&&invocation!=null&&invocation.Recipients.Any(x=>x.TargetId==now.ActorId&&x.ActualGain>0);
                    bool assisted=(riteHeal||invoked)&&after.MercyHealing.Any(x=>x.Revision==after.Revision
                        &&x.ProducerTargetId==now.ActorId&&x.ActualGain>0);
                    var latest=gain&&after.SourceChant!=null&&CampfireChantProfile.Healing(after)
                        ?after.Receipts.LastOrDefault():null;
                    bool chanted=latest?.Revision==after.Revision&&CampfireChantCommands.Own(CommandHistory.Read(latest).Kind);
                    string recovery=riteHeal?"HEALING RITE":invoked?"DIVINE INVOCATION":chanted?"SACRED CHANT":"RECOVERED";
                    if(gain&&after.SourceTrauma?.LastOrDefault() is SourceTraumaUse aid
                        &&aid.Revision==after.Revision&&aid.TargetId==now.ActorId)recovery="TRAUMA RESPONSE";
                    if(assisted)recovery=(invoked?"INVOCATION":recovery)+" + MERCY";
                    Emit(after,now.ActorId,hp,"HP",gain?recovery:label,
                        gain?new Color(.35f,1,.58f):label=="INTERPOSED"?new Color(.56f,.88f,1):Tint(type),
                        !gain&&critical,0,(riteHeal||invoked||chanted) ? .32f : 0);
                }
                if(temp!=0){
                    bool bolstered=temp>0&&presence!=null&&CampfireGuardianProfile.Recipients(presence.Mask).Contains(now.ActorId);
                    if(guardian&&temp<0&&tempLabel=="TEMP HP LOSS"&&before.SourceBolstering?.OwnedMask>0
                        &&after.SourceBolstering?.OwnedMask==0&&after.Encounter?.CurrentActor==CampfireSourceRosterContent.Paladin
                        &&before.Encounter?.TurnOrdinal!=after.Encounter?.TurnOrdinal
                        &&CampfireGuardianProfile.Recipients(before.SourceBolstering.OwnedMask).Contains(now.ActorId))
                        tempLabel="BOLSTER EXPIRED";
                    Emit(after,now.ActorId,temp,"TEMP",bolstered?"BOLSTERED":temp>0?"TEMP HP GAIN":tempLabel,
                        temp>0?new Color(.40f,.88f,1):new Color(.56f,.76f,1),hp==0&&temp<0&&critical,hp==0?0:.62f,bolstered?.31f:0);
                }
            }
            foreach(var attack in melee.Where(x=>!x.Attack.Hit)){
                bool visible=CampfireAmbushView.VisibleDefense(before,after,attack,out var defense);
                if(visible&&defense.GuardPrevented)
                    Emit(after,attack.TargetId,0,"GUARD","FIRST ATTACK",new Color(1,.86f,.48f),false,0);
                else if(visible&&defense.Blocked)
                    Emit(after,attack.TargetId,0,"BLOCK","SHIELD",new Color(.57f,.89f,1),false,0);
                else Emit(after,attack.TargetId,0,"MISS","MISS",new Color(.72f,.76f,.81f),false,0);
            }
            foreach(var attack in ranged.Where(x=>!x.Attack.Hit))
                Emit(after,attack.TargetId,0,"MISS","MISS",new Color(.72f,.76f,.81f),false,0);
            foreach(var attack in divine.Where(x=>!x.Attack.Hit))
                Emit(after,attack.TargetId,0,"MISS","MISS",new Color(.72f,.76f,.81f),false,0);
            if(CampfireCommanderProfile.IsSelected(after)){
                var volley=after.SuppressionFireVolleys.LastOrDefault(x=>x.Revision==after.Revision);
                if(volley!=null)foreach(var result in volley.Targets){
                    if(!CampfireTacticalWorld.CanDisplayActor(after,result.TargetActorId))continue;
                    Emit(after,result.TargetActorId,0,"SUPPRESSION",result.SaveSucceeded?"SAVED":"SLOWED",
                        result.SaveSucceeded?new Color(.7f,.83f,1):new Color(1,.72f,.35f),false,.8f,.21f);
                }
            }
            if(after.SourceTrauma?.LastOrDefault() is SourceTraumaUse kit&&kit.Revision==after.Revision&&kit.ActualGain==0)
                Emit(after,kit.TargetId,0,"STABLE","0 HP",new Color(.55f,1,.84f),false,0,.23f);
            var ward=after.SourceWard;
            if(ward?.Strain?.LastCastRevision==after.Revision&&after.Receipts.Length>0){
                var spell=CommandHistory.Read(after.Receipts[after.Receipts.Length-1]);
                if(spell.Kind==CommandKind.CastSpareTheDying)
                    Emit(after,spell.Target,0,"STABLE","0 HP",new Color(.55f,1,.84f),false,0,.23f);
                else if(spell.Kind==CommandKind.CastSanctuary)
                    Emit(after,spell.Target,0,"SANCTUARY","WIS DC "+ward.SanctuaryDc,new Color(1,.90f,.55f),false,0,.23f);
                else if(spell.Kind==CommandKind.CastArcaneWard||spell.Kind==CommandKind.CastShield)
                    Emit(after,spell.Target,0,spell.Kind==CommandKind.CastShield?"SHIELD":"WARD",
                        spell.Kind==CommandKind.CastShield?"+5 AC":"+1 AC",new Color(.52f,.83f,1),false,0,.15f);
            }
            var challenge=after.SourceChallenge;
            if(guardian&&challenge?.Revision==after.Revision)
                Emit(after,challenge.TargetId,0,"CHALLENGE",challenge.Success?"RESISTED":"WIS SAVE FAILED",
                    challenge.Success?new Color(.84f,.83f,.79f):new Color(1,.76f,.33f),false,0,.265f);
            if(CampfireFeintProfile.IsSelected(after)){
                foreach(var use in after.SourceFeints)
                    if(use.Revision==after.Revision)
                        Emit(after,use.TargetId,0,"FEINT",use.Success?"SUCCESS":"FAILED",
                            use.Success?new Color(.51f,1,.84f):new Color(.88f,.73f,.97f),false,0);
            }
        }
        private void Emit(Snapshot snapshot,string target,long amount,string metric,string label,Color color,bool critical,float offset,float delay=0)
        {
            if(!snapshot.Actors.Any(x=>x.Id==target)||!CampfireTacticalWorld.TryPresentedPosition(snapshot,target,out var position))return;
            var observed=new CampfireCombatPopup(target,snapshot.Revision,amount,metric,label,color,critical);
            Count++;history.Add(observed);if(history.Count>96)history.RemoveAt(0);
            var bubble=pool.FirstOrDefault(x=>!x.Root.gameObject.activeSelf);
            if(bubble==null&&pool.Count<24){bubble=CreateBubble();pool.Add(bubble);}
            if(bubble==null)bubble=pool.OrderByDescending(x=>x.Age).First();
            bubble.Root.gameObject.SetActive(false);
            bubble.Fact=observed;
            bubble.Actor=transform.Find(CampfireAmbushView.Name(target));
            bubble.Origin=position+Vector3.up*2.4f;
            // Keep the exact fact on commit. Bring up the glyph at gesture contact.
            bubble.Born=-1;bubble.Age=-delay;
            bubble.Lifetime=critical?1.86f:bubble.Miss?1.44f:1.62f;
            // Keep simultaneous TEMP, fire and normal losses distinct. They share an
            // arc direction and occupy separate rows, never an invented sum.
            bubble.Direction=(Count&1)==0?1:-1;
            var response=snapshot.SourceProtective?.Last;
            bool transfer=response?.Revision==snapshot.Revision&&response.Accepted;
            bubble.Linked=CampfireProtectiveProfile.IsSelected(snapshot)&&CampfireSourceScenario.Party.Contains(target)
                &&(transfer||snapshot.SourceBolstering?.Revision==snapshot.Revision
                    ||snapshot.SourceInvocation?.Uses.Any(u=>u.Revision==snapshot.Revision)==true);
            if(feedbackCamera){
                float x=feedbackCamera.WorldToViewportPoint(bubble.Origin).x;
                if(x<.25f||x>.75f)bubble.Direction=x<.5f?1:-1;
                else if(bubble.Linked){
                    bubble.Direction=x<.58f?-1:1;
                    if(transfer&&CampfireTacticalWorld.TryPresentedPosition(snapshot,response.Offer.AttackerId,out var attacker))
                        bubble.Direction=x<feedbackCamera.WorldToViewportPoint(attacker).x?-1:1;
                }
            }
            bubble.Stack=offset>0?58:0;
            foreach(var prior in pool){
                if(!prior.Root.gameObject.activeSelf||prior.Fact.TargetId!=target)continue;
                if(prior.Fact.Revision==observed.Revision){
                    bubble.Direction=prior.Direction;
                    bubble.Stack=Mathf.Max(bubble.Stack,prior.Stack+(prior.Fact.Critical||critical?88:61));
                }else if(prior.Age<.6f)bubble.Direction=-prior.Direction;
            }
            bubble.GroupTop=bubble.Stack;
            if(bubble.Stack>0)foreach(var prior in pool)
                if(prior.Root.gameObject.activeSelf&&prior.Fact.TargetId==target&&prior.Fact.Revision==observed.Revision)
                    prior.GroupTop=bubble.Stack;
            // Shape the text once. The fade changes vertex tint, even for criticals.
            // Label and total remain the exact retained facts, including mixed Smite.
            string number=bubble.Miss?"MISS":(amount>0?"+":"−")+Math.Abs(amount);
            string headline=metric=="FEINT"?"<size=44><i>FEINT</i></size>"
                :metric=="STABLE"||metric=="WARD"||metric=="SHIELD"||metric=="SANCTUARY"?"<size=37><i>"+metric+"</i></size>"
                :metric=="BLOCK"||metric=="GUARD"?"<size=49><i>"+metric+"</i></size>"
                :metric=="PROTECTED"?"<size=36><i>PROTECTED</i></size>"
                :metric=="CHALLENGE"?"<size=38><i>CHALLENGE</i></size>"
                :bubble.Miss?"<size=48><i>"+number+"</i></size>"
                :(critical?"<size=26>CRITICAL</size>\n":"")
                    +"<size="+(critical?88:66)+">"+number+"</size> <size=28>"+metric+"</size>";
            SetLine(bubble.Face,bubble.Outline,headline);
            bubble.Caption.transform.parent.gameObject.SetActive(!bubble.Miss);
            if(!bubble.Miss){
                string caption=label.Length>24?label.Replace(" + ","\n+ ").Replace(" · ","\n"):label;
                if(bubble.Linked)caption=CampfireAmbushView.Name(target).ToUpperInvariant()+" · "+caption;
                SetLine(bubble.Caption,bubble.CaptionOutline,caption);
                bubble.Caption.transform.parent.localPosition=Vector3.down*((critical?35:23)+(caption.Contains("\n")?7:0));
            }
            bubble.HalfWidth=bubble.Linked?89:metric=="CHALLENGE"||metric=="PROTECTED"?80:Mathf.Clamp(label.Length*4.4f,critical?66:50,122);
            bubble.Root.gameObject.SetActive(true);
            Pose(bubble,bubble.Age);
        }

        private static void SetLine(TextMesh face,TextMesh[] outline,string text)
        {
            face.text=text;
            foreach(var edge in outline)edge.text=text;
        }

        private Bubble CreateBubble()
        {
            var root=new GameObject("Native combat feedback").transform;
            root.SetParent(transform,false);
            var caption=new GameObject("Outcome").transform;
            caption.SetParent(root,false);
            TextMesh[] Stroke(Transform parent,int size,float radius)=>new[]{
                Text(parent,"Outline",new Vector3(-radius,0,.1f),size,6),
                Text(parent,"Outline",new Vector3(radius,0,.1f),size,6),
                Text(parent,"Outline",new Vector3(0,radius,.1f),size,6),
                Text(parent,"Shadow",new Vector3(0,-radius*1.65f,.1f),size,6)
            };
            return new Bubble{Root=root,Face=Text(root,"Number",Vector3.zero,66,7),Outline=Stroke(root,66,1.45f),
                Caption=Text(caption,"Damage type",Vector3.zero,26,7),CaptionOutline=Stroke(caption,26,1.05f)};
        }

        internal static TextMesh Text(Transform parent,string name,Vector3 position,int size,int order)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;
            var text=go.AddComponent<TextMesh>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var renderer=go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=text.font.material;
            renderer.sortingOrder=order;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            // Two font texels per reference pixel, then scale the entire anchored
            // group by camera world units per pixel. No UI hit surfaces.
            text.fontSize=size;text.fontStyle=FontStyle.Bold;text.characterSize=5f;text.anchor=TextAnchor.MiddleCenter;
            text.alignment=TextAlignment.Center;text.richText=true;text.lineSpacing=.9f;return text;
        }

        private static void TintLine(TextMesh face,TextMesh[] outline,Color tint,float alpha)
        {
            tint.a=alpha;face.color=tint;
            var dark=new Color(.029f,.022f,.033f,.96f*alpha);
            foreach(var edge in outline)edge.color=dark;
        }

        private void Pose(Bubble b,float age)
        {
            var camera=feedbackCamera;
            float t=Mathf.Clamp01(age/b.Lifetime);
            bool critical=b.Fact.Critical;
            float alpha=age<0?0:1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.66f,1,t));
            // The number punches outward at impact. Let the smaller source line
            // follow it in, with its own element color beneath an orange critical.
            TintLine(b.Face,b.Outline,critical?new Color(1,154f/255f,50f/255f):b.Fact.Color,alpha);
            if(!b.Miss)TintLine(b.Caption,b.CaptionOutline,b.Fact.Color,
                alpha*Mathf.SmoothStep(.55f,1,Mathf.Clamp01(age/.105f)));
            if(!camera){b.Root.position=b.Origin;b.Root.localScale=Vector3.one*.015f;return;}
            int height=Mathf.Max(1,camera.pixelHeight);
            float unit=Mathf.Clamp(height/800f,.9f,1.55f);
            float pixel=2*camera.orthographicSize/height;
            float impulse=Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/.195f));
            float scale=1+impulse*(critical?.32f:b.Miss?.1f:.22f);
            // A fast upward launch, slowing through the apex and dropping as
            // the text fades. A miss glances farther to the side.
            float sweep=(12+(b.Miss?79:58)*t)*b.Direction;
            float lift=(critical?85:b.Miss?41:60)*t*(3f-2.24f*t);
            float rise=(critical?48:b.Miss?21:34)+lift+b.Stack;
            var screen=camera.WorldToScreenPoint(b.Origin);
            if(screen.z>0&&screen.x>=0&&screen.x<=camera.pixelWidth&&screen.y>=0&&screen.y<=height){
                float margin=Mathf.Min(camera.pixelWidth*.45f,b.HalfWidth*unit*scale);
                // Reserve the centered target card (265 wide, bottom at ~139)
                // throughout the sweep, even while it fades in after impact.
                // Match the HUD scale, independent of camera zoom. Blend at
                // the outer edge so camera motion cannot snap the arc down.
                float hudScale=Mathf.Max(1f,height/900f);
                float edge=133*hudScale+(b.HalfWidth+92)*unit;
                float distance=Mathf.Abs(screen.x-camera.pixelWidth*.5f);
                float overlap=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(edge,edge+42*unit,distance));
                float reserved=Mathf.Lerp(Mathf.Max(69*hudScale,height*.13f),152*hudScale,overlap);
                float room=(height-reserved-screen.y)/unit-(critical?36:17);
                float peak=(critical||b.GroupTop>0?134:b.Miss?63:95)+b.GroupTop;
                float excess=Mathf.Max(0,peak-room);
                if(excess>0){
                    float direction=screen.x>camera.pixelWidth*.72f?-1:screen.x<camera.pixelWidth*.28f?1:b.Direction;
                    float side=Mathf.SmoothStep(0,1,Mathf.Clamp01(excess/46f));
                    sweep=Mathf.Lerp(sweep,direction*(b.HalfWidth+46+30*t),side);
                    rise-=excess;
                }
                if(b.Linked){
                    // Adjacent party members often stand in a column. Keep labels at
                    // shoulder height on one open flank, spaced below the target card
                    // by projected depth rather than folding every arc to the same Y.
                    var shoulder=camera.WorldToScreenPoint(b.Origin-Vector3.up*1.3f);
                    sweep=b.Direction*(110+34*t);
                    float top=height-reserved-42*unit;
                    foreach(var other in pool){
                        if(other==b||!other.Linked||!other.Root.gameObject.activeSelf
                            ||other.Fact.Revision!=b.Fact.Revision||other.Direction!=b.Direction
                            ||other.Fact.TargetId==b.Fact.TargetId||other.Stack>0)continue;
                        var neighbor=camera.WorldToScreenPoint(other.Origin-Vector3.up*1.3f);
                        if(Mathf.Abs(neighbor.x-shoulder.x)>175*unit)continue;
                        if(neighbor.y>shoulder.y||neighbor.y==shoulder.y&&neighbor.x<shoulder.x)
                            top-=(78+other.GroupTop)*unit;
                    }
                    float lane=Mathf.Min(top-(32+b.GroupTop)*unit,shoulder.y);
                    float y=lane+(.37f*lift+b.Stack)*unit;
                    rise=(Mathf.Max(183*hudScale,Mathf.Min(y,top))-screen.y)/unit;
                }
                sweep=(Mathf.Clamp(screen.x+sweep*unit,margin,camera.pixelWidth-margin)-screen.x)/unit;
            }
            var frame=camera.transform;
            b.Root.SetPositionAndRotation(b.Origin+(frame.right*sweep+frame.up*rise)*(unit*pixel),frame.rotation);
            b.Root.localScale=Vector3.one*(unit*pixel*scale);
        }

        private void LateUpdate()
        {
            float now=Time.realtimeSinceStartup;
            foreach(var bubble in pool){
                if(!bubble.Root.gameObject.activeSelf)continue;
                // Never follow an enemy after contact breaks. Keep the number
                // anchored to the observed impact, even if its actor moves on.
                if(bubble.Actor&&!bubble.Actor.gameObject.activeInHierarchy){
                    bubble.Root.gameObject.SetActive(false);continue;
                }
                if(bubble.Born>=0)bubble.Age+=Mathf.Clamp(now-bubble.Born,0,.05f);
                bubble.Born=now;
                if(bubble.Age>=bubble.Lifetime){bubble.Root.gameObject.SetActive(false);continue;}
                Pose(bubble,bubble.Age);
            }
        }
    }
}
#endif
