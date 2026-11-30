# Pruebas de aceptación automatizadas — Sprint 1

Verifican los criterios de aceptación de HU01, HU02, HU04 y HU08, además de RNF03, RNF04 y RNF05,
manejando un Chrome sin interfaz mediante el protocolo DevTools. Guardan una captura por criterio
y un `resultados_sprint1.json`.

Requisitos: la app corriendo en https://localhost:7137, MariaDB de XAMPP encendida, Node 20+ y Chrome.

1. Generar la cámara simulada (código EAN-13 de prueba 7750000000014):

       python gen_ean.py 775000000001 camara_ean.y4m
       python gen_ean.py 775000000001 camara_fuera.y4m fuera

2. Ejecutar (rutas absolutas de Windows para los videos):

       node --experimental-websocket pruebas_sprint1.js <carpeta_salida> <camara_ean.y4m> 7750000000014 <camara_fuera.y4m>

3. Limpiar los datos que crean las pruebas:

       DELETE FROM ingresos  WHERE CodigoProducto = '7750000000014';
       DELETE FROM productos WHERE CodigoProducto = '7750000000014';

Los videos .y4m pesan unos 20 MB y no se versionan: se regeneran con el paso 1.
