from pathlib import Path
r=Path(__file__).resolve().parent
def write(stem,*args):
 raw=(r/(stem+'12.py')).read_text()
 for old,new in args:
  assert old in raw,old
  raw=raw.replace(old,new)
 (r/(stem+'13.py')).write_text(raw)
write('routes', ('The newer driver adds corner pictures after tactical data collection. K2 is the retained Build11 control.','Both runs use the same Step driver, including post-timing corner pictures. L3 is the retained Build12 control.'))
write('angles',('K2 is the retained Build11 control.','L3 is the retained Build12 control.'))
write('paths',('(.005,.01,.02,.04)','(.005,.01,.02,.025,.04,.05,.1)'),("('0.005','0.01','0.02','0.04')","('0.005','0.01','0.02','0.025','0.04','0.05','0.1')"))
write('ordinary',('from routes12','from routes13'),('from paths12','from paths13'),(" if audit:(q/"," if audit and tag==candidate+'ordinary':(q/"),('All saved bytes compared with K2','All saved bytes compared with L3'))
write('battle',('battle12.py','battle13.py'),('Same profile and receipts as retained K2.','Same profile and receipts as retained L3.'))
write('intervals',('k2fight','l3fight'))
write('compare',('The retained K2 baseline completed both replays but incorrectly required a hit. The new driver validates','The retained L3 baseline and candidate both validate'),(' if not summary[\'complete\']:'," assert summary['complete']\n if not summary['complete']:"))
write('installhold',("for src in dict.fromkeys(['r0','r3','q3','s1','j1','k2',arm]):","from stage13 import layers\nfor src in layers(arm):"))
write('comparehold',('The earlier K2 control is expected to reproduce lost distance integrity. Any failed assertions are included verbatim.','Both control and candidate must traverse exactly one cell despite the deliberately injected stale synchronization.'),("abs(old['rootDistanceWorld']-6.45)<=.001","abs(old['rootDistanceWorld']-2.15)<=.001 and old['completed'] and not old['issues'] and old['checks']==new['checks']==24"))
