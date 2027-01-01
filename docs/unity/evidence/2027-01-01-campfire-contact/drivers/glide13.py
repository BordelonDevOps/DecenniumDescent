from pathlib import Path
import difflib
r=Path(__file__).resolve().parent
base=(r/'ClashProbe.cs.txt').read_text()
driver=base.replace('\\thp\\tvisible");','\\thp\\tvisible\\tpaidRevision");').replace('{(b.Root.gameObject.activeInHierarchy?1:0)}");','{(b.Root.gameObject.activeInHierarchy?1:0)}\\t{lastPaidRevision}");')
assert driver.count('paidRevision')==1 and driver.count('{lastPaidRevision}')==1
(r/'GlideProbe.cs.txt').write_text(driver)
(r/'Glide.patch.txt').write_text(''.join(difflib.unified_diff(base.splitlines(True),driver.splitlines(True),fromfile='ClashProbe.cs.txt',tofile='GlideProbe.cs.txt')))
(r/'runGlide.ps1').write_text((r/'runClash.ps1').read_text().replace('ClashProbe.cs.txt','GlideProbe.cs.txt'))
