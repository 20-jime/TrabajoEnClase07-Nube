// Gráficas de entradas / salidas por hora con actualización en tiempo real (SignalR).
(function () {
    'use strict';

    const cfg = window.configGraficas;
    const horas = Array.from({ length: 24 }, (_, h) => String(h));

    const $provincia = document.getElementById('provincia');
    const $parqueo = document.getElementById('parqueo');
    const $fecha = document.getElementById('fecha');
    const $btn = document.getElementById('btnConsultar');
    const $form = document.getElementById('formFiltros');
    const $resumen = document.getElementById('resumen');
    const $estado = document.getElementById('estadoConexion');

    /** Consulta que se está mostrando: { idParqueo, fecha, movimiento } */
    let consultaActual = null;
    let grupoActual = null;
    let temporizadorRecarga = null;

    // ---------- Hora del servidor ----------
    function ahoraServidor() { return new Date(Date.now() + cfg.desfaseMs); }

    function fechaISO(d) {
        const p = n => String(n).padStart(2, '0');
        return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}`;
    }

    function esHoy(fecha) { return fecha === fechaISO(ahoraServidor()); }

    // ---------- Plugin: línea vertical en la hora actual ----------
    const lineaHoraActual = {
        id: 'lineaHoraActual',
        afterDatasetsDraw(chart) {
            if (!consultaActual || !esHoy(consultaActual.fecha)) return;
            const ahora = ahoraServidor();
            const x = chart.scales.x;
            const h = ahora.getHours();
            const fraccion = ahora.getMinutes() / 60;
            const px = h < 23
                ? x.getPixelForValue(h) + (x.getPixelForValue(h + 1) - x.getPixelForValue(h)) * fraccion
                : x.getPixelForValue(23);
            const { top, bottom } = chart.chartArea;
            const ctx = chart.ctx;
            ctx.save();
            ctx.strokeStyle = '#b07d4f';
            ctx.lineWidth = 3;
            ctx.beginPath();
            ctx.moveTo(px, top);
            ctx.lineTo(px, bottom);
            ctx.stroke();
            ctx.fillStyle = '#b07d4f';
            ctx.font = '12px sans-serif';
            ctx.fillText(ahora.toTimeString().substring(0, 5), px + 4, top + 12);
            ctx.restore();
        }
    };

    // ---------- Creación de gráficas ----------
    function crearGrafico(idCanvas, etiqueta, color, tipo = 'line') {
        return new Chart(document.getElementById(idCanvas), {
            type: tipo,
            data: {
                labels: horas,
                datasets: [{
                    label: etiqueta,
                    data: new Array(24).fill(null),
                    borderColor: color,
                    backgroundColor: tipo === 'bar' ? color + 'aa' : color + '33',
                    fill: tipo === 'line',
                    borderWidth: tipo === 'bar' ? 1 : 2,
                    cubicInterpolationMode: 'monotone',   // la curva nunca baja de cero
                    pointRadius: 3,
                    spanGaps: false
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                animation: { duration: 400 },
                interaction: { mode: 'index', intersect: false },
                plugins: {
                    legend: { display: false },
                    tooltip: { callbacks: { title: items => `Hora ${items[0].label}:00 - ${items[0].label}:59` } }
                },
                scales: {
                    x: { title: { display: true, text: 'Hora' } },
                    y: { beginAtZero: true, ticks: { precision: 0 }, title: { display: true, text: 'Vehículos' } }
                }
            },
            plugins: [lineaHoraActual]
        });
    }

    const graficos = {
        total: crearGrafico('graficoTotal', 'Total', '#dc3545'),
        sedan: crearGrafico('graficoSedan', 'Sedán', '#198754', 'bar'),
        cuatroPorCuatro: crearGrafico('graficoCuatro', '4x4', '#fd7e14', 'bar'),
        otros: crearGrafico('graficoOtros', 'Otros', '#6f42c1')
    };

    function pintar(datos) {
        // Si la fecha es hoy, las horas que todavía no llegan quedan vacías (la línea se corta en la hora actual).
        const horaLimite = esHoy(consultaActual.fecha) ? ahoraServidor().getHours() : 23;
        for (const campo of Object.keys(graficos)) {
            const g = graficos[campo];
            g.data.datasets[0].data = datos.horas.map(h => (h.hora <= horaLimite ? h[campo] : null));
            g.data.datasets[0].pointRadius = datos.horas.map(h => (esHoy(consultaActual.fecha) && h.hora === horaLimite ? 6 : 3));
            g.update();
        }

        const visibles = datos.horas.filter(h => h.hora <= horaLimite);
        const total = visibles.reduce((s, h) => s + h.total, 0);
        const sedan = visibles.reduce((s, h) => s + h.sedan, 0);
        const cuatro = visibles.reduce((s, h) => s + h.cuatroPorCuatro, 0);
        const otros = visibles.reduce((s, h) => s + h.otros, 0);
        const verbo = datos.movimiento === 'Entrada' ? 'entraron' : 'salieron';
        const vivo = esHoy(consultaActual.fecha) ? ' &middot; <strong>actualización automática activa</strong>' : '';

        document.getElementById('tituloTotal').textContent =
            `Total de vehículos (${datos.movimiento === 'Entrada' ? 'hora de entrada' : 'hora de salida'})`;
        $resumen.innerHTML =
            `<strong>${datos.nombreParqueo}</strong> &middot; ${consultaActual.fecha}: ${verbo} <strong>${total}</strong> vehículos ` +
            `(${sedan} sedán, ${cuatro} 4x4, ${otros} otros). Fuente: ${datos.fuenteDatos}${vivo}` +
            ` <span class="text-muted small">(${new Date().toLocaleTimeString()})</span>`;
        $resumen.classList.remove('d-none');
    }

    // ---------- Consultas al controlador MVC (que usa el repositorio) ----------
    async function cargarParqueos() {
        $parqueo.innerHTML = '<option value="">-- Seleccione --</option>';
        $parqueo.disabled = true;
        $btn.disabled = true;
        if (!$provincia.value) return;

        const r = await fetch(`${cfg.urlParqueos}?provincia=${encodeURIComponent($provincia.value)}`);
        const parqueos = await r.json();
        for (const p of parqueos) {
            $parqueo.add(new Option(p.nombre, p.id));
        }
        $parqueo.disabled = parqueos.length === 0;
    }

    async function cargarDatos() {
        const c = consultaActual;
        const url = `${cfg.urlDatos}?idParqueo=${c.idParqueo}&fecha=${c.fecha}&movimiento=${c.movimiento}`;
        const r = await fetch(url);
        if (!r.ok) {
            $resumen.textContent = 'No se pudieron obtener los datos.';
            $resumen.classList.remove('d-none');
            return;
        }
        pintar(await r.json());
    }

    async function consultar(evento) {
        evento.preventDefault();
        if (!$parqueo.value || !$fecha.value) return;

        consultaActual = {
            idParqueo: parseInt($parqueo.value, 10),
            fecha: $fecha.value,
            movimiento: document.querySelector('input[name="movimiento"]:checked').value
        };
        await unirseAlGrupo(consultaActual.idParqueo);
        await cargarDatos();
    }

    // ---------- SignalR ----------
    const conexion = new signalR.HubConnectionBuilder()
        .withUrl(cfg.urlHub)
        .withAutomaticReconnect()
        .configureLogging(signalR.LogLevel.Warning)
        .build();

    function estado(texto, clase) {
        $estado.textContent = texto;
        $estado.className = `badge ${clase}`;
    }

    async function unirseAlGrupo(idParqueo) {
        if (conexion.state !== signalR.HubConnectionState.Connected) return;
        if (grupoActual !== null && grupoActual !== idParqueo) {
            await conexion.invoke('SalirDeParqueo', grupoActual);
        }
        await conexion.invoke('UnirseAParqueo', idParqueo);
        grupoActual = idParqueo;
    }

    conexion.on('MovimientoRegistrado', mensaje => {
        const c = consultaActual;
        if (!c || !esHoy(c.fecha)) return;                   // solo se actualiza automáticamente si la fecha es hoy
        if (mensaje.idParqueo !== c.idParqueo) return;
        if (mensaje.movimiento !== c.movimiento) return;
        if (String(mensaje.fechaHora).substring(0, 10) !== c.fecha) return;

        // Si llegan muchos movimientos seguidos se agrupan en una sola recarga.
        clearTimeout(temporizadorRecarga);
        temporizadorRecarga = setTimeout(cargarDatos, 300);
    });

    conexion.onreconnecting(() => estado('reconectando…', 'bg-warning text-dark'));
    conexion.onreconnected(async () => {
        estado('conectado', 'bg-success');
        grupoActual = null;
        if (consultaActual) {
            await unirseAlGrupo(consultaActual.idParqueo);
            await cargarDatos();                             // por si se perdió algún mensaje
        }
    });
    conexion.onclose(() => estado('desconectado', 'bg-danger'));

    async function iniciarSignalR() {
        try {
            await conexion.start();
            estado('conectado', 'bg-success');
            if (consultaActual) await unirseAlGrupo(consultaActual.idParqueo);
        } catch (e) {
            console.error('No se pudo conectar al hub', e);
            estado('sin conexión al API', 'bg-danger');
            setTimeout(iniciarSignalR, 5000);
        }
    }

    // ---------- Eventos ----------
    $provincia.addEventListener('change', cargarParqueos);
    $parqueo.addEventListener('change', () => { $btn.disabled = !$parqueo.value; });
    $form.addEventListener('submit', consultar);

    // Mueve la línea de "hora actual" cada minuto y recarga al cambiar de hora.
    let ultimaHora = ahoraServidor().getHours();
    setInterval(() => {
        if (!consultaActual || !esHoy(consultaActual.fecha)) return;
        const h = ahoraServidor().getHours();
        if (h !== ultimaHora) { ultimaHora = h; cargarDatos(); }
        else Object.values(graficos).forEach(g => g.update('none'));
    }, 60000);

    iniciarSignalR();
})();
