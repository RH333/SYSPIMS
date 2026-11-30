/**
 * Prueba de carga de SYSPIMS.
 *
 * Somete la consulta del producto —la operación que el operario dispara en cada lectura
 * de código— a un volumen sostenido de peticiones concurrentes y mide el tiempo de
 * respuesta, el rendimiento y los errores. El requisito no funcional RNF04 exige que la
 * consulta resuelva en menos de dos segundos.
 *
 * Uso:  node prueba_carga.js <carpeta_salida> [peticiones] [concurrencia]
 */
const fs = require('fs');
const path = require('path');
const https = require('https');

const BASE = 'https://localhost:7137';
const CORREO = 'papu@lince.com';
const CLAVE = '12345';
const CODIGO = '123456789';

const salida = process.argv[2] || '.';
const TOTAL = Number(process.argv[3] || 300);
const CONCURRENCIA = Number(process.argv[4] || 20);

const agente = new https.Agent({ rejectUnauthorized: false, keepAlive: true, maxSockets: CONCURRENCIA });

function pedir(ruta, { metodo = 'GET', cuerpo = null, cookie = null, tipo = null } = {}) {
  return new Promise((resolve, reject) => {
    const url = new URL(ruta, BASE);
    const cabeceras = {};
    if (cookie) cabeceras['Cookie'] = cookie;
    if (tipo) cabeceras['Content-Type'] = tipo;
    if (cuerpo) cabeceras['Content-Length'] = Buffer.byteLength(cuerpo);
    const inicio = process.hrtime.bigint();
    const req = https.request(url, { method: metodo, agent: agente, headers: cabeceras }, (res) => {
      let datos = '';
      res.on('data', (c) => (datos += c));
      res.on('end', () => {
        const ms = Number(process.hrtime.bigint() - inicio) / 1e6;
        resolve({ estado: res.statusCode, cabeceras: res.headers, cuerpo: datos, ms });
      });
    });
    req.on('error', reject);
    if (cuerpo) req.write(cuerpo);
    req.end();
  });
}

function cookiesDe(respuesta, previas = '') {
  const nuevas = (respuesta.cabeceras['set-cookie'] || []).map((c) => c.split(';')[0]);
  const mapa = new Map();
  previas.split('; ').filter(Boolean).forEach((c) => mapa.set(c.split('=')[0], c));
  nuevas.forEach((c) => mapa.set(c.split('=')[0], c));
  return [...mapa.values()].join('; ');
}

function percentil(valores, p) {
  const orden = [...valores].sort((a, b) => a - b);
  return orden[Math.min(orden.length - 1, Math.floor((p / 100) * orden.length))];
}

async function iniciarSesion() {
  const formulario = await pedir('/Login/Index');
  const cookie = cookiesDe(formulario);
  const token = (formulario.cuerpo.match(/name="__RequestVerificationToken"[^>]*value="([^"]+)"/) || [])[1];
  const cuerpo = new URLSearchParams({ username: CORREO, password: CLAVE, __RequestVerificationToken: token || '' }).toString();
  const acceso = await pedir('/Login/Index', {
    metodo: 'POST', cuerpo, cookie, tipo: 'application/x-www-form-urlencoded',
  });
  const sesion = cookiesDe(acceso, cookie);
  if (!/\.AspNetCore\.Cookies/.test(sesion)) throw new Error('no se obtuvo cookie de sesión');
  return sesion;
}

async function main() {
  fs.mkdirSync(salida, { recursive: true });
  const cookie = await iniciarSesion();
  console.log(`Sesión iniciada. Lanzando ${TOTAL} consultas con concurrencia ${CONCURRENCIA}.`);

  const tiempos = [];
  const errores = [];
  let lanzadas = 0;
  const inicio = Date.now();

  async function trabajador() {
    while (lanzadas < TOTAL) {
      lanzadas += 1;
      try {
        const r = await pedir(`/Ingresos/BuscarProducto?codigoProducto=${CODIGO}`, { cookie });
        if (r.estado !== 200 || !r.cuerpo.includes('nombre')) {
          errores.push(`HTTP ${r.estado}`);
        } else {
          tiempos.push(r.ms);
        }
      } catch (e) {
        errores.push(e.message);
      }
    }
  }

  await Promise.all(Array.from({ length: CONCURRENCIA }, trabajador));
  const duracion = (Date.now() - inicio) / 1000;

  const resumen = {
    fecha: new Date().toISOString(),
    peticiones: TOTAL,
    concurrencia: CONCURRENCIA,
    correctas: tiempos.length,
    errores: errores.length,
    duracion_s: Number(duracion.toFixed(2)),
    peticiones_por_segundo: Number((TOTAL / duracion).toFixed(1)),
    ms_minimo: Number(Math.min(...tiempos).toFixed(1)),
    ms_promedio: Number((tiempos.reduce((a, b) => a + b, 0) / tiempos.length).toFixed(1)),
    ms_p50: Number(percentil(tiempos, 50).toFixed(1)),
    ms_p95: Number(percentil(tiempos, 95).toFixed(1)),
    ms_maximo: Number(Math.max(...tiempos).toFixed(1)),
    limite_rnf04_ms: 2000,
  };
  resumen.cumple_rnf04 = resumen.ms_maximo <= resumen.limite_rnf04_ms && resumen.errores === 0;

  fs.writeFileSync(path.join(salida, 'resultados_carga.json'), JSON.stringify(resumen, null, 2), 'utf8');
  console.table(resumen);
  console.log(resumen.cumple_rnf04 ? 'RNF04: CONFORME' : 'RNF04: NO CONFORME');
}

main().catch((e) => {
  console.error('fallo la prueba de carga:', e.message);
  process.exit(1);
});
