const DestinosPorRol = {
  administrador: 'admin.html',
  encargado: 'index.html'
};

function mostrarMensaje(elemento, texto, ok) {
  elemento.textContent = texto;
  elemento.className = 'msg ' + (ok ? 'ok' : 'error');
}

function limpiarMensaje(elemento) {
  elemento.textContent = '';
  elemento.className = 'msg';
}

async function leerProblem(respuesta) {
  try {
    const problema = await respuesta.json();
    const partes = [problema.title, problema.detail].filter(Boolean);
    return partes.length ? partes.join(': ') : `Error HTTP ${respuesta.status}`;
  } catch {
    return `Error HTTP ${respuesta.status}`;
  }
}

// Centraliza el manejo de la sesión vencida: la API responde 401 y se vuelve al login.
async function pedir(url, opciones) {
  const respuesta = await fetch(url, opciones);

  if (respuesta.status === 401) {
    location.replace('login.html');
    // La navegación reemplaza la página; no conviene que el llamador siga procesando.
    return new Promise(() => {});
  }

  return respuesta;
}

async function exigirRol(rolEsperado) {
  const respuesta = await fetch('/api/auth/me');

  if (!respuesta.ok) {
    location.replace('login.html');
    return null;
  }

  const sesion = await respuesta.json();

  if (sesion.rol !== rolEsperado) {
    location.replace(DestinosPorRol[sesion.rol] ?? 'login.html');
    return null;
  }

  return sesion;
}

async function cerrarSesion() {
  try {
    await fetch('/api/auth/logout', { method: 'POST' });
  } catch {
    // Aunque falle la red, se vuelve a la pantalla de acceso.
  }

  location.replace('login.html');
}
