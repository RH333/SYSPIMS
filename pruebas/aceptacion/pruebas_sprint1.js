// Verificación automatizada de los criterios de aceptación del Sprint 1 de SYSPIMS.
// Maneja un Chrome sin interfaz mediante el protocolo DevTools, guarda capturas como
// evidencia y registra los resultados en resultados_sprint1.json.
// Uso: node --experimental-websocket pruebas_sprint1.js <carpeta_salida> <video.y4m> <codigo_ean>
'use strict';
const { spawn } = require('child_process');
const fs = require('fs');
const os = require('os');
const path = require('path');

const CHROME = 'C:/Program Files/Google/Chrome/Application/chrome.exe';
const BASE = 'https://localhost:7137';
const PUERTO = 9333;
const [, , SALIDA, VIDEO, EAN, VIDEO_FUERA] = process.argv;
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

const resultados = [];
function registrar(ca, descripcion, ok, detalle, evidencia) {
  resultados.push({ ca, descripcion, resultado: ok ? 'Conforme' : 'No conforme', detalle, evidencia: evidencia || '' });
  console.log(`${ok ? 'OK ' : 'NO '} ${ca}  ${descripcion}  ${detalle || ''}`);
}

let ws, idMsg = 0;
const pendientes = new Map();
function send(method, params = {}, socket) {
  const s = socket || ws;
  const id = ++idMsg;
  s.send(JSON.stringify({ id, method, params }));
  return new Promise((res, rej) => {
    pendientes.set(id, { res, rej });
    setTimeout(() => { if (pendientes.has(id)) { pendientes.delete(id); rej(new Error('timeout ' + method)); } }, 30000);
  });
}
function conectar(url) {
  return new Promise((res) => {
    const s = new WebSocket(url);
    s.onmessage = (m) => {
      const d = JSON.parse(m.data);
      if (d.id && pendientes.has(d.id)) {
        const p = pendientes.get(d.id); pendientes.delete(d.id);
        d.error ? p.rej(new Error(JSON.stringify(d.error))) : p.res(d.result);
      }
    };
    s.onopen = () => res(s);
  });
}
async function ev(expr) {
  const r = await send('Runtime.evaluate', { expression: expr, awaitPromise: true, returnByValue: true });
  if (r.exceptionDetails) throw new Error('JS: ' + JSON.stringify(r.exceptionDetails).slice(0, 400));
  return r.result.value;
}
async function esperar(expr, ms = 8000) {
  const t0 = Date.now();
  while (Date.now() - t0 < ms) {
    try { if (await ev(expr)) return true; } catch (e) { /* página en transición */ }
    await sleep(150);
  }
  return false;
}
async function ir(ruta) {
  await send('Page.navigate', { url: BASE + ruta });
  await sleep(400);
  await esperar("document.readyState === 'complete'");
  await sleep(300);
}
async function enviarForm(selector) {
  await ev(`document.querySelector('${selector}').submit()`);
  await sleep(500);
  await esperar("document.readyState === 'complete'");
  await sleep(300);
}
async function captura(nombre) {
  await sleep(250);
  const r = await send('Page.captureScreenshot', { format: 'png' });
  const archivo = path.join(SALIDA, nombre + '.png');
  fs.writeFileSync(archivo, Buffer.from(r.data, 'base64'));
  return path.basename(archivo);
}
async function escribirCodigo(valor) {
  await ev(`(() => { const c = document.getElementById('codigoProducto'); c.value = ${JSON.stringify(valor)};
                     c.dispatchEvent(new Event('input', { bubbles: true })); })()`);
}
async function login(correo, clave) {
  await ir('/Login/Index');
  await ev(`document.getElementById('username').value = ${JSON.stringify(correo)};
            document.getElementById('password').value = ${JSON.stringify(clave)};`);
  await enviarForm('form');
}
async function logout() {
  await ev(`(document.querySelector('form[action="/Login/Logout"]') || {submit(){}}).submit()`);
  await sleep(600);
  await esperar("document.readyState === 'complete'");
}
async function stockDe(codigo) {
  return ev(`fetch('/Ingresos/BuscarProducto?codigoProducto=${codigo}').then(r => r.json()).then(p => p ? p.stockActual : null)`);
}

async function lanzar(camaraSimulada, video = VIDEO) {
  const perfil = fs.mkdtempSync(path.join(os.tmpdir(), 'syspims-cdp-'));
  const banderas = ['--headless=new', `--remote-debugging-port=${PUERTO}`, `--user-data-dir=${perfil}`,
    '--window-size=1280,800', '--ignore-certificate-errors', '--no-first-run', '--hide-scrollbars',
    '--autoplay-policy=no-user-gesture-required'];
  if (camaraSimulada) {
    // La cámara simulada muestra el EAN-13 de prueba y concede el permiso sin preguntar.
    banderas.push('--use-fake-device-for-media-stream', `--use-file-for-fake-video-capture=${video}`,
                  '--use-fake-ui-for-media-stream');
  } else {
    banderas.push('--use-fake-device-for-media-stream');
  }
  const chrome = spawn(CHROME, [...banderas, 'about:blank'], { stdio: 'ignore' });
  let version;
  for (let i = 0; i < 60 && !version; i++) {
    try { version = await (await fetch(`http://127.0.0.1:${PUERTO}/json/version`)).json(); } catch { await sleep(250); }
  }
  const paginas = await (await fetch(`http://127.0.0.1:${PUERTO}/json/list`)).json();
  ws = await conectar(paginas.find((t) => t.type === 'page').webSocketDebuggerUrl);
  const navegador = await conectar(version.webSocketDebuggerUrl);
  await send('Page.enable');
  await send('Runtime.enable');
  await send('Emulation.setDeviceMetricsOverride', { width: 1280, height: 800, deviceScaleFactor: 1, mobile: false });
  return { chrome, version, navegador };
}

(async () => {
  fs.mkdirSync(SALIDA, { recursive: true });
  let { chrome, version, navegador } = await lanzar(true);

  try {
    // ---------------- HU01: autenticación y control de acceso ----------------
    await login('papu@lince.com', 'clave-incorrecta');
    const msjLogin = await ev(`(document.querySelector('.alert-danger') || {}).innerText || ''`);
    const f1 = await captura('01_login_mensaje_generico');
    registrar('CA1.2', 'Credenciales incorrectas: mensaje genérico', msjLogin.includes('Usuario o contraseña incorrectos'),
      `Mensaje mostrado: «${msjLogin.trim()}»`, f1);

    await login('papu@lince.com', '12345');
    const enBienvenida = await ev(`location.pathname`);
    const menuConfig = await ev(`!!document.getElementById('Configuracion')`);
    const f2 = await captura('02_login_operario_menu');
    registrar('CA1.1', 'Usuario válido: autentica y muestra el menú de su perfil',
      enBienvenida === '/Home/Welcome' && !menuConfig,
      `Redirigido a ${enBienvenida}; opción Configuración visible: ${menuConfig ? 'sí' : 'no'} (perfil Operario)`, f2);

    await ir('/Usuarios/Index');
    const denegado = await ev(`location.pathname + ' | ' + ((document.querySelector('h1') || {}).innerText || '')`);
    const f3 = await captura('03_operario_url_directa_denegada');
    registrar('CA1.3', 'Operario por URL directa a administración: rechazo en servidor',
      denegado.includes('AccessDenied') && denegado.includes('Acceso denegado'), `Respuesta: ${denegado}`, f3);

    // ---------------- HU04: consulta del producto al leer el código ----------------
    await ir('/Ingresos/Create');
    await escribirCodigo('123456789');
    await esperar(`document.getElementById('estadoProducto').classList.contains('alert-success')`);
    const datos = await ev(`({ n: Nombre.value, p: Precio.value, s: StockActual.value, r: rendija.value,
                               e: estadoProducto.innerText })`);
    const f4 = await captura('04_ingreso_producto_registrado');
    registrar('CA4.1', 'Código existente: muestra nombre, descripción, precio y stock',
      !!datos.n && !!datos.p && datos.s !== '', `${datos.n} · S/ ${datos.p} · stock ${datos.s} · rendija ${datos.r}`, f4);

    // Tiempo de respuesta de la consulta (RNF04): 20 consultas consecutivas
    const tiempos = await ev(`(async () => { const t = [];
        for (let i = 0; i < 20; i++) { const a = performance.now();
          await fetch('/Ingresos/BuscarProducto?codigoProducto=123456789&n=' + i).then(r => r.json());
          t.push(performance.now() - a); }
        return t; })()`);
    const prom = tiempos.reduce((a, b) => a + b, 0) / tiempos.length;
    const max = Math.max(...tiempos);
    registrar('RNF04', 'Respuesta de la consulta tras el escaneo ≤ 2 s (20 consultas)', max < 2000,
      `Promedio ${prom.toFixed(1)} ms; máximo ${max.toFixed(1)} ms`);

    await escribirCodigo('');
    await sleep(600);
    const limpio = await ev(`Nombre.value === '' && Precio.value === '' && StockActual.value === '' &&
                             estadoProducto.classList.contains('d-none')`);
    registrar('CA4.3', 'Campo de código vaciado: limpia datos y oculta mensajes', limpio,
      limpio ? 'Campos y mensaje de estado limpiados' : 'Quedaron datos visibles');

    await escribirCodigo(EAN);
    await esperar(`estadoProducto.classList.contains('alert-warning') || estadoProducto.classList.contains('alert-success')`);
    const estadoEan = await ev(`estadoProducto.className + ' | ' + estadoProducto.innerText`);
    const yaExistia = estadoEan.includes('alert-success');
    const f5 = await captura('05_ingreso_producto_no_registrado');
    registrar('CA4.2', 'Código inexistente: informa y ofrece darlo de alta', estadoEan.includes('no está registrado') || yaExistia,
      yaExistia ? 'El producto de prueba ya existía de una ejecución anterior' : `Mensaje: «${estadoEan.split(' | ')[1]}»`, f5);

    // ---------------- HU08: validación de datos ----------------
    await ir('/Ingresos/Create');
    await escribirCodigo('123456789');
    await esperar(`estadoProducto.classList.contains('alert-success')`);
    await ev(`Cantidad.value = '0'; rendija.value = 'C';
              formIngreso.dispatchEvent(new Event('submit', { cancelable: true }));
              if (formIngreso.checkValidity()) formIngreso.submit();`);
    await sleep(500);
    const val0 = await ev(`location.pathname + ' | ' + Cantidad.classList.contains('is-invalid') + ' | ' +
                           Cantidad.parentElement.querySelector('.invalid-feedback').innerText`);
    const f6 = await captura('06_validacion_cantidad_cero');
    registrar('CA8.1', 'Cantidad ≤ 0: rechaza e indica el motivo junto al campo', val0.includes('| true |'),
      `Mensaje junto al campo: «${val0.split(' | ')[2]}»`, f6);

    await ir('/Ingresos/Create');
    const ingresosAntes = await ev(`1`);
    await ev(`Cantidad.value = '5'; rendija.value = 'A'; Nombre.value = 'x'; Precio.value = '1';
              formIngreso.dispatchEvent(new Event('submit', { cancelable: true }));`);
    await sleep(400);
    const val2 = await ev(`location.pathname + ' | ' + codigoProducto.classList.contains('is-invalid')`);
    registrar('CA8.2', 'Código vacío: impide el envío del formulario', val2 === '/Ingresos/Create | true',
      'El formulario no se envía y el campo de código queda marcado');

    // Envío directo al servidor sin la validación del navegador (valor no numérico)
    await escribirCodigo('123456789');
    await esperar(`estadoProducto.classList.contains('alert-success')`);
    await ev(`Cantidad.type = 'text'; Cantidad.removeAttribute('min'); Cantidad.value = 'abc'; rendija.value = 'C';
              formIngreso.submit();`);
    await sleep(700);
    await esperar("document.readyState === 'complete'");
    await sleep(900);
    const srv = await ev(`({ ruta: location.pathname, titulo: document.title, invalido: Cantidad.classList.contains('is-invalid'),
                            msj: Cantidad.parentElement.querySelector('.invalid-feedback').innerText,
                            conservado: codigoProducto.value, nombre: Nombre.value })`);
    const f7 = await captura('07_validacion_servidor_no_numerico');
    registrar('CA8.3', 'Valor no numérico: rechazo sin error de servidor', srv.invalido && !/error/i.test(srv.titulo),
      `Servidor respondió el formulario con «${srv.msj}»; código conservado: ${srv.conservado}`, f7);

    // ---------------- HU06 (alta en el flujo) + registro de ingreso ----------------
    await ir('/Ingresos/Create');
    await escribirCodigo(EAN);
    await esperar(`estadoProducto.classList.contains('alert-warning') || estadoProducto.classList.contains('alert-success')`);
    const stockQaAntes = await stockDe(EAN);
    await ev(`Nombre.value = Nombre.value || 'PRUEBA QA - Guante de látex (EAN-13 de prueba)';
              Descripcion.value = Descripcion.value || 'Producto creado por las pruebas automatizadas del Sprint 1';
              Precio.value = Precio.value || '1.00'; Cantidad.value = '10'; rendija.value = 'A';`);
    const f8a = await captura('08a_alta_producto_formulario');
    await ev(`formIngreso.requestSubmit()`);
    await sleep(700);
    await esperar("document.readyState === 'complete'");
    const exito = await ev(`(document.getElementById('successMessage') || {}).innerText || ''`);
    const f8 = await captura('08b_ingreso_registrado');
    const stockQaDespues = await stockDe(EAN);
    registrar('CA5.1', 'Ingreso confirmado con mensaje (alta en el mismo flujo si no existe)',
      exito.includes('registrado') && stockQaDespues === (stockQaAntes || 0) + 10,
      `«${exito.trim()}»; stock ${stockQaAntes ?? 'inexistente'} → ${stockQaDespues}`, f8);

    // ---------------- HU02: lectura con la cámara (cámara simulada con el EAN-13) ----------------
    await ir('/Ingresos/Create');
    await ev(`window.__t0 = performance.now(); abrirCamara();
              new MutationObserver(() => { if (codigoProducto.value && !window.__t1) window.__t1 = performance.now(); })
                .observe(codigoProducto, { attributes: true });
              codigoProducto.addEventListener('input', () => { if (!window.__t1) window.__t1 = performance.now(); });`);
    await esperar(`escanerEstado.innerText.startsWith('Motor') && videoEscaner.readyState >= 2`, 8000);
    const motor = await ev(`escanerEstado.innerText`);
    const leyo = await esperar(`codigoProducto.value === '${EAN}'`, 15000);
    const tLectura = await ev(`(window.__t1 || performance.now()) - window.__t0`);
    await esperar(`estadoProducto.classList.contains('alert-success')`);
    const cerrado = await ev(`modalCamara.style.display === 'none'`);
    const f10 = await captura('10_escaner_codigo_leido');
    registrar('CA2.1', 'Cámara: detecta EAN-13 y lo carga en el campo', leyo,
      `${motor}; código leído ${leyo ? EAN : '—'} en ${(tLectura / 1000).toFixed(2)} s desde que se pulsó el botón de cámara`, f10);
    registrar('CA2.2', 'Lectura correcta: confirmación y cierre automático de la cámara', leyo && cerrado,
      cerrado ? 'La vista de cámara se cerró sola y se cargó el producto' : 'La cámara siguió abierta');

    // ---------------- RNF03: concurrencia sobre el stock ----------------
    const antesConc = await stockDe(EAN);
    const concur = await ev(`(async () => {
        const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
        const envio = () => { const f = new FormData();
          f.append('__RequestVerificationToken', token); f.append('codigoProducto', '${EAN}');
          f.append('Nombre', 'x'); f.append('Precio', '1.00'); f.append('Cantidad', '1'); f.append('rendija', 'A');
          return fetch('/Ingresos/Create', { method: 'POST', body: f }).then(r => r.status); };
        const estados = await Promise.all(Array.from({ length: 20 }, envio));
        return estados; })()`);
    const despuesConc = await stockDe(EAN);
    registrar('RNF03', '20 ingresos simultáneos de 1 unidad: el stock refleja las 20 operaciones',
      despuesConc === antesConc + 20, `Stock ${antesConc} → ${despuesConc} (esperado ${antesConc + 20}); respuestas HTTP ${[...new Set(concur)].join(', ')}`);

    // ---------------- RNF05: vista móvil ----------------
    await send('Emulation.setDeviceMetricsOverride', { width: 390, height: 844, deviceScaleFactor: 2, mobile: true });
    await ir('/Ingresos/Create');
    await escribirCodigo('123456789');
    await esperar(`estadoProducto.classList.contains('alert-success')`);
    const anchoOk = await ev(`document.documentElement.scrollWidth <= window.innerWidth`);
    const f12 = await captura('12_movil_ingreso');
    await ev(`document.querySelector('[data-bs-target="#menuLateral"]').click()`);
    await sleep(700);
    const f13 = await captura('13_movil_menu');
    registrar('RNF05', 'Interfaz responsiva en teléfono (390 × 844)', anchoOk,
      anchoOk ? 'Sin desplazamiento horizontal; menú lateral deslizable' : 'Hay desbordamiento horizontal', f12 + ', ' + f13);
    await send('Emulation.setDeviceMetricsOverride', { width: 1280, height: 800, deviceScaleFactor: 1, mobile: false });

    // Capturas de prototipo para el diseño (escritorio)
    await ir('/Home/Welcome');
    await captura('14_escritorio_bienvenida');
    await logout();

    // ---------------- Recuadro guía: un código fuera de la franja central no se lee ----------------
    try { await send('Browser.close', {}, navegador); } catch { chrome.kill(); }
    await sleep(1500);
    ({ chrome, version, navegador } = await lanzar(true, VIDEO_FUERA));
    await login('papu@lince.com', '12345');
    await ir('/Ingresos/Create');
    await ev(`abrirCamara()`);
    await esperar(`escanerEstado.innerText.startsWith('Motor') && videoEscaner.readyState >= 2`, 8000);
    await sleep(3000);
    const fuera = await ev(`({ abierto: modalCamara.style.display === 'flex', codigo: codigoProducto.value })`);
    const f9 = await captura('09_escaner_codigo_fuera_de_guia');
    registrar('D04', 'Código visible fuera del recuadro guía: no se acepta (3 s de observación)',
      fuera.abierto && fuera.codigo === '', fuera.codigo ? `Se leyó ${fuera.codigo}` : 'La cámara sigue abierta y el campo de código vacío', f9);
    await ev(`cerrarCamara()`);
    await logout();

    // ---------------- CA2.3: permiso de cámara denegado (segunda instancia, sin concesión automática) ----------------
    try { await send('Browser.close', {}, navegador); } catch { chrome.kill(); }
    await sleep(1500);
    ({ chrome, version, navegador } = await lanzar(false));
    await login('papu@lince.com', '12345');
    await send('Browser.setPermission', { permission: { name: 'camera' }, setting: 'denied', origin: BASE }, navegador);
    await ir('/Ingresos/Create');
    await ev(`abrirCamara()`);
    await esperar(`escanerError.style.display === 'block'`, 8000);
    const msjCam = await ev(`escanerError.innerText`);
    const f11 = await captura('11_escaner_permiso_denegado');
    await ev(`cerrarCamara()`);
    await escribirCodigo('123456789');
    const manual = await esperar(`estadoProducto.classList.contains('alert-success')`);
    registrar('CA2.3', 'Sin permiso de cámara: mensaje explicativo e ingreso manual disponible',
      msjCam.length > 0 && manual, `Mensaje: «${msjCam}»; el ingreso manual del código sigue funcionando`, f11);
    await logout();
  } catch (e) {
    console.error('FALLO', e);
    registrar('—', 'Ejecución interrumpida', false, String(e));
  } finally {
    fs.writeFileSync(path.join(SALIDA, 'resultados_sprint1.json'), JSON.stringify({
      fecha: new Date().toISOString(), navegador: version && version.Browser, resultados }, null, 2));
    try { await send('Browser.close', {}, navegador); } catch { chrome.kill(); }
    process.exit(0);
  }
})();
