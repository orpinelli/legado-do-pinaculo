# Tres aparencias por classe: os retratos de party.py com outras cores (as mesmas dos modelos 3D)
import re,colorsys
src=open("party.py").read().split("W,H=300,120")[0]; exec(src)
import subprocess
def dk(h,f=.72): r,g,b=[int(h[i:i+2],16) for i in(1,3,5)]; return "#%02x%02x%02x"%tuple(int(c*f) for c in(r,g,b))
def sk(h): return dk(h,.79)
BASE=dict(guerreiro=("#e0a878","#b87a54"),assassino=("#e0a878","#b87a54"),arqueiro=("#e0a878","#b87a54"),mago=("#e6b58c","#bf8a64"),batedor=("#c98d62","#a06a46"))
V=dict(
 guerreiro=[("#a86a42",{"#8a4a22":"#2a1c18","#4a2212":"#120a08","#c2503c":"#3f6fb0","#b5533f":"#4a78b0","#3a1a22":"#141f3a"}),
            ("#f0c49c",{"#8a4a22":"#d0a850","#4a2212":"#8a6420","#c2503c":"#5c8c4e","#b5533f":"#6a9a5a","#3a1a22":"#1c301e","#a9b4c0":"#b9a98c","#6c7886":"#85765c","#7c8794":"#8f8068","#566170":"#655a48"})],
 assassino=[("#f0c49c",{"#3b3158":"#5a2630","#282040":"#3c1820","#2c2540":"#40202a","#1d182e":"#2a141c","#8a2f3c":"#2c2a3a","#661f2e":"#1c1a28","#d8f36a":"#ffd24a","#5a4a8a":"#8a3a48","#1a1430":"#2a1018"}),
            ("#a86a42",{"#3b3158":"#28483c","#282040":"#1a3028","#2c2540":"#203a30","#1d182e":"#14261f","#8a2f3c":"#b08a3a","#661f2e":"#80622a","#d8f36a":"#8affd0","#5a4a8a":"#3a7a68","#1a1430":"#0e241e"})],
 arqueiro=[("#a86a42",{"#4d7a45":"#3a648c","#365a35":"#28486a","#5c8c4e":"#4678a4","#416a3b":"#305880","#d08a3a":"#3a2320","#c2503c":"#f0d080","#7fa25a":"#7aa2c0","#1e3324":"#182a3c"}),
           ("#f0c49c",{"#4d7a45":"#8c4c34","#365a35":"#683624","#5c8c4e":"#a05a3e","#416a3b":"#78402c","#d08a3a":"#b84a2c","#c2503c":"#5c8c4e","#7fa25a":"#c89a5a","#1e3324":"#3c2418"})],
 mago=[("#e0a878",{"#3c4f9c":"#6d3f94","#2a3876":"#4e2c6e","#e8e6ee":"#7a4a2a","#bdbccd":"#5a351e","#8fe3ff":"#e08fff","#9be8ff":"#e6a0ff","#4f86c9":"#9a62c0","#181f48":"#26123c"}),
       ("#a86a42",{"#3c4f9c":"#9c3a3a","#2a3876":"#742828","#e8e6ee":"#4a4a56","#bdbccd":"#33333c","#8fe3ff":"#ffb070","#9be8ff":"#ffc48a","#4f86c9":"#d0785a","#181f48":"#3a1414"})],
 batedor=[("#f0c49c",{"#9a6a3c":"#5c6a4a","#74502e":"#434e36","#3f8a8c":"#c2503c","#2c6668":"#8e382a","#3a2320":"#b84a2c","#d9a25a":"#a8b070","#4a2a1a":"#2c3420"}),
          ("#e0a878",{"#9a6a3c":"#6a5a7a","#74502e":"#4e4260","#3f8a8c":"#c99a3b","#2c6668":"#94702a","#3a2320":"#d0a050","#d9a25a":"#9a8ab0","#4a2a1a":"#2a2238"})])
for k,s in P.items():
    for v in range(3):
        t=s
        if v:
            sk1,m=V[k][v-1]; m=dict(m); m[BASE[k][0]]=sk1; m[BASE[k][1]]=sk(sk1); t=re.sub("#[0-9a-f]{6}",lambda x:m.get(x[0],x[0]),s)
        n=f"adv_{k}{v}"; open(n+".svg","w").write(t); subprocess.run(["rsvg-convert","-w","260",n+".svg","-o",n+".png"],check=True)
