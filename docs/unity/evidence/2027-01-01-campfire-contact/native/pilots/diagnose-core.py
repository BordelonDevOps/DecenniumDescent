from pathlib import Path
src=Path("com.decennium.foundation/Runtime/Core/Simulation.cs")
dest=Path("artifacts/lagNative/diag")
dest.mkdir(exist_ok=True)
s=src.read_text(encoding="utf-8-sig")
a=s.index("        public static void Snapshot(Snapshot s)\n")
b=s.index("            FerryWraithProfile.Validate(s);",a)
rows=s[a:b].splitlines()
for i, line in enumerate(rows):
    if line=="        {":
        rows[i]+='\n            LagNative.Mark("begin");'
    elif 'throw new ArgumentException("Invalid receipt.");' in line:
        rows[i]+='\n            LagNative.Mark("receipt valid");'
    elif 'throw new ArgumentException("Duplicate receipt.");' in line:
        rows[i]+='\n            LagNative.Mark("receipt duplicate");'
    elif line.startswith("            ") and ".Validate" in line and line.endswith(");") and not line.startswith("                "):
        rows[i]+='\n            LagNative.Mark("'+line.strip().split(".")[0].split(" ")[-1]+'");'
s=s[:a]+"\n".join(rows)+"\n"+s[b:]+"""
namespace Decennium.Foundation {
    public static class LagNative {
        public static System.Action<string> Sink;
        public static void Mark(string step){if(Sink!=null)Sink(step);}
    }
}
"""
(dest/src.name).write_text(s)
