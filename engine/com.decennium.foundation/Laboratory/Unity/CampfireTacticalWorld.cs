#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Presentation only: maps native cells to XZ, animates committed state and submits assessed options.</summary>
    public sealed partial class CampfireTacticalWorld : MonoBehaviour
    {
        [SerializeField] private CampfireAmbushView view;
        [SerializeField] private Camera tacticalCamera;
        [SerializeField] private GameObject[] models = Array.Empty<GameObject>();
        [SerializeField] private UnityEngine.Rendering.RenderPipelineAsset scenePipeline;
        private UnityEngine.Rendering.RenderPipelineAsset previousPipeline;
        private const float Cell = 2.15f;
        private const float ApproachCameraPitch = 40f, ApproachMinimumZoom = 2.65f;
        private sealed class Body
        {
            public string Id; public Transform Root; public CapsuleCollider PickCollider; public Transform Visual; public Animator Animator; public LineRenderer Ring;
            public Quaternion VisualRotation; public string Animation;
            public Vector3 Destination, WalkStart; public Quaternion Bearing;
            public Vector3[] CunningPoints; public float CunningDistance;
            // On the scouted map, carry speed between published edges. A bend
            // is an already paid vertex, never a predicted world position.
            public bool Striding, AlignAtStart, OpenLeft;
            public long PaidThrough=-1;
            // Manual routes allow one bend. A rapid sequence of external
            // displacements can publish more than one before a slow frame.
            public readonly List<Vector3> Bends=new List<Vector3>(2);
            public bool ToBend=>Bends.Count!=0;
            public Vector3 Bend=>Bends[0];
            public Vector3 AfterBend=>Bends.Count>1?Bends[1]:Destination;
            public Vector3 ExitDirection;
            public float Speed, Cruise, Turn, PivotAngle, Pivot;
            public float WalkBegan, WalkDuration; public long Hp; public bool Dead; public float HitUntil, ActionUntil;
            public string ActionAnimation; public bool ActionPending, HitPending; public TextMesh Label; public Renderer[] Renderers;
            public Transform HealthFlag, SelectionFlag;
            public bool Scouted;
            public LineRenderer HealthTrack, HealthFill, Chevron;
            public float FlagFraction, FlagUnit;
        }
        private readonly Dictionary<string, Body> bodies = new Dictionary<string, Body>();
        private readonly List<Material> materials = new List<Material>();
        private readonly List<Texture2D> textures = new List<Texture2D>();
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<GameObject> moveMarkers = new List<GameObject>();
        private sealed class BoltVisual
        {
            public LineRenderer Line; public Vector3 Start, End; public string Attacker, Target;
            public float Born, Duration; public bool Pending, Released;
        }
        private readonly List<BoltVisual> bolts = new List<BoltVisual>();
        private Material boltMaterial;
        private readonly HashSet<string> presentedBolts=new HashSet<string>(StringComparer.Ordinal);
        private readonly Queue<string> presentedBoltOrder=new Queue<string>();
        public int VisibleBoltCount=>bolts.Count(x=>x.Line.gameObject.activeSelf&&x.Line.enabled);
        public long BoltPresentationCount { get; private set; }
        public string LastBoltOutcome { get; private set; } = "";
        private long revision = -1;
        private string selection;
        private Vector3 focus = new Vector3(.767f, .3f, -4.9f);
        private float yaw = 35, zoom = 8.2f;
        private Vector3 displayedFocus, focusVelocity;
        private float displayedYaw, displayedZoom, yawVelocity, zoomVelocity;
        private bool manualPan, wasManualPan;
        private Light fire;
        private bool subscribed;
        private CampfireCombatFeedback combatFeedback;
        private CampfirePointAndClick navigation;
        private LineRenderer routeLine;
        private LineRenderer aimOutline;
        private readonly List<Vector2Int> pointerRoute=new List<Vector2Int>();
        private long pointerRouteRevision=-1;
        private string pointerRouteActor,pointerRouteTarget,pointerRouteHint;
        private CommandKind? pointerRouteKind;
        private int pointerRouteX,pointerRouteY,pointerBudgetSteps;
        private bool pointerRouteValid;
        private Vector2? heldPointer;
        private LineRenderer fireOutline;
        private Material healthTrack, healthFill, selectionAccent;
        private string hoverActor;
        private long hoverRevision=-1;
        private bool hoverInitialized;
        public CampfirePointAndClick Navigation=>navigation;
        public int ScoutedEnemyCount=>bodies.Values.Count(b=>b.Scouted&&b.Root.gameObject.activeInHierarchy);
        public string[] ScoutedEnemyActors=>bodies.Values.Where(b=>b.Scouted&&b.Root.gameObject.activeInHierarchy).Select(b=>b.Id).OrderBy(id=>id,StringComparer.Ordinal).ToArray();
        public int VisibleEnemyHealthFlagCount=>bodies.Values.Count(b=>b.HealthFlag!=null&&b.HealthFlag.gameObject.activeInHierarchy);
        public string[] VisibleEnemyHealthFlagActors=>bodies.Values.Where(b=>b.HealthFlag!=null&&b.HealthFlag.gameObject.activeInHierarchy).Select(b=>b.Id).OrderBy(id=>id,StringComparer.Ordinal).ToArray();
        public long CombatPopupCount=>combatFeedback?.Count??0;
        public int ActiveCombatPopupCount=>combatFeedback?.ActiveCount??0;
        public IReadOnlyList<CampfireCombatPopup> CombatPopupHistory=>combatFeedback==null?Array.Empty<CampfireCombatPopup>():combatFeedback.History;
        public string LastCombatPopupTarget=>combatFeedback?.Last?.TargetId??"";
        public long LastCombatPopupAmount=>combatFeedback?.Last?.Amount??0;
        public string LastCombatPopupLabel=>combatFeedback?.Last?.Label??"";
        public Color LastCombatPopupColor=>combatFeedback?.Last?.Color??Color.clear;
        public bool LastCombatPopupCritical=>combatFeedback?.Last?.Critical??false;
        public void Configure(CampfireAmbushView host, Camera camera, GameObject[] prefabs, UnityEngine.Rendering.RenderPipelineAsset pipeline)
        { view = host; tacticalCamera = camera; models = prefabs; scenePipeline = pipeline; }
        private void Awake(){previousPipeline=QualitySettings.renderPipeline;if(scenePipeline!=null)QualitySettings.renderPipeline=scenePipeline;combatFeedback=gameObject.AddComponent<CampfireCombatFeedback>();combatFeedback.Configure(tacticalCamera);navigation=gameObject.AddComponent<CampfirePointAndClick>();navigation.Configure(view,ReadyForNextStep);}
        // Overlap the next single native submission with the end of the
        // displayed edge. Only ground routes can lead. A bend must still be
        // visited exactly, even if the worker finishes before the foot lands.
        private bool ReadyForNextStep(string id)
        {
            if(!bodies.TryGetValue(id,out var b)||b.ToBend)return false;
            var remaining=b.Destination-b.Root.position;
            if(!b.Striding)return remaining.sqrMagnitude<.0025f;
            if(b.WalkDuration<=0)return true;
            if(navigation.TargetActor!=""||navigation.PlannedCells.Count==0)return false;
            var a=navigation.PlannedCells[0];
            var endpoint=Position(a.x,a.y);
            if((endpoint-b.Destination).sqrMagnitude>=.001f)
                return (Vector3.Dot(remaining.normalized,(endpoint-b.Destination).normalized)>.999f
                    ||Vector3.Dot(b.ExitDirection,(endpoint-b.Destination).normalized)>.999f)
                    &&view.Snapshot.WorldTraversals.Any(t=>t.ActorId==id&&t.ToX==a.x&&t.ToY==a.y);

            float limit=view.Snapshot.Encounter==null?.91f:.42f;
            if(remaining.sqrMagnitude>=Cell*Cell*limit*limit||!navigation.TryTurnAhead(id,out var turn))return false;
            var exit=new Vector3(turn.x,0,turn.y).normalized;
            if(Vector3.Dot(remaining.normalized,exit)<-.01f)return false;
            b.ExitDirection=exit;
            return true;
        }
        public static Vector3 Position(int x, int y) => new Vector3((x - 2) * Cell, 0, (y - 2) * Cell);
        // Keep native pixel resolution, the character shadows and the directional key.
        // Avoid four coverage samples and six extra point-light shadow passes on
        // the 2 GB integrated reference GPU. This camera belongs to the demo.
        private bool compactGraphics,previousMsaa,previousHdr;
        private void Start()
        {
            if(view == null || tacticalCamera == null || models.Length != 10 || models.Any(x => x == null))
                throw new InvalidOperationException("Campfire scene needs its source host, camera and all ten supplied model prefabs.");
            ConfigurePlayback();
            compactGraphics=SystemInfo.graphicsMemorySize>0&&SystemInfo.graphicsMemorySize<=2048;
            if(compactGraphics){
                previousMsaa=tacticalCamera.allowMSAA;previousHdr=tacticalCamera.allowHDR;
                tacticalCamera.allowMSAA=false;tacticalCamera.allowHDR=false;
            }
            if(measureFrames)Debug.Log($"CampfireGraphics compact={compactGraphics} memoryMB={SystemInfo.graphicsMemorySize} resolution={Screen.width}x{Screen.height}");
            EnsureEnvironment(view.Snapshot);
            routeLine=Line("Selected movement route",Vector3.zero,Vector3.zero,Material("Route preview",Color.white,true),.045f);
            routeLine.startColor=new Color(.29f,.86f,1,.92f);routeLine.endColor=GuideTeal;
            routeLine.numCornerVertices=4;routeLine.enabled=false;
            aimOutline=Line("Ability target preview",Vector3.zero,Vector3.zero,Material("Target preview",Color.white,true),.065f);aimOutline.loop=true;aimOutline.enabled=false;
            fireOutline=Line("Native campfire danger",Vector3.zero,Vector3.zero,Material("Fire danger",new Color(1,.18f,.08f,.85f),true),.07f);fireOutline.loop=true;fireOutline.positionCount=4;
            UpdateFireOutline(view.Snapshot);
            CameraPose(true);
            BuildCampAudio();
            Subscribe();
        }
        private void Subscribe(){if(!subscribed&&view!=null){view.CommandCommitted+=ShowCommand;view.StateCommitted+=ShowState;view.StateReplaced+=ShowReplacement;view.ActorFocusRequested+=FocusActor;view.CampsiteFocusRequested+=FocusCampsite;view.CameraRequested+=CameraControl;view.NavigationCancelled+=ForgetPointer;subscribed=true;}}
        private void OnEnable(){Subscribe();if(bodies.Count>0){var restored=view?.Snapshot;if(restored!=null)ShowReplacement(restored);}}
        private void OnDisable(){FlushFrames();lastFrame=0;ResetCharacterMotion();HideTacticalGuides();ClearBolts();ClearChantEffects();if(subscribed&&view!=null){view.CommandCommitted-=ShowCommand;view.StateCommitted-=ShowState;view.StateReplaced-=ShowReplacement;view.ActorFocusRequested-=FocusActor;view.CampsiteFocusRequested-=FocusCampsite;view.CameraRequested-=CameraControl;view.NavigationCancelled-=ForgetPointer;}subscribed=false;}
        private void ShowState(Snapshot before,Snapshot after)=>PresentCommit(before,after);
        private void ShowReplacement(Snapshot restored)
        {
            // Revision identifies a commit within one history, not a different loaded history.
            revision=-1;selection=null;hoverInitialized=false;heldPointer=null;ClearPointerPreview();
            shownShot=pointerShot=default;primaryForecast=null;DropCameraAim();
            ClearChantEffects();
            combatFeedback?.ClearVisible();ClearBolts();
            if(routeLine!=null)routeLine.enabled=false;
            Synchronize(restored,true);
            if(IsWaystation){
                playerFramed=false;FrameRestoredParty(restored);
                if(!PresentOffer(restored,true)&&restored.Encounter!=null&&view.FollowAction)FrameVisibleField(restored);
                CameraPose(true);
            }
        }
        private void ShowCommand(Command command)
        {
            if(view.Snapshot==null)return;
            Synchronize(view.Snapshot);
            if(!bodies.TryGetValue(command.Actor,out var body))return;
            // A protective decision holds the weapon over the attacker's
            // shoulder. PresentCommit releases that same swing after the choice.
            if(view.Snapshot.SourceProtective?.Pending?.AttackerId==command.Actor)return;
            var ward=view.Snapshot.SourceWard;
            // Neither a declaration awaiting Shield nor a failed Sanctuary
            // save is a strike. The resumed attack plays its own contact once.
            if(ward!=null&&((ward.PendingRevision>0&&ward.PendingAttacker==command.Actor)
                ||(ward.SaveRevision==view.Snapshot.Revision&&ward.SaveDamage==0
                    &&!ward.SavePassed&&ward.SaveActor==command.Actor)))return;
            string clip=null;
            if(command.Kind==CommandKind.AttackMeleeWeapon||command.Kind==CommandKind.RespondOpportunityAttack&&command.Combat.Choice)
                clip=CampfireSourceScenario.Enemies.Contains(command.Actor)?"HeavyBlow":command.Actor==CampfireSourceRosterContent.Soldier?"PointCommand":"MeleeSlash";
            if(command.Kind==CommandKind.AttackCreatureFeature)clip="HeavyBlow";
            if(command.Kind==CommandKind.AttackRepeatingCrossbow||command.Kind==CommandKind.WarningShot||command.Kind==CommandKind.CoveringFire||command.Kind==CommandKind.RespondOverwatch&&command.Combat.Choice)clip="CrossbowFire";
            if(command.Kind==CommandKind.SniperShot)clip="SniperShot";
            if(command.Kind==CommandKind.TacticalAssessment)clip="PointCommand";
            if(command.Kind==CommandKind.SuppressionFire){
                clip="CrossbowFire";
                Vector3 toward=Position(command.X,command.Y)-body.Destination;
                toward.y=0;
                if(toward.sqrMagnitude>.001f)body.Bearing=Quaternion.LookRotation(toward);
            }
            if(command.Kind==CommandKind.UseFeint)clip=command.X==(int)CharacterAbility.Charisma?"FeintBait":"FeintBlade";
            if(command.Kind==CommandKind.UseRighteousChallenge)clip="Challenge";
            if(command.Kind==CommandKind.UseBolsteringPresence)clip="Bolster";
            if(command.Kind==CommandKind.UseProtectiveStance||command.Kind==CommandKind.TakeGuard)clip="Protect";
            if(command.Kind==CommandKind.ReloadRepeatingCrossbow)clip="Reload";
            if(command.Kind==CommandKind.ResolveMercifulSmite&&!command.MercifulSmite.Declined)clip="Smite";
            if(command.Kind==CommandKind.UseLayOnHands||command.Kind==CommandKind.UseHealingRite)clip="Heal";
            if(command.Kind==CommandKind.UseDivineInvocation)clip="Invocation";
            if(command.Kind==CommandKind.CastArcaneWard||command.Kind==CommandKind.CastSanctuary||command.Kind==CommandKind.CastShield)clip="Cast";
            if(command.Kind==CommandKind.CastSpareTheDying||command.Kind==CommandKind.UseTraumaResponse)clip="Heal";
            if(command.Kind==CommandKind.StartSacredChant||command.Kind==CommandKind.MaintainSacredChant){
                clip="Chant";chantBegan=Time.unscaledTime;chantOrigin=body.Destination;
            }
            if(command.Kind==CommandKind.CastKnownSpell||command.Kind==CommandKind.UseDivineSmite)clip="Cast";
            if(command.Kind==CommandKind.UseConsecrate)clip="Consecrate";
            if(command.Kind==CommandKind.BeginPoisonPreparation||command.Kind==CommandKind.ApplyPreparedPoison)clip="ApplyPoison";
            if(command.Kind==CommandKind.DoffPortableShield||command.Kind==CommandKind.HandlePortableEquipment)clip="Interact";
            if(clip==null)return;
            body.Animation=null;body.ActionAnimation=clip;body.ActionPending=true;
            if(AutoCamera&&!IsFollowingAttack&&CampfireGuardianProfile.IsSelected(view.Snapshot))
                FrameSupportAction(command,body.Destination);
            // Contact already has a presentation clock. Keep the wind-up on that
            // clock even when the command arrives after this frame's Update.
            if(!shotInFlight&&impactAfter?.Revision==view.Snapshot.Revision&&command.Target==impactActor){
                body.ActionUntil=impactAt-MeleeContact+.85f;body.ActionPending=false;
            }
            // A reaction command targets the offer. Face the visible actor in the
            // settled attack record, never the offer id or a scouted silhouette.
            var targetId=command.Kind==CommandKind.RespondOverwatch
                ?view.Snapshot.RangedAttacks.FirstOrDefault(x=>x.Revision==view.Snapshot.Revision
                    &&x.AttackerId==command.Actor&&x.Damage.Amendment?.AttackKind=="overwatch")?.TargetId
                :command.Target;
            if(!string.IsNullOrEmpty(targetId)&&bodies.TryGetValue(targetId,out var target)
                &&body.Root.gameObject.activeSelf&&target.Root.gameObject.activeSelf&&!target.Scouted)
            {Vector3 direction=target.Destination-body.Destination;if(direction.sqrMagnitude>.001f)body.Bearing=Quaternion.LookRotation(direction);}
        }
        // Endpoints and HIT/MISS come only from new settled native records. This tracer has
        // no collider, trajectory query, hit callback, simulation clock or random-number use.
        private void RecordBolts(Snapshot before,Snapshot after)
        {
            if(before==null||after==null||after.Revision<=before.Revision)return;
            foreach(var shot in after.RangedAttacks.Where(x=>x.Revision==after.Revision
                &&x.AttackerId==CampfireSourceRosterContent.Soldier&&!before.RangedAttacks.Any(y=>y.Id==x.Id)))
            {
                string kind=shot.Damage.Amendment?.AttackKind;
                if(kind!="ordinary"&&kind!="sniper"&&kind!="warning"&&kind!="covering"&&kind!="overwatch")continue;
                if(presentedBolts.Contains(shot.Id))continue;
                if(!TryPresentedPosition(after,shot.AttackerId,out var origin)||!TryPresentedPosition(after,shot.TargetId,out var destination))continue;
                presentedBolts.Add(shot.Id);presentedBoltOrder.Enqueue(shot.Id);
                if(presentedBoltOrder.Count>128)presentedBolts.Remove(presentedBoltOrder.Dequeue());
                var bolt=bolts.FirstOrDefault(x=>!x.Line.gameObject.activeSelf);
                if(bolt==null&&bolts.Count<4){
                    if(boltMaterial==null)boltMaterial=Material("Visible crossbow tracer",Color.white,true);
                    var go=new GameObject("Committed Soldier bolt");go.transform.SetParent(transform,false);
                    var line=go.AddComponent<LineRenderer>();line.useWorldSpace=true;line.positionCount=3;
                    line.sharedMaterial=boltMaterial;line.widthMultiplier=.075f;line.numCapVertices=2;
                    line.startColor=new Color(1,.67f,.22f,0);line.endColor=new Color(1,.96f,.76f,1);
                    bolt=new BoltVisual{Line=line};bolts.Add(bolt);
                }
                if(bolt==null)bolt=bolts.OrderBy(x=>x.Pending?float.MaxValue:x.Born).First();
                origin+=Vector3.up*1.2f;destination+=Vector3.up*1.2f;
                Vector3 direction=(destination-origin).normalized;
                origin+=direction*.45f;
                // A fixed cosmetic miss offset illustrates the retained miss; it is not a native impact location.
                if(!shot.Attack.Hit)destination+=Vector3.Cross(Vector3.up,direction)*.85f+direction*.6f;
                bolt.Start=origin;bolt.End=destination;bolt.Attacker=shot.AttackerId;bolt.Target=shot.TargetId;
                bolt.Duration=Mathf.Clamp(Vector3.Distance(origin,destination)/30f,.42f,.7f);
                bolt.Pending=true;bolt.Released=false;bolt.Line.enabled=false;bolt.Line.gameObject.SetActive(true);
                BoltPresentationCount++;LastBoltOutcome=shot.Attack.Hit?"HIT":"MISS";
            }
        }
        private void UpdateBolts(Snapshot snapshot)
        {
            float now=Time.realtimeSinceStartup;
            foreach(var bolt in bolts){
                if(!bolt.Line.gameObject.activeSelf)continue;
                if(!CanDisplayActor(snapshot,bolt.Attacker)||!CanDisplayActor(snapshot,bolt.Target)){
                    bolt.Line.gameObject.SetActive(false);
                    if(shotInFlight&&bolt.Target==impactActor)ForgetStrike();
                    continue;
                }
                if(bolt.Pending){bolt.Born=now+(shotInFlight?.19f:0f);bolt.Pending=false;}
                if(now<bolt.Born)continue;
                if(!bolt.Released){
                    bolt.Released=true;bolt.Start=BoltOrigin(bolt);
                    PlayCue(releaseSound,.36f);
                }
                float t=Mathf.Clamp01((now-bolt.Born)/bolt.Duration);
                if(t>=1){
                    bolt.Line.gameObject.SetActive(false);
                    if(shotInFlight&&bolt.Target==impactActor)ReleaseStrike();
                    continue;
                }
                Vector3 direction=(bolt.End-bolt.Start).normalized,head=Vector3.Lerp(bolt.Start,bolt.End,t);
                float trail=Mathf.Min(1.1f,.4f+Vector3.Distance(bolt.Start,head));
                bolt.Line.SetPosition(0,head-direction*trail);bolt.Line.SetPosition(1,head-direction*.32f);bolt.Line.SetPosition(2,head);
                bolt.Line.enabled=true;
            }
        }
        private void ClearBolts(){ForgetStrike();contactStart=-1;if(contactRays!=null)foreach(var ray in contactRays)if(ray!=null)ray.enabled=false;foreach(var bolt in bolts)if(bolt.Line!=null)bolt.Line.gameObject.SetActive(false);presentedBolts.Clear();presentedBoltOrder.Clear();}
        private Material Material(string name, Color color, bool glow = false)
        {
            bool urp=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline!=null;
            var mat = new Material(Shader.Find(glow ? "Sprites/Default" : urp?"Universal Render Pipeline/Lit":"Standard")) { name = name, color = color };
            if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",color);
            if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",.1f);
            if(mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", .1f);
            materials.Add(mat); return mat;
        }
        private GameObject Shape(string name, PrimitiveType type, Vector3 at, Vector3 size, Material mat, bool collider = false)
        {
            var item = GameObject.CreatePrimitive(type); item.name = name; item.transform.SetParent(environmentRoot!=null?environmentRoot:transform, false);
            item.transform.position = at; item.transform.localScale = size; item.GetComponent<Renderer>().sharedMaterial = mat;
            if(!collider) Destroy(item.GetComponent<Collider>());
            return item;
        }
        private LineRenderer Ring(string name, Transform parent, float radius, Color color, float width = .045f)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>(); line.useWorldSpace = false; line.loop = true;
            line.widthMultiplier = width; line.positionCount = 48;
            line.sharedMaterial = Material(name, color, true);
            for(int i=0; i<48; i++){float a=i*Mathf.PI*2/48;line.SetPosition(i,new Vector3(Mathf.Cos(a)*radius,.045f,Mathf.Sin(a)*radius));}
            return line;
        }
        private Texture2D GroundTexture()
        {
            // Art-only value noise: independent of native RNG, terrain, movement and cover.
            const int size=512;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,true){name="Deterministic forest earth",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float wx=(x/(float)(size-1)-.5f)*42,wz=(y/(float)(size-1)-.5f)*42;
                float angle=Mathf.Atan2(wz,wx),radius=7.35f+.52f*Mathf.Sin(angle*3+.8f)+.34f*Mathf.Sin(angle*5)+.18f*Mathf.Sin(angle*9);
                float broad=Mathf.PerlinNoise(wx*.33f+37,wz*.33f+61),fine=Mathf.PerlinNoise(wx*3.8f+19,wz*3.8f+83);
                float grass=Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Sqrt(wx*wx+wz*wz)-radius+(broad-.5f)*1.2f+1)/2));
                Color dirt=Color.Lerp(new Color(.25f,.215f,.16f),new Color(.36f,.305f,.225f),broad);
                Color green=Color.Lerp(new Color(.105f,.16f,.12f),new Color(.19f,.245f,.155f),broad);
                pixels[y*size+x]=Color.Lerp(dirt,green,grass)*( .91f+fine*.18f);
            }
            texture.SetPixels(pixels);texture.Apply(true,true);textures.Add(texture);return texture;
        }
        private Texture2D FlameTexture()
        {
            const int size=64;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Soft flame silhouette",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float u=(x+.5f)/size*2-1,v=(y+.5f)/size*2-1;
                float width=.78f-.22f*Mathf.Max(0,v),distance=Mathf.Sqrt(u*u/(width*width)+v*v);
                float alpha=Mathf.Pow(Mathf.Clamp01(1-distance),1.45f);
                pixels[y*size+x]=new Color(1,1,1,alpha);
            }
            texture.SetPixels(pixels);texture.Apply(false,true);textures.Add(texture);return texture;
        }
        private void PineTier(Vector3 at,float radius,float height,float turn,Material material)
        {
            const int sides=9;
            var vertices=new Vector3[sides*6];var triangles=new int[vertices.Length];
            for(int i=0;i<sides;i++)
            {
                float a=turn+i*Mathf.PI*2/sides,b=turn+(i+1)*Mathf.PI*2/sides;
                float ra=radius*(1+.08f*Mathf.Sin(i*2.7f+turn)),rb=radius*(1+.08f*Mathf.Sin(((i+1)%sides)*2.7f+turn));
                Vector3 left=new Vector3(Mathf.Cos(a)*ra,0,Mathf.Sin(a)*ra),right=new Vector3(Mathf.Cos(b)*rb,0,Mathf.Sin(b)*rb);
                int k=i*6;vertices[k]=Vector3.up*height;vertices[k+1]=right;vertices[k+2]=left;
                vertices[k+3]=Vector3.zero;vertices[k+4]=left;vertices[k+5]=right;
                for(int j=0;j<6;j++)triangles[k+j]=k+j;
            }
            var mesh=new Mesh{name="Faceted pine branches"};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
            var go=new GameObject("Pine branch tier");go.transform.SetParent(environmentRoot!=null?environmentRoot:transform,false);go.transform.position=at;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
        private void BuildLegacyEnvironment()
        {
            var earth=Material("Mottled forest and trampled clearing",Color.white);
            var groundTexture=GroundTexture();earth.mainTexture=groundTexture;
            if(earth.HasProperty("_BaseMap"))earth.SetTexture("_BaseMap",groundTexture);
            var stone=Material("Weathered slate",new Color(.27f,.31f,.32f));
            var wood=Material("Dark pine bark",new Color(.16f,.12f,.09f));
            var foliage=Material("Pine shadow needles",new Color(.075f,.16f,.125f));
            var foliageLight=Material("Pine upper needles",new Color(.12f,.22f,.16f));
            var cloth=Material("Weathered bedroll",new Color(.34f,.31f,.24f));
            Shape("Flat forest floor with irregular clearing",PrimitiveType.Cube,new Vector3(0,-.25f,0),new Vector3(42,.4f,42),earth,true);
            // The source's existing blocked cell is a rock. Scenery outside the 5x5 board supplies no cover rules.
            for(int x=0;x<5;x++)for(int y=0;y<5;y++)
            {
                if(!TestOnlyPolicy.Walkable(x,y))
                    Shape("Native blocked cell",PrimitiveType.Sphere,Position(x,y)+Vector3.up*.45f,new Vector3(1.6f,1.2f,1.65f),stone);
            }
            BuildFire(Position(3,3),stone,wood);
            // Deterministic cosmetic placement does not use the simulation's RNG.
            var random=new System.Random(1407);
            for(int i=0;i<36;i++)
            {
                float a=(float)random.NextDouble()*Mathf.PI*2;float r=8.5f+(float)random.NextDouble()*9;
                Vector3 p=new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
                float height=3+(float)random.NextDouble()*3;
                Shape("Pine trunk",PrimitiveType.Cylinder,p+Vector3.up*(height*.45f),new Vector3(.3f,height*.45f,.3f),wood);
                for(int tier=0;tier<4;tier++)
                    PineTier(p+Vector3.up*(height*(.25f+tier*.16f)),height*(.29f-tier*.045f),height*(.46f-tier*.055f),a+tier*.37f,tier%2==0?foliage:foliageLight);
            }
            for(int i=0;i<22;i++)
            {float a=i*2.4f;float r=6.4f+(i%3)*.55f;Shape("Clearing rock",PrimitiveType.Sphere,new Vector3(Mathf.Cos(a)*r,.12f,Mathf.Sin(a)*r),new Vector3(.7f,.5f,.55f),stone);}
            for(int i=0;i<3;i++)
            {var roll=Shape("Bedroll",PrimitiveType.Cube,new Vector3(6.3f,.08f,1+i*1.4f),new Vector3(.9f,.16f,1.7f),cloth);roll.transform.rotation=Quaternion.Euler(0,-18,0);}
            Shape("Camp supply chest",PrimitiveType.Cube,new Vector3(5.9f,.35f,-1),new Vector3(1.2f,.7f,.8f),wood);
            Debug.Log("Campfire 3D presentation initialized; scenery does not grant cover or alter native rules.");
        }
        private void BuildFire(Vector3 center,Material stone,Material wood)
        {
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;Shape("Fire ring stone",PrimitiveType.Sphere,center+new Vector3(Mathf.Cos(a)*.73f,.10f,Mathf.Sin(a)*.73f),new Vector3(.38f,.24f,.3f),stone);
            }
            for(int i=0;i<3;i++)
            {var log=Shape("Campfire log",PrimitiveType.Cylinder,center+Vector3.up*.18f,new Vector3(.19f,.58f,.19f),wood);log.transform.rotation=Quaternion.Euler(90,i*60,0);}
            var ember=Material("Hot embers",new Color(1,.31f,.05f),true);
            Shape("Ember bed",PrimitiveType.Sphere,center+Vector3.up*.12f,new Vector3(.88f,.16f,.88f),ember);
            var flameGo=new GameObject("Campfire flame");flameGo.transform.SetParent(environmentRoot,false);flameGo.transform.position=center+Vector3.up*.24f;
            var flames=flameGo.AddComponent<ParticleSystem>();flames.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=flames.main;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.5f,.85f);main.startSpeed=new ParticleSystem.MinMaxCurve(.75f,1.25f);main.startSize=new ParticleSystem.MinMaxCurve(.35f,.65f);main.startColor=Color.white;main.maxParticles=70;
            flames.useAutoRandomSeed=false;flames.randomSeed=1407;
            var emission=flames.emission;emission.rateOverTime=35;var shape=flames.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.30f;shape.angle=8;
            flameGo.transform.rotation=Quaternion.Euler(-90,0,0);
            var size=flames.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,0));
            var flameMaterial=Material("Soft amber flame",Color.white,true);flameMaterial.mainTexture=FlameTexture();
            flames.GetComponent<ParticleSystemRenderer>().sharedMaterial=flameMaterial;
            var colors=flames.colorOverLifetime;colors.enabled=true;
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(new Color(1,.88f,.43f),0),new GradientColorKey(new Color(1,.38f,.065f),.5f),new GradientColorKey(new Color(.45f,.09f,.025f),1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.9f,.12f),new GradientAlphaKey(.55f,.6f),new GradientAlphaKey(0,1)});colors.color=new ParticleSystem.MinMaxGradient(gradient);
            flames.Play();
            var lightGo=new GameObject("Warm campfire light");lightGo.transform.SetParent(environmentRoot,false);lightGo.transform.position=center+Vector3.up*1.6f;
            fire=lightGo.AddComponent<Light>();fire.type=LightType.Point;fire.range=11;fire.intensity=3;fire.color=new Color(1,.55f,.25f);fire.shadows=compactGraphics?LightShadows.None:LightShadows.Soft;
        }
        private LineRenderer Line(string name,Vector3 start,Vector3 end,Material material,float width)
        {var go=new GameObject(name);go.transform.SetParent(transform,false);var l=go.AddComponent<LineRenderer>();l.positionCount=2;l.SetPosition(0,start);l.SetPosition(1,end);l.widthMultiplier=width;l.sharedMaterial=material;return l;}
        private void SetStride(Body body,Snapshot s,string id,Vector3 presentedPosition,bool reset)
        {
            bool smooth=CampfireScoutedProfile.IsSelected(s);
            body.AlignAtStart=false;
            var arrival=presentedPosition-body.Destination;
            var prior=body.Destination-(body.ToBend?body.Bends[body.Bends.Count-1]:body.Root.position);
            bool carry=smooth&&!reset&&body.Striding&&body.WalkDuration>0;
            if(!carry){
                body.Speed=body.Turn=body.PivotAngle=body.Pivot=0;
                body.Bends.Clear();
            }else if(prior!=Vector3.zero&&Vector3.Dot(prior.normalized,arrival.normalized)<.9999f){
                body.Bends.Add(body.Destination);
            }
            body.ExitDirection=Vector3.zero;
            body.Destination=presentedPosition;
            body.WalkStart=reset?presentedPosition:body.Root.position;
            Vector3 step=(body.ToBend?body.Bend:body.Destination)-body.WalkStart;
            body.WalkBegan=Time.realtimeSinceStartup;
            // Match the planted-foot cycle. This affects displayed poses
            // only. No progress is shown ahead of the committed position.
            bool controlled=!view.AutoPartyEnabled&&id==view.SelectedActor&&CampfireSourceScenario.Party.Contains(id);
            bool quiet=controlled&&s.Encounter==null&&characterMotion.TryGetValue(body,out var gait)&&gait.QuietApproach;
            bool approach=controlled&&s.Encounter==null&&navigation.Active;
            body.Cruise=quiet?2.8f:approach?4.15f:controlled?5.8f:s.Encounter==null?6.3f:7.15f;
            float length=step.magnitude;
            for(int n=0;n<body.Bends.Count;n++)
                length+=Vector3.Distance(body.Bends[n],n+1<body.Bends.Count?body.Bends[n+1]:body.Destination);
            body.WalkDuration=reset?0:smooth?length/body.Cruise
                :Mathf.Clamp(step.magnitude/(s.Encounter==null?6.4f:8.4f),.16f,.32f);
            if(step.sqrMagnitude>.001f)body.Bearing=Quaternion.LookRotation(step);
            BindCunningStride(body,s,reset);
            body.Striding=smooth&&body.CunningPoints==null;
            if(!body.Striding){body.Speed=body.Turn=body.PivotAngle=body.Pivot=0;body.Bends.Clear();}
            else if(!carry&&length>.001f){
                PreparePivot(body,step);
                // The heel has already risen during the clock wait. Carry
                // that weight shift into the first paid stride. Pivots still
                // need the backstep and the ordinary braking bound.
                if(approach&&body.PivotAngle==0&&characterMotion.TryGetValue(body,out var pose))
                    body.Speed=body.Cruise*Mathf.Lerp(.14f,.29f,pose.PushOff);
            }
        }

        private long lastPaidRevision=-1;
        private void StartPaidStride(Snapshot current)
        {
            if(!view.InputBusy||current.Revision<lastPaidRevision)return;
            bool automatic=view.AutoPartyEnabled&&current.Encounter!=null;
            if(automatic){
                if(navigation.Active||current.Encounter.CurrentActor!=view.SelectedActor
                    ||!CampfireSourceScenario.Party.Contains(view.SelectedActor))return;
            }else if(!navigation.Active||navigation.TargetActor!="")return;
            var id=automatic?view.SelectedActor:navigation.MovingActor;
            if(!bodies.TryGetValue(id,out var body)||body.WalkDuration>0||body.ToBend
                ||body.Scouted||!body.Root.gameObject.activeInHierarchy)return;
            // Give a valid manual approach an immediate weight shift.
            // Only the published traversal may turn the body and only
            // the clock's paid result can move it across the ground.
            if(!body.AlignAtStart&&current.Encounter==null&&navigation.StartingApproach(current.Revision)
                &&CampfireScoutedProfile.Staging(current)&&id==view.SelectedActor&&!view.AutoPartyEnabled){
                var first=navigation.PlannedCells[0];
                var direction=Position(first.x,first.y)-body.Destination;
                body.OpenLeft=Vector3.SignedAngle(body.Root.forward,direction,Vector3.up)<-114;
                body.AlignAtStart=true;
            }
            var paid=view.TakeCommittedStep(id);
            if(paid==null||paid.Revision<=lastPaidRevision||!TryPresentedPosition(paid,id,out var end)
                ||end==body.Destination)return;
            lastPaidRevision=body.PaidThrough=paid.Revision;
            SetStride(body,paid,id,end,false);
        }

        private void Synchronize(Snapshot s,bool replacement=false)
        {
            if(replacement)lastPaidRevision=-1;
            if(selection!=view.SelectedActor)ClearPointerPreview();
            EnsureEnvironment(s);UpdateFireOutline(s);
            bool reaction=CampfireSourceSession.HasPendingResponse(s);
            for(int i=0;i<10;i++)
            {
                string id=i<4?CampfireSourceScenario.Party[i]:CampfireSourceScenario.Enemies[i-4];
                var life=s.Lives.Single(a=>a.ActorId==id);
                bool presented=TryPresentedPosition(s,id,out Vector3 presentedPosition);
                bool scouted=!presented&&TryScoutedPosition(s,id,out presentedPosition);
                bool created=false;
                if(!bodies.TryGetValue(id,out var body))
                {
                    created=true;
                    var root=new GameObject(CampfireAmbushView.Name(id));root.transform.SetParent(transform,false);root.transform.position=presentedPosition;
                    var model=Instantiate(models[i],root.transform);model.name="Supplied rigged model";model.transform.localScale*=1.16f;
                    foreach(var c in model.GetComponentsInChildren<Collider>())Destroy(c);
                    var capsule=root.AddComponent<CapsuleCollider>();capsule.center=Vector3.up*.91f;capsule.height=1.82f;capsule.radius=.68f;
                    body=new Body{Id=id,Root=root.transform,PickCollider=capsule,Visual=model.transform,VisualRotation=model.transform.localRotation,
                        Animator=model.GetComponentInChildren<Animator>(),Renderers=model.GetComponentsInChildren<Renderer>(true),Hp=life.Hp,Dead=life.Dead};
                    if(body.Animator!=null){body.Animator.applyRootMotion=false;body.Animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;}
                    FitFigure(body,i);BindCharacterMotion(body,i);
                    body.Ring=Ring("Allegiance",root.transform,AllegianceRadius,i<4?Color.white:new Color(.94f,.30f,.18f));
                    var label=new GameObject("Name and native HP");label.transform.SetParent(root.transform,false);label.transform.localPosition=Vector3.up*2.15f;
                    body.Label=label.AddComponent<TextMesh>();body.Label.anchor=TextAnchor.MiddleCenter;body.Label.alignment=TextAlignment.Center;
                    body.Label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");body.Label.GetComponent<MeshRenderer>().sharedMaterial=body.Label.font.material;
                    body.Label.fontSize=32;body.Label.characterSize=.055f;body.Label.color=i<4?new Color(.81f,.93f,.93f):new Color(1,.78f,.65f);
                    bodies.Add(id,body);
                }
                bool wasVisible=body.Root.gameObject.activeSelf;
                body.Root.gameObject.SetActive(presented||scouted);
                if(body.Scouted!=scouted){
                    body.Scouted=scouted;
                    body.Ring.sharedMaterial.color=scouted?new Color(1,.70f,.28f,.94f):new Color(.94f,.30f,.18f);
                    body.Ring.widthCurve=scouted?ScoutedRingProfile():AnimationCurve.Linear(0,1,1,1);
                }
                if(!replacement&&(impactActor==id||view.InterposingActor==id)&&presented){
                    // Authority changes immediately, the HP flag and pose wait for contact.
                    if(body.SelectionFlag!=null&&id!=view.SelectedActor)body.SelectionFlag.gameObject.SetActive(false);
                    body.PickCollider.enabled=!life.Dead;continue;
                }
                SynchronizeHealthFlag(s,body,life,presented,i<4);
                if(!presented&&!scouted)continue;
                // A prone corpse must not intercept clicks with a standing capsule.
                // Downed, living characters remain pickable. The simulation owns occupancy.
                body.PickCollider.enabled=!life.Dead;
                bool reset=replacement||!wasVisible||created;
                // A hit can finish while this actor is already walking its
                // committed step, before the panel publishes that revision.
                // Refresh impact feedback without queueing the old cell as
                // another bend. A replacement owns a new revision sequence.
                if(reset||s.Revision>=body.PaidThrough)body.PaidThrough=-1;
                bool ownsDestination=body.PaidThrough<0;
                // Pending reactions stop the preview, never the paid segment.
                // Retain the rendered yaw and let the mover settle into stance.
                if(reaction&&body.ExitDirection!=Vector3.zero){
                    body.ExitDirection=Vector3.zero;
                    body.Bearing=body.Root.rotation;
                }
                body.AlignAtStart=false;
                // Between BeginWorldStep and the first clock result, only
                // orient toward the newly committed traversal. The root stays
                // planted until the snapshot contains actual displacement.
                if(ownsDestination&&!reset&&!reaction&&s.Encounter==null&&body.WalkDuration<=0
                    &&CampfireScoutedProfile.IsSelected(s)&&navigation.Active&&navigation.MovingActor==id){
                    var start=s.WorldTraversals.FirstOrDefault(x=>x.ActorId==id&&x.StartedRevision==s.Revision
                        &&x.Status==WorldTraversalStatus.Moving);
                    if(start!=null){
                        var direction=Position(start.ToX,start.ToY)-Position(start.FromX,start.FromY);
                        body.AlignAtStart=true;
                        body.OpenLeft=Vector3.SignedAngle(body.Root.forward,direction,Vector3.up)<-114;
                        body.Bearing=Quaternion.RotateTowards(body.Root.rotation,Quaternion.LookRotation(direction),46);
                    }
                }
                if(ownsDestination&&(reset||body.Destination!=presentedPosition))
                    SetStride(body,s,id,presentedPosition,reset);
                if(reset)
                {
                    body.Root.position=body.Destination;body.Root.rotation=body.Bearing=InitialBearing(s,id,presentedPosition,i);
                    body.HitUntil=0;body.ActionUntil=0;body.HitPending=false;body.ActionPending=false;body.ActionAnimation=null;body.Animation=null;
                }
                else if(life.Hp<body.Hp){body.HitPending=true;body.Animation=null;}
                body.Hp=life.Hp;body.Dead=life.Dead;
                SynchronizeEquipment(s,body,life);
                var health=i<4?body.SelectionFlag:body.HealthFlag;
                body.Label.text=scouted?"":CampfireAmbushView.Name(id)+
                    (health!=null&&health.gameObject.activeSelf?"":"\n"+life.Hp+" / "+life.MaximumHp);
                body.Ring.startColor=body.Ring.endColor=scouted?Color.white:id==view.SelectedActor?new Color(1,.82f,.43f,.96f):new Color(.36f,.87f,.80f,.85f);
                body.Ring.widthMultiplier=scouted?.056f:id==view.SelectedActor?.047f:.033f;
                if(replacement)Animate(body,life.Dead?"Death":"Idle",true);
                SyncThiefVeil(s,body);
                if(UsesCharacterMotion(body))SyncCharacterMotion(body,life.Prone,replacement||created||!wasVisible);
                else body.Visual.localRotation=body.VisualRotation*((life.Hp==0||life.Prone)&&!life.Dead?Quaternion.Euler(0,0,80):Quaternion.identity);
            }
            if(hoverActor!=null&&bodies.TryGetValue(hoverActor,out var hovered)&&(hovered.Scouted||!hovered.Root.gameObject.activeSelf))UpdateHoverTarget(null);
            if(moveMarkers.Count==0&&!CampfireApproachProfile.IsSelected(s))for(int x=0;x<5;x++)for(int y=0;y<5;y++)
            {
                var marker=new GameObject("Available native move "+x+","+y);marker.transform.SetParent(transform,false);marker.transform.position=Position(x,y);
                Ring("Legal step",marker.transform,.78f,new Color(.37f,.78f,.88f,.65f),.025f);moveMarkers.Add(marker);
            }
            foreach(var marker in moveMarkers)marker.SetActive(false);
            revision=s.Revision;selection=view.SelectedActor;
        }
        // Four amber arcs distinguish a briefing position from a live hostile ring.
        private static AnimationCurve ScoutedRingProfile()
        {
            var curve=new AnimationCurve();
            for(int arc=0;arc<4;arc++){
                float start=arc*.25f;
                curve.AddKey(start,0);curve.AddKey(start+.042f,1);
                curve.AddKey(start+.19f,1);curve.AddKey(start+.23f,0);
            }
            curve.AddKey(1,0);
            return curve;
        }
        // Keep hostile flags independent of selection. A bar uses the presented actor's
        // life only after the existing contact gate in Synchronize has released it.
        private void SynchronizeHealthFlag(Snapshot s,Body body,ActorLifeRecord life,bool presented,bool companion)
        {
            var flag=companion?body.SelectionFlag:body.HealthFlag;
            bool visible=CampfireApproachProfile.IsSelected(s)&&presented&&!life.Dead
                &&(!companion||body.Id==view.SelectedActor);
            if(!visible){
                if(flag!=null)flag.gameObject.SetActive(false);
                body.Label.transform.localPosition=Vector3.up*2.15f;
                return;
            }
            if(flag==null){
                EnsureHealthMaterials();
                flag=new GameObject(companion?"Selected companion health":"Disclosed enemy health flag").transform;
                flag.SetParent(body.Root,false);
                flag.localPosition=Vector3.up*(companion?2.39f:2.18f);
                if(companion){
                    body.SelectionFlag=flag;
                    body.Chevron=HealthFlagLine("Selection chevron",flag,selectionAccent,4);
                    body.Chevron.positionCount=3;
                }else body.HealthFlag=flag;
                body.HealthTrack=HealthFlagLine("Native HP track",flag,healthTrack,3);
                body.HealthFill=HealthFlagLine("Native HP fill",flag,healthFill,4);
                body.HealthFill.startColor=body.HealthFill.endColor=companion
                    ?new Color(.56f,.97f,.84f):new Color(.95f,.24f,.21f);
            }
            flag.gameObject.SetActive(true);
            // Living zero-HP actors retain the empty track. Crop the patterned strip
            // at the true HP fraction so the ten divisions never move as HP changes.
            float fraction=life.MaximumHp>0?Mathf.Clamp01((float)life.Hp/life.MaximumHp):0;
            body.HealthFill.enabled=fraction>0;
            if(body.FlagFraction!=fraction){
                body.FlagFraction=fraction;
                body.HealthFill.textureScale=new Vector2(fraction,1);
                body.FlagUnit=0;
            }
            FaceHealthFlag(body,flag,tacticalCamera.transform.rotation,HealthPixel);
        }
        private void EnsureHealthMaterials()
        {
            if(healthTrack!=null)return;
            healthTrack=Material("Health ink",new Color(.03f,.045f,.06f,.96f),true);
            selectionAccent=Material("Selection jade",new Color(.65f,1,.88f),true);
            healthFill=Material("Segmented health",Color.white,true);
            var mask=new Texture2D(80,1,TextureFormat.RGBA32,false){
                name="Health divisions",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
            };
            for(int i=0;i<mask.width;i++){
                bool separator=i>0&&i<mask.width-1&&(i%8==7||i%8==0);
                mask.SetPixel(i,0,separator?new Color(1,1,1,.08f):Color.white);
            }
            mask.Apply(false,true);textures.Add(mask);healthFill.mainTexture=mask;
        }
        private static LineRenderer HealthFlagLine(string name,Transform parent,Material material,int order)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);
            var line=go.AddComponent<LineRenderer>();line.sharedMaterial=material;line.useWorldSpace=false;
            line.alignment=LineAlignment.TransformZ;line.positionCount=2;line.sortingOrder=order;
            line.textureMode=LineTextureMode.Stretch;
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;
            return line;
        }
        // One screen-space unit at ordinary HUD sizes. Cap the footprint below
        // a cell at the widest zoom. Refit only on zoom, resize or a health change.
        private float HealthPixel=>Mathf.Min(.031f,2*tacticalCamera.orthographicSize/Mathf.Clamp(tacticalCamera.pixelHeight,1,900));
        private static void FaceHealthFlag(Body body,Transform flag,Quaternion rotation,float unit)
        {
            flag.rotation=rotation;
            if(Mathf.Approximately(body.FlagUnit,unit))return;
            body.FlagUnit=unit;
            body.HealthTrack.widthMultiplier=7*unit;
            body.HealthTrack.SetPosition(0,Vector3.left*(30*unit));
            body.HealthTrack.SetPosition(1,Vector3.right*(30*unit));
            body.HealthFill.widthMultiplier=4*unit;
            body.HealthFill.SetPosition(0,Vector3.left*(28*unit));
            body.HealthFill.SetPosition(1,Vector3.right*((56*body.FlagFraction-28)*unit));
            if(body.Chevron==null)return;
            body.Chevron.widthMultiplier=2*unit;
            body.Chevron.SetPosition(0,new Vector3(-5,-6,0)*unit);
            body.Chevron.SetPosition(1,new Vector3(0,-10,0)*unit);
            body.Chevron.SetPosition(2,new Vector3(5,-6,0)*unit);
        }
        private static bool HeldMelee(Snapshot s,string actor,string itemId,ActorLifeRecord life)
        {
            var item=s.PortableEquipment.SingleOrDefault(x=>x.Id==itemId);
            var ready=s.MeleeWeaponReadiness.SingleOrDefault(x=>x.ItemId==itemId);
            return item!=null&&item.CustodianId==actor&&item.ParentId==""&&item.Placement==PortablePlacement.Carried
                &&ready!=null&&ready.Kind==WeaponReadinessKind.Held&&life.HeldItems.Contains(itemId);
        }
        private static bool StowedMelee(Snapshot s,string actor,string itemId,ActorLifeRecord life)
        {
            var item=s.PortableEquipment.SingleOrDefault(x=>x.Id==itemId);
            var ready=s.MeleeWeaponReadiness.SingleOrDefault(x=>x.ItemId==itemId);
            return item!=null&&item.CustodianId==actor&&item.ParentId==""&&item.Placement==PortablePlacement.Carried
                &&ready!=null&&ready.Kind==WeaponReadinessKind.BodyStowed&&!life.HeldItems.Contains(itemId);
        }
        private void SynchronizeEquipment(Snapshot s,Body body,ActorLifeRecord life)
        {
            string actor=body.Id;bool held=false,stowed=false,alternate=false;
            if(actor==CampfireSourceRosterContent.Soldier)
            {
                var crossbow=s.RepeatingCrossbows.SingleOrDefault(x=>x.Id==CampfireSourceRosterContent.SoldierWeaponId);
                held=crossbow!=null&&crossbow.HeldBy==actor&&crossbow.CustodianId==actor&&life.HeldItems.Contains(crossbow.Id);
                stowed=StowedMelee(s,actor,actor+".dagger.1",life);
                // The supplied crossbow mesh never stands in for the unavailable held-dagger mesh.
            }
            else
            {
                string item=actor==CampfireSourceRosterContent.Paladin?actor+".longsword.1":
                    actor==CampfireSourceRosterContent.Cleric?actor+".mace.1":
                    actor==CampfireSourceRosterContent.Thief?actor+".shortsword.1":actor+".warhammer";
                held=HeldMelee(s,actor,item,life);
                if(actor==CampfireSourceRosterContent.Cleric)stowed=StowedMelee(s,actor,item,life);
                if(actor==CampfireSourceRosterContent.Paladin||actor==CampfireSourceRosterContent.Thief)
                    alternate=StowedMelee(s,actor,item,life);
                // The delivered two-dagger prop is one renderer. Show it only when both real
                // daggers are stowed; there is no separate single/held dagger representation.
                if(actor==CampfireSourceRosterContent.Thief)
                    stowed=StowedMelee(s,actor,actor+".dagger.1",life)&&StowedMelee(s,actor,actor+".dagger.2",life);
            }
            bool shield=s.PortableEquipment.Any(x=>x.OwnerId==actor&&x.CustodianId==actor&&x.ParentId==""
                &&x.ProfileId=="armor-and-shields.shield"&&(x.Placement==PortablePlacement.Worn
                    ||x.Placement==PortablePlacement.Carried&&x.HeldHands==1&&life.HeldItems.Contains(x.Id)));
            foreach(var renderer in body.Renderers)
            {
                if(renderer==null)continue;
                string name=renderer.gameObject.name;
                if(name.EndsWith("_HeldWeapon",StringComparison.Ordinal))
                {
                    ImproveEquipmentReadability(body,renderer,true);
                    renderer.enabled=held;
                }
                else if(name.EndsWith("_AlternateStowedWeapon",StringComparison.Ordinal))renderer.enabled=alternate;
                else if(name.EndsWith("_StowedWeapon",StringComparison.Ordinal))renderer.enabled=stowed;
                else if(name.EndsWith("_Shield",StringComparison.Ordinal))
                {
                    ImproveEquipmentReadability(body,renderer,false);
                    renderer.enabled=shield;
                }
            }
            // Delivered Soldier/Thief meshes contain only body-stowed daggers. Project a
            // separate physical dagger only when the same actual item is held or otherwise
            // cannot be represented by the delivered combined two-dagger belt mesh.
            if(actor==CampfireSourceRosterContent.Soldier)
                SynchronizeDaggerVisual(s,body,life,actor+".dagger.1",false,0);
            if(actor==CampfireSourceRosterContent.Thief)
            {
                SynchronizeDaggerVisual(s,body,life,actor+".dagger.1",!stowed,0);
                SynchronizeDaggerVisual(s,body,life,actor+".dagger.2",!stowed,1);
            }
        }
        private void ImproveEquipmentReadability(Body body,Renderer renderer,bool weapon)
        {
            if(!CampfireSourceScenario.Party.Contains(body.Id))return;
            var skin=renderer as SkinnedMeshRenderer;var source=skin!=null?skin.sharedMesh:null;
            if(source==null||source.name.EndsWith(".native-visible",StringComparison.Ordinal))return;
            var weights=source.boneWeights;if(weights.Length==0)return;
            int index=weights[0].boneIndex0;
            // These supplied props are rigid, single-bone meshes. Do not reinterpret a
            // differently authored skin or change its skeleton, animations or source asset.
            if(index>=skin.bones.Length||index>=source.bindposes.Length
                ||weights.Any(w=>w.boneIndex0!=index||w.weight0<.999f))return;
            var bone=skin.bones[index];if(bone==null)return;
            var mesh=Instantiate(source);mesh.name=source.name+".native-visible";meshes.Add(mesh);
            var bind=source.bindposes[index];var inverse=bind.inverse;var vertices=mesh.vertices;
            Vector3 pivot=Vector3.zero,offset=Vector3.zero;Quaternion rotation=Quaternion.identity;float scale=1;
            if(weapon)
            {
                // The supplied downward sword pose puts the Paladin blade below the
                // ground plane. Rotate around the true grip, retaining its animated bone.
                if(body.Id==CampfireSourceRosterContent.Paladin||body.Id==CampfireSourceRosterContent.Thief)
                    rotation=UsesCharacterMotion(body)?Quaternion.identity:Quaternion.AngleAxis(180,bone.InverseTransformDirection(body.Root.forward));
                else scale=body.Id==CampfireSourceRosterContent.Cleric?1.12f:1.06f;
            }
            else
            {
                var bounds=new Bounds(bind.MultiplyPoint3x4(vertices[0]),Vector3.zero);
                foreach(var v in vertices)bounds.Encapsulate(bind.MultiplyPoint3x4(v));
                pivot=bounds.center;scale=1.22f;
                if(!UsesCharacterMotion(body))offset=bone.worldToLocalMatrix.MultiplyVector(body.Root.TransformDirection(new Vector3(-.06f,.025f,.07f)));
            }
            for(int i=0;i<vertices.Length;i++)vertices[i]=inverse.MultiplyPoint3x4(pivot+rotation*((bind.MultiplyPoint3x4(vertices[i])-pivot)*scale)+offset);
            mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateBounds();skin.sharedMesh=mesh;
            FinishPartyGear(body,skin,mesh,bind,index,weapon);
            skin.updateWhenOffscreen=true;
        }
        private void SynchronizeDaggerVisual(Snapshot s,Body body,ActorLifeRecord life,string itemId,bool showSingleStowed,int slot)
        {
            bool held=HeldMelee(s,body.Id,itemId,life),stowed=showSingleStowed&&StowedMelee(s,body.Id,itemId,life);
            string visualName="Native equipment "+itemId;
            var existing=body.Visual.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==visualName);
            if(!held&&!stowed){if(existing!=null)existing.gameObject.SetActive(false);return;}
            bool otherRight=HeldMelee(s,body.Id,body.Id+".shortsword.1",life)
                ||slot==1&&HeldMelee(s,body.Id,body.Id+".dagger.1",life);
            string boneName=held?(otherRight?"Hand.L":"Hand.R"):"Hips";
            var bone=body.Visual.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==boneName);
            if(bone==null)return;
            if(existing==null)
            {
                existing=new GameObject(visualName).transform;
                var materials=body.Renderers.Where(r=>r!=null).SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).ToArray();
                var steel=materials.FirstOrDefault(m=>m.name.IndexOf("edge",StringComparison.OrdinalIgnoreCase)>=0)
                    ??materials.FirstOrDefault(m=>m.name.IndexOf("steel",StringComparison.OrdinalIgnoreCase)>=0)??materials.FirstOrDefault();
                var leather=materials.FirstOrDefault(m=>m.name.IndexOf("leather",StringComparison.OrdinalIgnoreCase)>=0)??steel;
                EquipmentPart(existing,"Grip",new Vector3(0,.025f,0),new Vector3(.035f,.13f,.035f),leather);
                EquipmentPart(existing,"Guard",new Vector3(0,.10f,0),new Vector3(.13f,.025f,.04f),steel);
                EquipmentPart(existing,"Blade",new Vector3(0,.255f,0),new Vector3(.045f,.29f,.018f),steel);
                EquipmentPart(existing,"Pommel",new Vector3(0,-.05f,0),new Vector3(.047f,.035f,.04f),steel);
            }
            if(existing.parent!=bone)
            {
                existing.SetParent(bone,false);
                var scale=bone.lossyScale;existing.localScale=new Vector3(1/Mathf.Max(.001f,Mathf.Abs(scale.x)),1/Mathf.Max(.001f,Mathf.Abs(scale.y)),1/Mathf.Max(.001f,Mathf.Abs(scale.z)));
                if(held&&UsesCharacterMotion(body))existing.localRotation=Quaternion.identity;
                else existing.rotation=body.Root.rotation*(held?Quaternion.Euler(0,0,otherRight?-12:12):Quaternion.Euler(0,0,180));
                existing.position=bone.position+(stowed?body.Root.TransformDirection(new Vector3(slot==0?-.18f:.18f,-.02f,-.12f)):Vector3.zero);
            }
            existing.gameObject.SetActive(true);
        }
        private static void EquipmentPart(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
        {
            var part=GameObject.CreatePrimitive(PrimitiveType.Cube);part.name=name;part.transform.SetParent(parent,false);
            part.transform.localPosition=position;part.transform.localScale=scale;part.GetComponent<Renderer>().sharedMaterial=material;
            var collider=part.GetComponent<Collider>();if(collider!=null){collider.enabled=false;Destroy(collider);}
        }
        private static void PreparePivot(Body body,Vector3 edge)
        {
            float yaw=Vector3.SignedAngle(body.Root.forward,edge,Vector3.up);
            body.PivotAngle=Mathf.Abs(yaw)>68?yaw:0;
            body.Pivot=0;
        }

        // Use one update per rendered frame. A refreshed destination extends
        // the run without restarting the acceleration clock. Only committed
        // distance can be consumed, including on a late worker or cancellation.
        private static bool AdvanceStride(Body body)
        {
            var here=body.Root.position;
            var end=body.ToBend?body.Bend:body.Destination;
            var edge=end-here;
            float length=edge.magnitude;
            float dt=Mathf.Min(.075f,Time.unscaledDeltaTime);
            float speed=body.Cruise;
            float distance=length+(body.ToBend?Vector3.Distance(body.Bend,body.AfterBend):0);
            // Braking bound for a discrete integration step. A delayed command
            // ends in a clean stop instead of an asymptotic crawl.
            // Reserve more of a straight leg for easing when a follow-up
            // is still outstanding. A late result cannot extend the paid path.
            bool waiting=!body.ToBend&&Vector3.Dot(edge.normalized,body.ExitDirection)>.999f;
            float brake=speed/(waiting?.46f:.21f),half=.5f*brake*dt;
            float limit=Mathf.Sqrt(2*brake*distance+half*half)-half;
            if(body.ToBend||body.ExitDirection!=Vector3.zero){
                var exit=body.ToBend?(body.AfterBend-body.Bend).normalized:body.ExitDirection;
                float corner=1-Mathf.Clamp01(Vector3.Dot(edge.normalized,exit));
                speed*=1-.36f*corner*(1-Mathf.SmoothStep(0,1,length/(Cell*.47f)));
            }
            // Ease into a reversal with a short backstep. Keep the root on
            // the paid segment and open the stride as the hips face travel.
            if(body.PivotAngle!=0){
                float left=Vector3.Angle(body.Root.forward,edge);
                float phase=1-Mathf.Clamp01(left/Mathf.Abs(body.PivotAngle));
                body.Pivot=Mathf.Sin(phase*Mathf.PI)*Mathf.Sign(body.PivotAngle);
                float push=Mathf.SmoothStep(0,1,Mathf.InverseLerp(116,34,left));
                speed=Mathf.Lerp(Mathf.Min(.82f,speed*.21f),speed,push);
                if(left<4)body.PivotAngle=body.Pivot=0;
            }
            // Begin the paid push on the ball of the foot. Keep the
            // braking envelope and never integrate uncommitted distance.
            float launch=body.Speed==0?Mathf.Min(speed,body.Cruise*.14f):body.Speed;
            float next=Mathf.MoveTowards(launch,speed,body.Cruise*dt/.15f);
            float advance=Mathf.Min(limit,next)*dt;
            body.Speed=Mathf.Min(limit,next);
            if(length>advance+.0005f){
                body.Root.position=here+edge*(advance/length);
                return true;
            }
            body.Root.position=end;
            if(body.ToBend){
                body.Bends.RemoveAt(0);
                body.WalkStart=end;
                var exit=(body.ToBend?body.Bend:body.Destination)-end;
                if(exit.sqrMagnitude>.000001f){
                    body.Bearing=Quaternion.LookRotation(exit);
                    PreparePivot(body,exit);
                }
                return true;
            }
            body.Speed=body.PivotAngle=body.Pivot=body.WalkDuration=0;
            return false;
        }

        private static bool Travel(Body body,float now)
        {
            if(body.WalkDuration<=0)return false;
            if(body.Striding)return AdvanceStride(body);
            float t=Mathf.Clamp01((now-body.WalkBegan)/body.WalkDuration);
            const float ramp=.18f,length=1-ramp;
            float fraction=t<ramp?t*t/(2*ramp):t>1-ramp?length-(1-t)*(1-t)/(2*ramp):t-ramp*.5f;
            body.Root.position=body.CunningPoints==null?Vector3.Lerp(body.WalkStart,body.Destination,fraction/length)
                :TraverseCunning(body,fraction/length);
            if(t>=1)body.WalkDuration=0;
            return t<1;
        }
        private void FaceStride(Body body,bool finishing)
        {
            var facing=body.Bearing;
            float dt=Mathf.Clamp(Time.unscaledDeltaTime,0,.055f);
            if(finishing&&body.Striding&&!body.Dead&&body.Hp>0){
                if(!navigation.Active||body.Id!=navigation.MovingActor)body.ExitDirection=Vector3.zero;
                var exit=body.ToBend?(body.AfterBend-body.Bend).normalized:body.ExitDirection;
                if(exit!=Vector3.zero){
                    var end=body.ToBend?body.Bend:body.Destination;
                    var incoming=end-body.WalkStart;
                    if(incoming.sqrMagnitude>.000001f){
                        float left=Vector3.Distance(body.Root.position,end);
                        float lead=1-Mathf.SmoothStep(0,1,left/(Cell*.55f));
                        facing=Quaternion.Slerp(Quaternion.LookRotation(incoming),Quaternion.LookRotation(exit),.53f*lead);
                        body.Bearing=facing;
                    }
                }
            }
            // A hit may have changed the presentation bearing. Finish
            // turning onto the paid edge before honouring the new bearing.
            if(finishing&&body.PivotAngle!=0){
                var edge=(body.ToBend?body.Bend:body.Destination)-body.Root.position;
                if(edge.sqrMagnitude>.000001f)facing=Quaternion.LookRotation(edge);
            }
            var current=body.Root.rotation;
            bool walking=finishing&&body.Striding;
            if(!walking){
                body.Turn=Mathf.MoveTowards(body.Turn,0,dt*6);
                if(current!=facing)body.Root.rotation=Quaternion.Slerp(current,facing,1-Mathf.Exp(-18*dt));
                return;
            }
            float angle=Mathf.DeltaAngle(current.eulerAngles.y,facing.eulerAngles.y);
            body.Turn=Mathf.MoveTowards(body.Turn,Mathf.Clamp(angle/48,-1,1),dt*6);
            var eased=Quaternion.Slerp(current,facing,1-Mathf.Exp(-18*dt));
            // A large turn needs a quicker weight transfer. Ease back to
            // the ordinary tracking rate before the trailing foot lands.
            float pivotRate=body.PivotAngle==0?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(48,135,Mathf.Abs(angle)));
            body.Root.rotation=Quaternion.RotateTowards(current,eased,dt*(395+125*pivotRate));
        }
        private LineRenderer chantReach,chantWave;
        private float chantBegan=-1;
        private Vector3 chantOrigin;
        private void ClearChantEffects()
        {
            chantBegan=-1;
            if(chantReach!=null)chantReach.enabled=false;
            if(chantWave!=null)chantWave.enabled=false;
        }
        private void ShowChantReach(Snapshot s)
        {
            // Campfire measures distance by the greater axis, including diagonals.
            // This marks reach only. The tooltip uses the native recipient rules.
            if(view.PreviewChantReach&&s.InventoryCombat&&bodies.TryGetValue(CampfireSourceRosterContent.Cleric,out var caster)){
                if(chantReach==null){
                    chantReach=Ring("Prayer reach · 15 ft",transform,1,new Color(.62f,1f,.86f,.72f),.042f);
                    chantReach.positionCount=4;
                    const float r=3*Cell;
                    chantReach.SetPosition(0,new Vector3(-r,.092f,-r));
                    chantReach.SetPosition(1,new Vector3(-r,.092f,r));
                    chantReach.SetPosition(2,new Vector3(r,.092f,r));
                    chantReach.SetPosition(3,new Vector3(r,.092f,-r));
                }
                chantReach.transform.position=caster.Destination;chantReach.enabled=true;
            }else if(chantReach!=null)chantReach.enabled=false;
            float t=(Time.unscaledTime-chantBegan)/.80f;
            if(chantBegan<0||t>=1){
                if(chantWave!=null)chantWave.enabled=false;
                return;
            }
            if(chantWave==null)chantWave=Ring("Chant pulse",transform,1,Color.white);
            chantWave.enabled=true;
            chantWave.transform.position=chantOrigin+Vector3.up*.084f;
            float radius=Mathf.Lerp(.45f,3*Cell,1-(1-t)*(1-t));
            chantWave.transform.localScale=new Vector3(radius,1,radius);
            chantWave.widthMultiplier=Mathf.Lerp(.116f,.024f,t);
            chantWave.startColor=chantWave.endColor=new Color(1,.87f,.49f,.82f*Mathf.Sin(Mathf.PI*t));
        }

        private void Update()
        {
            if(view==null||tacticalCamera==null)return;
            var s=view.Snapshot;if(s==null)return;
            if(fireOutline!=null){
                fireOutline.enabled=CampfireHazardProfile.IsSelected(s);
                fireOutline.widthMultiplier=.034f;
                fireOutline.startColor=fireOutline.endColor=new Color(1,.76f,.55f,.55f);
            }
            if(s.Revision!=revision||selection!=view.SelectedActor)Synchronize(s);
            StartPaidStride(s);
            foreach(var body in bodies.Values)
            {
                if(!body.Root.gameObject.activeInHierarchy)continue;
                float visualNow=Time.realtimeSinceStartup;
                if(body.AlignAtStart&&!view.InputBusy&&(!navigation.Active||navigation.MovingActor!=body.Id))body.AlignAtStart=false;
                bool traversing=body.WalkDuration>0;
                bool moving=Travel(body,visualNow);
                FaceStride(body,traversing);
                if(body.HitPending){body.HitUntil=visualNow+.6f;body.HitPending=false;}
                if(body.ActionPending){body.ActionUntil=visualNow+.85f;body.ActionPending=false;}
                Animate(body,body.Dead?"Death":body.Hp<=0?"Idle":moving?"Run":visualNow<body.HitUntil?"HitReact":visualNow<body.ActionUntil?body.ActionAnimation:"Idle");
                bool enemyFlag=body.HealthFlag!=null&&body.HealthFlag.gameObject.activeSelf;
                body.Ring.enabled=!body.Dead&&(body.Scouted||enemyFlag||body.Id==hoverActor||body.Id==view.SelectedActor||s.Encounter?.CurrentActor==body.Id);
            }
            ShowChantReach(s);DriftVanishRune();UpdateBolts(s);TickImpact();
            UpdateWaystationContacts(s);
            if(fire!=null)fire.intensity=IsWaystation?HearthIntensity():2.6f+Mathf.Sin(Time.unscaledTime*11)*.20f+Mathf.Sin(Time.unscaledTime*19)*.12f;
            if(routeLine!=null){
                routeLine.enabled=navigation.Active&&navigation.PlannedCells.Count>0&&bodies.ContainsKey(navigation.MovingActor);
                if(routeLine.enabled){
                    var mover=bodies[navigation.MovingActor];
                    var first=navigation.PlannedCells[0];
                    bool leading=mover.ExitDirection!=Vector3.zero
                        &&(mover.Destination-Position(first.x,first.y)).sqrMagnitude>.001f;
                    int count=1+mover.Bends.Count+(leading?1:0);
                    routeLine.positionCount=navigation.PlannedCells.Count+count;
                    routeLine.SetPosition(0,mover.Root.position+Vector3.up*.06f);
                    for(int i=0;i<mover.Bends.Count;i++)routeLine.SetPosition(i+1,mover.Bends[i]+Vector3.up*.06f);
                    if(leading)routeLine.SetPosition(count-1,mover.Destination+Vector3.up*.06f);
                    for(int i=0;i<navigation.PlannedCells.Count;i++){
                        var cell=navigation.PlannedCells[i];
                        routeLine.SetPosition(i+count,Position(cell.x,cell.y)+Vector3.up*.06f);
                    }
                }
            }
            // A resized player or an attached render target can change the opening aspect
            // after Start. Do not pull the camera away once the player takes control.
            if(openingAspect>0&&view.Revision==0&&s.Encounter==null&&IsWaystation
                &&!playerFramed&&Mathf.Abs(tacticalCamera.aspect-openingAspect)>.01f)
                FrameApproach(s);
            HandleInput();
            FacePresentedTarget();
            CameraPose(false);
            view.PlaceTargetBanner(this);
            var rotation=tacticalCamera.transform.rotation;
            float unit=HealthPixel;
            foreach(var body in bodies.Values){
                var flag=body.HealthFlag??body.SelectionFlag;
                if(!body.Root.gameObject.activeInHierarchy)continue;
                bool flagged=flag!=null&&flag.gameObject.activeInHierarchy;
                if(flagged)FaceHealthFlag(body,flag,rotation,unit);
                if(flagged&&flag==body.HealthFlag){
                    bool emphasized=body.Id==hoverActor||view.Snapshot.Encounter?.CurrentActor==body.Id;
                    body.Ring.startColor=body.Ring.endColor=emphasized?Color.white:new Color(1,.72f,.65f,.52f);
                    body.Ring.widthMultiplier=emphasized?.04f:.025f;
                }
                // Pick and pose first. A label from the preceding frame can otherwise
                // name a different dwarf from the aim line and the shot preview.
                bool label=!body.Scouted&&!IsFollowingAttack&&Time.realtimeSinceStartup>=body.HitUntil&&
                    (body.Id==hoverActor||body.Id==view.SelectedActor&&!IsWaystation&&displayedZoom<6.3f);
                body.Label.gameObject.SetActive(label);
                if(!label)continue;
                body.Label.transform.rotation=rotation;
                if(flagged)body.Label.transform.position=flag.position+rotation*Vector3.up*(16*unit);
                body.Label.transform.localScale=Vector3.one*(flagged?4.4f*unit/body.Label.characterSize:Mathf.Clamp(displayedZoom/5.25f,.8f,1.95f));
            }
        }
        private static void Animate(Body body,string wanted,bool immediate=false)
        {
            if(body.Animator==null||!body.Animator.enabled||body.Animator.runtimeAnimatorController==null)return;
            if(!immediate&&body.Animation==wanted)return;
            int hash=Animator.StringToHash("Base Layer."+(wanted=="Chant"?"Invocation":wanted));
            if(!body.Animator.HasState(0,hash))return;
            if(immediate){body.Animator.Play(hash,0,wanted=="Death"?1f:0f);body.Animator.Update(0f);}
            else body.Animator.CrossFadeInFixedTime(hash,.08f,0,0f);
            body.Animation=wanted;
        }
        private void FacePresentedTarget()
        {
            if(!CampfireScoutedProfile.IsSelected(view.Snapshot)||view.InputBusy||IsFollowingAttack||navigation.Active)return;
            string target=view.IsTargeting&&view.AimIsValid?view.AimedActor:
                pointerShot.Frame==Time.frameCount&&pointerShot.State==view.Snapshot?pointerShot.Option?.Target:null;
            if(target==null||!bodies.TryGetValue(view.SelectedActor,out var actor)||actor.WalkDuration>0||
                !actor.Root.gameObject.activeInHierarchy||!bodies.TryGetValue(target,out var other)||actor==other||
                other.Scouted||!other.Root.gameObject.activeInHierarchy)return;
            var toward=other.Root.position-actor.Root.position;
            if(toward.sqrMagnitude>.001f)actor.Bearing=Quaternion.LookRotation(toward);
        }

        private void HandleInput()
        {
            manualPan=false;
            pointerShot=default;
            // Preserve the preview while the fire decision owns the pointer.
            // Even the dismissal frame cannot dispatch a second world command.
            if(view.FireOwnsInput){DropCameraAim();view.ConsumeCancelInput();return;}
            if(view.HandleCombatLogInput()){ClearWorldAim();UpdateHoverTarget(null);return;}
            if(view.BattleFinished||view.TurnLimitPaused){ClearWorldAim();UpdateHoverTarget(null);return;}
            var keyboard=Keyboard.current;var mouse=Mouse.current;
            if(view.ConsumeCancelInput()){
                if(mouse!=null)heldPointer=mouse.position.ReadValue();
                pointerShot=shownShot=default;
                primaryFrame=-1;
                ClearWorldAim();UpdateHoverTarget(null);
                return;
            }
            if(cameraAim.Held&&!CurrentCameraAim(out _)){
                DropCameraAim();shownShot=default;
            }
            if(view.HasSelectedShot)HoldCameraAim();
            if(keyboard!=null)
            {
                float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);
                // A quick tap can start and end between rendered frames.
                int AxisKey(UnityEngine.InputSystem.Controls.KeyControl key)=>key.isPressed||key.wasPressedThisFrame?1:0;
                float horizontal=AxisKey(keyboard.dKey)-AxisKey(keyboard.aKey);
                float vertical=AxisKey(keyboard.wKey)-AxisKey(keyboard.sKey);
                if(horizontal!=0||vertical!=0)PanCamera(new Vector3(horizontal,0,vertical).normalized*dt*(IsWaystation?Mathf.Clamp(displayedZoom*1.28f,3.6f,20):7));
                int orbit=AxisKey(keyboard.eKey)-AxisKey(keyboard.qKey);
                if(orbit!=0){ManualCamera();yaw+=orbit*dt*96;}
                if(keyboard.fKey.wasPressedThisFrame)FocusSelectedActor();
                if(keyboard.tKey.wasPressedThisFrame)CameraControl(CampfireAmbushView.CameraRequest.Target);
                if(!view.InputBusy){
                    int index=keyboard.digit1Key.wasPressedThisFrame?0:keyboard.digit2Key.wasPressedThisFrame?1:keyboard.digit3Key.wasPressedThisFrame?2:keyboard.digit4Key.wasPressedThisFrame?3:-1;
                    if(index>=0){view.SelectActor(CampfireSourceScenario.Party[index]);ClearWorldAim();return;}
                }
                if(!view.InputBusy&&keyboard.spaceKey.wasPressedThisFrame&&!view.AvailableOptions.Any(c=>c.Kind==CommandKind.EndFixedEncounter)){var end=view.AvailableOptions.FirstOrDefault(c=>c.Kind==CommandKind.EndRegularTurn);if(end!=null){view.Execute(end);ClearWorldAim();return;}}
            }
            if(mouse==null)return;
            Vector2 point=mouse.position.ReadValue();
            var document=view.GetComponent<UIDocument>();var root=document.rootVisualElement;
            var uiPoint=RuntimePanelUtils.ScreenToPanel(root.panel,new Vector2(point.x,Screen.height-point.y));
            var picked=root.panel.Pick(uiPoint);bool overUi=picked!=null&&picked!=root&&picked.name!="campfire-panel";
            if(mouse.leftButton.wasPressedThisFrame){
                view.ObservePrimaryPress(overUi||view.HudOwnsPress);
                if(view.HudOwnsPress||(!overUi||picked.name!="party-switch")&&view.ConsumeBusyPress()){
                    heldPointer=point;SuspendPointer();return;
                }
            }
            if(overUi){heldPointer=point;SuspendPointer();return;}
            if(mouse.middleButton.isPressed){
                var drag=mouse.delta.ReadValue();
                if(drag.sqrMagnitude>0){
                    if(IsWaystation){
                        // Convert screen pixels to the displayed ground plane so close zoom
                        // and different window heights do not make drag speed jump.
                        float worldPerPixel=2*displayedZoom/Mathf.Max(1,tacticalCamera.pixelHeight);
                        float groundY=drag.y/Mathf.Sin(ApproachCameraPitch*Mathf.Deg2Rad);
                        PanCamera(-new Vector3(drag.x,0,groundY)*worldPerPixel);
                    }else PanCamera(-new Vector3(drag.x,0,drag.y)*(.0025f*zoom));
                }
            }
            // Input System 1.20 defaults to one unit per wheel notch, not the old Windows 120.
            float wheel=mouse.scroll.ReadValue().y;
            if(InputSystem.settings.scrollDeltaBehavior==InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange
                &&(Application.platform==RuntimePlatform.WindowsEditor||Application.platform==RuntimePlatform.WindowsPlayer))wheel/=120f;
            if(Mathf.Abs(wheel)>.01f)ZoomAtPointer(point,wheel);
            // Closing a tray, changing actor, and losing a fallen foe's collider
            // can all put the ground beneath a motionless cursor.
            // A fresh click always wins, even at the very same pixel.
            if(heldPointer.HasValue&&(mouse.leftButton.wasPressedThisFrame||manualPan||
                Mathf.Abs(wheel)>.01f||(point-heldPointer.Value).sqrMagnitude>16f))
                heldPointer=null;
            if(view.InputBusy){ClearWorldAim();UpdateHoverTarget(null);return;}
            if(mouse.middleButton.isPressed||cameraInputFrame==Time.frameCount){
                if(mouse.leftButton.wasPressedThisFrame)view.SetPresentationHint("Release camera controls to act.");
                SuspendPointer();return;
            }
            if(!AutoCamera&&CameraTravelling){
                // Never eat the first click during the tail of an orbit. Stop
                // exactly on the rendered pose, then use the real picker below.
                if(mouse.leftButton.wasPressedThisFrame)StopCameraEase();
                else {HoldCameraAim();SuspendPointer();return;}
            }
            if(heldPointer.HasValue&&!view.IsTargeting){ClearWorldAim();UpdateHoverTarget(null);return;}
            Ray ray=tacticalCamera.ScreenPointToRay(point);
            Body pointed=null;if(Physics.Raycast(ray,out var hit,120))pointed=bodies.Values.FirstOrDefault(b=>b.Root.gameObject.activeInHierarchy&&hit.transform==b.Root);
            if(pointed!=null&&pointed.Scouted){
                // An overlapping briefing silhouette must never obscure a selectable
                // companion or a sighted foe. Prefer the nearest real body under it.
                pointed=null;
                float nearest=120;
                foreach(var body in bodies.Values){
                    if(body.Scouted||!body.PickCollider.enabled||!body.Root.gameObject.activeInHierarchy)continue;
                    if(body.PickCollider.Raycast(ray,out var other,nearest)){
                        pointed=body;nearest=other.distance;
                    }
                }
                if(pointed==null&&!WatchAim(view.TargetingKind)){ShowScoutedHint(point);return;}
            }
            if(pointed!=null&&!CanDisplayActor(view.Snapshot,pointed.Id))pointed=null;
            if(!view.CanIssueWorldIntent){
                UpdateHoverTarget(pointed?.Id);
                ClearWorldAim();
                if(mouse.leftButton.wasPressedThisFrame){
                    if(pointed!=null&&CampfireSourceScenario.Party.Contains(pointed.Id))view.SelectActor(pointed.Id);
                    else view.ExplainWorldLock();
                }
                return;
            }
            var ground=new Plane(Vector3.up,Vector3.zero);
            bool onGround=ground.Raycast(ray,out float enter);
            Vector3 groundPoint=onGround?ray.GetPoint(enter):Vector3.zero;
            int x=Mathf.RoundToInt(groundPoint.x/Cell+2),y=Mathf.RoundToInt(groundPoint.z/Cell+2);
            onGround=onGround&&MapCell(view.Snapshot,x,y);
            // A click on the ground ring is also inspection, never a walk order.
            if(pointed==null&&onGround&&!WatchAim(view.TargetingKind)&&CampfireScoutedProfile.Staging(view.Snapshot)){
                foreach(var body in bodies.Values){
                    if(body.Scouted&&(body.Root.position-groundPoint).sqrMagnitude<.76f*.76f){
                        ShowScoutedHint(point);return;
                    }
                }
            }
            if(onGround&&!view.IsGroundTargeting)pointed=PickVisibleRing(pointed,groundPoint,ray);
            if(KeepCameraAim(pointed,point,x,y,onGround,mouse.leftButton.wasPressedThisFrame))return;
            UpdateHoverTarget(pointed?.Id);
            view.ShowFireWarning(onGround&&FireCell(view.Snapshot,x,y)||navigation.PlannedCells.Any(p=>FireCell(view.Snapshot,p.x,p.y)));
            if(view.IsTargeting){
                // A character at the edge of the map can be hit above the last walkable cell.
                // Only a ground-targeted ability needs the ray's floor intersection on the map.
                if(!onGround&&(view.IsGroundTargeting||pointed==null)){ClearWorldAim();return;}
                if(WatchAim(view.TargetingKind)){x--;y--;}
                view.PreviewAbilityTarget(pointed?.Id,x,y);ShowAimPreview(pointed,x,y);
                bool previewApproach=pointed!=null&&view.HighlightApproach&&!navigation.Active;
                if(previewApproach)ShowPointerRoute(x,y,pointed.Id,point,false);
                else if(pointerRouteRevision>=0)ClearPointerPreview();
                bool blocked=previewApproach&&!pointerRouteValid;
                if(blocked)aimOutline.startColor=aimOutline.endColor=new Color(1,.3f,.23f,.8f);
                view.ShowTargetHint(previewApproach?pointerRouteHint:view.TargetingPointerHint,point,this);
                ObserveShotPointer(view.PointerForecastOption,pointed);
                if(mouse.leftButton.wasPressedThisFrame){
                    if(view.AimIsValid){
                        ConfirmPointerAim(pointed,point,false);
                    }
                    else if(pointed!=null&&view.PrepareTargetedApproach(pointed.Id))navigation.ApproachTarget(pointed.Id);
                    else view.ConfirmAbilityTarget();
                }
                return;
            }
            if(aimOutline!=null)aimOutline.enabled=false;
            if(onGround&&pointed==null)ShowPointerRoute(x,y,null,point,true);
            else if(pointed!=null&&!navigation.Active)ShowPrimaryGuide(pointed,point);
            else ClearPointerPreview();
            if(!mouse.leftButton.wasPressedThisFrame)return;
            if(pointed!=null)
            {
                if(CampfireSourceScenario.Party.Contains(pointed.Id)){view.SelectActor(pointed.Id);return;}
                if(view.BeginPrimaryAttackTarget(pointed.Id)){
                    if(CampfireScoutedProfile.Staging(view.Snapshot)&&view.AimIsValid){
                        HoldCameraAim(true);
                        view.SetPresentationHint("Target selected. Click again to begin the ambush.");return;
                    }
                    if(view.AimIsValid){
                        ConfirmPointerAim(pointed,point,true);
                    }else if(view.AimCanAttemptApproach&&view.PrepareTargetedApproach(pointed.Id))navigation.ApproachTarget(pointed.Id);
                    else view.ConfirmAbilityTarget();
                }
                return;
            }
            if(onGround)navigation.MoveToCell(x,y);
        }
        private void ConfirmPointerAim(Body pointed,Vector2 point,bool primary)
        {
            if(HoldForShotPreview(pointed,point,primary)){HoldCameraAim(true);return;}
            if(view.ConfirmAbilityTarget())heldPointer=point;
        }
        private const float AllegianceRadius=.67f;
        private Body PickVisibleRing(Body pointed,Vector3 groundPoint,Ray ray)
        {
            if(!CampfireCommanderProfile.IsSelected(view.Snapshot))return pointed;
            // When silhouettes overlap, an eligible body keeps priority. Allow the
            // player to reach a marked ally or foe by its actual rendered foot ring
            // even when an ineligible figure stands in front. Never snap area spells.
            if(view.IsTargeting&&!view.IsGroundTargeting){
                CacheGuideChoices();
                if(pointed!=null&&eligibleBodies.Contains(pointed)&&!pointed.Dead&&!pointed.Scouted
                    &&pointed.PickCollider.enabled&&pointed.Root.gameObject.activeInHierarchy
                    &&CanDisplayActor(view.Snapshot,pointed.Id))return pointed;
                if(new Plane(Vector3.up,Vector3.up*ReticleHeight).Raycast(ray,out float t)){
                    var hit=ray.GetPoint(t);
                    Body closest=null;
                    float closestDistance=float.PositiveInfinity;
                    foreach(var candidate in eligibleBodies){
                        if(candidate.Scouted||candidate.Dead||!candidate.PickCollider.enabled||
                            !candidate.Root.gameObject.activeInHierarchy)continue;
                        var offset=candidate.Root.position-hit;
                        bool locked=candidate.Id==view.AimedActor||view.BolsterChosen(candidate.Id)||view.CommanderPicked(candidate.Id);
                        float radius=ReticleRadius(locked);
                        float distance=offset.x*offset.x+offset.z*offset.z;
                        if(distance>radius*radius||distance>closestDistance||!CanDisplayActor(view.Snapshot,candidate.Id))continue;
                        // Equal distances must not depend on dictionary traversal or draw order.
                        if(closest!=null&&distance==closestDistance&&string.CompareOrdinal(candidate.Id,closest.Id)>=0)continue;
                        closest=candidate;
                        closestDistance=distance;
                    }
                    if(closest!=null)return closest;
                }
            }
            if(pointed!=null)return pointed;
            // The enemy's ordinary allegiance circle also works for melee heroes.
            Body nearest=null;
            float best=float.PositiveInfinity;
            // Equal distances resolve in roster order even during a crossing animation.
            var enemies=CampfireSourceScenario.Enemies;
            for(int i=0;i<enemies.Count;i++){
                if(!bodies.TryGetValue(enemies[i],out var body)||body.Scouted||body.Dead
                    ||!body.PickCollider.enabled||!body.Ring.enabled||!body.Ring.gameObject.activeInHierarchy)continue;
                var offset=body.Root.position-groundPoint;
                float d=offset.x*offset.x+offset.z*offset.z;
                if(d>AllegianceRadius*AllegianceRadius||d>=best||!CanDisplayActor(view.Snapshot,body.Id))continue;
                nearest=body;best=d;
            }
            return nearest;
        }
        private void ShowScoutedHint(Vector2 point)
        {
            if(CurrentCameraAim(out var held)){DrawCameraAim(held);return;}
            ClearWorldAim();UpdateHoverTarget(null);
            view.SetWorldPointerHint("Scouted · out of sight",point);
        }
        private void ClearWorldAim()
        {
            DropCameraAim();ClearPointerPreview();view.ClearAbilityAim();view.ShowFireWarning(false);
            if(aimOutline!=null)aimOutline.enabled=false;
        }
        private void UpdateHoverTarget(string actor)
        {
            if(hoverInitialized&&hoverActor==actor&&hoverRevision==view.Revision&&view.HoveredActor==actor)return;
            hoverActor=actor;hoverRevision=view.Revision;hoverInitialized=true;view.HoverTarget(actor);
        }
        // Project the displayed poses only. Never reserve a screen rectangle
        // based on a concealed actor or its undisclosed simulation position.
        internal int VisibleFigureRects(Rect[] result,float width,float height)
        {
            float halfWidth=Mathf.Max(34,height*.42f/tacticalCamera.orthographicSize);
            int count=0;
            foreach(var body in bodies.Values){
                if(body.Scouted||body.Dead||!body.Root.gameObject.activeInHierarchy)continue;
                var feet=tacticalCamera.WorldToViewportPoint(body.Root.position);
                if(feet.z<=0||feet.x<0||feet.x>1||feet.y<0||feet.y>1)continue;
                var head=tacticalCamera.WorldToViewportPoint(body.Root.position+Vector3.up*2.4f);
                result[count++]=Rect.MinMaxRect(feet.x*width-halfWidth,(1-head.y)*height-12,
                    feet.x*width+halfWidth,(1-feet.y)*height+halfWidth*.7f);
                if(count==result.Length)break;
            }
            return count;
        }

        private void ShowAimPreview(Body pointed,int x,int y)
        {
            bool ground=view.IsGroundTargeting;
            aimOutline.enabled=ground||pointed!=null;if(!aimOutline.enabled)return;
            var color=view.HighlightAim?GuideColor(view.TargetingKind,pointed):view.HighlightApproach?GuideGold:GuideBlocked;
            aimOutline.startColor=aimOutline.endColor=color;
            aimOutline.widthMultiplier=GuideStroke;
            Vector3 center=ground?AimCenter(view.TargetingKind,x,y):pointed.Root.position;
            if(ground){
                float extent=AimExtent(view.TargetingKind);
                aimOutline.positionCount=4;
                aimOutline.SetPosition(0,center+new Vector3(-extent,.08f,-extent));
                aimOutline.SetPosition(1,center+new Vector3(-extent,.08f,extent));
                aimOutline.SetPosition(2,center+new Vector3(extent,.08f,extent));
                aimOutline.SetPosition(3,center+new Vector3(extent,.08f,-extent));
            }else{
                aimOutline.positionCount=48;for(int i=0;i<48;i++){float angle=i*Mathf.PI*2/48;aimOutline.SetPosition(i,center+new Vector3(Mathf.Cos(angle)*.84f,.08f,Mathf.Sin(angle)*.84f));}
            }
        }
        private void ForgetPointer()
        {
            ClearPointerPreview();
            if(!view.CancelledThisFrame)return;
            pointerShot=shownShot=default;
            primaryFrame=-1;
            var mouse=Mouse.current;
            if(mouse!=null)heldPointer=mouse.position.ReadValue();
            ClearWorldAim();
        }
        private void ClearPointerPreview()
        {
            pointerRouteRevision=-1;pointerRouteValid=false;pointerRoute.Clear();
            pointerCrossesFire=false;
            if(routeLine!=null&&(navigation==null||!navigation.Active))routeLine.enabled=false;
            view?.ClearWorldPointerHint();
        }
        private void ShowPointerRoute(int x,int y,string target,Vector2 screenPosition,bool showHint)
        {
            // This is a cached read of the same native-aware planner, never a queued intent.
            // A committed/queued route always owns the line until it finishes or is cancelled.
            if(navigation.Active){if(showHint)view.ClearWorldPointerHint();return;}
            if(pointerRouteRevision!=view.Revision||pointerRouteActor!=view.SelectedActor||pointerRouteX!=x||pointerRouteY!=y||pointerRouteTarget!=target||pointerRouteKind!=view.TargetingKind){
                pointerRoute.Clear();pointerRouteRevision=view.Revision;pointerRouteActor=view.SelectedActor;
                pointerRouteX=x;pointerRouteY=y;pointerRouteTarget=target;pointerRouteKind=view.TargetingKind;
                pointerRouteValid=navigation.PreviewSteps(x,y,target,pointerRoute,out pointerRouteHint,out pointerBudgetSteps);
                pointerCrossesFire=pointerRouteValid&&CampfirePointAndClick.EntersFire(view.Snapshot,pointerRoute,pointerBudgetSteps);
                pointerRouteHint+=RouteProtectionHint();
            }
            bool visible=pointerRouteValid&&pointerRoute.Count>0&&bodies.TryGetValue(view.SelectedActor,out _);
            routeLine.enabled=visible;
            if(visible){
                routeLine.positionCount=pointerRoute.Count+1;routeLine.SetPosition(0,bodies[view.SelectedActor].Root.position+Vector3.up*.06f);
                for(int i=0;i<pointerRoute.Count;i++)routeLine.SetPosition(i+1,Position(pointerRoute[i].x,pointerRoute[i].y)+Vector3.up*.06f);
                view.ShowFireWarning(FireCell(view.Snapshot,x,y)||pointerCrossesFire);
            }
            if(showHint)view.SetWorldPointerHint(pointerRouteHint??"",screenPosition);
        }
        private void ZoomAtPointer(Vector2 screen,float wheel)
        {
            ManualCamera();
            if(!IsWaystation){zoom=Mathf.Clamp(zoom-wheel*.8f,5.5f,13);return;}
            // Intersect the actual rendered ray, including the HUD's vertical
            // offset. Preserve the anchor at each interpolation sample, even
            // if the next notch arrives before the previous zoom has settled.
            var ray=tacticalCamera.ScreenPointToRay(screen);
            if(displayedZoom<=0||!new Plane(Vector3.up,displayedFocus).Raycast(ray,out float t))return;
            float requested=Mathf.Clamp(zoom*Mathf.Pow(.88f,Mathf.Clamp(wheel,-5,5)),ApproachMinimumZoom,25);
            if(Mathf.Approximately(zoom,requested))return;
            var axis=(displayedFocus-ray.GetPoint(t))/displayedZoom;
            axis.y=0;
            if((zoom-displayedZoom)*(requested-displayedZoom)<0)zoomVelocity=0;
            focus=displayedFocus+axis*(requested-displayedZoom);
            focusVelocity=axis*zoomVelocity;
            zoom=requested;
            ClampFocus();
        }

        private void PanCamera(Vector3 localDelta)
        {
            if(IsWaystation){
                // A manual pan takes over from an unfinished F/portrait focus immediately.
                // There is no auto-follow or selection-driven recenter to pull it back.
                if(!manualPan&&!wasManualPan){focus=displayedFocus;focusVelocity=Vector3.zero;}
                ManualCamera();manualPan=true;
            }
            focus+=Quaternion.Euler(0,IsWaystation?displayedYaw:yaw,0)*localDelta;ClampFocus();
        }
        private void CameraPose(bool instant)
        {
            tacticalCamera.orthographic=true;
            if(!IsWaystation){
                var legacyRotation=Quaternion.Euler(52,yaw,0);var legacyDestination=focus-legacyRotation*Vector3.forward*19;
                tacticalCamera.orthographicSize=Mathf.Lerp(tacticalCamera.orthographicSize,zoom,instant?1:Time.unscaledDeltaTime*8);
                tacticalCamera.transform.position=instant?legacyDestination:Vector3.Lerp(tacticalCamera.transform.position,legacyDestination,Time.unscaledDeltaTime*9);
                tacticalCamera.transform.rotation=legacyRotation;return;
            }
            if(instant){displayedFocus=focus;displayedYaw=yaw;displayedZoom=zoom;focusVelocity=Vector3.zero;yawVelocity=zoomVelocity=0;wasManualPan=false;}
            else {
                float dt=Mathf.Max(.0001f,Time.unscaledDeltaTime);
                bool follow=AutoCamera&&!manualPan;
                float tick=follow?Mathf.Min(.06f,dt):dt;
                displayedFocus=Vector3.SmoothDamp(displayedFocus,focus,ref focusVelocity,manualPan?.052f:follow?.225f:.105f,Mathf.Infinity,tick);
                displayedYaw=Mathf.SmoothDampAngle(displayedYaw,yaw,ref yawVelocity,.082f,Mathf.Infinity,dt);
                displayedZoom=Mathf.SmoothDamp(displayedZoom,zoom,ref zoomVelocity,follow?.225f:.105f,Mathf.Infinity,tick);
            }
            // A shallower view keeps the existing character silhouettes readable without
            // enlarging bodies, colliders, footprints or authoritative actor positions.
            var rotation=Quaternion.Euler(ApproachCameraPitch,displayedYaw,0);
            // Focus sits at 62–66% of viewport height: the compact HUD needs more room.
            float dockOffset=Mathf.Lerp(.32f,.24f,Mathf.InverseLerp(540,900,tacticalCamera.pixelHeight));
            Vector3 framedFocus=displayedFocus-rotation*Vector3.up*(displayedZoom*dockOffset);
            tacticalCamera.farClipPlane=Mathf.Max(tacticalCamera.farClipPlane,160);
            tacticalCamera.orthographicSize=displayedZoom;
            tacticalCamera.transform.SetPositionAndRotation(framedFocus-rotation*Vector3.forward*Mathf.Max(35,displayedZoom*2.2f),rotation);
            wasManualPan=manualPan;
        }
        private void OnDestroy(){if(compactGraphics&&tacticalCamera){tacticalCamera.allowMSAA=previousMsaa;tacticalCamera.allowHDR=previousHdr;}DisposeCampAudio();RestoreWaystationLighting();if(originalSceneFog.HasValue)RenderSettings.fog=originalSceneFog.Value;foreach(var mesh in meshes)if(mesh!=null)Destroy(mesh);foreach(var texture in textures)if(texture!=null)Destroy(texture);foreach(var material in materials)if(material!=null)Destroy(material);if(scenePipeline!=null&&QualitySettings.renderPipeline==scenePipeline)QualitySettings.renderPipeline=previousPipeline;}
    }
}
#endif
