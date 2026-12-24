from cena import *
import sys
g=ground_plane(False); nat=nature()
cs={n:build[n]().done(*where(n)) for n in build if n not in ("garden0","garden2")}
sc.render.resolution_percentage=int(sys.argv[3]) if len(sys.argv)>3 else 100
light("n" in sys.argv[1]); shot("prova_"+sys.argv[1],int(sys.argv[2]))
