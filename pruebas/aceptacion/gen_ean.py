# -*- coding: utf-8 -*-
"""Genera un código EAN-13 de prueba y un video Y4M que Chrome usa como cámara simulada."""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

L = ['0001101', '0011001', '0010011', '0111101', '0100011',
     '0110001', '0101111', '0111011', '0110111', '0001011']
R = [''.join('1' if b == '0' else '0' for b in c) for c in L]
G = [c[::-1] for c in R]
PARIDAD = ['LLLLLL', 'LLGLGG', 'LLGGLG', 'LLGGGL', 'LGLLGG',
           'LGGLLG', 'LGGGLL', 'LGLGLG', 'LGLGGL', 'LGGLGL']


def digito_control(doce):
    s = sum(int(d) * (3 if i % 2 else 1) for i, d in enumerate(doce))
    return str((10 - s % 10) % 10)


def modulos_ean13(codigo):
    primero, izq, der = int(codigo[0]), codigo[1:7], codigo[7:]
    bits = '101'
    for d, p in zip(izq, PARIDAD[primero]):
        bits += (L if p == 'L' else G)[int(d)]
    bits += '01010'
    for d in der:
        bits += R[int(d)]
    return bits + '101'


def imagen_etiqueta(codigo, modulo=6, alto=300):
    bits = modulos_ean13(codigo)
    quiet = 11
    ancho = (len(bits) + 2 * quiet) * modulo
    img = Image.new('L', (ancho, alto + 60), 255)
    d = ImageDraw.Draw(img)
    for i, b in enumerate(bits):
        if b == '1':
            x = (quiet + i) * modulo
            d.rectangle([x, 10, x + modulo - 1, 10 + alto], fill=0)
    try:
        f = ImageFont.truetype('arial.ttf', 34)
    except OSError:
        f = ImageFont.load_default()
    d.text((ancho / 2, alto + 30), codigo, fill=0, font=f, anchor='mm')
    return img


def escena(codigo, W=1280, H=720):
    fondo = Image.new('L', (W, H), 150)
    etiqueta = imagen_etiqueta(codigo)
    marco = Image.new('L', (etiqueta.width + 40, etiqueta.height + 40), 250)
    marco.paste(etiqueta, (20, 20))
    fondo.paste(marco, ((W - marco.width) // 2, (H - marco.height) // 2))
    return fondo.filter(ImageFilter.GaussianBlur(0.8))


def y4m(ruta, escena_l, cuadros=15, semilla=7):
    W, H = escena_l.size
    base = np.asarray(escena_l, dtype=np.float32)
    rng = np.random.default_rng(semilla)
    uv = np.full((H // 2) * (W // 2), 128, dtype=np.uint8).tobytes()
    with open(ruta, 'wb') as f:
        f.write(f'YUV4MPEG2 W{W} H{H} F15:1 Ip A1:1 C420jpeg\n'.encode())
        for _ in range(cuadros):
            ruido = rng.normal(0, 4, base.shape)
            y = np.clip(base + ruido, 0, 255).astype(np.uint8)
            f.write(b'FRAME\n')
            f.write(y.tobytes())
            f.write(uv)
            f.write(uv)


def escena_fuera_de_guia(codigo, W=1280, H=720):
    """Código visible pero en el borde superior, fuera de la franja central que se analiza."""
    fondo = Image.new('L', (W, H), 150)
    etiqueta = imagen_etiqueta(codigo, modulo=4, alto=95)
    marco = Image.new('L', (etiqueta.width + 30, etiqueta.height + 16), 250)
    marco.paste(etiqueta, (15, 8))
    fondo.paste(marco, ((W - marco.width) // 2, 6))
    return fondo.filter(ImageFilter.GaussianBlur(0.8))


if __name__ == '__main__':
    doce = sys.argv[1]
    destino = sys.argv[2]
    codigo = doce + digito_control(doce)
    esc = escena_fuera_de_guia(codigo) if len(sys.argv) > 3 and sys.argv[3] == 'fuera' else escena(codigo)
    esc.save(destino.replace('.y4m', '.png'))
    y4m(destino, esc)
    print(codigo)
