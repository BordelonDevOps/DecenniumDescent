#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class CampfireAmbushView : MonoBehaviour
    {
        [SerializeField] private StyleSheet style;
        [SerializeField] private Font font;
        private CampfireAmbushSession session;
        private string selected;
        private Label heading, feedback, status;
        private VisualElement panel, party;
        private ScrollView actions;
        private Sprite square;
        private GameObject world;
        private readonly Dictionary<string, SpriteRenderer> actors = new Dictionary<string, SpriteRenderer>();
        private float nextEnemy;
        private bool started;
        public string SavePath => Path.Combine(Application.persistentDataPath,"DecenniumTestOnly","campfire-v1.ddsave");
        public long Revision => session?.Capture().Revision ?? -1;
        public int ActorCount => session?.Capture().Actors.Length ?? 0;
        public void Configure(StyleSheet stylesheet, Font textFont) { style=stylesheet; font=textFont; }
        private void OnEnable() { if(started) Initialize(); }
        private void Start() { started=true; Initialize(); }
        private void Initialize()
        {
            if(panel!=null)return;
            if(session==null)session=new CampfireAmbushSession();
            selected=selected??CampfireAmbushScenario.Party[0];
            square=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,Texture2D.whiteTexture.width,Texture2D.whiteTexture.height),Vector2.one*.5f,Texture2D.whiteTexture.width);
            world=new GameObject("TEST_ONLY_CampfireViews");world.transform.SetParent(transform,false);
            for(int x=0;x<5;x++)for(int y=0;y<5;y++)
                Tile("Floor",x,y,2,TestOnlyPolicy.Walkable(x,y)?new Color(.14f,.21f,.18f):new Color(.32f,.34f,.35f),.94f);
            Tile("Campfire stones",3,3,1,new Color(.37f,.31f,.24f),.72f);
            Tile("Campfire embers",3,3,.5f,new Color(1f,.32f,.07f),.42f);
            Tile("Campfire core",3,3,.3f,new Color(1f,.76f,.25f),.22f);
            foreach(var actor in session.Capture().Actors)
                actors.Add(actor.Id,Tile(Name(actor.Id),actor.X,actor.Y,-.2f,Color.white,.56f));
            var root=GetComponent<UIDocument>().rootVisualElement;
            panel=new VisualElement {name="campfire-panel"};root.Add(panel);
            if(style!=null)panel.styleSheets.Add(style);
            if(font!=null)panel.style.unityFont=font;
            heading=new Label("CAMPFIRE AMBUSH");heading.AddToClassList("title");panel.Add(heading);
            panel.Add(new Label("Melee prototype • 4 party / 6 enemies"));
            status=new Label();panel.Add(status);
            party=new VisualElement();party.AddToClassList("party");panel.Add(party);
            feedback=new Label("Choose a stance, move, then attack. Enemy turns run automatically.");feedback.AddToClassList("feedback");panel.Add(feedback);
            actions=new ScrollView();actions.AddToClassList("actions");panel.Add(actions);
            var files=new VisualElement();files.AddToClassList("files");panel.Add(files);
            Button(files,"Save",()=>Attempt(()=>{Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
                new FileSaveStore().Save(SavePath,new SnapshotCodec().Decode(session.Save()));},"Saved encounter"));
            Button(files,"Load",()=>Attempt(()=>session=new CampfireAmbushSession(saved:new SnapshotCodec().Encode(new FileSaveStore().Load(SavePath))),"Restored encounter"));
            Button(files,"Restart",()=>Attempt(()=>session=new CampfireAmbushSession(),"New encounter; disk save retained"));
            panel.Add(new Label("TEST_ONLY • numerical melee profiles\nCampfire is visual. Ambush, scouting and co-op follow."));
            Refresh();
        }
        private static void Button(VisualElement parent,string text,Action action)
        {parent.Add(new Button(action){text=text});}
        private SpriteRenderer Tile(string name,float x,float y,float z,Color color,float size)
        {
            var go=new GameObject(name);go.transform.SetParent(world.transform,false);go.transform.position=new Vector3(x,y,z);
            go.transform.localScale=Vector3.one*size;var view=go.AddComponent<SpriteRenderer>();view.sprite=square;view.color=color;return view;
        }
        public void SelectParty(int index)
        {if(index<0||index>=4)throw new ArgumentOutOfRangeException(nameof(index));selected=CampfireAmbushScenario.Party[index];Refresh();}
        public void SubmitOption(int index)
        {
            var options=session.Options(selected);if(index<0||index>=options.Count)throw new ArgumentOutOfRangeException(nameof(index));
            Submit(options[index]);
        }
        private void Submit(Command command)=>Attempt(()=>{
            var result=session.SubmitPlayer(command);feedback.text=result.Outcome==Outcome.Committed?Label(command)+" completed.":"Unable to act: "+result.Code;
        },null);
        private void Attempt(Action action,string success)
        {
            try {action();if(success!=null)feedback.text=success;Refresh();}
            catch(Exception error){feedback.text=error.Message;Debug.LogWarning(error.ToString());}
        }
        private void Update()
        {
            if(session==null||panel==null||Time.unscaledTime<nextEnemy||session.BattleOutcome!="In progress")return;
            nextEnemy=Time.unscaledTime+.45f;
            try {var result=session.StepEnemy();if(result!=null){feedback.text="Enemy: "+result.Outcome+" / "+result.Code;Refresh();}}
            catch(Exception error){feedback.text=error.Message;enabled=false;Debug.LogException(error);}
        }
        private void Refresh()
        {
            if(panel==null)return;
            var s=session.Capture();
            status.text=session.BattleOutcome+" • Round "+s.Encounter?.Round+"\nActive: "+Name(s.Encounter?.CurrentActor)+" • Selected: "+Name(selected);
            party.Clear();
            for(int i=0;i<4;i++) {int index=i;string id=CampfireAmbushScenario.Party[i];var life=s.Lives.Single(x=>x.ActorId==id);
                Button(party,(id==selected?"▶ ":"")+Name(id)+"  "+life.Hp+"/"+life.MaximumHp,()=>SelectParty(index));}
            foreach(var actor in s.Actors)
            {
                var life=s.Lives.Single(x=>x.ActorId==actor.Id);var view=actors[actor.Id];
                view.transform.position=new Vector3(actor.X,actor.Y,-.2f);
                view.color=life.Dead?new Color(.23f,.24f,.24f):life.Hp==0?new Color(.51f,.43f,.37f)
                    :actor.Id==selected?new Color(.54f,.90f,1f):CampfireAmbushScenario.Party.Contains(actor.Id)?new Color(.22f,.58f,.83f):new Color(.84f,.32f,.22f);
                view.transform.localScale=Vector3.one*(actor.Id==s.Encounter?.CurrentActor ? .68f:.56f);
            }
            actions.Clear();var options=session.Options(selected);
            foreach(var command in options){var captured=command;Button(actions,Label(command),()=>Submit(captured));}
            if(options.Count==0)actions.Add(new Label("No available action for this selection. Select the active party member or the party member asked to respond."));
        }
        private static string Label(Command c)
        {
            if(c.Kind==CommandKind.SelectCombatStance)return "Stance: "+(CombatStance)c.Combat.Stance;
            if(c.Kind==CommandKind.TacticalStep)return "Move to "+c.X+", "+c.Y;
            if(c.Kind==CommandKind.AttackClub)return "Attack "+Name(c.Target);
            if(c.Kind==CommandKind.EndRegularTurn)return "End turn";
            return c.Kind+" "+(c.Combat?.Choice==true?"Accept":"Decline / ordinary outcome");
        }
        public static string Name(string id)
        {
            for(int i=0;i<4;i++)if(CampfireAmbushScenario.Party[i]==id)return new[]{"Aster","Bryn","Cora","Dain"}[i];
            for(int i=0;i<6;i++)if(CampfireAmbushScenario.Enemies[i]==id)return "Raider "+(i+1);
            return id??"—";
        }
        private void OnDisable()
        {
            panel?.RemoveFromHierarchy();panel=null;actors.Clear();
            if(world!=null)Destroy(world);if(square!=null)Destroy(square);world=null;square=null;
        }
    }
}
#endif
