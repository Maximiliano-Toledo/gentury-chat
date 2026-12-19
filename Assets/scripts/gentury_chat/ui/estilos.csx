// gentury-chat: la hoja de estilos de toda la interfaz. Solo clases con prefijo genturychat-, px y %.
// Regla de la ventana: nada cambia de lugar al abrir. La cabecera y el pie existen siempre y solo
// cambian de opacidad, así las filas quedan quietas. Cerrada, nada recibe el ratón.
// Movimiento: abrir 250 ms, cerrar 150 ms, curva de salida suave; solo late el hueco de una imagen que carga.
// El lugar y el tamaño de la ventana (y de los paneles del costado) los pone GenturyChatVentana; acá van los de fábrica.
// Hoja es una plantilla: los colores y la fuente van como fichas ({texto}, {acento}…) que pone el tema (GenturyChatTema).
// La densidad compacta y el halo del texto van por clase en la ventana.
public static class GenturyChatEstilos
{
	public const string Hud = @"
.genturychat-hud { position: absolute; left: 0px; top: 0px; width: 100%; height: 100%; pointer-events: none; }
";

	public const string Hoja = @"
.genturychat { position: absolute; left: 64px; bottom: 20%; width: 600px; height: 446px; flex-direction: column; padding: 12px; gap: 8px; border: 1px solid rgba( 44, 55, 67, 0 ); border-radius: 10px; background-color: rgba( {fondo_rgb}, 0 ); font-family: {fuente}; font-size: 15px; font-weight: 400; color: {texto}; pointer-events: none; transition: background-color 0.15s ease-out, border-color 0.15s ease-out; }
.genturychat.genturychat-letra0 { font-size: 13px; }
.genturychat.genturychat-letra2 { font-size: 18px; }
.genturychat.genturychat-abierta { pointer-events: all; background-color: {fondo_abierta}; border-color: {borde}; box-shadow: 0px 8px 24px rgba( 0, 0, 0, 0.45 ); transition: background-color 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ), border-color 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ); }

.genturychat-cabecera { flex-direction: row; align-items: center; flex-shrink: 0; height: 40px; margin: -12px -12px 0px -12px; padding: 12px 12px 0px 10px; gap: 4px; cursor: move; opacity: 0; transition: opacity 0.15s ease-out; }
.genturychat-abierta .genturychat-cabecera { opacity: 1; transition: opacity 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ); }
.genturychat-cabecera-mover { flex-shrink: 0; font-size: 16px; color: {tenue}; transition: color 0.15s ease-out; }
.genturychat-cabecera:hover .genturychat-cabecera-mover { color: {texto2}; }
.genturychat-titulo { flex-grow: 1; font-size: 12px; font-weight: 600; letter-spacing: 1px; color: {texto3}; }

.genturychat-esquina { position: absolute; width: 20px; height: 20px; opacity: 0; transition: opacity 0.15s ease-out; }
.genturychat-abierta .genturychat-esquina { opacity: 1; transition: opacity 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ); }
.genturychat-esquina-marca { position: absolute; width: 14px; height: 14px; border: 0px solid {texto3}; transition: border-color 0.15s ease-out; }
.genturychat-esquina:hover .genturychat-esquina-marca { border-color: {acento}; }
.genturychat-esquina:active .genturychat-esquina-marca { border-color: {acento_suave}; }
.genturychat-pos0 .genturychat-esquina { right: -7px; top: -7px; cursor: nesw-resize; }
.genturychat-pos1 .genturychat-esquina { right: -7px; bottom: -7px; cursor: nwse-resize; }
.genturychat-pos2 .genturychat-esquina { left: -7px; top: -7px; cursor: nwse-resize; }
.genturychat-pos3 .genturychat-esquina { left: -7px; bottom: -7px; cursor: nesw-resize; }
.genturychat-pos0 .genturychat-esquina-marca { right: 10px; top: 10px; border-top-width: 3px; border-right-width: 3px; border-top-right-radius: 6px; }
.genturychat-pos1 .genturychat-esquina-marca { right: 10px; bottom: 10px; border-bottom-width: 3px; border-right-width: 3px; border-bottom-right-radius: 6px; }
.genturychat-pos2 .genturychat-esquina-marca { left: 10px; top: 10px; border-top-width: 3px; border-left-width: 3px; border-top-left-radius: 6px; }
.genturychat-pos3 .genturychat-esquina-marca { left: 10px; bottom: 10px; border-bottom-width: 3px; border-left-width: 3px; border-bottom-left-radius: 6px; }

.genturychat-medio { flex-direction: column; flex-grow: 1; flex-shrink: 1; flex-basis: 0px; min-height: 0px; justify-content: flex-end; }
.genturychat-pos1 .genturychat-medio { justify-content: flex-start; }
.genturychat-pos3 .genturychat-medio { justify-content: flex-start; }
.genturychat-lista { flex-direction: column; flex-shrink: 1; min-height: 0px; max-height: 100%; gap: 2px; overflow-y: scroll; }
.genturychat-sin-reemplazo .genturychat-lista { opacity: 0; }
.genturychat-abierta.genturychat-sin-reemplazo .genturychat-lista { opacity: 1; }

.genturychat-fila { flex-direction: row; flex-shrink: 0; align-items: flex-start; align-self: flex-start; max-width: 100%; gap: 8px; padding: 4px 8px; border-radius: 6px; background-color: {fondo_fila}; opacity: 1; transition: opacity 0.35s ease-out, background-color 0.15s ease-out, transform 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ); }
.genturychat-fila:intro { opacity: 0; transform: translateY( 8px ); }
.genturychat-fila.genturychat-vieja { opacity: 0; }
.genturychat-abierta .genturychat-fila { align-self: stretch; background-color: rgba( {fondo_rgb}, 0 ); }
.genturychat-abierta .genturychat-fila.genturychat-vieja { opacity: 1; }
.genturychat-abierta .genturychat-fila { cursor: pointer; }
.genturychat-abierta .genturychat-fila:hover { background-color: rgba( {acento_rgb}, 0.10 ); }
.genturychat-abierta .genturychat-fila.genturychat-marcada { background-color: rgba( {acento_rgb}, 0.22 ); }
.genturychat-abierta .genturychat-fila.genturychat-marcada:hover { background-color: rgba( {acento_rgb}, 0.28 ); }

.genturychat-avatar { flex-shrink: 0; width: 22px; height: 22px; border-radius: 5px; background-color: {borde}; background-size: cover; }
.genturychat-letra0 .genturychat-avatar { width: 20px; height: 20px; }
.genturychat-letra2 .genturychat-avatar { width: 26px; height: 26px; }
.genturychat-icono { flex-shrink: 0; width: 22px; height: 22px; justify-content: center; align-items: center; font-size: 18px; color: {texto3}; }
.genturychat-chip { flex-shrink: 0; height: 22px; padding: 0px 7px; align-items: center; border-radius: 5px; background-color: {acento}; font-size: 12px; font-weight: 700; letter-spacing: 0.5px; color: {sobre_acento}; }
.genturychat-letra2 .genturychat-icono { height: 26px; }
.genturychat-letra2 .genturychat-chip { height: 26px; }

.genturychat-contenido { flex-direction: column; flex-grow: 1; flex-shrink: 1; min-width: 0px; gap: 4px; }
.genturychat-cuerpo { display: block; flex-shrink: 0; white-space: normal; word-break: break-word; }
.genturychat-in { display: inline; white-space: normal; word-break: break-word; }
.genturychat-nombre { font-weight: 600; color: {acento}; }
.genturychat-hora { color: {texto4}; }
.genturychat-enlace { color: {acento_suave}; text-decoration: underline; }
.genturychat-aviso .genturychat-tramo { font-weight: 500; color: {texto3}; }

.genturychat-nuevos { position: absolute; right: 8px; bottom: 6px; flex-direction: row; align-items: center; gap: 4px; height: 28px; padding: 0px 10px 0px 6px; border-radius: 14px; background-color: {acento}; font-size: 12px; font-weight: 600; color: {sobre_acento}; opacity: 0; pointer-events: none; transform: translateY( 4px ); transition: opacity 0.15s ease-out, transform 0.15s ease-out, background-color 0.15s ease-out; }
.genturychat-abierta .genturychat-nuevos.genturychat-visible { opacity: 1; pointer-events: all; transform: translateY( 0px ); transition: opacity 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ), transform 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ), background-color 0.15s ease-out; }
.genturychat-abierta .genturychat-nuevos.genturychat-visible:hover { background-color: {acento_suave}; }
.genturychat-nuevos-icono { font-size: 16px; color: {sobre_acento}; }

.genturychat-cartel { position: absolute; left: 0px; bottom: 6px; width: 100%; flex-direction: row; justify-content: center; opacity: 0; pointer-events: none; transform: translateY( 8px ); transition: opacity 0.15s ease-out, transform 0.15s ease-out; }
.genturychat-cartel.genturychat-visible { opacity: 1; transform: translateY( 0px ); transition: opacity 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ), transform 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ); }
.genturychat-cartel-texto { max-width: 90%; padding: 5px 12px; border: 1px solid {acento}; border-radius: 6px; background-color: {superficie}; box-shadow: 0px 4px 12px rgba( 0, 0, 0, 0.4 ); font-size: 13px; font-weight: 500; color: {texto}; }

.genturychat-pie { flex-direction: row; align-items: center; flex-shrink: 0; min-height: 36px; gap: 6px; opacity: 0; transition: opacity 0.15s ease-out; }
.genturychat-abierta .genturychat-pie { opacity: 1; transition: opacity 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ); }

.genturychat-campo { flex-grow: 1; flex-shrink: 1; min-width: 0px; height: 36px; padding: 0px 10px; align-items: center; border: 1px solid {borde}; border-radius: 6px; background-color: {campo}; font-family: {fuente}; font-size: 15px; font-weight: 400; color: {texto}; caret-color: {acento}; transition: border-color 0.15s ease-out; }
.genturychat-campo:hover { border-color: {borde_fuerte}; }
.genturychat-campo:focus { border-color: {acento}; }
.genturychat-campo .placeholder { color: {texto4}; }
.genturychat-contador { flex-shrink: 0; width: 30px; justify-content: flex-end; font-size: 13px; font-weight: 500; color: {texto3}; display: none; }
.genturychat-contador.genturychat-visible { display: flex; }
.genturychat-contador.genturychat-justo { color: {peligro}; }
.genturychat-boton { flex-shrink: 0; width: 36px; height: 36px; justify-content: center; align-items: center; border: 1px solid rgba( 44, 55, 67, 0 ); border-radius: 6px; background-color: rgba( {acento_rgb}, 0 ); transition: background-color 0.15s ease-out, border-color 0.15s ease-out; }
.genturychat-boton:hover { background-color: rgba( {acento_rgb}, 0.12 ); }
.genturychat-boton:active { background-color: rgba( {acento_rgb}, 0.22 ); }
.genturychat-boton.genturychat-activo { background-color: rgba( {acento_rgb}, 0.18 ); border-color: {acento}; }
.genturychat-boton-icono { font-size: 20px; color: {texto2}; }
.genturychat-boton:hover .genturychat-boton-icono { color: {texto}; }
.genturychat-boton.genturychat-activo .genturychat-boton-icono { color: {acento_suave}; }

.genturychat-sugerencias { position: absolute; left: 0px; bottom: 6px; width: 280px; max-width: 100%; flex-direction: column; gap: 2px; padding: 4px; border: 1px solid {borde}; border-radius: 8px; background-color: {superficie}; box-shadow: 0px 4px 12px rgba( 0, 0, 0, 0.4 ); display: none; }
.genturychat-abierta .genturychat-sugerencias.genturychat-visible { display: flex; }
.genturychat-sugerencia { flex-direction: row; align-items: center; flex-shrink: 0; gap: 8px; height: 30px; padding: 0px 8px; border-radius: 5px; background-color: rgba( {acento_rgb}, 0 ); transition: background-color 0.15s ease-out; }
.genturychat-sugerencia:hover { background-color: rgba( {acento_rgb}, 0.12 ); }
.genturychat-sugerencia.genturychat-primera { background-color: rgba( {acento_rgb}, 0.18 ); }
.genturychat-sugerencia-signo { font-size: 17px; }
.genturychat-sugerencia-nombre { font-size: 13px; font-weight: 500; color: {texto2}; }
.genturychat-sugerencias-pista { position: absolute; right: 10px; top: 9px; height: 20px; padding: 0px 6px; align-items: center; border: 1px solid {borde_fuerte}; border-radius: 4px; font-size: 12px; font-weight: 600; color: {texto3}; }

.genturychat-emojis { position: absolute; width: 336px; height: 388px; flex-direction: column; gap: 8px; padding: 12px; border: 1px solid {borde}; border-radius: 10px; background-color: rgba( {fondo_rgb}, 0.97 ); box-shadow: 0px 8px 24px rgba( 0, 0, 0, 0.45 ); opacity: 0; pointer-events: none; transform: scale( 0.99 ); transition: opacity 0.15s ease-out, transform 0.15s ease-out; }
.genturychat-pos0 .genturychat-emojis { transform-origin: 0% 100%; }
.genturychat-pos1 .genturychat-emojis { transform-origin: 0% 0%; }
.genturychat-pos2 .genturychat-emojis { transform-origin: 100% 100%; }
.genturychat-pos3 .genturychat-emojis { transform-origin: 100% 0%; }
.genturychat-abierta .genturychat-emojis.genturychat-visible { opacity: 1; pointer-events: all; transform: scale( 1 ); transition: opacity 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ), transform 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ); }
.genturychat-emojis-buscador { flex-grow: 0; flex-shrink: 0; }
.genturychat-emojis-rotulo { flex-shrink: 0; font-size: 12px; font-weight: 600; letter-spacing: 1px; color: {texto3}; }
.genturychat-emojis-recientes { flex-direction: row; flex-wrap: wrap; flex-shrink: 0; max-height: 76px; overflow: hidden; }
.genturychat-emojis-grilla { flex-direction: row; flex-wrap: wrap; align-content: flex-start; flex-grow: 1; flex-shrink: 1; min-height: 0px; overflow-y: scroll; }
.genturychat-emoji { flex-shrink: 0; width: 38px; height: 38px; justify-content: center; align-items: center; border-radius: 6px; background-color: rgba( {acento_rgb}, 0 ); font-size: 22px; transition: background-color 0.15s ease-out; }
.genturychat-emoji:hover { background-color: rgba( {acento_rgb}, 0.16 ); }
.genturychat-emoji:active { background-color: rgba( {acento_rgb}, 0.28 ); }
.genturychat-emojis-vacio { flex-shrink: 0; font-size: 13px; color: {texto2}; display: none; }
.genturychat-emojis-vacio.genturychat-visible { display: flex; }
.genturychat-oculto { display: none; }
.genturychat-retirado { display: none; }

.genturychat-seleccion { flex-direction: row; align-items: center; flex-shrink: 0; gap: 6px; margin-top: 6px; padding: 5px 5px 5px 12px; border: 1px solid {borde}; border-radius: 8px; background-color: {superficie}; }
.genturychat-seleccion-pista { flex-grow: 1; flex-shrink: 1; min-width: 0px; font-size: 13px; font-weight: 500; color: {texto3}; }
.genturychat-accion { flex-shrink: 0; height: 30px; padding: 0px 12px; align-items: center; border-radius: 6px; background-color: rgba( {acento_rgb}, 0 ); font-size: 13px; font-weight: 600; color: {texto2}; transition: background-color 0.15s ease-out; }
.genturychat-accion:hover { background-color: rgba( {acento_rgb}, 0.12 ); color: {texto}; }
.genturychat-accion.genturychat-principal { background-color: {acento}; color: {sobre_acento}; }
.genturychat-accion.genturychat-principal:hover { background-color: {acento_suave}; color: {sobre_acento}; }
.genturychat-seleccionando .genturychat-nuevos { bottom: 54px; }
.genturychat-seleccionando .genturychat-cartel { bottom: 54px; }
.genturychat-seleccionando .genturychat-sugerencias { bottom: 54px; }

.genturychat-imagen { flex-direction: column; flex-shrink: 0; align-self: flex-start; max-width: 100%; gap: 6px; padding: 6px 6px 6px 10px; border: 1px solid {borde}; border-radius: 8px; background-color: {superficie}; font-size: 13px; font-weight: 400; color: {texto2}; }
.genturychat-imagen.genturychat-imagen-apagada { background-color: rgba( {superficie_rgb}, 0.55 ); }
.genturychat-imagen-fila { flex-direction: row; align-items: center; gap: 10px; min-width: 0px; }
.genturychat-imagen-icono { flex-shrink: 0; font-size: 20px; color: {acento_suave}; }
.genturychat-imagen-apagada .genturychat-imagen-icono { color: {texto3}; }
.genturychat-imagen-textos { flex-direction: column; flex-grow: 1; flex-shrink: 1; min-width: 0px; }
.genturychat-imagen-titulo { font-weight: 600; color: {texto}; white-space: normal; word-break: break-word; }
.genturychat-imagen-texto { color: {texto2}; white-space: normal; word-break: break-word; }
.genturychat-imagen-sitio { font-size: 12px; font-weight: 500; color: {texto3}; white-space: normal; word-break: break-word; }
.genturychat-imagen.genturychat-imagen-sola { padding: 0px; border-width: 0px; background-color: rgba( {superficie_rgb}, 0 ); }
.genturychat-imagen-marco { flex-shrink: 0; justify-content: center; align-items: center; border-radius: 6px; background-color: {campo}; overflow: hidden; }
.genturychat-imagen-hueco { position: absolute; left: 0px; top: 0px; width: 100%; height: 100%; justify-content: center; align-items: center; font-size: 28px; color: {tenue}; animation-name: genturychat-late; animation-duration: 1s; animation-iteration-count: infinite; animation-timing-function: linear; transition: opacity 0.4s ease-in-out; }
.genturychat-cargada .genturychat-imagen-hueco { opacity: 0; animation-name: none; }
@keyframes genturychat-late { 0% { opacity: 1; } 50% { opacity: 0.5; } 100% { opacity: 1; } }
.genturychat-imagen-foto { flex-shrink: 0; background-size: contain; background-repeat: no-repeat; background-position: center; opacity: 1; filter: blur( 0px ); transition: opacity 0.4s ease-in-out, filter 0.4s ease-in-out; }
.genturychat-imagen-foto:intro { opacity: 0; filter: blur( 2px ); }

.genturychat-menu { position: absolute; left: 0px; top: 0px; width: 100%; height: 100%; font-family: {fuente}; font-size: 14px; font-weight: 400; color: {texto}; opacity: 0; pointer-events: none; transition: opacity 0.15s ease-out; }
.genturychat-menu.genturychat-visible { opacity: 1; pointer-events: all; transition: opacity 0.2s cubic-bezier( 0.22, 1, 0.36, 1 ); }
.genturychat-menu-lista { position: absolute; width: 280px; flex-direction: column; padding: 4px; border: 1px solid {borde}; border-radius: 8px; background-color: {superficie}; box-shadow: 0px 8px 24px rgba( 0, 0, 0, 0.45 ); transform: scale( 0.97 ); transform-origin: 0% 0%; transition: transform 0.15s ease-out; }
.genturychat-menu.genturychat-visible .genturychat-menu-lista { transform: scale( 1 ); transition: transform 0.2s cubic-bezier( 0.22, 1, 0.36, 1 ); }
.genturychat-menu-opcion { flex-direction: row; align-items: center; flex-shrink: 0; height: 32px; gap: 10px; padding: 0px 10px; border-radius: 5px; background-color: rgba( {acento_rgb}, 0 ); cursor: pointer; transition: background-color 0.15s ease-out; }
.genturychat-menu-opcion:hover { background-color: rgba( {acento_rgb}, 0.14 ); }
.genturychat-menu-opcion.genturychat-enfocada { background-color: rgba( {acento_rgb}, 0.20 ); }
.genturychat-menu-icono { flex-shrink: 0; font-size: 18px; color: {texto3}; }
.genturychat-menu-texto { flex-shrink: 1; min-width: 0px; white-space: nowrap; }
.genturychat-menu-opcion.genturychat-peligro .genturychat-menu-texto { color: {peligro}; }
.genturychat-menu-opcion.genturychat-peligro .genturychat-menu-icono { color: {peligro}; }
.genturychat-menu-separador { flex-shrink: 0; height: 1px; margin: 4px 6px; background-color: {borde}; }

.genturychat-cabecera .genturychat-boton { width: 28px; height: 28px; cursor: pointer; }
.genturychat-cabecera .genturychat-boton-icono { font-size: 18px; }

.genturychat-ajustes { position: absolute; width: 440px; height: 560px; flex-direction: column; border: 1px solid {borde}; border-radius: 10px; background-color: rgba( {fondo_rgb}, 0.97 ); box-shadow: 0px 8px 24px rgba( 0, 0, 0, 0.45 ); font-size: 14px; font-weight: 400; color: {texto}; pointer-events: all; opacity: 1; transform: scale( 1 ); transition: opacity 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ), transform 0.25s cubic-bezier( 0.22, 1, 0.36, 1 ); }
.genturychat-ajustes:intro { opacity: 0; transform: scale( 0.99 ); }
.genturychat-pos0 .genturychat-ajustes { transform-origin: 0% 100%; }
.genturychat-pos1 .genturychat-ajustes { transform-origin: 0% 0%; }
.genturychat-pos2 .genturychat-ajustes { transform-origin: 100% 100%; }
.genturychat-pos3 .genturychat-ajustes { transform-origin: 100% 0%; }
.genturychat-letra0 .genturychat-ajustes { font-size: 13px; }
.genturychat-letra2 .genturychat-ajustes { font-size: 17px; }
.genturychat-ajustes-cabeza { flex-direction: row; align-items: center; flex-shrink: 0; gap: 6px; padding: 10px 10px 0px 16px; }
.genturychat-ajustes-titulo { flex-grow: 1; flex-shrink: 1; min-width: 0px; font-size: 15px; font-weight: 600; color: {texto}; }
.genturychat-ajustes-cabeza .genturychat-boton { width: 30px; height: 30px; }
.genturychat-ajustes-pestanas { flex-direction: row; flex-shrink: 0; gap: 4px; padding: 4px 12px 0px 12px; border-bottom: 1px solid {borde}; }
.genturychat-pestana { flex-shrink: 0; height: 36px; padding: 0px 10px; align-items: center; border-bottom: 2px solid rgba( {acento_rgb}, 0 ); font-weight: 600; color: {texto3}; cursor: pointer; transition: color 0.15s ease-out, border-color 0.15s ease-out; }
.genturychat-pestana:hover { color: {texto}; }
.genturychat-pestana.genturychat-activa { color: {texto}; border-bottom-color: {acento}; }
.genturychat-ajustes-cuerpo { flex-direction: column; flex-grow: 1; flex-shrink: 1; min-height: 0px; gap: 18px; padding: 14px 16px 16px 16px; overflow-y: scroll; }
.genturychat-ajustes-grupo { flex-direction: column; flex-shrink: 0; gap: 6px; }
.genturychat-ajustes-rotulo { flex-shrink: 0; font-weight: 600; color: {texto2}; white-space: normal; }
.genturychat-ajustes-nota { flex-shrink: 0; font-size: 13px; font-weight: 400; color: {texto3}; white-space: normal; word-break: break-word; }
.genturychat-letra0 .genturychat-ajustes-nota { font-size: 12px; }
.genturychat-letra2 .genturychat-ajustes-nota { font-size: 15px; }
.genturychat-ajustes-nota.genturychat-cambia { color: {acento_suave}; }
.genturychat-ajustes-nota.genturychat-mal { color: {peligro}; }
.genturychat-opciones { flex-direction: column; flex-shrink: 0; gap: 3px; padding: 3px; border: 1px solid {borde}; border-radius: 8px; background-color: {campo}; }
.genturychat-opciones-fila { flex-direction: row; gap: 3px; }
.genturychat-opcion { flex-grow: 1; flex-shrink: 1; flex-basis: 0px; min-width: 0px; min-height: 32px; padding: 4px 6px; justify-content: center; align-items: center; border: 1px solid rgba( {acento_rgb}, 0 ); border-radius: 6px; background-color: rgba( {acento_rgb}, 0 ); font-weight: 500; color: {texto2}; text-align: center; white-space: normal; cursor: pointer; transition: background-color 0.15s ease-out, border-color 0.15s ease-out; }
.genturychat-opcion:hover { background-color: rgba( {acento_rgb}, 0.12 ); color: {texto}; }
.genturychat-opciones-lista .genturychat-opcion { justify-content: flex-start; padding: 4px 12px; text-align: left; }
.genturychat-opcion.genturychat-elegida { background-color: rgba( {acento_rgb}, 0.18 ); border-color: {acento}; color: {texto}; }
.genturychat-casilla { flex-direction: row; flex-shrink: 0; align-items: flex-start; gap: 10px; padding: 2px 0px; cursor: pointer; }
.genturychat-casilla:hover .genturychat-casilla-caja { border-color: {tenue}; }
.genturychat-casilla-caja { flex-shrink: 0; width: 20px; height: 20px; margin-top: 1px; justify-content: center; align-items: center; border: 2px solid {borde_fuerte}; border-radius: 5px; background-color: {campo}; transition: background-color 0.15s ease-out, border-color 0.15s ease-out; }
.genturychat-casilla-marca { font-size: 16px; color: {sobre_acento}; opacity: 0; }
.genturychat-casilla.genturychat-marcada .genturychat-casilla-caja { border-color: {acento}; background-color: {acento}; }
.genturychat-casilla.genturychat-marcada .genturychat-casilla-marca { opacity: 1; }
.genturychat-casilla-textos { flex-direction: column; flex-grow: 1; flex-shrink: 1; min-width: 0px; gap: 3px; }
.genturychat-casilla-texto { font-weight: 500; color: {texto}; white-space: normal; }
.genturychat-ajustes-numero { flex-direction: row; flex-shrink: 0; align-items: center; gap: 10px; }
.genturychat-ajustes-numero .genturychat-ajustes-rotulo { flex-grow: 1; flex-shrink: 1; min-width: 0px; }
.genturychat-ajustes .genturychat-campo { font-size: 14px; }
.genturychat-letra2 .genturychat-ajustes .genturychat-campo { font-size: 17px; }
.genturychat-ajustes-entrada { flex-grow: 0; flex-shrink: 0; width: 96px; }
.genturychat-ajustes-rangos { flex-grow: 0; flex-shrink: 0; width: 100%; }
.genturychat-ajustes-marco { flex-direction: column; flex-shrink: 0; max-height: 150px; overflow-y: scroll; border-radius: 6px; }
.genturychat-ajustes-sitios { flex-grow: 0; flex-shrink: 0; width: 100%; height: auto; min-height: 112px; padding: 8px 10px; align-items: flex-start; }
.genturychat-ajustes-sitios label { width: 100%; white-space: pre-wrap; word-break: break-all; }
.genturychat-ajustes-avisos { flex-direction: column; flex-shrink: 0; gap: 2px; }
.genturychat-ajustes-aviso { flex-direction: column; flex-shrink: 0; gap: 8px; padding: 9px 12px; border: 1px solid {acento}; border-radius: 8px; background-color: {superficie}; }
.genturychat-ajustes-aviso-texto { font-size: 13px; color: {texto}; white-space: normal; }
.genturychat-ajustes-aviso .genturychat-accion { align-self: flex-start; border: 1px solid {borde_fuerte}; }
.genturychat-ajustes-pie { flex-direction: row; flex-shrink: 0; align-items: center; gap: 12px; padding: 10px 12px 10px 16px; border-top: 1px solid {borde}; }
.genturychat-ajustes-estado { flex-grow: 1; flex-shrink: 1; min-width: 0px; font-size: 13px; font-weight: 500; color: {texto3}; white-space: normal; }
.genturychat-ajustes-estado.genturychat-bien { color: {acento_suave}; }
.genturychat-ajustes-estado.genturychat-mal { color: {peligro}; }
.genturychat-ajustes-fabrica { align-self: flex-start; border: 1px solid {borde_fuerte}; cursor: pointer; }
.genturychat-ajustes-guardar { height: 34px; padding: 0px 18px; }
.genturychat-accion.genturychat-principal.genturychat-deshabilitada { background-color: {borde}; color: {texto4}; cursor: default; }
.genturychat-boton:focus, .genturychat-accion:focus, .genturychat-opcion:focus, .genturychat-pestana:focus, .genturychat-nuevos:focus { outline: 2px solid {acento_suave}; }
.genturychat-casilla:focus .genturychat-casilla-caja { outline: 2px solid {acento_suave}; }
.genturychat-emojis-grilla:focus .genturychat-emoji.genturychat-marcada, .genturychat-emojis-recientes:focus .genturychat-emoji.genturychat-marcada { background-color: rgba( {acento_rgb}, 0.22 ); outline: 2px solid {acento_suave}; }
.genturychat-abierta .genturychat-lista:focus .genturychat-fila.genturychat-enfocada { background-color: rgba( {acento_rgb}, 0.14 ); outline: 2px solid {acento_suave}; }

.genturychat-compacta .genturychat-lista { gap: 0px; }
.genturychat-compacta .genturychat-fila { gap: 6px; padding: 1px 8px; }
.genturychat-compacta .genturychat-contenido { gap: 2px; }
.genturychat-compacta .genturychat-avatar { width: 18px; height: 18px; }
.genturychat-compacta .genturychat-icono { width: 18px; height: 18px; font-size: 15px; }
.genturychat-compacta .genturychat-chip { height: 18px; padding: 0px 5px; font-size: 11px; }
.genturychat-letra2.genturychat-compacta .genturychat-avatar { width: 22px; height: 22px; }
.genturychat-letra2.genturychat-compacta .genturychat-icono { height: 22px; }
.genturychat-letra2.genturychat-compacta .genturychat-chip { height: 22px; }
.genturychat-halo .genturychat-in, .genturychat-halo .genturychat-icono, .genturychat-halo .genturychat-titulo, .genturychat-halo .genturychat-contador, .genturychat-halo .genturychat-cabecera-mover, .genturychat-halo .genturychat-cabecera .genturychat-boton-icono, .genturychat-halo .genturychat-pie .genturychat-boton-icono { text-shadow: {halo}; }

.genturychat-temas .genturychat-opcion { flex-direction: column; gap: 4px; padding: 6px 4px; }
.genturychat-fuentes .genturychat-opcion { height: 36px; min-height: 36px; padding: 0px 6px; }
.genturychat-tema-muestra { flex-direction: row; flex-shrink: 0; width: 44px; height: 16px; padding: 3px; gap: 3px; border: 1px solid {borde_fuerte}; border-radius: 4px; }
.genturychat-tema-punto { flex-grow: 1; border-radius: 2px; }
.genturychat-muestras { flex-direction: row; flex-wrap: wrap; flex-shrink: 0; gap: 6px; }
.genturychat-muestra { flex-shrink: 0; width: 34px; height: 34px; justify-content: center; align-items: center; border: 2px solid rgba( {acento_rgb}, 0 ); border-radius: 17px; cursor: pointer; transition: border-color 0.15s ease-out; }
.genturychat-muestra:hover { border-color: {borde_fuerte}; }
.genturychat-muestra.genturychat-elegida { border-color: {texto}; }
.genturychat-muestra-color { width: 22px; height: 22px; border-radius: 11px; }
.genturychat-muestra-marca { font-size: 16px; color: {sobre_acento}; opacity: 0; }
.genturychat-muestra.genturychat-elegida .genturychat-muestra-marca { opacity: 1; }
.genturychat-deslizador { flex-direction: row; flex-shrink: 0; align-items: center; gap: 12px; }
.genturychat-deslizador-pista { flex-grow: 1; flex-shrink: 1; height: 28px; justify-content: center; cursor: pointer; }
.genturychat-deslizador-riel { position: absolute; left: 0px; top: 11px; width: 100%; height: 6px; border-radius: 3px; background-color: {borde}; }
.genturychat-deslizador-lleno { position: absolute; left: 0px; top: 11px; height: 6px; border-radius: 3px; background-color: {acento}; }
.genturychat-deslizador-perilla { position: absolute; top: 5px; width: 18px; height: 18px; margin-left: -9px; border: 2px solid {acento}; border-radius: 9px; background-color: {texto}; transition: border-color 0.15s ease-out; }
.genturychat-deslizador-pista:hover .genturychat-deslizador-perilla { border-color: {acento_suave}; }
.genturychat-deslizador-valor { flex-shrink: 0; width: 48px; justify-content: flex-end; font-weight: 600; color: {texto2}; }
.genturychat-deslizador-pista:focus .genturychat-deslizador-perilla { outline: 2px solid {acento_suave}; }
.genturychat-muestra:focus { outline: 2px solid {acento_suave}; }
";

	// La hoja de un tema: la plantilla con los valores de cada ficha.
	public static string Para( GenturyChatTema tema )
	{
		StringBuilder sb = new StringBuilder( Hoja );
		foreach ( KeyValuePair<string, string> par in tema.Valores() ) sb.Replace( "{" + par.Key + "}", par.Value );
		return sb.ToString();
	}
}

// La hoja del tema puesta en un panel (la ventana o el menú). Cambiar de tema cambia la hoja entera: la nueva se arma
// antes de sacar la vieja, así un problema deja la que estaba. Cada tema tiene la suya, compartida y armada una vez.
public sealed class GenturyChatHojaTema
{
	private Sandbox.UI.StyleSheet hoja;
	public string Firma { get; private set; }

	public void Poner( Sandbox.UI.Panel panel, GenturyChatTema tema )
	{
		string firma = tema.Firma();
		if ( hoja != null && firma == Firma ) return;
		Sandbox.UI.StyleSheet nueva = Sandbox.UI.StyleSheet.FromInline( GenturyChatEstilos.Para( tema ), firma );
		if ( nueva == null ) return;
		if ( hoja != null ) panel.StyleSheet.Remove( hoja );
		panel.StyleSheet.Add( nueva );
		hoja = nueva;
		Firma = firma;
	}
}
