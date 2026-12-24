# Monta as folhas da viagem em art/
import cv2,numpy as np
from folhas2 import *
for i in range(1,11): save(f"ceu{i}.webp",faz(i),84); save(f"faixa{i}.webp",faixa(i),84)
for n in "gosma aranha golem sapo esqueleto fantasma escorpiao yeti fogo dragao".split(): save(f"bicho_{n}.webp",spr(f"t/b_{n}.png"))
for j in (0,1): save(f"bau{j}.webp",spr(f"t/bau{j}.png"))
for k in "guerreiro assassino arqueiro mago batedor".split():
    for v in range(3): save(f"andar_{k}{v}.webp",np.hstack([spr(f"t/w_{k}{v}_{w}.png") for w in range(4)]))
