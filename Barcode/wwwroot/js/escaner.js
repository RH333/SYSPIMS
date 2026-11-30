/*
 * Escáner de códigos de barras de SYSPIMS.
 *
 * Reemplaza a QuaggaJS, que no recibe mantenimiento desde 2017 y capturaba a 640x480,
 * resolución insuficiente para leer códigos impresos pequeños.
 *
 * Estrategia:
 *   1. BarcodeDetector nativo del navegador (Chrome en Android, ChromeOS y macOS;
 *      no existe en Chrome para Windows).
 *      Es el más rápido y preciso: la decodificación la hace el sistema operativo.
 *   2. Si no está disponible, ZXing local (wwwroot/lib/zxing), sin depender de internet.
 *
 * Precisión: además del motor, tres decisiones influyen más que la librería elegida:
 *   - Pedir la mayor resolución disponible y enfoque continuo.
 *   - Limitar los formatos a los que el almacén realmente usa (EAN-13, EAN-8, Code 128):
 *     menos formatos significa menos lecturas equivocadas.
 *   - Exigir que el mismo código se lea varias veces seguidas antes de aceptarlo.
 */
window.EscanerBarras = (function () {
    'use strict';

    // Formatos que maneja el almacén. Añadir otros aumenta los falsos positivos.
    const FORMATOS_NATIVOS = ['ean_13', 'ean_8', 'code_128'];

    // Cuántas lecturas idénticas seguidas se exigen para dar el código por bueno.
    const CONFIRMACIONES_REQUERIDAS = 2;

    // Parte central del cuadro que analiza ZXing y pausa entre cuadros analizados.
    const FRACCION_FRANJA = 0.6;
    const MS_ENTRE_CUADROS_ZXING = 120;

    let flujo = null;          // MediaStream activo
    let detectorNativo = null; // BarcodeDetector
    let lectorZxing = null;    // ZXing
    let lienzo = null;         // cuadro de video que analiza ZXing
    let contexto = null;
    let temporizadorZxing = null;
    let animacion = null;      // requestAnimationFrame
    let escaneando = false;
    let ultimoCodigo = null;
    let vecesRepetido = 0;
    let alDetectar = null;
    let sonido = null;

    function hayDetectorNativo() {
        return typeof window.BarcodeDetector !== 'undefined';
    }

    function motorEnUso() {
        return detectorNativo ? 'nativo del navegador' : 'ZXing';
    }

    function reproducirBeep() {
        try {
            if (!sonido) {
                sonido = new Audio('/audio/Beep.mp3');
                sonido.load();
            }
            sonido.currentTime = 0;
            sonido.play().catch(function () { /* el navegador puede bloquearlo */ });
        } catch (e) { /* el sonido no es crítico */ }
    }

    /** Acepta el código solo tras varias lecturas idénticas consecutivas. */
    function confirmar(codigo) {
        if (!codigo) { return; }

        if (codigo === ultimoCodigo) {
            vecesRepetido++;
        } else {
            ultimoCodigo = codigo;
            vecesRepetido = 1;
        }

        if (vecesRepetido >= CONFIRMACIONES_REQUERIDAS) {
            reproducirBeep();
            const callback = alDetectar;
            detener();
            if (callback) { callback(codigo); }
        }
    }

    async function abrirCamara(video) {
        // Se pide la mayor resolución posible: es lo que más mejora la lectura de
        // códigos pequeños o impresos con poca calidad.
        const restricciones = {
            audio: false,
            video: {
                facingMode: { ideal: 'environment' },
                width: { ideal: 1920 },
                height: { ideal: 1080 }
            }
        };

        flujo = await navigator.mediaDevices.getUserMedia(restricciones);
        video.srcObject = flujo;
        video.setAttribute('playsinline', 'true'); // iOS no debe abrir el reproductor
        await video.play();

        // Enfoque continuo cuando la cámara lo permite.
        const pista = flujo.getVideoTracks()[0];
        const capacidades = pista.getCapabilities ? pista.getCapabilities() : {};
        if (capacidades.focusMode && capacidades.focusMode.includes('continuous')) {
            try { await pista.applyConstraints({ advanced: [{ focusMode: 'continuous' }] }); }
            catch (e) { /* no todas las cámaras lo aceptan */ }
        }
        return pista;
    }

    function bucleNativo(video) {
        if (!escaneando) { return; }
        detectorNativo.detect(video)
            .then(function (codigos) {
                if (codigos && codigos.length) { confirmar(codigos[0].rawValue); }
            })
            .catch(function () { /* fotograma no legible */ })
            .finally(function () {
                if (escaneando) { animacion = requestAnimationFrame(function () { bucleNativo(video); }); }
            });
    }

    function iniciarZxing(video) {
        const pistas = new Map();
        pistas.set(ZXing.DecodeHintType.POSSIBLE_FORMATS, [
            ZXing.BarcodeFormat.EAN_13,
            ZXing.BarcodeFormat.EAN_8,
            ZXing.BarcodeFormat.CODE_128
        ]);
        pistas.set(ZXing.DecodeHintType.TRY_HARDER, true);

        // Se usa solo el decodificador de ZXing y el bucle lo controla este módulo.
        // El lector "Browser" de ZXing espera el evento `playing` del video, que no vuelve a
        // dispararse porque la cámara ya se abrió aquí, y su reset() no detiene el bucle continuo.
        lectorZxing = new ZXing.MultiFormatReader();
        lectorZxing.setHints(pistas);
        lienzo = document.createElement('canvas');
        contexto = lienzo.getContext('2d', { willReadFrequently: true });
        bucleZxing(video);
    }

    function bucleZxing(video) {
        if (!escaneando) { return; }

        if (video.readyState >= 2 && video.videoWidth > 0) {
            // Se analiza la franja central del cuadro, que es donde el recuadro guía pide
            // encuadrar el código: menos píxeles que procesar y menos lecturas espurias.
            const ancho = video.videoWidth;
            const alto = video.videoHeight;
            const franja = Math.round(alto * FRACCION_FRANJA);
            const desdeY = Math.round((alto - franja) / 2);
            lienzo.width = ancho;
            lienzo.height = franja;
            contexto.drawImage(video, 0, desdeY, ancho, franja, 0, 0, ancho, franja);

            try {
                const fuente = new ZXing.HTMLCanvasElementLuminanceSource(lienzo);
                const mapa = new ZXing.BinaryBitmap(new ZXing.HybridBinarizer(fuente));
                confirmar(lectorZxing.decodeWithState(mapa).getText());
            } catch (e) {
                // NotFoundException en cada cuadro sin código legible: es lo normal.
            } finally {
                lectorZxing && lectorZxing.reset();
            }
        }

        if (escaneando) { temporizadorZxing = setTimeout(function () { bucleZxing(video); }, MS_ENTRE_CUADROS_ZXING); }
    }

    /**
     * Inicia el escaneo.
     * @param {Object} opciones {video, onDetectar, onError, onEstado, botonLinterna}
     */
    async function iniciar(opciones) {
        const video = opciones.video;
        alDetectar = opciones.onDetectar;
        ultimoCodigo = null;
        vecesRepetido = 0;

        try {
            const pista = await abrirCamara(video);
            escaneando = true;

            if (hayDetectorNativo()) {
                detectorNativo = new window.BarcodeDetector({ formats: FORMATOS_NATIVOS });
                bucleNativo(video);
            } else if (typeof ZXing !== 'undefined') {
                iniciarZxing(video);
            } else {
                throw new Error('No hay ningún motor de lectura disponible.');
            }

            if (opciones.onEstado) { opciones.onEstado('Motor: ' + motorEnUso()); }
            prepararLinterna(pista, opciones.botonLinterna);
        } catch (error) {
            detener();
            if (opciones.onError) { opciones.onError(traducirError(error)); }
        }
    }

    /** La linterna ayuda mucho en almacenes con poca luz; no todos los equipos la exponen. */
    function prepararLinterna(pista, boton) {
        if (!boton) { return; }
        const capacidades = pista && pista.getCapabilities ? pista.getCapabilities() : {};
        if (!capacidades.torch) {
            boton.style.display = 'none';
            return;
        }
        boton.style.display = '';
        let encendida = false;
        boton.onclick = async function () {
            encendida = !encendida;
            try {
                await pista.applyConstraints({ advanced: [{ torch: encendida }] });
                boton.classList.toggle('active', encendida);
            } catch (e) { /* algunos equipos la rechazan */ }
        };
    }

    function traducirError(error) {
        const nombre = error && error.name ? error.name : '';
        if (nombre === 'NotAllowedError') {
            return 'Permiso de cámara denegado. Actívelo desde el candado de la barra de direcciones.';
        }
        if (nombre === 'NotFoundError' || nombre === 'OverconstrainedError') {
            return 'No se encontró una cámara disponible en este dispositivo.';
        }
        if (nombre === 'NotReadableError') {
            return 'La cámara está siendo usada por otra aplicación.';
        }
        if (location.protocol !== 'https:' && location.hostname !== 'localhost') {
            return 'La cámara solo funciona sobre HTTPS. Abra la aplicación con https://';
        }
        return 'No se pudo iniciar la cámara: ' + (error && error.message ? error.message : 'error desconocido');
    }

    function detener() {
        escaneando = false;

        if (animacion) { cancelAnimationFrame(animacion); animacion = null; }

        if (temporizadorZxing) { clearTimeout(temporizadorZxing); temporizadorZxing = null; }
        lectorZxing = null;
        lienzo = null;
        contexto = null;
        detectorNativo = null;

        if (flujo) {
            flujo.getTracks().forEach(function (pista) { pista.stop(); });
            flujo = null;
        }

        ultimoCodigo = null;
        vecesRepetido = 0;
    }

    return {
        iniciar: iniciar,
        detener: detener,
        hayDetectorNativo: hayDetectorNativo,
        motorEnUso: motorEnUso
    };
})();
