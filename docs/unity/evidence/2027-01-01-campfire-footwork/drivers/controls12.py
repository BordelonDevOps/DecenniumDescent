from pathlib import Path
r=Path(__file__).resolve().parent
p=(r/'StepProbe.cs.txt').read_text()
a,b=p.index('    IEnumerator Exercise(){'),p.index('    Texture2D grabUI')
session="""        internal void StepDwarfProbe()=>RunCommand(null);
        internal void ObserveFresh(CampfireSourceSession fresh,string actor=R.Thief){
            session=fresh;selected=actor;previousTurn=null;failedAutoEnd=-1;ClearCombatLog();SetMenuVisible(false);ColdRender();
        }
"""
observer="""        internal string RelaySight()=>string.Concat(CampfireSourceScenario.Enemies.Select(id=>bodies.TryGetValue(id,out var b)&&b.Root.gameObject.activeInHierarchy&&!b.Scouted?"1":"0"));
"""
p=p[:a]+(r/'reaction12.inc').read_text()+'\n'+(r/'stale12.inc').read_text()+'\n'+(r/'controls12.inc').read_text()+'\n'+p[b:]
p=p.replace('        internal Transform RelayVisual',observer+'        internal Transform RelayVisual').replace('        internal void RelayRestart()',session+'        internal void RelayRestart()')
(r/'ControlProbe.cs.txt').write_text(p)
(r/'runControl.ps1').write_text((r/'runStep.ps1').read_text().replace('StepProbe.cs.txt','ControlProbe.cs.txt'))
